using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Principal;
using System.Security.AccessControl;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Management;
using System.Text.RegularExpressions;

partial class Manager {
 // No file content is opened. Directory handles are kept without delete sharing
 // while descending, to reduce the chance of a directory being replaced.
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern SafeFileHandle CreateFile(string path,uint access,uint sharing,IntPtr security,uint disposition,uint flags,IntPtr template);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
 static extern uint QueryDosDevice(string device,System.Text.StringBuilder buffer,int length);
 static readonly StringComparison CI=StringComparison.OrdinalIgnoreCase;
 static readonly SecurityIdentifier user=WindowsIdentity.GetCurrent().User;
 static bool Under(string child,string parent){return child.StartsWith(parent.TrimEnd('\\')+"\\",CI);}
 static IOException Denied(){return new IOException("仅接受本机自有的独立工作区。请检查目录归属、共享、链接、权限和路径。");}
 static string CleanPath(string path){
 if(string.IsNullOrEmpty(path)||!Regex.IsMatch(path,@"^[A-Za-z]:\\")||path.IndexOf(':',2)>=0||path.Contains("/")||path.Length>230)throw Denied();
 string p=path.TrimEnd('\\');
 if(p.Length<4||Regex.IsMatch(p,@"(?:^|\\)(?:\.ssh|\.aws|\.gnupg|\.azure|\.kube|\.codex|\.git|\$Recycle\.Bin|System Volume Information)(?:\\|$)",RegexOptions.IgnoreCase)||Regex.IsMatch(p,@"~\d+(?:\.|\\|$)")||p.Substring(3).Split('\\').Any(x=>x.Length==0||x.EndsWith(" ")||x.EndsWith(".")||x.IndexOfAny(Path.GetInvalidFileNameChars())>=0||Regex.IsMatch(x,@"[\p{Cf}\p{Cc}]|^(?:con|nul|aux|prn|com\d|lpt\d)(?:\.|$)",RegexOptions.IgnoreCase)))throw Denied();
 if(!String.Equals(Path.GetFullPath(p),p,CI))throw Denied();
 return p;
 }
 static bool Overlap(string a,string b){return string.Equals(a,b,CI)||Under(a,b)||Under(b,a);}
 static void RejectShared(string path,IEnumerable<string> shared){
 foreach(var s in shared)if(!string.IsNullOrEmpty(s)&&Overlap(path,s))throw Denied();
 }
 static List<string> Shares(){
 var paths=new List<string>();
 using(var q=new ManagementObjectSearcher("SELECT Name,Path,Type FROM Win32_Share"))
 using(var rows=q.Get()){
 foreach(ManagementObject row in rows)using(row){
 string name=Convert.ToString(row["Name"]);string p=Convert.ToString(row["Path"]);
 if((Convert.ToUInt32(row["Type"])&0x7fffffff)!=0)continue;
 if(Regex.IsMatch(name,@"^[A-Za-z]\$$")||name.Equals("ADMIN$",CI))continue;
 if(string.IsNullOrWhiteSpace(p))throw Denied();
 paths.Add(p.TrimEnd('\\'));
 }}
 return paths;
 }
 static void Local(string path){
 string drive=path.Substring(0,2);
 var buffer=new System.Text.StringBuilder(4096);
 if(QueryDosDevice(drive,buffer,4096)==0||!buffer.ToString().StartsWith(@"\Device\HarddiskVolume",CI))throw Denied();
 var d=new DriveInfo(drive+"\\");if(d.DriveType!=DriveType.Fixed||!d.DriveFormat.Equals("NTFS",CI))throw Denied();
 string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
 foreach(var known in new[]{Environment.SpecialFolder.UserProfile,Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Windows,Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.CommonApplicationData,Environment.SpecialFolder.LocalApplicationData,Environment.SpecialFolder.ApplicationData}){
 string s=Environment.GetFolderPath(known);
 if(s.Length==0)continue;
 if(path.Equals(s,CI)||Under(s,path))throw Denied();
 if(known!=Environment.SpecialFolder.UserProfile&&known!=Environment.SpecialFolder.MyDocuments&&known!=Environment.SpecialFolder.DesktopDirectory&&Under(path,s))throw Denied();
 }
 var users=Directory.GetParent(home);
 if(users!=null&&Under(path,users.FullName)&&!Under(path,home))throw Denied();
 if(Overlap(path,Path.Combine(home,".codex")))throw Denied();
 }
 static SafeFileHandle Hold(string p,bool own){
 CleanPath(p);
 var h=CreateFile(p,0,3,IntPtr.Zero,3,0x02200000,IntPtr.Zero);
 try{
 if(h.IsInvalid)throw Denied();
 var a=File.GetAttributes(p);
 if((a&(FileAttributes.Directory|FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.System))!=FileAttributes.Directory)throw Denied();
 if(own&&!user.Equals(Directory.GetAccessControl(p,AccessControlSections.Owner).GetOwner(typeof(SecurityIdentifier))))throw Denied();
 return h;
 }catch{h.Dispose();throw;}
 }
 static bool IsDay(string name){
 DateTime day;return DateTime.TryParseExact(name,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out day);
 }
 static bool Source(string name){return Regex.IsMatch(name,@"\.(cs|cpp|h|go|rs|js|ts|jsx|tsx|py|java|swift|rb|sh|ps1|ipynb|md|sql|vue|sln|c|lsp|dwg|json|yaml|xaml)$",RegexOptions.IgnoreCase);}
 static void Walk(Project p,DirectoryInfo dir,string group,int depth){
 if(depth>60){p.Bad=true;return;}
 try{
 foreach(var f in dir.EnumerateFileSystemInfos()){
 if(!Under(f.FullName,p.Dir))throw Denied();
 if(f.Name.Equals(".git",CI)){p.Git=true;continue;}
 if(Regex.IsMatch(f.Name,@"^(\.ssh|\.aws|\.gnupg|\.azure|\.kube|\.codex)$",RegexOptions.IgnoreCase)){p.Bad=true;continue;}
 if((f.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.System))!=0){p.Bad=true;continue;}
 if(f.LastWriteTimeUtc>DateTime.UtcNow.AddHours(-24))p.Recent=true;
 if(f.Name.EndsWith(".lock",CI)||f.Name.StartsWith("~$"))p.Locked=true;
 if(f is DirectoryInfo){
 var category=group??f.Name.ToLowerInvariant();
 if(depth==0){p.HasWork|=category=="work";p.HasOut|=category=="outputs";}
 using(Hold(f.FullName,true))Walk(p,(DirectoryInfo)f,category,depth+1);
 }else{
 var n=((FileInfo)f).Length;
 if(Source(f.Name))p.Source=true;
 checked{p.Size+=n;p.Files++;if(group=="work"){p.W+=n;p.WFiles++;}if(group=="outputs"){p.O+=n;p.OFiles++;}}
 }
 }
 }catch(Exception){p.Bad=true;}
 }
 static bool Approved(string proposal,bool accepted){return accepted&&!String.IsNullOrEmpty(proposal);}
 static List<Project> Scan(){
 string p=CleanPath(root);Local(p);
 var pins=new Stack<SafeFileHandle>();var items=new List<Project>();int skipped=0;
 try{
 var chain=new Stack<string>();
 for(DirectoryInfo f=new DirectoryInfo(p);f.Parent!=null;f=f.Parent)chain.Push(f.FullName);
 foreach(string path in chain)pins.Push(Hold(path,path.Equals(p,CI)));
 #if SYNTHETIC
 RejectShared(p,new string[0]);
 #else
 RejectShared(p,Shares());
 #endif
 bool outerGit=Directory.Exists(Path.Combine(p,".git"))||File.Exists(Path.Combine(p,".git"));
 foreach(var d in new DirectoryInfo(p).EnumerateDirectories()){
 if(!IsDay(d.Name))continue;
 try{using(Hold(d.FullName,true)){
 bool dayGit=Directory.Exists(Path.Combine(d.FullName,".git"))||File.Exists(Path.Combine(d.FullName,".git"));
 foreach(var sub in d.EnumerateDirectories()){
 if(sub.Name.StartsWith(".")||sub.Name.StartsWith("$")){skipped++;continue;}
 try{
 if(!Under(sub.FullName,p)||!sub.Parent.FullName.Equals(d.FullName,CI))throw Denied();
 using(Hold(sub.FullName,true)){
 var project=new Project{Dir=sub.FullName,Title=sub.Name,Folder=sub.Name,Day=d.Name,Git=outerGit||dayGit,Recent=sub.LastWriteTimeUtc>DateTime.UtcNow.AddHours(-24)};
 Walk(project,sub,null,0);items.Add(project);
 }
 }catch{skipped++;}
 }
 }}catch{skipped++;}
 }
 }finally{foreach(var h in pins)h.Dispose();}
 status="已统计可读文件 · 不含 .git"+(skipped>0||items.Any(i=>i.Bad)?" · 存在跳过项，结果不完整":"");
 return Sorted(items);
 }
 static List<Project> Sorted(List<Project> items){
 long sum=items.Sum(p=>p.Size);foreach(var p in items)p.Ratio=100.0*p.Size/Math.Max(1,sum);
 return items.OrderByDescending(p=>p.Size).ThenByDescending(p=>p.Day).ToList();
 }
 static string Risks(Project p,string part,int? sessions=null){
 if(part!=""&&part!="work"&&part!="outputs")throw Denied();
 var notes=new List<string>();
 notes.Add("操作已禁用。请先核对会话和独立备份。");
 notes.Add(sessions.HasValue&&sessions.Value>1?"多会话共享，禁止操作":"会话关联未知，可能被多处共用");
 notes.Add(p.Locked||p.Recent?"有锁文件或近 24 小时变动，可能正在使用":"未核实活动状态，不能推断空闲");
 notes.Add(p.Git?"发现 Git。未提交、未跟踪及未推送状态均未核实":"未检出 Git 标记，版本控制状态仍未知");
 if(p.Source)notes.Add("发现可能的源码或原始资料");
 if(p.HasOut)notes.Add("含 outputs 成果目录");
 if(p.Bad)notes.Add("读取不完整，存在链接、权限或路径限制");
 return (part==""?p.Dir:Path.Combine(p.Dir,part))+"\n可见文件大小  "+Project.F(part=="work"?p.W:part=="outputs"?p.O:p.Size)+"\n\n"+String.Join("\n",notes);
 }
}
