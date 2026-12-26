using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class Slot {
 public string Label, Action, Value;
 public Slot(){}
 public Slot(string s){Label=Action=s;Value="";}
}
public class Page {
 public string Name,Apps="";
 public Slot[] Keys;
 public Page(){}
 public Page(string name,string actions){Name=name;Keys=actions.Split('|').Select(s=>new Slot(s)).ToArray();}
}
public class Config {
 public int OpacityPercent=80,SizePercent=100,AccentArgb; public string Theme="Mint"; public PadMapping Pad; public bool Hardware,Automatic,Startup,Rotary,ReverseRotary;
 public List<Page> Pages=new List<Page>();
 private static Slot Link(string label,string url){return new Slot{Label=label,Action="Website",Value=url};}
 private static Slot Prompt(string label,string instruction){return new Slot{Label=label,Action="AI prompt",Value=instruction};}
 private static Page Layout(string name,params Slot[] keys){return new Page{Name=name,Keys=keys};}
 public static Config Create(){
   var c=new Config();
   c.Pages.Add(CreateDailyPage());
   c.Pages.Add(CreateResearchPage());
   c.Pages.Add(CreateTradingPage());
   return c;
 }
 internal static Page CreateLegacyDailyPage(){
   return Layout("Daily",
     new Slot("ChatGPT"),new Slot("Task Manager"),new Slot{Label="LoL",Action="League of Legends",Value=""},
     new Slot{Label="To Greek",Action="Translate to Greek",Value=""},new Slot{Label="Codex",Action="Codex desktop",Value=""},new Slot("Discord"),
     Prompt("Summarize","Summarize the following material clearly. Include the main points and any important caveats."),
     Prompt("Rewrite","Rewrite the following text in a clear, professional style while preserving its meaning."),
     Prompt("Explain","Explain the following material in plain language, including any necessary background."),
     Prompt("To Greek","Translate the following text into natural Greek. Preserve the meaning and tone."),
     Prompt("To English","Translate the following text into natural English. Preserve the meaning and tone."),
     new Slot{Label="Web search",Action="Search selection",Value=""},
     Prompt("Draft reply","Draft a concise, helpful reply to the following message. Match its context and tone."),
     Prompt("Fix grammar","Correct spelling and grammar in the following text while preserving the original voice."),
     Prompt("Shorten","Make the following text more concise without losing important information."),
     Prompt("Extract tasks","Extract actionable tasks, owners and deadlines from the following material. Flag missing details."),
     Prompt("Brainstorm","Brainstorm practical ideas for the following topic. Group them by feasibility."),
     Prompt("Explain error","Explain the following error, likely causes and practical troubleshooting steps.")
   );
 }
 internal static Page CreateDailyPage(){
   var page=CreateLegacyDailyPage();
   page.Keys[1]=new Slot("Explorer"){Label="File Explorer"};
   page.Keys[2]=new Slot("VSCode");
   page.Keys[3]=new Slot("Firefox");
   page.Keys[6]=new Slot("Print screen");
   page.Keys[7]=new Slot("Record screen");
   page.Keys[8]=new Slot{Label="LoL",Action="League of Legends",Value=""};
   page.Keys[9]=new Slot("VirtualBox");
   page.Keys[11]=new Slot{Label="To Greek",Action="Translate to Greek",Value=""};
   page.Keys[12]=new Slot("Shut down");
   page.Keys[13]=new Slot("Lock");
   page.Keys[14]=new Slot("Sleep");
   page.Keys[15]=new Slot("Restart");
   page.Keys[16]=new Slot{Label="Ask Codex",Action="Copy + Codex",Value=""};
   page.Keys[17]=new Slot("Screen + AI");
   return page;
 }
 internal bool UpgradeDefaultDaily(){
   var previous=CreateLegacyDailyPage();
   var updated=CreateDailyPage();
   var daily=Pages.FirstOrDefault(p=>p.Name=="Daily");
   if(daily==null||daily.Keys.Length!=18)return false;
   bool changed=false;
   foreach(int index in new[]{1,2,3,6,7,8,9,11,12,13,14,15,16,17}){
     Slot current=daily.Keys[index],old=previous.Keys[index];
     if(current.Label==old.Label&&current.Action==old.Action&&current.Value==old.Value){
       daily.Keys[index]=updated.Keys[index];
       changed=true;
     }
   }
   return changed;
 }
 internal static Page CreateTradingPage(){
   return Layout("Trading",
     Link("Charts","https://www.tradingview.com/chart/"),new Slot{Label="Stock quote",Action="Stock quote",Value=""},
     Link("Screener","https://www.tradingview.com/screener/"),Link("Earnings","https://www.investing.com/earnings-calendar/"),
     Link("Market news","https://www.investing.com/news/stock-market-news"),new Slot("Calculator"),
     Link("Heatmap","https://www.tradingview.com/heatmap/stock/"),new Slot{Label="Stock news",Action="Stock news",Value=""},
     new Slot{Label="Financials",Action="Stock financials",Value=""},Link("Economy","https://www.investing.com/economic-calendar/"),
     Link("Dividends","https://www.investing.com/dividends-calendar/"),Link("SEC filings","https://www.sec.gov/edgar/search/"),
     Prompt("Thesis","Review the supplied company or stock information. Outline bull, base and bear cases, catalysts and material risks. Date the evidence, separate facts from assumptions and flag missing information."),
     Prompt("Earnings review","Summarize the supplied earnings report or transcript. Extract reported revenue, earnings, margins, cash flow, guidance and the comparable prior period. Distinguish reported results from estimates and identify source dates."),
     Prompt("Valuation","Review the supplied valuation data. Identify the relevant multiples, assumptions, time periods and sensitivity to changes in growth or margins. Flag missing inputs rather than inventing figures."),
     Prompt("Risk checklist","Build a pre-trade research checklist from the supplied information. Include liquidity, spread, event risk, concentration, downside scenarios, and the inputs needed to calculate position size. Do not prescribe a trade."),
     Prompt("Compare stocks","Compare the supplied companies using consistent periods and metrics. Cover growth, margins, free cash flow, balance sheet, valuation and material risks. Cite available evidence and flag incomparable or missing data."),
     Prompt("Trade journal","Organize the supplied notes into a trading journal with date, ticker, thesis, planned risk, catalysts, entry and exit observations, actual outcome and lessons. Leave missing fields blank.")
   );
 }
 internal static Page CreateResearchPage(){
   return Layout("Research",
     Prompt("Research topic","Investigate the following topic. Use credible sources and distinguish verified facts from uncertainty."),
     Prompt("Fact-check","Fact-check the following claims. Cite reliable sources and identify unsupported claims."),
     new Slot{Label="Web search",Action="Search selection",Value=""},Link("Scholar","https://scholar.google.com/"),
     Link("Pull requests","https://github.com/pulls"),Link("Codex","https://chatgpt.com/codex"),
     Prompt("Compare","Compare the following options using consistent criteria and summarize trade-offs."),
     Prompt("Find sources","Find credible primary sources for the following topic and explain what each supports."),
     Prompt("Key points","Extract the most important points, assumptions and unresolved questions from the following material."),
     Prompt("Questions","Generate useful follow-up questions about the following topic."),
     Prompt("Explain code","Explain the following code, its purpose and important behavior."),
     Prompt("Code review","Review the following code for correctness, edge cases and maintainability. Prioritize concrete findings."),
     Prompt("Plan steps","Turn the following goal into a practical step-by-step plan with clear deliverables."),
     Prompt("Test ideas","Suggest focused test cases for the following requirements or code, including edge cases."),
     Prompt("Debug code","Diagnose the following code or error and suggest a minimal fix. Explain how to verify it."),
     Prompt("Find risks","Identify material risks, assumptions and possible mitigations in the following plan or design."),
     Prompt("Tech translate","Translate the following material into clear English while retaining technical terminology."),
     Prompt("Draft notes","Organize the following material into concise notes with headings and action items.")
   );
 }
 internal bool EnsureCoreProfiles(){
   bool changed=false;
   if(!Pages.Any(page=>page.Name=="Daily")){Pages.Insert(0,CreateDailyPage());changed=true;}
   if(!Pages.Any(page=>page.Name=="Research")){
     int trading=Pages.FindIndex(page=>page.Name=="Trading");
     Pages.Insert(trading<0?Pages.Count:trading,CreateResearchPage());
     changed=true;
   }
   if(!Pages.Any(page=>page.Name=="Trading")){Pages.Add(CreateTradingPage());changed=true;}
   return changed;
 }
}
internal sealed class GuidePalette {
    internal readonly Color Background,Tile,Hover,Flash,Text,Muted,Accent,SelectedText;
    internal readonly Color[] GestureColors;
    internal static readonly string[] Names={"Mint","Ocean","Violet","Amber","Rose","Light"};

    GuidePalette(Color background,Color tile,Color hover,Color text,Color muted,Color accent) {
        Background=background;Tile=tile;Hover=hover;Text=text;Muted=muted;
        Color target=Contrast(Color.White,background)>Contrast(Color.Black,background)?Color.White:Color.Black;
        Accent=ReadableColor(accent,target);
        Flash=Mix(tile,Accent,0.12);
        SelectedText=Contrast(Color.White,Accent)>Contrast(Color.Black,Accent)?Color.White:Color.Black;
        GestureColors=new[]{Color.Turquoise,Color.SkyBlue,Color.Gold}
            .Select(color=>ReadableColor(color,target)).ToArray();
    }

    Color ReadableColor(Color accent,Color target) {
        for(int i=0;i<20;i++) {
            Color flash=Flash.IsEmpty?Mix(Tile,accent,0.12):Flash;
            if(Contrast(accent,Background)>=4.5 && Contrast(accent,Tile)>=4.5 &&
               Contrast(accent,Hover)>=4.5 && Contrast(accent,flash)>=4.5)break;
            accent=Mix(accent,target,0.20);
        }
        return accent;
    }

    internal static string Normalize(string name) {
        return Names.Contains(name)?name:Names[0];
    }
    internal static GuidePalette Create(string name,int customAccent=0) {
        string[] colors;
        switch(Normalize(name)) {
            case "Ocean": colors=new[]{"#101C29","#23384D","#2D475F","#F3F8FF","#B6C7DB","#65C8FA"};break;
            case "Violet": colors=new[]{"#241D35","#3B304F","#4B3D63","#FAF5FF","#CFBEDF","#CDA8FF"};break;
            case "Amber": colors=new[]{"#282119","#413528","#50422F","#FFF7E9","#D8C6AA","#FFD17B"};break;
            case "Rose": colors=new[]{"#2B1D29","#432D40","#56384F","#FFF3FA","#DABDD0","#FFA8CA"};break;
            case "Light": colors=new[]{"#F4F7FB","#E2E9F0","#D5E0EC","#182536","#47566B","#176B69"};break;
            default: colors=new[]{"#151922","#262D3C","#374356","#FFFFFF","#A7B4C9","#69EBCA"};break;
        }
        Color[] c=colors.Select(ColorTranslator.FromHtml).ToArray();
        Color accent=customAccent==0?c[5]:Color.FromArgb(255,Color.FromArgb(customAccent));
        return new GuidePalette(c[0],c[1],c[2],c[3],c[4],accent);
    }
    static Color Mix(Color a,Color b,double factor) {
        return Color.FromArgb((int)Math.Round(a.R+(b.R-a.R)*factor),
            (int)Math.Round(a.G+(b.G-a.G)*factor),(int)Math.Round(a.B+(b.B-a.B)*factor));
    }
    static double Linear(int value) {
        double x=value/255.0;
        return x<=0.04045?x/12.92:Math.Pow((x+0.055)/1.055,2.4);
    }
    static double Luminance(Color color) {
        return 0.2126*Linear(color.R)+0.7152*Linear(color.G)+0.0722*Linear(color.B);
    }
    internal static double Contrast(Color a,Color b) {
        double x=Luminance(a),y=Luminance(b);
        return (Math.Max(x,y)+0.05)/(Math.Min(x,y)+0.05);
    }
}
partial class Deck:Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [DllImport("user32.dll")] static extern void keybd_event(byte k,byte scan,uint flags,UIntPtr info);
 [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
 [DllImport("user32.dll",SetLastError=true)] static extern bool LockWorkStation();
 [DllImport("user32.dll")] static extern bool ReleaseCapture();
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,int a,int b);
 static Dictionary<string,int[]> Commands=new Dictionary<string,int[]>{
 {"Dictate",new[]{91,72}},{"Snip",new[]{91,16,83}},{"Clipboard",new[]{91,86}},{"Explorer",new[]{91,69}},{"Task view",new[]{91,9}},{"Print screen",new[]{44}},{"Record screen",new[]{91,16,82}},{"Paste plain",new[]{17,16,86}},{"Mute",new[]{173}},{"Settings",new[]{91,73}},{"Paste",new[]{17,86}},{"Desktop",new[]{91,68}},{"Copy",new[]{17,67}},{"New tab",new[]{17,84}},{"Select all",new[]{17,65}},{"Undo",new[]{17,90}},{"Redo",new[]{17,89}},{"Save",new[]{17,83}},{"Find",new[]{17,70}},{"Cut",new[]{17,88}},{"Save as",new[]{17,16,83}},{"Replace",new[]{17,72}},{"Prev track",new[]{177}},{"Play / pause",new[]{179}},{"Next track",new[]{176}},{"Quieter",new[]{174}},{"Louder",new[]{175}}};
 static string[] Actions=Commands.Keys.Concat("Browser|Downloads|Translate|Translate to Greek|ChatGPT|Copy + AI|Copy + Codex|Screen + AI|AI prompt|Search selection|Task Manager|League of Legends|Codex desktop|Discord|VSCode|Firefox|VirtualBox|Shut down|Lock|Sleep|Restart|Calculator|Stock quote|Stock news|Stock financials|Next profile|Previous|Edit keys|Shortcut|Website|Launch app|Type text|Disabled".Split('|')).OrderBy(s=>s).ToArray();
 static string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"profiles.json");
 static JavaScriptSerializer json=new JavaScriptSerializer();
 Config cfg; int page,hover=-1,flash=-1; long until; float scale;
 GuidePalette palette;
 NotifyIcon tray; Timer tick=new Timer(); Stopwatch time=Stopwatch.StartNew();
 bool editing,registered,rotaryRegistered;
 uint screenAiClipboard;
 long screenAiDeadline,screenAiNoticeUntil;
 string screenAiNotice; IntPtr last; long check;
 long[] down=new long[6],pending=new long[6]; bool[] held=new bool[6];
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
 static void Validate(Config c){
 if(c==null||c.Pages==null||c.Pages.Count<1||c.Pages.Any(p=>p==null||String.IsNullOrWhiteSpace(p.Name)||p.Keys==null||p.Keys.Length!=18||p.Keys.Any(s=>s==null||!Actions.Contains(s.Action)||String.IsNullOrWhiteSpace(s.Label))))throw new Exception("Invalid profile file.");
 if(c.Pad!=null && !c.Pad.Valid())throw new Exception("Invalid keypad mapping."); foreach(var p in c.Pages)foreach(var s in p.Keys)if(s.Action=="Shortcut")Parse(s.Value);}
 public Deck(bool test){
 cfg=!test && File.Exists(file)?json.Deserialize<Config>(File.ReadAllText(file)):Config.Create();Validate(cfg);
 if(!test&&File.Exists(file)&&cfg.EnsureCoreProfiles()){
   try{WriteSettings(cfg);}
   catch(IOException e){MessageBox.Show("Core profiles loaded, but saving failed: "+e.Message,"Sixpad");}
   catch(UnauthorizedAccessException e){MessageBox.Show("Core profiles loaded, but saving failed: "+e.Message,"Sixpad");}
 }
 if(!test&&File.Exists(file)&&cfg.UpgradeDefaultDaily()){
   try{WriteSettings(cfg);}
   catch(IOException e){MessageBox.Show("Updated Daily profile loaded, but saving failed: "+e.Message,"Sixpad");}
   catch(UnauthorizedAccessException e){MessageBox.Show("Updated Daily profile loaded, but saving failed: "+e.Message,"Sixpad");}
 }
 cfg.OpacityPercent=ClampOpacity(cfg.OpacityPercent);
 cfg.SizePercent=ClampWindowSize(cfg.SizePercent);
 cfg.Theme=GuidePalette.Normalize(cfg.Theme);
 palette=GuidePalette.Create(cfg.Theme,cfg.AccentArgb);
 Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;BackColor=palette.Background;Text="Sixpad";
 using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96f;
 ClientSize=GuideSize();DockBottomRight();
 Opacity=cfg.OpacityPercent/100.0;
 if(test){listening=KeyboardInput.Listen(Handle);if(listening)KeyboardInput.Listen(IntPtr.Zero);return;}
 tray=new NotifyIcon{Icon=this.Icon,Text="Sixpad",Visible=true};
 var menu=new ContextMenuStrip();
 menu.Items.Add("Show / hide",null,(s,e)=>{if(Visible)Hide();else Show();});
 menu.Items.Add("Set up keypad",null,(s,e)=>SetupPad()); menu.Items.Add("Edit profiles",null,(s,e)=>Edit(0));
 var transparency=new ToolStripMenuItem("Window opacity");
 foreach(int percent in new[]{40,60,80,90,100}){
   var item=new ToolStripMenuItem(percent==100?"100% (solid)":percent+"%") {Tag=percent};
   item.Click+=(sender,e)=>SetWindowOpacity((int)((ToolStripMenuItem)sender).Tag);
   transparency.DropDownItems.Add(item);
 }
 transparency.DropDownOpening+=(sender,e)=>{
   foreach(ToolStripMenuItem item in transparency.DropDownItems)
     item.Checked=(int)item.Tag==cfg.OpacityPercent;
 };
 menu.Items.Add(transparency);
 var sizing=new ToolStripMenuItem("Window size");
 foreach(int percent in new[]{60,75,90,100,110,125,150}){
   var item=new ToolStripMenuItem(percent==100?"100% (default)":percent+"%"){Tag=percent};
   item.Click+=(sender,e)=>SetWindowSize((int)((ToolStripMenuItem)sender).Tag);
   sizing.DropDownItems.Add(item);
 }
 sizing.DropDownOpening+=(sender,e)=>{
   foreach(ToolStripMenuItem item in sizing.DropDownItems)
     item.Checked=(int)item.Tag==cfg.SizePercent;
 };
 menu.Items.Add(sizing);
 var themes=new ToolStripMenuItem("Color theme");
 foreach(string name in GuidePalette.Names){
   var item=new ToolStripMenuItem(name){Tag=name};
   item.Click+=(sender,e)=>SetTheme((string)((ToolStripMenuItem)sender).Tag,0);
   themes.DropDownItems.Add(item);
 }
 themes.DropDownItems.Add(new ToolStripSeparator());
 var customAccent=new ToolStripMenuItem("Custom accent…");
 customAccent.Click+=(sender,e)=>PickAccent();
 themes.DropDownItems.Add(customAccent);
 themes.DropDownOpening+=(sender,e)=>{
   foreach(ToolStripMenuItem item in themes.DropDownItems.OfType<ToolStripMenuItem>())
     item.Checked=item.Tag is string && (string)item.Tag==cfg.Theme;
   customAccent.Checked=cfg.AccentArgb!=0;
 };
 menu.Items.Add(themes);
 menu.Items.Add("Keypad RGB…",null,(s,e)=>EditLighting());
 menu.Items.Add("Reset to bottom right",null,(s,e)=>{DockBottomRight();Show();});
 menu.Items.Add("Exit",null,(s,e)=>Close());
 tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>Show();
 Shown+=(s,e)=>{DockBottomRight();listening=KeyboardInput.Listen(Handle); Bind();};FormClosed+=(s,e)=>{tick.Stop();Unbind();if(listening)KeyboardInput.Listen(IntPtr.Zero);tray.Dispose();};
 tick.Interval=20;tick.Tick+=(s,e)=>UpdateKeys();tick.Start();
 }
 void SetTheme(string name,int accentArgb){
   if(editing)return;
   try{
     var next=json.Deserialize<Config>(json.Serialize(cfg));
     next.Theme=GuidePalette.Normalize(name);
     next.AccentArgb=accentArgb;
     var nextPalette=GuidePalette.Create(next.Theme,next.AccentArgb);
     WriteSettings(next);
     cfg=next;palette=nextPalette;
     BackColor=palette.Background;
     Invalidate();
   }catch(Exception e){MessageBox.Show(e.Message,"Sixpad");}
 }
 void PickAccent(){
   if(editing)return;
   using(var picker=new ColorDialog{FullOpen=true,Color=palette.Accent}){
     editing=true;
     DialogResult result;
     try{result=picker.ShowDialog();}
     finally{editing=false;}
     if(result==DialogResult.OK)
       SetTheme(cfg.Theme,Color.FromArgb(255,picker.Color).ToArgb());
   }
 }
 static int ClampOpacity(int percent){return Math.Max(40,Math.Min(100,percent));}
 void SetWindowOpacity(int percent){
   if(editing)return;
   try{
     var next=json.Deserialize<Config>(json.Serialize(cfg));
     next.OpacityPercent=ClampOpacity(percent);
     WriteSettings(next);
     cfg=next;
     var previousHandle=Handle;
     Opacity=cfg.OpacityPercent/100.0;
     if(Handle!=previousHandle){
       listening=KeyboardInput.Listen(Handle);
       Bind();
     }
   }catch(Exception e){MessageBox.Show(e.Message,"Sixpad");}
 }
 static int ClampWindowSize(int percent){return Math.Max(60,Math.Min(150,percent));}
 float GuideScale {get{return scale*cfg.SizePercent/100f;}}
 Size GuideSize(){return new Size((int)Math.Round(510*GuideScale),(int)Math.Round(330*GuideScale));}
 void ResizeGuide(){
   var area=Screen.FromRectangle(Bounds).WorkingArea;
   int right=Right;
   int top=Top;
   ClientSize=GuideSize();
   Location=new Point(
     Math.Max(area.Left,Math.Min(right-Width,area.Right-Width)),
     Math.Max(area.Top,Math.Min(top,area.Bottom-Height)));
   hover=-1;
   Invalidate();
 }
 void SetWindowSize(int percent){
   if(editing)return;
   try{
     var next=json.Deserialize<Config>(json.Serialize(cfg));
     next.SizePercent=ClampWindowSize(percent);
     WriteSettings(next);
     cfg=next;
     ResizeGuide();
   }catch(Exception e){MessageBox.Show(e.Message,"Sixpad");}
 }

 void DockBottomRight(){
   var area=Screen.PrimaryScreen.WorkingArea;
   Location=new Point(Math.Max(area.Left,area.Right-Width-14),Math.Max(area.Top,area.Bottom-Height-14));
 }
 void Box(Graphics g,int x,int y,int w,int h,Color c){
 using(var path=new GraphicsPath())using(var b=new SolidBrush(c)){
 int d=14;path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);path.CloseFigure();g.FillPath(b,path);}}
 void Txt(Graphics g,string s,int x,int y,int w,int size,Color c,bool bold=false,bool center=false){
 using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(c))using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
 g.DrawString(s,f,b,new RectangleF(x,y,w,22),fmt);}
 void Draw(Graphics g){
   g.Clear(palette.Background);
   g.ScaleTransform(GuideScale,GuideScale);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
   var profile=cfg.Pages[page];
   var accent=palette.Accent;
   var muted=palette.Muted;
   g.DrawIcon(Icon,new Rectangle(10,9,24,24));
   Txt(g,"Sixpad",39,10,105,16,palette.Text,true);
   Txt(g,"‹",160,9,30,21,muted,true,true);
   Txt(g,profile.Name,192,10,126,15,accent,true,true);
   Txt(g,"›",320,9,30,21,muted,true,true);
   Txt(g,"Edit",390,10,58,13,muted,true,true);
   Txt(g,"–",471,9,28,18,muted,true,true);
   string[] gestures={"Tap","2×","Hold"};
   for(int key=0;key<6;key++){
     int x=12+key%3*164,y=45+key/3*130;
     Box(g,x,y,158,124,palette.Tile);
     Txt(g,"0"+(key+1),x+9,y+2,36,13,accent,true);
     for(int gesture=0;gesture<3;gesture++){
       int index=key+gesture*6;
       int row=y+26+gesture*31;
       if(index==flash||index==hover)
         Box(g,x+3,row,152,29,index==flash?palette.Flash:palette.Hover);
       Txt(g,gestures[gesture],x+8,row+3,35,11,palette.GestureColors[gesture],true);
       Txt(g,profile.Keys[index].Label,x+45,row+3,109,13,palette.GestureColors[gesture],true);
     }
   }
   Txt(g,PadStatus,13,303,145,12,muted);
   Txt(g,screenAiNotice??brightnessFeedback??"Turn: screen · Press: profile",161,303,215,12,muted,false,true);
   Txt(g,"Set up keypad ›",380,303,120,13,accent,true,true);
 }
 protected override void OnPaint(PaintEventArgs e){Draw(e.Graphics);}
 int Hit(int x,int y){
   x-=12;y-=45;
   if(x<0||y<0||x>=492||y>=260||x%164>=158||y%130>=124)return -1;
   int localY=y%130-26;
   if(localY<0||localY>=93)return -1;
   int gesture=localY/31;
   int key=x/164+3*(y/130);
   return key+6*gesture;
 }
 protected override void OnMouseMove(MouseEventArgs e){
   int x=(int)(e.X/GuideScale),y=(int)(e.Y/GuideScale),i=Hit(x,y);
   if(i!=hover){hover=i;Invalidate();}
   Cursor=i>=0||(y>=302&&x>=380)?Cursors.Hand:Cursors.Default;
 }
 protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){
   int x=(int)(e.X/GuideScale),y=(int)(e.Y/GuideScale),i=Hit(x,y);
   if(i>=0){
     if(e.Button==MouseButtons.Right)Edit(i);
     else if(e.Button==MouseButtons.Left)Fire(i);
   }else if(y>=302&&x>=380)SetupPad();
   else if(y<41){
     if(x<155){ReleaseCapture();SendMessage(Handle,161,2,0);}
     else if(x<192)Change(page-1);
     else if(x<356)Change(page+1);
     else if(x>=390&&x<456)Edit(0);
     else if(x>=465)Hide();
   }
 }
 void Change(int n){page=(n+cfg.Pages.Count)%cfg.Pages.Count;flash=-1;Invalidate();}
 void Unbind(){if(rotaryRegistered){for(int i=6;i<9;i++)UnregisterHotKey(Handle,100+i);rotaryRegistered=false;}for(int i=0;i<6;i++){if(registered)UnregisterHotKey(Handle,100+i);down[i]=pending[i]=0;held[i]=false;}registered=false;}
 void Bind(){Unbind();if(listening)Detect(IntPtr.Zero);if(cfg.Hardware){for(int i=0;i<6;i++)if(!RegisterHotKey(Handle,100+i,0x4000,(uint)(124+i))){
 for(int j=0;j<i;j++)UnregisterHotKey(Handle,100+j);MessageBox.Show("F13–F18 are unavailable. Virtual keys remain active.");return;}registered=true;}
 if(cfg.Rotary){
   for(int i=6;i<9;i++){
     if(!RegisterHotKey(Handle,100+i,0x4000,(uint)(124+i))){
       for(int j=6;j<i;j++)UnregisterHotKey(Handle,100+j);
       MessageBox.Show("F19–F21 are unavailable. The six buttons remain active.");
       Invalidate();return;
     }
   }
   rotaryRegistered=true;
 }
 Invalidate();}
 void TurnRotary(int key){
   if(key==8){Change(page+1);return;}
   int direction=key==6?1:-1;
   QueueBrightness(cfg.ReverseRotary?-direction:direction);
 }
 protected override void WndProc(ref Message m){
 if(listening && m.Msg==0xFE)Detect(m.WParam.ToInt32()==1 ? m.LParam : IntPtr.Zero);
 if(listening && m.Msg==0xFF && (setup!=null || activePad!=IntPtr.Zero)){KeyboardInput.Packet key;if(KeyboardInput.Read(m.LParam,out key))RawKey(key);}
 if(m.Msg==0x312&&!editing){
   int i=m.WParam.ToInt32()-100;
   if(registered&&i>=0&&i<6&&down[i]==0)down[i]=time.ElapsedMilliseconds+1;
   if(rotaryRegistered&&i>=6&&i<9)TurnRotary(i);
 }
 base.WndProc(ref m);}
 void UpdateKeys(){
 if(editing)return;long now=time.ElapsedMilliseconds;UpdateBrightness(now);UpdateScreenAi(now);
 if(flash>=0&&now>=until){flash=-1;Invalidate();}
 if(registered || activePad!=IntPtr.Zero)for(int i=0;i<6;i++){
 if(down[i]>0){
 if(pending[i]!=0 && now>pending[i]){pending[i]=0;Fire(i);if(down[i]==0)continue;}
 if(registered && (GetAsyncKeyState(i+124)&32768)==0)ReleaseButton(i,now);
 else if(!held[i]&&now-down[i]>=520){held[i]=true;pending[i]=0;Fire(i+12);}}
 else if(pending[i]>0&&now>=pending[i]){pending[i]=0;Fire(i);}}
 if(cfg.Automatic&&now>check&&!down.Any(t=>t!=0)&&!pending.Any(t=>t!=0)){check=now+350;var h=GetForegroundWindow();if(h==last)return;last=h;uint pid;GetWindowThreadProcessId(h,out pid);
 try{using(var proc=Process.GetProcessById((int)pid)){string name=proc.ProcessName;int n=cfg.Pages.FindIndex(p=>(p.Apps??"").Split(',').Any(a=>String.Equals(a.Trim(),name,StringComparison.OrdinalIgnoreCase)));if(n>=0)Change(n);}}catch(ArgumentException){}catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}}
 }
 static int[] Parse(string v){var keys=v.Split('+').Select(a=>{string k=a.Trim().ToUpperInvariant();if(k=="CTRL")return 17;if(k=="ALT")return 18;if(k=="SHIFT")return 16;if(k=="WIN")return 91;
 Keys key;if(!Enum.TryParse<Keys>(k,true,out key)||!Enum.IsDefined(typeof(Keys),key)||(int)key<8||(int)key>254||k.Contains(",")||char.IsDigit(k[0]))throw new Exception("Use key names such as Ctrl+Shift+S or Win+D1.");return (int)key;}).ToArray();
 if(keys.Length>5||keys.Distinct().Count()!=keys.Length||keys.Any(k=>k>=124&&k<=132))throw new Exception("Use up to five distinct keys. F13–F21 are reserved.");return keys;}
 static void Chord(int[] keys){foreach(int k in keys)keybd_event((byte)k,0,k>=166?1u:0u,UIntPtr.Zero);foreach(int k in keys.Reverse())keybd_event((byte)k,0,k>=166?3u:2u,UIntPtr.Zero);}
 static void CheckSlot(Slot s){Uri u;
 if(s.Action=="Shortcut")Parse(s.Value);
 if(s.Action=="AI prompt"&&String.IsNullOrWhiteSpace(s.Value))throw new Exception("Enter an AI instruction.");
 if(s.Action=="Website"&&(!Uri.TryCreate(s.Value,UriKind.Absolute,out u)||(u.Scheme!="https"&&u.Scheme!="http")))throw new Exception("Enter a full https:// address.");
 if(s.Action=="Launch app"&&(!Path.IsPathRooted(s.Value)||!File.Exists(s.Value)||!(s.Value.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||s.Value.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))))throw new Exception("Choose an existing .exe or .lnk file.");}
 string CaptureSelection(){
   uint before=GetClipboardSequenceNumber();
   Chord(Commands["Copy"]);
   for(int attempt=0;attempt<24;attempt++){
     System.Threading.Thread.Sleep(25);
     if(GetClipboardSequenceNumber()==before)continue;
     try{return Clipboard.ContainsText(TextDataFormat.UnicodeText)?Clipboard.GetText(TextDataFormat.UnicodeText):"";}
     catch(System.Runtime.InteropServices.ExternalException){}
   }
   return "";
 }
 internal static string ComposePrompt(string instruction,string selection){
   return String.IsNullOrWhiteSpace(selection)?instruction.Trim():instruction.Trim()+"\r\n\r\n"+selection;
 }
 internal static string ComposeTranslationUrl(string selection){
   const string url="https://translate.google.com/?sl=auto&tl=el&op=translate";
   const int maxUrlLength=8000;
   if(String.IsNullOrWhiteSpace(selection)||selection.Length>maxUrlLength)return url;
   try{
     string withText=url+"&text="+Uri.EscapeDataString(selection);
     return withText.Length<=maxUrlLength?withText:url;
   }catch(UriFormatException){return url;}
 }
 internal static string ComposeStockUrl(string selection,string section){
   string symbol=(selection??"").Trim().ToUpperInvariant();
   if(!System.Text.RegularExpressions.Regex.IsMatch(symbol,@"\A[A-Z0-9][A-Z0-9._-]{0,23}(?::[A-Z0-9][A-Z0-9._-]{0,23})?\z"))
     return section=="news/"?"https://www.investing.com/news/stock-market-news":"https://www.tradingview.com/chart/";
   return "https://www.tradingview.com/symbols/"+Uri.EscapeDataString(symbol.Replace(':','-'))+"/"+section;
 }
 static string UserPath(Environment.SpecialFolder folder,string relativePath){
   return Path.Combine(Environment.GetFolderPath(folder),relativePath);
 }
 internal static string FindInstalledLauncher(params string[] paths){
   return paths.FirstOrDefault(path=>!String.IsNullOrWhiteSpace(path)&&Path.IsPathRooted(path)&&File.Exists(path));
 }
 static void LaunchInstalled(string name,params string[] paths){
   string launcher=FindInstalledLauncher(paths);
   if(launcher==null)throw new Exception(name+" launcher was not found. Install the app or select its shortcut using Launch app in Edit.");
   Process.Start(launcher);
 }
 static void SetClipboardText(string text){
   for(int attempt=0;attempt<10;attempt++){
     try{Clipboard.SetText(text,TextDataFormat.UnicodeText);return;}
     catch(System.Runtime.InteropServices.ExternalException){if(attempt==9)throw;System.Threading.Thread.Sleep(30);}
   }
 }
 void StartScreenAi(){
   screenAiClipboard=GetClipboardSequenceNumber();
   screenAiDeadline=time.ElapsedMilliseconds+60000;
   screenAiNotice="Select a screen region…";
   screenAiNoticeUntil=screenAiDeadline;
   Invalidate();
   Chord(Commands["Snip"]);
 }
 void UpdateScreenAi(long now){
   if(screenAiDeadline!=0){
     if(now>=screenAiDeadline){
       screenAiDeadline=0;screenAiNotice=null;Invalidate();
     }else if(GetClipboardSequenceNumber()!=screenAiClipboard){
       bool hasImage=false;
       try{hasImage=Clipboard.ContainsImage();}
       catch(System.Runtime.InteropServices.ExternalException){}
       if(hasImage){
         screenAiDeadline=0;
         screenAiNotice="Screenshot ready to paste";
         screenAiNoticeUntil=now+3500;Invalidate();
         try{Process.Start("https://chatgpt.com/");}
         catch(Exception e){MessageBox.Show(e.Message,"Sixpad");}
       }
     }
   }else if(screenAiNotice!=null&&now>=screenAiNoticeUntil){
     screenAiNotice=null;Invalidate();
   }
 }
 void Fire(int i){
 var s=cfg.Pages[page].Keys[i];flash=i;until=time.ElapsedMilliseconds+240;Invalidate();
 try{CheckSlot(s);if(Commands.ContainsKey(s.Action)){Chord(Commands[s.Action]);return;}
 switch(s.Action){
 case "Next profile":Change(page+1);break;case "Previous":Change(page-1);break;case "Edit keys":Edit(i);break;
 case "Copy + AI":CaptureSelection();goto case "ChatGPT";
 case "Copy + Codex":CaptureSelection();goto case "Codex desktop";
 case "Screen + AI":StartScreenAi();break;
 case "AI prompt":SetClipboardText(ComposePrompt(s.Value,CaptureSelection()));goto case "ChatGPT";
 case "Search selection":
   string query=CaptureSelection().Trim();
   if(query.Length>1800){
     int limit=Char.IsHighSurrogate(query[1799])?1799:1800;
     query=query.Substring(0,limit);
   }
   Process.Start(String.IsNullOrWhiteSpace(query)?"https://www.google.com/":"https://www.google.com/search?q="+Uri.EscapeDataString(query));
   break;
 case "ChatGPT":Process.Start("https://chatgpt.com/");break;
 case "Translate":Process.Start("https://translate.google.com/");break;
 case "Translate to Greek":Process.Start(ComposeTranslationUrl(CaptureSelection()));break;
 case "Stock quote":Process.Start(ComposeStockUrl(CaptureSelection(),""));break;
 case "Stock news":Process.Start(ComposeStockUrl(CaptureSelection(),"news/"));break;
 case "Stock financials":Process.Start(ComposeStockUrl(CaptureSelection(),"financials-overview/"));break;
 case "Calculator":LaunchInstalled("Calculator",Path.Combine(Environment.SystemDirectory,"calc.exe"));break;
 case "Task Manager":LaunchInstalled("Task Manager",Path.Combine(Environment.SystemDirectory,"Taskmgr.exe"));break;
 case "League of Legends":
   LaunchInstalled("League of Legends",
     UserPath(Environment.SpecialFolder.CommonPrograms,@"Riot Games\League of Legends.lnk"),
     UserPath(Environment.SpecialFolder.Programs,@"Riot Games\League of Legends.lnk"),
     UserPath(Environment.SpecialFolder.DesktopDirectory,"League of Legends.lnk"),
     UserPath(Environment.SpecialFolder.CommonDesktopDirectory,"League of Legends.lnk"));break;
 case "Codex desktop":
   LaunchInstalled("Codex desktop",UserPath(Environment.SpecialFolder.LocalApplicationData,@"Microsoft\WindowsApps\chatgpt-desktop.exe"));break;
 case "Discord":
   LaunchInstalled("Discord",
     UserPath(Environment.SpecialFolder.Programs,@"Discord Inc\Discord.lnk"),
     UserPath(Environment.SpecialFolder.Programs,"Discord.lnk"),
     UserPath(Environment.SpecialFolder.CommonPrograms,@"Discord Inc\Discord.lnk"),
     UserPath(Environment.SpecialFolder.DesktopDirectory,"Discord.lnk"),
     UserPath(Environment.SpecialFolder.LocalApplicationData,@"Discord\Discord.exe"));break;
 case "VSCode":
   LaunchInstalled("Visual Studio Code",
     UserPath(Environment.SpecialFolder.Programs,@"Visual Studio Code\Visual Studio Code.lnk"),
     UserPath(Environment.SpecialFolder.CommonPrograms,@"Visual Studio Code\Visual Studio Code.lnk"),
     UserPath(Environment.SpecialFolder.LocalApplicationData,@"Programs\Microsoft VS Code\Code.exe"),
     UserPath(Environment.SpecialFolder.ProgramFiles,@"Microsoft VS Code\Code.exe"));break;
 case "Firefox":
   LaunchInstalled("Firefox",
     UserPath(Environment.SpecialFolder.Programs,"Firefox.lnk"),
     UserPath(Environment.SpecialFolder.CommonPrograms,"Firefox.lnk"),
     UserPath(Environment.SpecialFolder.ProgramFiles,@"Mozilla Firefox\firefox.exe"),
     UserPath(Environment.SpecialFolder.ProgramFilesX86,@"Mozilla Firefox\firefox.exe"));break;
 case "VirtualBox":
   LaunchInstalled("Oracle VirtualBox",
     UserPath(Environment.SpecialFolder.Programs,@"Oracle VirtualBox\Oracle VirtualBox.lnk"),
     UserPath(Environment.SpecialFolder.CommonPrograms,@"Oracle VirtualBox\Oracle VirtualBox.lnk"),
     UserPath(Environment.SpecialFolder.ProgramFiles,@"Oracle\VirtualBox\VirtualBox.exe"));break;
 case "Shut down":case "Restart":
   Process.Start(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),s.Action=="Shut down"?"/s /t 0":"/r /t 0");break;
 case "Lock":if(!LockWorkStation())throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());break;
 case "Sleep":if(!Application.SetSuspendState(PowerState.Suspend,false,false))throw new Exception("Windows could not enter sleep.");break;
 case "Browser":Process.Start("https://www.google.com/");break;
 case "Downloads":Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"));break;
 case "Shortcut":Chord(Parse(s.Value));break;
 case "Website":case "Launch app":Process.Start(s.Value);break;
 case "Type text":SendKeys.SendWait(String.Concat(s.Value.Select(ch=>"+^%~(){}[]".Contains(ch)?"{"+ch+"}":ch.ToString())));break;}
 }catch(Exception e){MessageBox.Show(e.Message,"Sixpad");}}
 static T Add<T>(Form f,T c,int x,int y,int w,int h) where T:Control{c.SetBounds(x,y,w,h);f.Controls.Add(c);return c;}
 static void LabelAt(Form f,string t,int x,int y,int w){Add(f,new Label{Text=t},x,y,w,23);}
 static ComboBox ListAt(Form f,int x,int y,int w,string[] choices){var b=Add(f,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},x,y,w,30);b.Items.AddRange(choices);return b;}
 static void WriteSettings(Config c){
 string tmp=file+".tmp";File.WriteAllText(tmp,json.Serialize(c));
 if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);}
 void Edit(int start){
 if(editing)return;editing=true;Unbind();Hide();
 try{var c=json.Deserialize<Config>(json.Serialize(cfg));
 using(var f=new Form{Icon=this.Icon,Text="Sixpad   /   Profiles and keys",StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=new Font("Segoe UI",10),ClientSize=new Size(572,513),BackColor=Color.White,TopMost=true}){
 LabelAt(f,"Profile",20,16,150);var profiles=ListAt(f,20,40,185,c.Pages.Select(item=>item.Name).ToArray());
 var add=Add(f,new Button{Text="+ Duplicate"},212,38,116,31);
 LabelAt(f,"Profile name",340,16,200);var name=Add(f,new TextBox{MaxLength=16},340,40,210,28);
 LabelAt(f,"Switch to this profile for these apps (e.g. excel, code, chrome)",20,82,535);
 var apps=Add(f,new TextBox(),20,106,530,28);
 LabelAt(f,"Button and gesture",20,152,180);var list=Add(f,new ListBox{IntegralHeight=false},20,177,177,194);
 for(int j=0;j<18;j++)list.Items.Add("Key "+(j%6+1)+"    /    "+new[]{"Tap","Double tap","Hold"}[j/6]);
 LabelAt(f,"Action",214,152,130);var action=ListAt(f,214,177,336,Actions);
 LabelAt(f,"Button label",214,213,200);var label=Add(f,new TextBox{MaxLength=24},214,237,336,27);
 var hint=Add(f,new Label(),214,276,336,23);var val=Add(f,new TextBox(),214,302,336,27);
 var browse=Add(f,new Button{Text="Choose application…"},214,335,180,31);
 var auto=Add(f,new CheckBox{Text="Auto profiles",Checked=c.Automatic},20,385,146,30);
 var hw=Add(f,new CheckBox{Text="Enable F13–F18",Checked=c.Hardware},182,385,168,30);
 var startup=Add(f,new CheckBox{Text="Start with Windows",Checked=c.Startup},360,385,193,30);
 var rotary=Add(f,new CheckBox{Text="Knob: brightness / profile (F19–F21)",Checked=c.Rotary},20,420,300,30);
 var reverse=Add(f,new CheckBox{Text="Reverse knob direction",Checked=c.ReverseRotary},340,420,210,30);
 var save=Add(f,new Button{Text="Save changes"},293,458,136,36);
 var cancel=Add(f,new Button{Text="Cancel",DialogResult=DialogResult.Cancel},438,458,112,36);f.CancelButton=cancel;
 bool busy=false;Page p=null;Slot slot=null;
 Action refresh=()=>{busy=true;slot=p.Keys[list.SelectedIndex];action.SelectedItem=slot.Action;label.Text=slot.Label;val.Text=slot.Value;
 string a=slot.Action;hint.Text=a=="Shortcut"?"Shortcut (e.g. Ctrl+Shift+S)":a=="Launch app"?"Application or shortcut path":a=="Website"?"Website address":a=="Type text"?"Plain text (stored in profiles.json)":a=="AI prompt"?"Instruction (selection added automatically)":"";
 val.Multiline=a=="AI prompt";val.Height=a=="AI prompt"?62:27;val.ScrollBars=a=="AI prompt"?ScrollBars.Vertical:ScrollBars.None;
 val.Visible=hint.Text!="";browse.Visible=a=="Launch app";busy=false;};
 profiles.SelectedIndexChanged+=(s,e)=>{if(busy)return;p=c.Pages[profiles.SelectedIndex];name.Text=p.Name;apps.Text=p.Apps;if(list.SelectedIndex<0)list.SelectedIndex=start;refresh();};
 list.SelectedIndexChanged+=(s,e)=>refresh();
 name.TextChanged+=(s,e)=>{p.Name=name.Text;busy=true;profiles.Items[profiles.SelectedIndex]=name.Text;busy=false;};
 apps.TextChanged+=(s,e)=>p.Apps=apps.Text;
 label.TextChanged+=(s,e)=>{if(!busy)slot.Label=label.Text;};
 val.TextChanged+=(s,e)=>{if(!busy)slot.Value=val.Text;};
 action.SelectedIndexChanged+=(s,e)=>{if(busy)return;slot.Label=slot.Action=action.Text;slot.Value="";refresh();};
 browse.Click+=(s,e)=>{using(var d=new OpenFileDialog{Filter="Applications and shortcuts|*.exe;*.lnk"})if(d.ShowDialog(f)==DialogResult.OK)val.Text=d.FileName;};
 add.Click+=(s,e)=>{var q=json.Deserialize<Page>(json.Serialize(p));q.Name="Profile "+(c.Pages.Count+1);q.Apps="";c.Pages.Add(q);profiles.Items.Add(q.Name);profiles.SelectedIndex=c.Pages.Count-1;};
 save.Click+=(s,e)=>{try{
 c.Automatic=auto.Checked;c.Hardware=hw.Checked;c.Startup=startup.Checked;c.Rotary=rotary.Checked;c.ReverseRotary=reverse.Checked;
 foreach(var q in c.Pages)for(int j=0;j<18;j++)try{CheckSlot(q.Keys[j]);}catch{profiles.SelectedIndex=c.Pages.IndexOf(q);list.SelectedIndex=j;throw;}
 Validate(c);

 if(c.Startup!=cfg.Startup)using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
 if(c.Startup)k.SetValue("Sixpad","\""+Application.ExecutablePath+"\"");else k.DeleteValue("Sixpad",false);}
 WriteSettings(c);
 cfg=c;page=profiles.SelectedIndex;last=IntPtr.Zero;f.Close();
 }catch(Exception err){MessageBox.Show(f,err.Message,"Check your settings");}};
 profiles.SelectedIndex=page;f.Scale(new SizeF(scale,scale));f.ShowDialog();}
 }finally{editing=false;Show();Bind();Invalidate();}}
 [STAThread]static int Main(string[] args){
 SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
 bool test=args.Length>0&&args[0]=="--test";
 try{using(var mutex=new System.Threading.Mutex(false,"Local\\SixpadDesktop_v1")){
 if(!test&&!mutex.WaitOne(0))return 0;
 using(var d=new Deck(test)){
 if(test){
 var copy=json.Deserialize<Config>(json.Serialize(d.cfg));Validate(copy);
 if(Parse("Ctrl+Shift+S")[2]!=83)throw new Exception("Shortcut");
 for(int k=0;k<6;k++)for(int g=0;g<3;g++)if(d.Hit(60+164*(k%3),83+130*(k/3)+31*g)!=k+6*g)throw new Exception("Hit test");
 int previewPage=args.Length>2?Int32.Parse(args[2]):0,previewGesture=args.Length>3?Int32.Parse(args[3]):0;
 if(previewPage<0||previewPage>=copy.Pages.Count||previewGesture<0||previewGesture>2)throw new ArgumentOutOfRangeException("Preview page or gesture");
 for(int n=0;n<copy.Pages.Count;n++){d.Change(n);using(var b=new Bitmap(d.Width,d.Height))using(var g=Graphics.FromImage(b)){d.Draw(g);if(n==previewPage)b.Save(args[1]);}}
 return 0;}
 Application.Run(d);}}
 return 0;}catch(Exception e){if(test)Console.Error.WriteLine(e);else MessageBox.Show(e.Message,"Sixpad");return 1;}}
}
