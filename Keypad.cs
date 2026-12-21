using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Raw Input lets us distinguish two keyboards without installing a filter driver.
static class KeyboardInput {
    [StructLayout(LayoutKind.Sequential)]
    struct Registration { public ushort Page, Usage; public uint Flags; public IntPtr Target; }
    [StructLayout(LayoutKind.Sequential)]
    struct Device { public IntPtr Handle; public uint Type; }
    [StructLayout(LayoutKind.Sequential)]
    struct Header { public uint Type, Size; public IntPtr Handle, Param; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Packet {
        internal uint Type, Size;
        internal IntPtr Handle, Param;
        internal ushort Scan, Flags, Reserved, Key;
        internal uint Message, Extra;
        internal bool Released { get { return (Flags & 1) != 0; } }
        internal int Code { get { return Scan == 0 ? 65536 + Key : Scan | ((Flags & 6) << 16); } }
    }
    [DllImport("user32.dll", SetLastError=true)]
    static extern bool RegisterRawInputDevices(ref Registration device, uint count, uint size);
    [DllImport("user32.dll")]
    static extern uint GetRawInputDeviceList([Out] Device[] devices, ref uint count, uint size);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, StringBuilder data, ref uint size);
    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr input, uint command, out Packet packet, ref uint size, uint header);

    internal static bool Listen(IntPtr window) {
        // RIDEV_INPUTSINK | RIDEV_DEVNOTIFY, or RIDEV_REMOVE on shutdown
        var r = new Registration { Page=1, Usage=6, Flags=window==IntPtr.Zero ? 1u : 0x2100u, Target=window };
        return RegisterRawInputDevices(ref r, 1, (uint)Marshal.SizeOf(r));
    }
    internal static bool Read(IntPtr input, out Packet p) {
        uint size=(uint)Marshal.SizeOf(typeof(Packet));
        uint result=GetRawInputData(input, 0x10000003, out p, ref size, (uint)Marshal.SizeOf(typeof(Header)));
        return result==Marshal.SizeOf(typeof(Packet)) && p.Type==1 && p.Handle!=IntPtr.Zero && p.Key!=255 && p.Scan!=255;
    }
    internal class Keyboard {
        internal IntPtr Handle;
        internal string Path;
        public override string ToString() {
            var id=Regex.Match(Path, @"VID_[0-9A-F]{4}&PID_[0-9A-F]{4}", RegexOptions.IgnoreCase);
            var parts=Path.Split('#');
            string suffix=parts.Length>2 ? parts[2] : Path;
            return (id.Success ? id.Value : "Keyboard")+"   ·   "+suffix.Substring(Math.Max(0,suffix.Length-20));
        }
    }
    internal static List<Keyboard> Connected() {
        var list=new List<Keyboard>();
        uint count=0, size=(uint)Marshal.SizeOf(typeof(Device));
        for(int attempt=0;attempt<3;attempt++) {
            if(GetRawInputDeviceList(null,ref count,size)!=0 || count==0) break;
            var devices=new Device[count];
            uint n=GetRawInputDeviceList(devices,ref count,size);
            if(n==uint.MaxValue) continue;
            foreach(var d in devices.Take((int)n).Where(x=>x.Type==1)) {
                uint len=0;
                if(GetRawInputDeviceInfo(d.Handle,0x20000007,null,ref len)!=0 || len==0) continue;
                var path=new StringBuilder((int)len);
                if(GetRawInputDeviceInfo(d.Handle,0x20000007,path,ref len)==uint.MaxValue) continue;
                if(path.Length>0) list.Add(new Keyboard{Handle=d.Handle,Path=path.ToString()});
            }
            break;
        }
        return list;
    }
}

public class PadMapping {
    public string Path;
    public int[] Codes;
    public bool Valid() {
        return !String.IsNullOrEmpty(Path) && Codes!=null && Codes.Length==6 &&
            Codes.All(x=>x>0) && Codes.Distinct().Count()==6;
    }
    internal IntPtr Find(IEnumerable<KeyboardInput.Keyboard> devices) {
        var match=devices.FirstOrDefault(x=>String.Equals(x.Path,Path,StringComparison.OrdinalIgnoreCase));
        return match==null ? IntPtr.Zero : match.Handle;
    }
}

partial class Deck {
    bool listening;
    IntPtr activePad;
    SetupForm setup;
    string PadStatus {
        get {
            if(registered) return rotaryRegistered ? "Keys + knob enabled" : "F13–F18 enabled";
            if(!listening) return "USB unavailable";
            if(cfg.Pad==null) return "Virtual keys";
            return activePad==IntPtr.Zero ? "Pad offline" : "Pad connected";
        }
    }
    void Detect(IntPtr arrival) {
        var devices=KeyboardInput.Connected();
        IntPtr found=cfg.Pad!=null && !cfg.Hardware ? cfg.Pad.Find(devices) : IntPtr.Zero;
        SelectPad(found);
        if(setup!=null) setup.RefreshList(devices,arrival);
    }
    void SelectPad(IntPtr found) {
        if(found!=activePad) {
            activePad=found;
            ResetPresses();
        }
        Invalidate();
    }
    void ResetPresses() {
        Array.Clear(down,0,6); Array.Clear(pending,0,6); Array.Clear(held,0,6);
    }
    void RawKey(KeyboardInput.Packet key) {
        if(setup!=null) { setup.Receive(key); return; }
        if(editing || activePad==IntPtr.Zero || key.Handle!=activePad || cfg.Pad==null) return;
        int i=Array.IndexOf(cfg.Pad.Codes,key.Code);
        if(i<0) return;
        long now=time.ElapsedMilliseconds;
        if(key.Released) {
            if(down[i]>0) ReleaseButton(i,now);
        } else if(down[i]==0) down[i]=now+1;
    }
    void ReleaseButton(int i,long now) {
        down[i]=0;
        if(held[i]) held[i]=false;
        else if(pending[i]!=0 && now<=pending[i]) { pending[i]=0; Fire(i+6); }
        else {
            bool overdue=pending[i]!=0;
            pending[i]=now+275;
            if(overdue) Fire(i);
        }
    }
    void SetupPad() {
        if(editing) return;
        editing=true; Unbind(); Hide();
        try {
            using(var form=new SetupForm(Icon,scale,cfg.Pad, pad=>{
                var next=json.Deserialize<Config>(json.Serialize(cfg));
                next.Pad=pad;
                next.Hardware=false;
                Validate(next);
                WriteSettings(next);
                cfg=next;
            })) {
                setup=form;
                Application.AddMessageFilter(form);
                try { Detect(IntPtr.Zero); form.ShowDialog(); }
                finally { Application.RemoveMessageFilter(form); setup=null; }
            }
        } finally { editing=false; Show(); Bind(); Invalidate(); }
    }
}

partial class SetupForm : Form, IMessageFilter {
    ComboBox devices=new ComboBox();
    Label prompt=new Label(), detail=new Label();
    Label[] tiles=new Label[6];
    Button start=new Button(), save=new Button(), forget=new Button();
    List<int> codes=new List<int>();
    readonly Action<PadMapping> commit;
    readonly PadMapping previous;
    bool learning, refreshing;
    int pressed;
    KeyboardInput.Keyboard Selected { get { return devices.SelectedItem as KeyboardInput.Keyboard; } }
    T Place<T>(T c,string text,int x,int y,int w,int h) where T:Control {
        c.Text=text; c.SetBounds(x,y,w,h); Controls.Add(c); return c;
    }
    internal SetupForm(Icon icon,float scale,PadMapping pad,Action<PadMapping> apply) {
        previous=pad; commit=apply;
        Icon=icon; Text="Sixpad   /   Keypad setup"; TopMost=true;
        StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=MinimizeBox=false; ClientSize=new Size(540,444);
        Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(21,25,34); ForeColor=Color.White;
        Place(new Label(),"Connect your keypad",20,15,490,30).Font=new Font("Segoe UI",14,FontStyle.Bold);
        Place(new Label(),"Plug it in now to select it automatically, or choose its keyboard ID.",20,51,505,25);
        devices.DropDownStyle=ComboBoxStyle.DropDownList;
        Place(devices,"",20,80,360,30);
        Place(start,"Start learning",390,78,130,32);
        Place(prompt,"",20,129,500,28).ForeColor=Color.FromArgb(105,235,202);
        for(int i=0;i<6;i++) {
            var box=Place(new Label(),"",20+169*(i%3),165+60*(i/3),162,52);
            box.TextAlign=ContentAlignment.MiddleCenter;
            tiles[i]=box;
        }
        Place(detail,"",20,289,500,38);
        Place(new Label(),"Use six distinct single keys, ideally F13–F18. Original keystrokes still reach other apps. Avoid letters and shortcuts you use elsewhere.",20,330,500,55).ForeColor=Color.LightSteelBlue;
        Place(forget,"Forget keypad",20,394,140,34).Enabled=pad!=null;
        var cancel=Place(new Button(),"Cancel",298,394,102,34);
        Place(save,"Save keys",409,394,111,34);
        foreach(var b in new[]{start,save,forget,cancel}) { b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderColor=Color.SlateGray; b.BackColor=Color.FromArgb(38,45,60); }
        devices.SelectedIndexChanged+=(s,e)=>{if(!refreshing) ResetCapture(false);};
        start.Click+=(s,e)=>ResetCapture(true);
        cancel.Click+=(s,e)=>Close();
        save.Click+=(s,e)=>{if(Selected!=null && codes.Count==6) Finish(new PadMapping{Path=Selected.Path,Codes=codes.ToArray()});};
        forget.Click+=(s,e)=>Finish(null);
        Deactivate+=(s,e)=>{if(learning) ResetCapture(false);};
        Scale(new SizeF(scale,scale));
    }
    void Finish(PadMapping pad) {
        try { commit(pad); Close(); }
        catch(Exception ex) { MessageBox.Show(this,ex.Message,"Unable to save keypad"); }
    }
    internal void RefreshList(List<KeyboardInput.Keyboard> list,IntPtr arrival) {
        IntPtr old=Selected==null ? IntPtr.Zero : Selected.Handle;
        IntPtr target=old;
        if(old==IntPtr.Zero && previous!=null) target=previous.Find(list);
        if(!learning && codes.Count==0 && list.Any(x=>x.Handle==arrival)) target=arrival;
        refreshing=true;
        devices.Items.Clear(); devices.Items.AddRange(list.ToArray());
        devices.SelectedIndex=list.FindIndex(x=>x.Handle==target);
        refreshing=false;
        if(Selected==null || Selected.Handle!=old) ResetCapture(false);
    }
    void ResetCapture(bool begin) {
        learning=begin && Selected!=null; pressed=0; codes.Clear();
        for(int i=0;i<6;i++) tiles[i].Text="0"+(i+1);
        detail.Text=learning ? "Press and release one button at a time, left to right, top row first." :
            previous!=null ? "Saving replaces the previous mapping. Cancel keeps your settings." : "Saving switches off global F13–F18 hotkeys.";
        Render();
    }
    void Render() {
        start.Enabled=Selected!=null; start.Text=learning || codes.Count>0 ? "Start over" : "Start learning";
        save.Enabled=codes.Count==6 && Selected!=null;
        prompt.Text=save.Enabled ? "All six buttons learned. Review and save." : learning ? "Press button "+(codes.Count+1)+" of 6" :
            Selected==null ? "Waiting for a keyboard selection" : "Ready. Choose Start learning.";
        for(int i=0;i<6;i++) {
            bool current=learning && codes.Count==i;
            tiles[i].BackColor=current ? Color.FromArgb(105,235,202) : Color.FromArgb(38,45,60);
            tiles[i].ForeColor=current ? BackColor : Color.White;
        }
    }
    // Stop e.g. Space and Enter from activating wizard buttons during capture.
    public bool PreFilterMessage(ref Message m) {
        return learning && ContainsFocus && m.Msg>=0x100 && m.Msg<=0x109;
    }
    internal void Receive(KeyboardInput.Packet key) {
        if(!ContainsFocus) return;
        CaptureKey(key);
    }
    void CaptureKey(KeyboardInput.Packet key) {
        if(!learning || Selected==null || Selected.Handle!=key.Handle) return;
        if(!key.Released) {
            if(pressed==0) pressed=key.Code;
            else if(pressed!=key.Code) { ResetCapture(false); detail.Text="Multiple keys detected. Use single-key assignments and restart."; }
            return;
        }
        if(pressed!=key.Code) return;
        pressed=0;
        if(codes.Contains(key.Code)) { detail.Text="Already assigned. Press a different button or choose Start over."; return; }
        int i=codes.Count; codes.Add(key.Code);
        tiles[i].Text="0"+(i+1)+"     "+((Keys)key.Key).ToString();
        learning=codes.Count<6;
        detail.Text=learning ? "Release each button before pressing the next." : "Hold gestures require a sustained key-down signal.";
        Render();
    }
}
