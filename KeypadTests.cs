using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class SetupForm {
    internal void Exercise(List<KeyboardInput.Keyboard> devices,string preview) {
        RefreshList(devices,devices[1].Handle);
        Deck.Check(Selected==devices[1],"automatic selection");
        ResetCapture(true);
        var key=new KeyboardInput.Packet{Handle=devices[0].Handle,Scan=1,Key=124};
        CaptureKey(key); key.Flags=1; CaptureKey(key);
        Deck.Check(codes.Count==0,"other keyboard ignored");
        key.Handle=devices[1].Handle;
        for(int i=0;i<6;i++) {
            key.Scan=(ushort)(i+1); key.Key=(ushort)(124+i);
            key.Flags=0; CaptureKey(key); CaptureKey(key);
            key.Flags=1; CaptureKey(key);
            if(i==0){ key.Flags=0; CaptureKey(key); key.Flags=1; CaptureKey(key); }
            Deck.Check(codes.Count==i+1,"unique releases");
            if(i==2) using(var bmp=new Bitmap(Width,Height)) {
                DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));
                bmp.Save(preview);
            }
        }
        Deck.Check(save.Enabled,"ready to save");
        var mapping=new PadMapping{Path=Selected.Path,Codes=codes.ToArray()};
        RefreshList(devices.Take(1).ToList(),IntPtr.Zero);
        Deck.Check(!save.Enabled && codes.Count==0,"disconnect during setup");
        Finish(mapping);
    }
}

partial class Deck {
    internal static void Check(bool success,string label) { if(!success) throw new Exception(label); }
    [STAThread] public static void TestPad() {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        using(var d=new Deck(true)) {
            Check(d.cfg.OpacityPercent==80 && Math.Abs(d.Opacity-0.8)<0.001,"default window opacity");
            var workArea=Screen.PrimaryScreen.WorkingArea;
            Check(d.StartPosition==FormStartPosition.Manual && d.Right==workArea.Right-14 && d.Bottom==workArea.Bottom-14,"default bottom-right position");
            d.DockBottomRight();
            Check(d.Right==workArea.Right-14 && d.Bottom==workArea.Bottom-14,"bottom-right reset");
            d.DockBottomRight();
            Check(json.Deserialize<Config>("{}").OpacityPercent==80,"legacy opacity default");
            Check(ClampOpacity(0)==40 && ClampOpacity(140)==100 && ClampOpacity(60)==60,"opacity bounds");
            Check(d.cfg.SizePercent==100 && json.Deserialize<Config>("{}").SizePercent==100,"window size defaults");
            Check(ClampWindowSize(0)==60 && ClampWindowSize(180)==150,"window size bounds");
            Check(json.Deserialize<Config>("{}").Theme=="Mint","legacy theme default");
            Check(GuidePalette.Normalize("bad")=="Mint","unknown theme default");
            foreach(string theme in GuidePalette.Names){
                foreach(int accentArgb in new[]{0,Color.Black.ToArgb(),Color.White.ToArgb(),Color.Gray.ToArgb()}){
                    var colors=GuidePalette.Create(theme,accentArgb);
                    Check(GuidePalette.Contrast(colors.Accent,colors.Background)>=4.5,"accent background contrast "+theme);
                    Check(GuidePalette.Contrast(colors.Accent,colors.Tile)>=4.5,"accent tile contrast "+theme);
                    Check(GuidePalette.Contrast(colors.Accent,colors.Flash)>=4.5,"flash contrast "+theme);
                    Check(colors.GestureColors.Distinct().Count()==3,"distinct gesture colors "+theme);
                    foreach(var color in colors.GestureColors)
                        Check(new[]{colors.Tile,colors.Hover,colors.Flash}.All(bg=>GuidePalette.Contrast(color,bg)>=4.5),"gesture contrast "+theme);
                    Check(GuidePalette.Contrast(colors.SelectedText,colors.Accent)>=4.5,"selected text contrast "+theme);
                }
            }
            Check(d.cfg.Pages.Select(p=>p.Name).SequenceEqual(new[]{"Daily","Research","Trading"}) && d.cfg.Pages[0].Keys[0].Action=="ChatGPT","focused default profiles");
            Check(d.cfg.Pages[0].Keys.Take(6).Select(k=>k.Label).SequenceEqual(new[]{"ChatGPT","File Explorer","VSCode","Firefox","Codex","Discord"}),"default Daily tap labels");
            Check(d.cfg.Pages[0].Keys.Take(6).Select(k=>k.Action).SequenceEqual(new[]{"ChatGPT","Explorer","VSCode","Firefox","Codex desktop","Discord"}),"default Daily tap actions");
            Check(d.cfg.Pages[0].Keys.Skip(6).Take(4).Select(k=>k.Action).SequenceEqual(new[]{"Print screen","Record screen","League of Legends","VirtualBox"}),"Daily double tap");
            Check(d.cfg.Pages[0].Keys.Skip(12).Take(4).Select(k=>k.Action).SequenceEqual(new[]{"Shut down","Lock","Sleep","Restart"}),"Daily hold power controls");
            Check(Commands["Record screen"].SequenceEqual(new[]{91,16,82}),"screen recording shortcut");
            Check(d.cfg.Pages[0].Keys[11].Action=="Translate to Greek","Daily double tap Greek translation");
            Check(d.cfg.Pages[0].Keys[16].Action=="Copy + Codex" && d.cfg.Pages[0].Keys[17].Action=="Screen + AI","Daily hold AI workflows");
            foreach(var slot in d.cfg.Pages[0].Keys)CheckSlot(slot);
            var priorDaily=Config.Create();
            priorDaily.Pages[0]=Config.CreateLegacyDailyPage();
            priorDaily.Pages[0].Keys[4].Label="My Codex";
            priorDaily.Pages[0].Keys[2].Label="Custom game";
            Check(priorDaily.UpgradeDefaultDaily(),"upgrade default Daily slots");
            Check(priorDaily.Pages[0].Keys[2].Label=="Custom game" && priorDaily.Pages[0].Keys[4].Label=="My Codex","preserve customized slots");
            Check(priorDaily.Pages[0].Keys[3].Action=="Firefox" && priorDaily.Pages[0].Keys[12].Action=="Shut down","upgrade changed default slots");
            Check(priorDaily.Pages[0].Keys[11].Action=="Translate to Greek" && priorDaily.Pages[0].Keys[16].Action=="Copy + Codex" && priorDaily.Pages[0].Keys[17].Action=="Screen + AI","upgrade old AI actions");
            Check(priorDaily.Pages[0].Keys[1].Action=="Explorer","upgrade Daily 02 tap");
            Check(!priorDaily.UpgradeDefaultDaily(),"idempotent Daily upgrade");
            Check(d.cfg.Pages[2].Name=="Trading" && d.cfg.Pages[2].Keys.Length==18,"default Trading profile");
            Check(d.cfg.Pages[2].Keys.Take(6).Select(k=>k.Label).SequenceEqual(new[]{"Charts","Stock quote","Screener","Earnings","Market news","Calculator"}),"Trading tap labels");
            foreach(var slot in d.cfg.Pages[1].Keys.Concat(d.cfg.Pages[2].Keys))CheckSlot(slot);
            Check(ComposeStockUrl(" nasdaq:aapl ","")=="https://www.tradingview.com/symbols/NASDAQ-AAPL/","exchange-qualified stock quote");
            Check(ComposeStockUrl("BRK.B","news/")=="https://www.tradingview.com/symbols/BRK.B/news/","stock news");
            Check(ComposeStockUrl("AAPL","financials-overview/")=="https://www.tradingview.com/symbols/AAPL/financials-overview/","stock financials");
            Check(ComposeStockUrl("","")=="https://www.tradingview.com/chart/","empty stock selection");
            Check(ComposeStockUrl("https://example.com","news/")=="https://www.investing.com/news/stock-market-news","invalid stock selection");
            var researchOnly=Config.Create();
            researchOnly.Pages.RemoveAt(2);
            var daily=researchOnly.Pages[0];
            var research=researchOnly.Pages[1];
            research.Keys[0].Label="My research";
            research.Apps="notepad";
            Check(researchOnly.EnsureCoreProfiles() && researchOnly.Pages[2].Name=="Trading","add Trading to Research edition");
            Check(researchOnly.Pages[0]==daily && researchOnly.Pages[1]==research && research.Keys[0].Label=="My research" && research.Apps=="notepad","preserve personalized Research");
            Check(!researchOnly.EnsureCoreProfiles(),"idempotent unified migration");
            var tradingOnly=Config.Create();
            tradingOnly.Pages.RemoveAt(1);
            var trading=tradingOnly.Pages[1];
            Check(tradingOnly.EnsureCoreProfiles() && tradingOnly.Pages[1].Name=="Research" && tradingOnly.Pages[2]==trading,"add Research to Trading edition");
            Check(d.cfg.Pages.SelectMany(p=>p.Keys).All(k=>!Commands.ContainsKey(k.Action)||new[]{"Explorer","Dictate","Print screen","Record screen"}.Contains(k.Action)),"only requested shortcut actions in defaults");
            Check(ComposePrompt("Summarize","Example")=="Summarize\r\n\r\nExample","AI prompt with selected text");
            Check(ComposePrompt("Summarize","")=="Summarize","AI prompt without selection");
            string translate="https://translate.google.com/?sl=auto&tl=el&op=translate";
            string selected="Bonjour & γειά\r\nhello";
            Check(ComposeTranslationUrl(selected)==translate+"&text="+Uri.EscapeDataString(selected),"Greek translation with encoded selected text");
            Check(ComposeTranslationUrl("")==translate,"Greek translation without selection");
            Check(ComposeTranslationUrl(new string('α',8000))==translate,"long translation retains clipboard without truncating the URL");
            string shortcut=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".lnk");
            try{
                System.IO.File.WriteAllBytes(shortcut,new byte[0]);
                CheckSlot(new Slot{Label="Test",Action="Launch app",Value=shortcut});
                Check(FindInstalledLauncher("missing.lnk",shortcut)==shortcut,"portable app launcher lookup");
                Check(FindInstalledLauncher("missing.lnk")==null,"uninstalled app launcher");
            }finally{if(System.IO.File.Exists(shortcut))System.IO.File.Delete(shortcut);}
            var originalSize=d.ClientSize;
            var originalScale=d.GuideScale;
            d.cfg.SizePercent=75;d.ResizeGuide();
            Check(Math.Abs(d.Width-originalSize.Width*0.75)<2 && Math.Abs(d.GuideScale-originalScale*0.75)<0.001,"75 percent size");
            d.cfg.SizePercent=150;d.ResizeGuide();
            Check(Math.Abs(d.Width-originalSize.Width*1.5)<2,"150 percent size");
            d.cfg.SizePercent=100;d.ResizeGuide();
            Check(d.ClientSize==originalSize,"restore original size");
            var devices=new List<KeyboardInput.Keyboard>{
                new KeyboardInput.Keyboard{Handle=(IntPtr)1,Path="Other"},
                new KeyboardInput.Keyboard{Handle=(IntPtr)2,Path="HID#VID_1234&PID_5678#Test pad"}};
            Check(KeyboardInput.Listen(d.Handle),"Raw Input registration");
            try { Console.WriteLine("Keyboard interfaces found: "+KeyboardInput.Connected().Count); }
            finally { KeyboardInput.Listen(IntPtr.Zero); }
            using(var wizard=new SetupForm(d.Icon,d.scale,null,p=>d.cfg.Pad=p)) {
                wizard.ShowInTaskbar=false; wizard.Opacity=0; wizard.Show(); wizard.Exercise(devices,"setup-test.png");
            }
            Validate(d.cfg);
            d.cfg=json.Deserialize<Config>(json.Serialize(d.cfg));
            Validate(d.cfg);
            d.SelectPad(d.cfg.Pad.Find(devices));
            Check(d.activePad==(IntPtr)2,"restored selection");
            var key=new KeyboardInput.Packet{Handle=(IntPtr)1,Scan=1,Key=124};
            d.RawKey(key); Check(d.down[0]==0,"unselected keyboard");
            key.Handle=(IntPtr)2;
            for(int i=0;i<18;i++)d.cfg.Pages[0].Keys[i].Action="Disabled";
            d.cfg.Pages[0].Keys[0].Action="Next profile";
            d.cfg.Pages[0].Keys[6].Action="Previous";
            d.cfg.Pages[0].Keys[12].Action="Next profile";
            Action tap=()=>{key.Flags=0;d.RawKey(key);key.Flags=1;d.RawKey(key);};
            tap(); Check(d.pending[0]>0,"tap queued");
            d.pending[0]=1; d.UpdateKeys(); Check(d.page==1,"tap");
            d.Change(0);tap();tap();Check(d.page==d.cfg.Pages.Count-1,"double tap");
            d.Change(0);key.Flags=0;d.RawKey(key);
            System.Threading.Thread.Sleep(550);d.UpdateKeys();Check(d.page==1,"hold");
            key.Flags=1;d.RawKey(key);Check(d.pending[0]==0,"hold release");
            tap();d.SelectPad(IntPtr.Zero);Check(d.pending[0]==0,"disconnect cancels tap");
            devices[1].Handle=(IntPtr)3;d.SelectPad(d.cfg.Pad.Find(devices));
            Check(d.activePad==(IntPtr)3,"reconnect");
            d.Change(0);d.TurnRotary(8);Check(d.page==1,"knob press next profile");
            d.TurnRotary(8);Check(d.page==2,"knob press Trading");
            d.TurnRotary(8);Check(d.page==0,"knob press wraps");
            d.TurnRotary(6);Check(d.brightnessSteps==1 && d.page==0,"clockwise brightness");
            d.TurnRotary(7);Check(d.brightnessSteps==0 && d.page==0,"counterclockwise brightness");
            d.cfg.ReverseRotary=true;d.TurnRotary(7);Check(d.brightnessSteps==1,"reverse brightness");
            Check(ScreenBrightness.NextPercent(95,2)==100 && ScreenBrightness.NextPercent(5,-2)==0 && ScreenBrightness.NextPercent(50,1)==55,"screen brightness clamps and steps");
            Check(ScreenBrightness.ToPercent(10,55,100)==50 && ScreenBrightness.FromPercent(10,100,50)==55,"monitor brightness range conversion");
            for(int keyIndex=0;keyIndex<6;keyIndex++)for(int gesture=0;gesture<3;gesture++)
                Check(d.Hit(60+164*(keyIndex%3),83+130*(keyIndex/3)+31*gesture)==keyIndex+6*gesture,"all 18 hit targets");
            Console.WriteLine("Keypad tests passed");
        }
    }
}
class RunTests { [STAThread] static void Main(){ Deck.TestPad(); } }
