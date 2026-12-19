using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Linq;
using System.Diagnostics;
using System.IO.Compression;
using System.Globalization;
using System.Text;

public sealed class BackupRequired:IOException {
 public BackupRequired(string file):base("Original "+file+" was not found. Select a clean Japanese game folder to recover missing originals."){}
}
public enum Mode { English, Original }

public sealed class Entry {
 public readonly string Name, JP, EN;
 public readonly long Offset, JLen, ELen;
 public Entry(string name,long offset,long jl,long el,string jp,string en) {
  Name=name.Replace('/','\\'); Offset=offset; JLen=jl; ELen=el; JP=jp; EN=en;
 }
 public string Hash(bool en){return en?EN:JP;}
 public long Size(bool en){return en?ELen:JLen;}
}

public partial class Patch {
 public const string Id="BLJM60329";
 const int Block=1024*1024;
 readonly Action<int,string> status;
 readonly CancellationToken token;
 public string JapaneseSource;
 const string EngineHash="cd377ff5a16b4e821e16710b325ce4b62e0a831fc57789ed237c87a19bd82067";
 readonly byte[] a=new byte[Block];
 int progress;
 void Show(int value,string text){progress=Math.Max(value,progress);status(progress,text);}
 public Patch(Action<int,string> report,CancellationToken cancel){status=report;token=cancel;}
 static void Check(bool ok,string why){if(!ok) throw new InvalidDataException(why);}
 static string Join(string a,string b){return Path.Combine(a,b);}
 static void Safe(string p) {
  if(File.Exists(p)||Directory.Exists(p))
   Check((File.GetAttributes(p)&FileAttributes.ReparsePoint)==0,"Please choose a real folder without linked items.\n"+p);
 }
 public static string Find(string input) {
  Check(!String.IsNullOrWhiteSpace(input),"Select the folder for CLANNAD (Japan) first.");
  string root=Path.GetFullPath(input.Trim().Trim('"'));
  if(File.Exists(root))root=Path.GetDirectoryName(root);
  if(Path.GetFileName(root.TrimEnd('\\')).Equals("data",StringComparison.OrdinalIgnoreCase)) root=Directory.GetParent(root).FullName;
  foreach(var candidate in new[]{Join(root,@"PS3_GAME\USRDIR"),Join(root,"USRDIR"),root}) {
   string u=new DirectoryInfo(candidate).FullName.TrimEnd('\\');
   if((!File.Exists(Join(u,"EBOOT.BIN"))&&!File.Exists(Join(u,"EBOOT.ELF")))||!Directory.Exists(Join(u,"data")))continue;
   Check(!(File.Exists(Join(u,"EBOOT.BIN"))&&File.Exists(Join(u,"EBOOT.ELF"))),"Both EBOOT.BIN and EBOOT.ELF exist. Move the extra file to a safe place before continuing.");
   Safe(u); Safe(Join(u,"data"));
   var parent=Directory.GetParent(u);
   if(parent!=null) {
    Safe(parent.FullName);
    var sfo=Join(parent.FullName,"PARAM.SFO");
    if(File.Exists(sfo)){
     Check(new FileInfo(sfo).Length<1048576 && Encoding.ASCII.GetString(File.ReadAllBytes(sfo)).Contains("\0"+Id+"\0"),"This edition is not CLANNAD Japan ("+Id+").");
    }
   }
   foreach(var f in Files) {
    string p=Existing(u,f);
    Check(File.Exists(p),"Missing "+f.Name+". Select the complete game folder.");
    Safe(p);
    long l=new FileInfo(p).Length;
    Check(l==f.JLen||l==f.ELen,"Unsupported file size for "+f.Name+". Use the Japanese BLJM60329 release or the matching English mod.");
   }
   return u;
  }
  throw new IOException("Game not found. Choose the game folder, PS3_GAME or USRDIR.");
 }
 public static string Backup(string u){
  var p=Directory.GetParent(u);
  string root=p!=null&&p.Name.Equals("PS3_GAME",StringComparison.OrdinalIgnoreCase)&&p.Parent!=null?p.Parent.FullName:u;
  if(root==Path.GetPathRoot(root))return Join(root,"CLANNAD-BLJM60329-JP");
  return root.TrimEnd('\\')+".BLJM60329-JP";
 }
 public static string Describe(string u){
  int count=0;
  foreach(var f in Files.Take(3))if(new FileInfo(Join(u,f.Name)).Length==f.ELen)count++;
  bool elf=File.Exists(Join(u,"EBOOT.ELF"));
  if(count==3)return elf?"English edition":"English data";
  return count==0&&!elf?"Japanese edition":"Mixed installation";
 }
 static string Existing(string u,Entry f){
  if(f.Name=="EBOOT.BIN"&&File.Exists(Join(u,"EBOOT.ELF")))return Join(u,"EBOOT.ELF");
  return Join(u,f.Name);
 }
 public static string Digest(string file) {
  using(var s=File.OpenRead(file))using(var sha=new SHA256CryptoServiceProvider())
   return BitConverter.ToString(sha.ComputeHash(s)).Replace("-","").ToLowerInvariant();
 }
 string Transfer(string file,string dest,int from,int to,string activity) {
  Safe(file);
  using(var src=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read,Block,FileOptions.SequentialScan))
  using(var dst=dest==null?null:new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None,Block,FileOptions.SequentialScan))
  using(var sha=new SHA256CryptoServiceProvider()) {
   int n;
   while((n=src.Read(a,0,Block))>0){
    token.ThrowIfCancellationRequested();
    sha.TransformBlock(a,0,n,null,0); if(dst!=null)dst.Write(a,0,n);
    Show(from+(int)(src.Position*(to-from)/src.Length),activity);
   }
   sha.TransformFinalBlock(a,0,0);
   if(dst!=null)dst.Flush(true);
   return BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
  }
 }
 void Translate(string work){
  string dir=Join(Path.GetTempPath(),"Clannad-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  string engine=Join(dir,"CLANNAD_1_1.exe");
  try{
   using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("translation"))
   using(var src=new DeflateStream(raw,CompressionMode.Decompress))
   using(var dst=new FileStream(engine,FileMode.CreateNew,FileAccess.Write,FileShare.None)) src.CopyTo(dst);
   Check(Digest(engine)==EngineHash,"Translation engine failed verification.");
   Show(31,"Translating the game on a temporary copy");
   token.ThrowIfCancellationRequested();
   var psi=new ProcessStartInfo(engine,"--cli \""+work+"\""){
    WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
   using(var child=Process.Start(psi)){
    var errors=child.StandardError.ReadToEndAsync();
    string line; string label="Translating the game";
    while((line=child.StandardOutput.ReadLine())!=null) {
     foreach(var f in Files)if(line.Contains(Path.GetFileName(f.Name)))label="Translating "+Path.GetFileName(f.Name);
     int v;
     if(line.TrimEnd().EndsWith("%")&&int.TryParse(line.Trim().TrimEnd('%'),out v))
      Show(31+Math.Min(100,Math.Max(0,v))*48/100,token.IsCancellationRequested?"Cancelling after the translation engine exits":label);
    }
    child.WaitForExit();errors.Wait();
    token.ThrowIfCancellationRequested();
    Check(child.ExitCode==0,"The translation engine stopped. Check disk space and folder permissions. No game files were replaced.");
   }
  }finally{try{File.Delete(engine);Directory.Delete(dir);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
 sealed class Item {
  public Entry F;
  public string Live,Destination,Next,Previous,Expected,Current,Original;
  public DateTime Stamp;
  public bool Backup;
 }
 string Original(Item c,string backup){
  if(c.Current==c.F.JP)return c.Live;
  var paths=new List<string>{Join(backup,Path.GetFileName(c.F.Name)),Join(Path.GetDirectoryName(c.Live),Path.GetFileName(c.F.Name)+".orig")};
  if(!String.IsNullOrEmpty(JapaneseSource))paths.Add(Join(Find(JapaneseSource),c.F.Name));
  foreach(string path in paths){
   if(File.Exists(path)&&new FileInfo(path).Length==c.F.JLen){
    Safe(path);if(Digest(path)==c.F.JP)return path;
   }
  }
  throw new BackupRequired(Path.GetFileName(c.Live));
 }
 public string Run(string input,Mode mode) {
  string u=Find(input);
  using(var gate=new Mutex(false,@"Local\CLANNAD_BLJM60329_English")) {
   bool locked;
   try{locked=gate.WaitOne(0);}catch(AbandonedMutexException){locked=true;}
   Check(locked,"Another patch is in progress.");
   try{return ProcessFiles(u,mode);}finally{gate.ReleaseMutex();}
  }
 }

 string ProcessFiles(string u,Mode mode) {
  string backup=Backup(u);Safe(backup);
  string stage=Join(u,".clannad-"+Guid.NewGuid().ToString("N").Substring(0,12));
  string work=Join(stage,"USRDIR");
  var jobs=new List<Item>();var all=new List<Item>();

  bool generate=false;
  int[] edges={0,1,3,17,18};
  for(int i=0;i<Files.Length;i++) {
   var f=Files[i];string name=Path.GetFileName(f.Name),live=Existing(u,f);
   string save=Join(backup,name);
   var c=new Item{F=f,Live=live,Stamp=File.GetLastWriteTimeUtc(live)};
   c.Current=Transfer(live,null,edges[i],edges[i+1],"Checking "+name);
   bool boot=f.Name=="EBOOT.BIN";
   Check(c.Current==f.JP||c.Current==f.EN,"Unrecognized "+name+". No files were changed.");
   bool english=mode==Mode.English;
   c.Expected=f.Hash(english);
   c.Destination=english&&boot?Join(u,"EBOOT.ELF"):Join(u,f.Name);
   all.Add(c);if(c.Current==c.Expected&&c.Live==c.Destination)continue;
   c.Next=Join(stage,name+".next");
   c.Backup=c.Current==f.JP&&!File.Exists(save);
   if(c.Current==f.JP&&!c.Backup){
    Safe(save); Check(Digest(save)==f.JP,"A different backup exists for "+name+". Preserve it and move it aside before continuing.");
   }
   c.Previous=c.Backup?save:Join(stage,name+".old");
   if(c.Expected==f.EN&&c.Current!=f.EN)generate=true;
   jobs.Add(c);
  }
  if(jobs.Count==0){Show(100,"Already verified");return "This version is already installed. All four files match.";}
  foreach(var c in all)if(generate||c.Expected==c.F.JP&&jobs.Contains(c))c.Original=Original(c,backup);
  long space=generate?4150000000L:jobs.Sum(c=>Math.Max(c.F.JLen,c.F.ELen))+110000000L;
  string volume=Path.GetPathRoot(u);
  if(volume.Length==3)Check(new DriveInfo(volume).AvailableFreeSpace>space,"Please free at least "+(space/1073741824.0+.1).ToString("0.0")+" GiB on the game drive.");
  var done=new List<Item>();bool preserve=false;
  try{
   Directory.CreateDirectory(Join(work,"data"));
   if(generate){
    int i=0;
    foreach(var c in all){
     int[] copy={18,19,21,29,30};
     Check(Transfer(c.Original,Join(work,c.F.Name),copy[i],copy[i+1],"Preparing "+Path.GetFileName(c.Live))==c.F.JP,"Original file changed during the copy.");i++;
    }
    Translate(work);
   }
   int ix=0;
   foreach(var c in jobs){
    var f=c.F;
    if(c.Expected==f.EN&&generate)File.Move(Join(work,f.Name),c.Next);
    else{
     string input=c.Expected==f.JP?c.Original:c.Live;
     Check(Transfer(input,c.Next,progress,progress,"Preparing "+Path.GetFileName(c.Live))==c.Expected,"Source file changed during the copy.");
    }
    int start=generate?79:19;
    int lo=start+ix*(97-start)/jobs.Count,hi=start+(ix+1)*(97-start)/jobs.Count;
    Check(Transfer(c.Next,null,lo,hi,"Verifying "+Path.GetFileName(c.Live))==c.Expected,"Unexpected output for "+f.Name+". Nothing was installed.");
    ix++;
   }
   foreach(var c in all){
    Check(File.GetLastWriteTimeUtc(c.Live)==c.Stamp,"Game files changed during translation. Close the game and try again.");
   }
   token.ThrowIfCancellationRequested();
   Show(98,"Installing verified files");
   if(jobs.Any(c=>c.Backup))Directory.CreateDirectory(backup);
   foreach(var c in jobs){
    File.Move(c.Live,c.Previous);
    done.Add(c);File.Move(c.Next,c.Destination);
   }
  }catch(Exception ex){
   done.Reverse();
   foreach(var c in done)try{
    if(!File.Exists(c.Next)&&File.Exists(c.Destination))File.Move(c.Destination,c.Next);
    File.Move(c.Previous,c.Live);
   }catch{preserve=true;}
   if(preserve)throw new IOException("Recovery required. Keep both folders and check the files before playing.\n"+stage+"\n"+backup+"\n"+ex.Message);
   throw;
  }finally{
   if(!preserve&&Directory.Exists(stage))try{
    if(Directory.GetParent(stage).FullName==u&&Path.GetFileName(stage).StartsWith(".clannad-"))Directory.Delete(stage,true);
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  Show(100,"Complete");
  if(mode==Mode.Original)return "Original Japanese files restored and verified.";
  return "English patch installed and verified. The translated executable is unsigned.\n\n"+Join(u,"EBOOT.ELF");
 }
}
