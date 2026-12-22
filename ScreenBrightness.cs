using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Windows exposes external monitor brightness through DDC/CI and built-in
// display brightness through WMI. Only the monitor containing the guide is adjusted.
internal static class ScreenBrightness {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    internal struct PhysicalMonitor {
        internal IntPtr Handle;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] internal string Name;
    }
    [DllImport("user32.dll")] internal static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
    [DllImport("dxva2.dll",SetLastError=true)]
    static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor,out uint count);
    [DllImport("dxva2.dll",SetLastError=true)]
    static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor,uint count,[Out] PhysicalMonitor[] devices);
    [DllImport("dxva2.dll")] static extern bool DestroyPhysicalMonitors(uint count,[In] PhysicalMonitor[] devices);
    [DllImport("dxva2.dll",SetLastError=true)]
    static extern bool GetMonitorBrightness(IntPtr monitor,out uint minimum,out uint current,out uint maximum);
    [DllImport("dxva2.dll",SetLastError=true)]
    static extern bool SetMonitorBrightness(IntPtr monitor,uint brightness);

    internal static int NextPercent(int current,int steps){
        return Math.Max(0,Math.Min(100,current+steps*5));
    }
    internal static int ToPercent(uint minimum,uint current,uint maximum){
        if(maximum<=minimum)throw new IOException("The monitor returned an invalid brightness range.");
        return (int)Math.Round(100.0*(Math.Max(minimum,Math.Min(maximum,current))-minimum)/(maximum-minimum));
    }
    internal static uint FromPercent(uint minimum,uint maximum,int percent){
        return minimum+(uint)Math.Round((maximum-minimum)*Math.Max(0,Math.Min(100,percent))/100.0);
    }
    internal sealed class Display : IDisposable {
        readonly PhysicalMonitor[] monitors;
        readonly IntPtr selected;
        internal Display(IntPtr monitor){
            uint count;
            if(monitor==IntPtr.Zero||!GetNumberOfPhysicalMonitorsFromHMONITOR(monitor,out count)||count==0)
                throw new IOException("Windows could not enumerate the physical monitor.");
            monitors=new PhysicalMonitor[count];
            if(!GetPhysicalMonitorsFromHMONITOR(monitor,count,monitors))
                throw new IOException("Windows could not open the physical monitor.");
            try{
                bool supported=false;
                foreach(var device in monitors){
                    uint min,cur,max;
                    if(GetMonitorBrightness(device.Handle,out min,out cur,out max)&&max>min){
                        selected=device.Handle;supported=true;break;
                    }
                }
                if(!supported)throw new IOException("The monitor does not expose DDC/CI brightness.");
            }catch{Dispose();throw;}
        }
        internal uint[] Read(){
            uint min,cur,max;
            if(!GetMonitorBrightness(selected,out min,out cur,out max)||max<=min)
                throw new IOException("Could not read the monitor brightness.");
            return new[]{min,cur,max};
        }
        internal void SetRaw(uint value){
            if(!SetMonitorBrightness(selected,value))throw new IOException("The monitor rejected the brightness change.");
        }
        internal int Adjust(int steps){
            uint[] state=Read();
            int desired=NextPercent(ToPercent(state[0],state[1],state[2]),steps);
            uint target=FromPercent(state[0],state[2],desired);
            if(target!=state[1])SetRaw(target);
            uint[] actual=Read();
            return ToPercent(actual[0],actual[1],actual[2]);
        }
        public void Dispose(){DestroyPhysicalMonitors((uint)monitors.Length,monitors);}
    }

    internal static int Adjust(IntPtr monitor,int steps,bool singleScreen){
        Display display=null;
        try{display=new Display(monitor);}
        catch(IOException){if(!singleScreen)throw;}
        if(display!=null){using(display){return display.Adjust(steps);}}
        return AdjustInternal(steps);
    }
    static int AdjustInternal(int steps){
        var scope=new ManagementScope(@"root\wmi");
        using(var query=new ManagementObjectSearcher(scope,new ObjectQuery("SELECT * FROM WmiMonitorBrightness WHERE Active=True")))
        using(var results=query.Get()){
            var active=results.Cast<ManagementObject>().ToArray();
            try{
                if(active.Length!=1)throw new IOException("No single internal display brightness controller found.");
                var brightness=active[0];
                int current=Convert.ToInt32(brightness["CurrentBrightness"]);
                int desired=NextPercent(current,steps);
                var levels=(brightness["Level"] as byte[])??new byte[0];
                if(levels.Length>0){
                    var candidates=levels.OrderBy(level=>Math.Abs(level-desired)).ToArray();
                    desired=candidates[0];
                    if(desired==current&&steps>0)desired=levels.Where(level=>level>current).Select(level=>(int)level).DefaultIfEmpty(current).Min();
                    if(desired==current&&steps<0)desired=levels.Where(level=>level<current).Select(level=>(int)level).DefaultIfEmpty(current).Max();
                }
                if(desired==current)return current;
                using(var methodQuery=new ManagementObjectSearcher(scope,new ObjectQuery("SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=True")))
                using(var methods=methodQuery.Get()){
                    foreach(ManagementObject method in methods){
                        using(method){
                            if(!String.Equals(Convert.ToString(method["InstanceName"]),Convert.ToString(brightness["InstanceName"]),StringComparison.OrdinalIgnoreCase))continue;
                            using(var input=method.GetMethodParameters("WmiSetBrightness")){
                                input["Timeout"]=(uint)0;
                                input["Brightness"]=(byte)desired;
                                using(var output=method.InvokeMethod("WmiSetBrightness",input,null)){
                                    if(Convert.ToUInt32(output["ReturnValue"])!=0)throw new IOException("Windows rejected the display brightness change.");
                                }
                            }
                            brightness.Get();
                            return Convert.ToInt32(brightness["CurrentBrightness"]);
                        }
                    }
                }
                throw new IOException("Windows could not find the display brightness method.");
            }finally{foreach(var item in active)item.Dispose();}
        }
    }
}

partial class Deck {
    int brightnessSteps;
    long brightnessDue,brightnessFeedbackUntil;
    bool brightnessBusy;
    string brightnessFeedback;

    void QueueBrightness(int delta){
        brightnessSteps=Math.Max(-20,Math.Min(20,brightnessSteps+delta));
        brightnessDue=time.ElapsedMilliseconds+120;
    }
    void UpdateBrightness(long now){
        if(brightnessFeedback!=null&&now>=brightnessFeedbackUntil){
            brightnessFeedback=null;Invalidate();
        }
        if(brightnessBusy||brightnessSteps==0||now<brightnessDue)return;
        int steps=brightnessSteps;
        brightnessSteps=0;brightnessBusy=true;
        IntPtr monitor=ScreenBrightness.MonitorFromWindow(Handle,2);
        bool singleScreen=Screen.AllScreens.Length==1;
        System.Threading.ThreadPool.QueueUserWorkItem(_=>{
            string feedback;
            try{feedback="Screen brightness "+ScreenBrightness.Adjust(monitor,steps,singleScreen)+"%";}
            catch(Exception){feedback="Screen brightness unavailable";}
            try{
                BeginInvoke(new Action(()=>{
                    brightnessBusy=false;brightnessFeedback=feedback;
                    brightnessFeedbackUntil=time.ElapsedMilliseconds+2200;Invalidate();
                }));
            }catch(InvalidOperationException){}
        });
    }
}
