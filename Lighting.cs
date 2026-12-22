using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

// G-LRA k6_n1, SDCX configuration protocol, USB VID:PID 36AE:246F.
// Only the vendor lighting interface is opened. Keyboard assignments are untouched.
internal sealed class KeypadLighting : IDisposable {
    internal static readonly int[] KeyIndices={0,1,2,7,8,9};
    const int CustomMode=12;
    const int ReportSize=65;
    readonly SafeFileHandle handle;
    readonly FileStream stream;

    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List_Size(out uint size,ref Guid interfaceClass,string device,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List(ref Guid interfaceClass,string device,[Out] char[] paths,uint size,uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint creation,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool CancelIoEx(SafeFileHandle file,IntPtr overlapped);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle file,out IntPtr data);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data,byte[] caps);
    [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle file,byte[] data,int length);

    internal sealed class State {
        internal readonly byte[] Light,Table;
        internal State(byte[] light,byte[] table){Light=light;Table=table;}
        internal int Mode {get{return Light[2];}}
        internal int Brightness {get{return Light[3];}}
        internal Color[] Colors {
            get {
                return KeyIndices.Select(i=>Color.FromArgb(Table[i*3],Table[i*3+1],Table[i*3+2])).ToArray();
            }
        }
    }

    static string FindInterface() {
        var guid=new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
        for(int attempt=0;attempt<3;attempt++){
            uint count;
            if(CM_Get_Device_Interface_List_Size(out count,ref guid,null,0)!=0)break;
            if(count==0)break;
            var buffer=new char[count];
            uint result=CM_Get_Device_Interface_List(ref guid,null,buffer,count,0);
            if(result!=0)continue;
            var matching=new string(buffer).Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries)
                .Where(path=>path.IndexOf("HID#VID_36AE&PID_246F&MI_02#",StringComparison.OrdinalIgnoreCase)>=0)
                .ToArray();
            if(matching.Length==1)return matching[0];
            if(matching.Length>1)throw new IOException("Multiple k6_n1 keypads are connected. Connect one keypad at a time for RGB editing.");
            break;
        }
        throw new IOException("Connect your G-LRA k6_n1 (36AE:246F) keypad by USB to edit its RGB lighting.");
    }

    internal static KeypadLighting Open(){return new KeypadLighting(FindInterface());}

    KeypadLighting(string path){
        handle=CreateFile(path,0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
        try{
            if(handle.IsInvalid)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            IntPtr data;
            if(!HidD_GetPreparsedData(handle,out data))throw new IOException("Cannot read the keypad HID descriptor.");
            var caps=new byte[64];
            try{
                if(HidP_GetCaps(data,caps)!=0x110000 ||
                   BitConverter.ToUInt16(caps,0)!=2 || BitConverter.ToUInt16(caps,2)!=0xff00 ||
                   BitConverter.ToUInt16(caps,4)!=ReportSize || BitConverter.ToUInt16(caps,6)!=ReportSize)
                    throw new IOException("The connected lighting interface does not match the supported keypad.");
            }finally{HidD_FreePreparsedData(data);}
            byte[] product=new byte[256];
            if(!HidD_GetProductString(handle,product,product.Length) ||
                !String.Equals(Encoding.Unicode.GetString(product).TrimEnd('\0'),"k6_n1",StringComparison.OrdinalIgnoreCase))
                throw new IOException("The connected keypad model could not be verified.");
            stream=new FileStream(handle,FileAccess.ReadWrite,ReportSize,true);
        }catch{handle.Dispose();throw;}
    }

    void Complete(IAsyncResult operation,Action<IAsyncResult> finish,string description){
        using(var wait=operation.AsyncWaitHandle){
            if(!wait.WaitOne(2000)){
                CancelIoEx(handle,IntPtr.Zero);
                throw new IOException("Keypad timed out during "+description+".");
            }
            finish(operation);
        }
    }

    byte[] Request(params byte[] command){
        var report=new byte[ReportSize];
        report[1]=0x06;
        Array.Copy(command,0,report,2,command.Length);
        Complete(stream.BeginWrite(report,0,report.Length,null,null),stream.EndWrite,"write");
        for(int attempt=0;attempt<8;attempt++){
            var reply=new byte[ReportSize];
            int length=0;
            Complete(stream.BeginRead(reply,0,reply.Length,null,null),r=>length=stream.EndRead(r),"read");
            if(length!=ReportSize)throw new IOException("Unexpected keypad report size.");
            if(reply[0]==0 && reply[1]==0xaa && reply[2]==command[0])
                return reply.Skip(1).ToArray();
        }
        throw new IOException("The keypad did not acknowledge the lighting command.");
    }

    internal State Read(){
        byte[] light=Request(10).Skip(5).Take(11).ToArray();
        byte[] table=Request(19,58,0,0).Skip(8).Take(30).ToArray();
        if(light[0]!=1 || light[2]>CustomMode || light[3]>4)
            throw new IOException("Unexpected lighting configuration.");
        return new State(light,table);
    }

    void WriteLight(byte[] setting){
        Request(new byte[]{11,11,0,0}.Concat(setting).ToArray());
    }
    void WriteColor(int index,Color color){
        Request(20,3,(byte)(3*index),0,0,0,0,color.R,color.G,color.B);
    }

    internal static int NextBrightness(int current,int delta){return Math.Max(1,Math.Min(4,current+delta));}
    internal State AdjustBrightness(int delta){
        State original=Read();
        if(original.Mode==0)return original;
        int next=NextBrightness(original.Brightness,delta);
        if(next==original.Brightness)return original;
        var updated=(byte[])original.Light.Clone();
        updated[3]=(byte)next;
        try{
            WriteLight(updated);
            State actual=Read();
            if(actual.Mode!=original.Mode||actual.Brightness!=next||!actual.Table.SequenceEqual(original.Table))
                throw new IOException("Brightness readback did not match.");
            return actual;
        }catch(Exception failure){
            try{Restore(original);}
            catch(Exception rollback){throw new IOException(failure.Message+" Could not verify restoration: "+rollback.Message,failure);}
            throw;
        }
    }

    internal State Apply(Color[] colors,int brightness,bool off){
        if(colors==null || colors.Length!=6 || brightness<1 || brightness>4)
            throw new ArgumentException("Select six colors and a brightness from 1 to 4.");
        State original=Read();
        try{
            var expected=(byte[])original.Table.Clone();
            var light=(byte[])original.Light.Clone();
            if(off){
                light[2]=0;light[6]=0;
                WriteLight(light);
            }else{
                if(original.Mode!=CustomMode)light=Request(22,0,0,0,1,0,CustomMode).Skip(5).Take(11).ToArray();
                light[2]=CustomMode;light[3]=(byte)brightness;
                WriteLight(light);
                for(int i=0;i<6;i++){
                    int offset=KeyIndices[i]*3;
                    expected[offset]=colors[i].R;expected[offset+1]=colors[i].G;expected[offset+2]=colors[i].B;
                    if(!original.Table.Skip(offset).Take(3).SequenceEqual(expected.Skip(offset).Take(3)))
                        WriteColor(KeyIndices[i],colors[i]);
                }
            }
            State actual=Read();
            if(actual.Mode!=light[2] || (!off && actual.Brightness!=brightness) || !actual.Table.SequenceEqual(expected))
                throw new IOException("The RGB settings did not match the keypad's readback.");
            return actual;
        }catch(Exception failure){
            try{Restore(original);}
            catch(Exception rollback){throw new IOException(failure.Message+" Could not verify restoration: "+rollback.Message,failure);}
            throw new IOException(failure.Message+" Previous lighting settings were restored.",failure);
        }
    }

    internal void Restore(State original){
        State current=Read();
        var colors=original.Colors;
        for(int i=0;i<6;i++){
            int offset=KeyIndices[i]*3;
            if(!current.Table.Skip(offset).Take(3).SequenceEqual(original.Table.Skip(offset).Take(3)))
                WriteColor(KeyIndices[i],colors[i]);
        }
        WriteLight(original.Light);
        State actual=Read();
        if(!actual.Light.SequenceEqual(original.Light) || !actual.Table.SequenceEqual(original.Table))
            throw new IOException("Original lighting state could not be verified.");
    }
    public void Dispose(){stream.Dispose();}
}

internal sealed class LightingForm : Form {
    readonly Button[] swatches=new Button[6];
    readonly ComboBox brightness=new ComboBox();
    readonly Label status=new Label();
    readonly Color themeAccent;
    readonly Color[] colors;
    KeypadLighting.State state;
    internal LightingForm(Icon icon,float dpi,Color accent,KeypadLighting.State initial){
        Icon=icon;themeAccent=accent;state=initial;colors=initial.Colors;
        Text="Sixpad / Keypad RGB";StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
        ClientSize=new Size(508,435);Font=new Font("Segoe UI",10);TopMost=true;
        BackColor=Color.FromArgb(21,25,34);ForeColor=Color.White;
        Place(new Label(),"Physical key lighting",20,16,450,31).Font=new Font("Segoe UI",15,FontStyle.Bold);
        Place(new Label(),"G-LRA k6_n1 · 36AE:246F",20,52,450,24).ForeColor=Color.LightSteelBlue;
        for(int i=0;i<6;i++){
            int key=i;
            var button=Place(new Button(),"",20+157*(i%3),89+76*(i/3),150,68);
            button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderColor=Color.SlateGray;
            button.Click+=(s,e)=>{Color choice;if(Pick(colors[key],out choice)){colors[key]=choice;Render();}};
            swatches[i]=button;
        }
        AddButton("All keys…",20,252,116,32,()=>{Color choice;if(Pick(colors[0],out choice)){for(int i=0;i<6;i++)colors[i]=choice;Render();}});
        AddButton("Match app theme",144,252,156,32,()=>{for(int i=0;i<6;i++)colors[i]=themeAccent;Render();});
        Place(new Label(),"Brightness",20,298,140,25);
        Place(brightness,"",143,296,156,28);
        brightness.DropDownStyle=ComboBoxStyle.DropDownList;
        brightness.Items.AddRange(new object[]{"1 / Low","2 / Medium","3 / High","4 / Maximum"});
        brightness.SelectedIndex=Math.Max(0,Math.Min(3,initial.Brightness-1));
        Place(status,"",20,337,470,40).ForeColor=Color.LightSteelBlue;
        AddButton("Turn off",20,389,116,34,()=>Apply(true));
        AddButton("Close",273,389,96,34,()=>Close());
        AddButton("Apply colors",377,389,108,34,()=>Apply(false)).ForeColor=themeAccent;
        Render();ShowState();
        Scale(new SizeF(dpi,dpi));
    }
    T Place<T>(T control,string text,int x,int y,int width,int height) where T:Control{
        control.Text=text;control.SetBounds(x,y,width,height);Controls.Add(control);return control;
    }
    Button AddButton(string label,int x,int y,int width,int height,Action click){
        var button=Place(new Button(),label,x,y,width,height);
        button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderColor=Color.SlateGray;
        button.BackColor=Color.FromArgb(38,45,60);button.Click+=(s,e)=>click();return button;
    }
    bool Pick(Color initial,out Color choice){
        using(var dialog=new ColorDialog{FullOpen=true,Color=initial}){
            bool accepted=dialog.ShowDialog(this)==DialogResult.OK;choice=dialog.Color;return accepted;
        }
    }
    void Render(){
        for(int i=0;i<6;i++){
            Color color=colors[i];
            swatches[i].BackColor=color;
            swatches[i].ForeColor=GuidePalette.Contrast(Color.White,color)>GuidePalette.Contrast(Color.Black,color)?Color.White:Color.Black;
            swatches[i].Text="Key "+(i+1)+"\n#"+color.R.ToString("X2")+color.G.ToString("X2")+color.B.ToString("X2");
        }
    }
    void ShowState(){
        status.Text=state.Mode==0?"Lighting is off. Apply colors to turn it on.":
            state.Mode==12?"Custom RGB active. Apply colors to save changes.":
            "Current lighting effect "+state.Mode+". Apply colors to switch to Custom.";
    }
    void Apply(bool off){
        try{
            UseWaitCursor=true;
            using(var device=KeypadLighting.Open())state=device.Apply(colors,brightness.SelectedIndex+1,off);
            status.Text=off?"Lighting off. Verified on the keypad.":"Colors and brightness saved and verified on the keypad.";
        }catch(Exception e){MessageBox.Show(this,e.Message,"Keypad lighting");}
        finally{UseWaitCursor=false;}
    }
}

partial class Deck {
    int brightnessSteps;
    long brightnessDue,brightnessFeedbackUntil;
    bool brightnessBusy;
    string brightnessFeedback;

    void QueueBrightness(int delta){
        brightnessSteps=Math.Max(-4,Math.Min(4,brightnessSteps+delta));
        brightnessDue=time.ElapsedMilliseconds+120;
    }
    void UpdateBrightness(long now){
        if(brightnessFeedback!=null&&now>=brightnessFeedbackUntil){
            brightnessFeedback=null;Invalidate();
        }
        if(brightnessBusy||brightnessSteps==0||now<brightnessDue)return;
        int steps=brightnessSteps;
        brightnessSteps=0;brightnessBusy=true;
        System.Threading.ThreadPool.QueueUserWorkItem(_=>{
            string feedback;
            try{
                using(var device=KeypadLighting.Open()){
                    var state=device.AdjustBrightness(steps);
                    feedback=state.Mode==0?"RGB off":"RGB brightness "+state.Brightness+"/4";
                }
            }catch(Exception){feedback="RGB unavailable";}
            try{
                BeginInvoke(new Action(()=>{
                    brightnessBusy=false;brightnessFeedback=feedback;
                    brightnessFeedbackUntil=time.ElapsedMilliseconds+2200;Invalidate();
                }));
            }catch(InvalidOperationException){}
        });
    }
    void EditLighting(){
        if(brightnessBusy){MessageBox.Show("Wait for the brightness change to finish, then reopen Keypad RGB.","Sixpad");return;}
        brightnessSteps=0;
        if(editing)return;
        editing=true;Unbind();Hide();
        try{
            KeypadLighting.State state;
            using(var device=KeypadLighting.Open())state=device.Read();
            using(var dialog=new LightingForm(Icon,scale,palette.Accent,state))dialog.ShowDialog();
        }catch(Exception e){MessageBox.Show(e.Message,"Keypad lighting");}
        finally{editing=false;Show();Bind();Invalidate();}
    }
}
