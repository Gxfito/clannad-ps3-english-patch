using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Linq;
using System.Security.Cryptography;

class Tests {
 static string root,usr,source,reference;
 static string PathFor(string name){return Path.Combine(usr,name);}
 static void Check(bool value,string msg){if(!value)throw new Exception(msg);}
 static string Digest(string p){
  using(var s=File.OpenRead(p))using(var sha=new SHA256CryptoServiceProvider())return BitConverter.ToString(sha.ComputeHash(s)).Replace("-","").ToLowerInvariant();
 }
 static void Verify(Mode choice) {
  foreach(var f in Patch.Files){
   bool en=choice==Mode.English;
   string target=en&&f.Name=="EBOOT.BIN"?"EBOOT.ELF":f.Name;
   Check(!File.Exists(PathFor(en?"EBOOT.BIN":"EBOOT.ELF")),"Unexpected duplicate");
   Check(Digest(PathFor(target))==f.Hash(en),"Bad output "+f.Name);
  }
  Check(File.ReadAllText(PathFor("data/untouched.txt"))=="Leave me alone.","Unrelated file changed");
  Console.WriteLine("PASS SHA-256 on disk: "+choice);
 }
 static string Run(Mode mode){
  int last=0;
  var engine=new Patch((n,s)=>{Check(n>=last,"progress");last=n;},CancellationToken.None);
  string result=engine.Run(root,mode);
  Check(last==100,"no complete");
  Console.WriteLine(result);
  return result;
 }
 static void Draw(Form win, Bitmap bmp) {
   win.DrawToBitmap(bmp,new Rectangle(0,0,win.Width,win.Height));
   using(var g=Graphics.FromImage(bmp)){
    int x=(win.Width-win.ClientSize.Width)/2,y=win.Height-win.ClientSize.Height-x;
    foreach(Control ctrl in win.Controls)using(var part=new Bitmap(ctrl.Width,ctrl.Height)){
      ctrl.DrawToBitmap(part,new Rectangle(0,0,ctrl.Width,ctrl.Height));
      g.DrawImageUnscaled(part,x+ctrl.Left,y+ctrl.Top);
    }
   }
 }
 static void Render(){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  using(var win=new MainWindow()){
   win.Icon=Icon.ExtractAssociatedIcon(typeof(Patch).Assembly.Location);
   win.CreateControl();
   foreach(Control c in win.Controls){var handle=c.Handle;}
   using(var bmp=new Bitmap(win.Width,win.Height)){
    Draw(win,bmp);
    bmp.Save("build/Preview.png");
    var txt=win.Controls.OfType<TextBox>().First();
    txt.Text=source;
    Draw(win,bmp);
    bmp.Save("build/Ready.png");
   }
  }
  Console.WriteLine("Rendered UI");
 }
 [STAThread] static int Main(string[] args){
  try{
   source=Path.GetFullPath(args[0]);reference=Path.GetFullPath(args[1]);
   if(args.Length==2||args[2]=="preview"){Render();if(args.Length>2)return 0;}
   root=Path.Combine(Path.GetFullPath("build"),"Fixture-"+Guid.NewGuid().ToString("N").Substring(0,10));
   usr=Path.Combine(root,@"PS3_GAME\USRDIR");Directory.CreateDirectory(PathFor("data"));
   Console.WriteLine("Fixture "+root);
   File.WriteAllText(PathFor("data/untouched.txt"),"Leave me alone.");
   File.Copy(Path.Combine(source,"..","PARAM.SFO"),PathFor(@"..\PARAM.SFO"));
   foreach(var f in Patch.Files){
    Check(Digest(Path.Combine(reference,f.Name))==f.EN,"reference");
    File.Copy(Path.Combine(source,f.Name),PathFor(f.Name));
   }
   Check(Patch.Find(root)==usr&&Patch.Find(Path.Combine(root,"PS3_GAME"))==usr&&Patch.Find(usr)==usr,"paths");
   var first=PathFor(Patch.Files[0].Name);
   using(var fs=File.Open(first,FileMode.Open,FileAccess.Write))fs.WriteByte(0);
   bool failed=false;
   try{Run(Mode.English);}catch(InvalidDataException){failed=true;}
   Check(failed,"bad checksum accepted");
   File.Copy(Path.Combine(source,Patch.Files[0].Name),first,true);
   Console.WriteLine("PASS rejected corrupt file");
   var cancel=new CancellationTokenSource();
   try{new Patch((n,s)=>{if(s.StartsWith("Translating"))cancel.Cancel();},cancel.Token).Run(root,Mode.English);throw new Exception("cancel ignored");}catch(OperationCanceledException){}
   Console.WriteLine("PASS cancellation");
   Run(Mode.English);Verify(Mode.English);
   foreach(var f in Patch.Files)Check(Digest(Path.Combine(Patch.Backup(usr),Path.GetFileName(f.Name)))==f.JP,"bad backup");
   Console.WriteLine("PASS backups");
   Check(Run(Mode.English).Contains("already"),"repeat");
   File.Move(PathFor("EBOOT.ELF"),PathFor("EBOOT.BIN"));
   Run(Mode.English);Verify(Mode.English);
   File.WriteAllText(PathFor("EBOOT.BIN"),"do not overwrite");
   try{Run(Mode.Original);throw new Exception("conflict not caught");}catch(InvalidDataException){}
   Check(File.ReadAllText(PathFor("EBOOT.BIN"))=="do not overwrite","conflict");
   File.Delete(PathFor("EBOOT.BIN"));
   Console.WriteLine("PASS conflict");
   Run(Mode.Original);Verify(Mode.Original);
   Console.WriteLine("ALL TESTS PASSED");
   return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
}
