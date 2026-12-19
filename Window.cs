using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Reflection;
using System.Diagnostics;

[assembly: AssemblyTitle("CLANNAD English Patcher")]
[assembly: AssemblyProduct("CLANNAD • English Patch for PS3")]
[assembly: AssemblyVersion("1.0.0.0")]
static class Style {
 public static Color C(string c){return ColorTranslator.FromHtml("#"+c);}
 public static Font Font(float pt,bool bold=false){return new Font(bold?"Segoe UI Semibold":"Segoe UI",pt,FontStyle.Regular,GraphicsUnit.Pixel);}
 public static GraphicsPath Round(Rectangle r,int d){
  var p=new GraphicsPath();
  p.AddArc(r.X,r.Y,d,d,180,90); p.AddArc(r.Right-d,r.Y,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 public static void Box(Graphics g,Rectangle rect,int d,string fill,string line){
  using(var path=Round(rect,d))using(var b=new SolidBrush(C(fill)))using(var p=new Pen(C(line))){
   g.FillPath(b,path);g.DrawPath(p,path);
  }
 }
 public static void Label(Graphics g,string text,int x,int y,int w,int h,float size,string color,bool bold=false,bool center=false){
  using(var f=Font(size,bold))using(var b=new SolidBrush(C(color)))using(var sf=new StringFormat()){
   sf.Alignment=center?StringAlignment.Center:StringAlignment.Near;sf.LineAlignment=StringAlignment.Center;
   sf.Trimming=StringTrimming.EllipsisCharacter; sf.FormatFlags=StringFormatFlags.NoWrap;
   g.DrawString(text,f,b,new RectangleF(x,y,w,h),sf);
  }
 }
}
class ActionBox:Button {
 public int Kind; bool over;
 public ActionBox(string title,int kind,int x,int y,int w,int h,EventHandler handler){
  Text=title; AccessibleName=title; Kind=kind;
  Bounds=new Rectangle(x,y,w,h);Cursor=Cursors.Hand;TabStop=true;
  FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Style.C("F8F9FD");
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Click+=handler;
 }
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
  bool hot=Enabled&&over,primary=Kind==1;
  string bg=primary?(!Enabled?"B1BCD0":hot?"30466D":"3E588A"):hot?"F1F4FC":"FFFFFF";
  string border=primary?bg:hot?"859FC7":"D1D9E8";
  Style.Box(g,new Rectangle(1,1,Width-3,Height-3),18,bg,border);
  Style.Label(g,Text,0,0,Width,Height,15,primary?"FFFFFF":Enabled?"334D78":"9AA6BC",true,true);
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(6,6,Width-13,Height-13));
 }
}
public class MainWindow:Form {
 readonly TextBox folder=new TextBox();
 readonly ActionBox browse,apply,restore;

 readonly Image scene,logo;

 bool busy,committing,problem;
 int percent;
 string info="Choose a game folder or drop it here.";
 CancellationTokenSource cancel;
 static Image Resource(string n){
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(n))using(var img=Image.FromStream(s))return new Bitmap(img);
 }
 public MainWindow() {
  Text="CLANNAD   •   English Patcher   /   1.0";BackColor=Style.C("F8F9FD");
  AutoScaleMode=AutoScaleMode.None; ClientSize=new Size(840,664); MaximizeBox=false;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath); FormBorderStyle=FormBorderStyle.FixedSingle;
  StartPosition=FormStartPosition.CenterScreen;DoubleBuffered=true;
  scene=Resource("scene");logo=Resource("logo");
  folder.BorderStyle=BorderStyle.None; folder.Font=Style.Font(15);folder.ForeColor=Style.C("263958");
  folder.Bounds=new Rectangle(50,281,593,25);folder.BackColor=Color.White;
  folder.GotFocus+=delegate{Invalidate();}; folder.LostFocus+=delegate{Invalidate();};
  folder.TextChanged+=delegate{if(!busy)Inspect();};
  folder.KeyDown+=delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Enter){Inspect();e.SuppressKeyPress=true;}};
  Controls.Add(folder);
  browse=Add("Browse…",0,664,268,142,46,ChooseFolder);
  restore=Add("Restore Japanese",0,34,580,205,49,delegate{if(busy){if(!committing){cancel.Cancel();restore.Enabled=false;info="Cancelling safely. Keep this window open.";Invalidate();}}else StartJob(Mode.Original);});
  apply=Add("Apply English Patch",1,548,580,258,49,delegate{StartJob(Mode.English);});
  AcceptButton=apply;
  AllowDrop=true;
  DragEnter+=delegate(object s,DragEventArgs e){if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
  DragDrop+=delegate(object s,DragEventArgs e){if(!busy)folder.Text=((string[])e.Data.GetData(DataFormats.FileDrop))[0];};
  FormClosing+=delegate(object s,FormClosingEventArgs e){if(busy){e.Cancel=true;if(!committing)cancel.Cancel();}};
  Inspect();
 }
 ActionBox Add(string t,int kind,int x,int y,int w,int h,EventHandler action){
  var a=new ActionBox(t,kind,x,y,w,h,action); Controls.Add(a);return a;
 }
 void ChooseFolder(object sender,EventArgs e){
  using(var dialog=new FolderBrowserDialog()){
   dialog.Description="Select CLANNAD (Japan), PS3_GAME or USRDIR"; dialog.ShowNewFolderButton=false;
   if(Directory.Exists(folder.Text))dialog.SelectedPath=folder.Text;
   if(dialog.ShowDialog(this)==DialogResult.OK)folder.Text=dialog.SelectedPath;
  }
 }
 void Inspect(){
  percent=0;problem=false;bool ok=false;
  if(String.IsNullOrWhiteSpace(folder.Text))info="Choose a game folder or drop it here.";
  else try{
   string path=Patch.Find(folder.Text);info=Patch.Describe(path)+"   ·   Ready to verify files";ok=true;
  }catch(Exception e){info=e.Message;problem=true;}
  apply.Enabled=restore.Enabled=ok;Invalidate();
 }
 void Busy(bool running){
  busy=running;
  folder.ReadOnly=running;browse.Enabled=apply.Enabled=!running;
  restore.Text=running?"Cancel":"Restore Japanese";restore.Enabled=true;
  restore.AccessibleName=restore.Text;
  Invalidate(true);
 }
 void Report(int n,string s) {
  if(cancel!=null&&cancel.IsCancellationRequested&&n<98)s="Cancelling safely. Keep this window open.";
  if(n>=98){committing=true;restore.Enabled=false;}
  percent=n;info=s;Invalidate(new Rectangle(26,490,788,80));
 }
 async void StartJob(Mode mode){
  if(busy)return;
  string path=folder.Text;
  string u;
  try{u=Patch.Find(path);}catch(Exception e){MessageBox.Show(this,e.Message,Text);return;}
  string title=mode==Mode.Original?"Restore Japanese files":"Apply English patch";
  string note=mode==Mode.Original?"Restore the Japanese data and EBOOT.BIN. The translated EBOOT.ELF will be removed.":"Install the English script and images. The translated executable will be saved as EBOOT.ELF in USRDIR. It is unsigned and will not be installed as EBOOT.BIN.";
  string save=mode==Mode.Original?"":"\n\nOriginals changed by this patch are backed up beside the game folder.\n"+Patch.Backup(u);
  if(MessageBox.Show(this,note+"\n\nGame folder\n"+u+save+"\n\nClose the game before continuing. Proceed?",title,MessageBoxButtons.OKCancel,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
  problem=committing=false;percent=0;cancel=new CancellationTokenSource();Busy(true);
  int last=-1;string prev="";
  var engine=new Patch((n,s)=>{
    if(last==n&&prev==s)return;
    last=n;prev=s;Invoke((Action)(()=>Report(n,s)));
  },cancel.Token);
  try {

   string result=null;
   try{result=await Task.Run(()=>engine.Run(path,mode));}
   catch(BackupRequired ex){
    using(var original=new FolderBrowserDialog()){
     original.Description=ex.Message;original.ShowNewFolderButton=false;
     if(original.ShowDialog(this)!=DialogResult.OK)throw new OperationCanceledException();
     engine.JapaneseSource=original.SelectedPath;
    }
   }
   if(result==null)result=await Task.Run(()=>engine.Run(path,mode));
   percent=100;info="Verified   ·   "+Patch.Describe(u);
   MessageBox.Show(this,result,"CLANNAD  •  Complete",MessageBoxButtons.OK,MessageBoxIcon.Information);
  }catch(OperationCanceledException){info="Cancelled. Game files were left unchanged.";percent=0;}
  catch(Exception ex){info="Patch stopped. Check the message for details.";problem=true;percent=0;
   string message=ex.Message;
   if(ex is UnauthorizedAccessException)message="Write access denied. Choose a writable game folder and check the backup location.";
   if((ex.HResult&65535)==32 || (ex.HResult&65535)==33)message="A file is in use. Close the game and any tools using the game files, then try again.";
   MessageBox.Show(this,message,"CLANNAD  •  Patch stopped",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  finally{cancel.Dispose();Busy(false);}
 }
 static void Dango(Graphics g,int x,int y,string tint){
  using(var b=new SolidBrush(Style.C(tint)))using(var p=new Pen(Style.C("907987"),1.2f)){
   g.FillEllipse(b,x,y,39,29);g.DrawEllipse(p,x,y,39,29);
   using(var eye=new Pen(Style.C("53475B"),1.8f)){
    g.DrawLine(eye,x+15,y+11,x+15,y+17);g.DrawLine(eye,x+24,y+11,x+24,y+17);
   }
  }
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.DrawImage(scene,new Rectangle(0,0,840,210),0,0,scene.Width,scene.Height*0.90f,GraphicsUnit.Pixel);
  using(var fade=new LinearGradientBrush(new Rectangle(0,0,545,210),Color.FromArgb(254,255,253,253),Color.FromArgb(0,255,253,253),0.0f)){
   fade.WrapMode=WrapMode.TileFlipX;fade.Blend=new Blend{Positions=new float[]{0,.5f,1},Factors=new float[]{0,.12f,1}};g.FillRectangle(fade,0,0,545,210);
  }
  g.DrawImage(logo,36,26,295,100);
  using(var f=new Font("Georgia",23,FontStyle.Regular,GraphicsUnit.Pixel))using(var b=new SolidBrush(Style.C("243958")))g.DrawString("English Translation",f,b,41,133);
  Style.Label(g,"PLAYSTATION 3     /     BLJM60329",42,164,345,22,12,"485C7B",true);
  Style.Label(g,"Game folder",33,226,220,32,19,"273B5A",true);
  Style.Label(g,"Japan   ·   Folder format",619,229,200,26,13,"626F87",false,true);
  Style.Box(g,new Rectangle(35,269,615,44),16,"FFFFFF","CDD6E5");

  Style.Label(g,"Included in the English patch",33,329,590,35,19,"273B5A",true);
  Style.Box(g,new Rectangle(35,373,769,104),18,"EFF4FF","D2DEEF");
  Style.Label(g,"Story and artwork",52,386,330,28,17,"25385C",true);
  Style.Label(g,"203 scripts and 246 translated images",52,424,340,26,15,"51617F");
  using(var divider=new Pen(Style.C("CEDBF0")))g.DrawLine(divider,412,390,412,458);
  Style.Label(g,"Translated executable",436,386,335,28,17,"25385C",true);
  Style.Label(g,"USRDIR  /  EBOOT.ELF    ·    Unsigned",436,424,340,26,15,"51617F");
  using(var line=new Pen(Style.C("E0E5F0")))g.DrawLine(line,35,495,805,495);
  Style.Label(g,info,34,503,703,31,14,problem?"AF3C56":"425675",true);
  Style.Label(g,percent+"%",747,503,62,31,14,"415780",true,true);
  Style.Box(g,new Rectangle(35,542,769,8),8,"E3E9F2","E3E9F2");
  if(percent>0)Style.Box(g,new Rectangle(35,542,Math.Max(8,769*percent/100),8),8,"718FC0","718FC0");
  Dango(g,373,591,"F5D896");Dango(g,406,585,"F6BDCE");Dango(g,439,591,"BEDAC6");
  Style.Label(g,"FAN TRANSLATION     /     PATCHER  1.0",241,631,367,22,11,"717F97",true,true);
 }
 protected override void Dispose(bool disposing){if(disposing){if(scene!=null)scene.Dispose();if(logo!=null)logo.Dispose();}base.Dispose(disposing);}
}
static class Launcher {
 [STAThread] public static void Main(){
  Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
  Application.Run(new MainWindow());
 }
}
