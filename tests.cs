#if SYNTHETIC
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Collections;
using System.ComponentModel;

class Suite {
 [STAThread] static int Main(){
 try{Manager.Synthetic();return 0;}
 catch(Exception e){Console.Error.WriteLine(e.GetType().Name+" "+e.Message);return 1;}
 }
}
partial class Manager {
 static void Assert(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);Console.WriteLine("PASS "+label);}
 static void Reject(Action a,string label){bool rejected=false;try{a();}catch(IOException){rejected=true;}Assert(rejected,label);}
 static void Capture(string name){
 win.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));win.UpdateLayout();
 var panel=(FrameworkElement)win.Content;
 int w=(int)panel.ActualWidth,h=(int)panel.ActualHeight;
 var result=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
 var background=new DrawingVisual();
 using(var g=background.RenderOpen()){
 var baseColor=currentDark==true?Color.FromRgb(26,41,68):Color.FromRgb(214,231,247);
 g.DrawRectangle(new SolidColorBrush(baseColor),null,new Rect(0,0,w,h));}
 result.Render(background);result.Render(panel);
 var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(result));
 using(var f=new FileStream(name,FileMode.CreateNew))enc.Save(f);
 }
 internal static void Synthetic(){
 string dir=Directory.GetCurrentDirectory();
 if(!Path.GetFileName(dir).StartsWith("zj-fixture-")||!File.Exists(Path.Combine(dir,"synthetic.flag")))throw Denied();
 root=Path.Combine(dir,"示例 work space");
 Reject(()=>Local(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),"profile root");
 Reject(()=>CleanPath(Path.GetPathRoot(root)),"volume root");
 Reject(()=>CleanPath(@"\\example.invalid\data"),"UNC");
 Reject(()=>CleanPath(root+@"\..\sibling"),"traversal");
 Reject(()=>CleanPath(root+@"\.ssh"),"sensitive directory");
 Reject(()=>CleanPath(root+@"\ends."),"ambiguous component");
 Reject(()=>RejectShared(root,new[]{root+@"\nested"}),"local share");
 Assert(!Approved(root,false)&&!Approved(null,true),"cancel and no consent");
 var projects=Scan();
 var baseItem=projects.Single(p=>p.Title=="alpha");
 Assert(baseItem.Size==18&&baseItem.W==11&&baseItem.O==7&&baseItem.Files==2,"metadata sizes");
 Assert(baseItem.Source&&baseItem.HasOut&&Risks(baseItem,"work").Contains("源码"),"source and output caution");
 Assert(Risks(baseItem,"",2).Contains("多会话")&&Risks(baseItem,"").Contains("关联未知"),"shared sessions and unknown sessions");
 Assert(projects.All(p=>Risks(p,"").Contains("操作已禁用")),"no project eligible for cleanup");
 Assert(projects.Single(p=>p.Title=="active").Locked,"active marker");
 Assert(projects.Single(p=>p.Title=="dirty").Git&&projects.Single(p=>p.Title=="unknown").Git,"dirty and unknown git blocked");
 Assert(projects.Single(p=>p.Title=="denied").Bad,"access denied");
 Assert(projects.Single(p=>p.Title=="linked").Bad&&projects.All(p=>p.Title!="escape"),"junction skipped");
 Reject(()=>Risks(baseItem,@"..\outside"),"invalid target");
 root=Path.Combine(dir,"redirect");Reject(()=>Scan(),"linked root");
 root=Path.Combine(dir,"another");Assert(Scan().Count==1,"switch root");
 root=null;demo=true;var a=new Application();mode="Auto";Apply();
 using(var s=typeof(Manager).Assembly.GetManifestResourceStream("view.xaml"))win=(Window)System.Windows.Markup.XamlReader.Load(s);
 using(var s=typeof(Manager).Assembly.GetManifestResourceStream("mark.png"))El<Image>("BrandMark").Source=BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
 win.ShowInTaskbar=false;win.Opacity=0;win.Width=1150;win.Height=863;
 grid=El<DataGrid>("List");search=El<TextBox>("Search");hide=El<CheckBox>("Hide");
 InitMaterial(true);InitTheme();grid.SelectionChanged+=delegate{Select();};grid.SizeChanged+=delegate{Resize();};
 win.Show();Resize();
 demo=false;status="";Display();
 win.Dispatcher.BeginInvoke(new Action(()=>{if(modal!=null)modal.DialogResult=false;}));
 ChooseRoot();Assert(root==null&&data.Count==0&&!El<Button>("Refresh").IsEnabled,"initial picker cancelled without scan");
 StartDemo();
 Assert(root==null&&grid.Items.Count==8&&!El<Button>("Root").IsEnabled,"memory demo only");
 foreach(var key in new[]{"Light","Dark","Auto"}){
 El<RadioButton>(key).IsChecked=true;
 Assert(mode==key&&currentDark==(key=="Auto"?SystemDark():key=="Dark"),key);
 if(key!="Auto")Capture(key+".png");
 }
 foreach(var k in new[]{"Mica","Solid","Acrylic"}){
 El<RadioButton>(k).IsChecked=true;
 Assert(material==k&&(actual==(k=="Mica"?2:k=="Acrylic"?3:1)||(actual==1&&reason.Length>0)),k+" DWM="+actual);
 }
 simulateOff=true;SyncAppearance();Assert(actual==1,"solid fallback");simulateOff=false;SyncAppearance();
 search.Text="纸飞机";Filter();Assert(grid.Items.Count==1,"search");
 search.Text="absent";Filter();Assert(grid.Items.Count==0&&!El<Button>("Remove").IsEnabled,"empty disabled");
 search.Clear();hide.IsChecked=true;Filter();Assert(grid.Items.Count==7,"hide empty");
 foreach(var c in grid.Columns){
 grid.Items.SortDescriptions.Clear();grid.Items.SortDescriptions.Add(new SortDescription(c.SortMemberPath,ListSortDirection.Ascending));
 var col=grid.Items.Cast<Project>().Select(p=>typeof(Project).GetProperty(c.SortMemberPath).GetValue(p,null)).ToList();
 var cmp=new Comparer(System.Globalization.CultureInfo.GetCultureInfo("zh-CN"));
 Assert(!col.Zip(col.Skip(1),(x,y)=>cmp.Compare(x,y)).Any(v=>v>0),"sort "+c.SortMemberPath);
 }
 win.Dispatcher.BeginInvoke(new Action(()=>{if(modal!=null)modal.DialogResult=false;}));
 Assert(!Dialog("模拟授权","仅用于合成测试",true),"cancel dialog");
 win.Close();
 }
}
#endif
