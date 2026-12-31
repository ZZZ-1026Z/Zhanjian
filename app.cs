using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Win32;
[assembly:System.Reflection.AssemblyVersion("0.1.0.0")]
[assembly:System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
[assembly:System.Reflection.AssemblyTitle("栈间")]
[assembly:System.Reflection.AssemblyProduct("Zhanjian")]
[assembly:System.Reflection.AssemblyDescription("栈间 · Zhanjian")]
class Project {
 public string Dir;
 public int WFiles,OFiles;
 public bool Git,Recent,Source,Locked,HasWork,HasOut;
 public string Sub{get{return Bad?"不完整 · 已跳过":Git?"Git · 状态未知":Recent?"近期有变动":HasOut?"含成果目录":"会话关联未知";}}
 public string Title{get;set;} public string Day{get;set;} public string Folder{get;set;}
 public long Size{get;set;} public long W{get;set;} public long O{get;set;} public int Files{get;set;}
 public string Percent{get{return Bad||Ratio<=0?"":Ratio<0.1?"<0.1%":Ratio.ToString("0.#")+"%";}} public bool Bad; public double Ratio{get;set;}
 public static string F(long n){double v=n;int i=0;while(v>=1024&&i<4){i++;v/=1024;}return v.ToString("0.##")+" "+new[]{"B","KB","MB","GB","TB"}[i];}
 public string Display{get{return Bad?"部分统计":F(Size);}} public string WText{get{return F(W);}} public string OText{get{return F(O);}}
}
partial class Manager{
 static string root;static bool demo;
 static Window win;static DataGrid grid;static TextBox search;static CheckBox hide;static bool busy;
 static List<Project> data=new List<Project>();static string status;
 static T El<T>(string n) where T:class{return win.FindName(n) as T;}
 static void Label(string k,string s){El<TextBlock>(k).Text=s;}
 static Project P{get{return grid.SelectedItem as Project;}}
 static void Click(string n,Action a){El<Button>(n).Click+=delegate{try{a();}catch(Exception e){Dialog("未能完成操作",e.Message,false);}};}
 static void Select(){
 var p=P;bool ok=p!=null&&!busy;
 foreach(string k in new[]{"Open","Work","Out","Remove","Clear"})El<Button>(k).IsEnabled=ok;
 El<Button>("Refresh").IsEnabled=!busy&&(root!=null||demo);
 El<Button>("Root").IsEnabled=!busy&&!demo;
 Label("PathLabel",p==null?"请选择一个项目":p.Dir);
 Label("Info",p==null?"选择日期目录的上级文件夹，确认后才会统计。":"工作文件  "+p.WText+"     成果  "+p.OText+"     其他  "+Project.F(p.Size-p.O-p.W)+"     ·     "+(p.Bad?"统计不完整":"共 "+p.Files.ToString("N0")+" 个文件"));
 if(!ok)return;
 El<Button>("Work").IsEnabled=p.HasWork;
 El<Button>("Out").IsEnabled=p.HasOut;
 El<Button>("Remove").IsEnabled=true;
 El<Button>("Clear").IsEnabled=p.HasWork;
 El<Button>("Open").IsEnabled=!demo;
 }
 static void Filter(){
 string q=search.Text.Trim();var old=P;
 var rows=data.Where(p=>(hide.IsChecked!=true||p.Files>0||p.Bad)&&(p.Title+" "+p.Dir).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).ToList();
 grid.ItemsSource=rows;System.Windows.Data.CollectionViewSource.GetDefaultView(rows).Culture=System.Globalization.CultureInfo.GetCultureInfo("zh-CN");foreach(var c in grid.Columns)c.SortDirection=null;
 grid.Columns[2].SortDirection=ListSortDirection.Descending;
 grid.SelectedItem=rows.FirstOrDefault(p=>old!=null&&p.Dir==old.Dir)??rows.FirstOrDefault();
 Label("Matches",rows.Count+" / "+data.Count);
 Label("Status",status);El<StackPanel>("Empty").Visibility=rows.Count==0?Visibility.Visible:Visibility.Collapsed;
 Label("EmptyTitle",busy?"正在扫描工作区":!demo&&root==null?"请先选择工作区":data.Count==0?"未找到符合条件的项目":"没有匹配的项目");
 Label("EmptyHelp",busy?"请稍候":!demo&&root==null?"点击右上角「选择目录」，或重新打开程序进入演示":data.Count==0?"请检查目录或按 F5 重新扫描":"按 Esc 清空搜索，或取消隐藏空项目");Select();
 }
 static void Display(){
 Label("Count",data.Count.ToString());Label("Total",Project.F(data.Sum(p=>p.Size)));Label("Working",Project.F(data.Sum(p=>p.W)));Label("Finals",Project.F(data.Sum(p=>p.O)));
 Label("Free",Project.F(data.Sum(p=>p.Size-p.W-p.O)));
 busy=false;Filter();
 }
 static async void Refresh(){
 if(busy||(!demo&&root==null))return;busy=true;Select();status="正在扫描工作区…";Label("Status",status);
 try{data=await Task.Run(()=>demo?Examples():Scan());}catch(Exception e){data.Clear();status="扫描失败  "+e.Message;}
 Display();
 }
 static void Resize(){
 bool narrow=win.ActualWidth<990,small=win.ActualHeight<665;
 El<Border>("Canvas").Padding=narrow||small?new Thickness(11,9,11,7):new Thickness(22,16,22,12);
 foreach(string n in new[]{"Count","Total","Working","Finals","Free"})El<TextBlock>(n).FontSize=narrow?17:23;
 El<Border>("FindBox").Width=narrow?240:315;
 grid.RowHeight=small?46:54;
 double[] widths=narrow?new double[]{0,103,127,99,99,82}:new double[]{0,119,146,118,118,94};
 for(int i=1;i<6;i++)grid.Columns[i].Width=widths[i];
 grid.Columns[0].Width=new DataGridLength(Math.Max(155,grid.ActualWidth-widths.Sum()-15));
 El<TextBlock>("Info").Visibility=win.ActualWidth<860?Visibility.Collapsed:Visibility.Visible;
 foreach(string k in new[]{"Open","Work","Out","Remove","Clear","Root","Bin","Refresh"})El<Button>(k).Padding=new Thickness(narrow?8:13,0,narrow?8:13,0);
 }
 static string mode="Auto";static bool? currentDark;static Window modal;
 static System.Windows.Threading.DispatcherTimer watch;
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int size);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int a,out int v,int size);
 static int Caption(Window w){
 if(w==null)return -1;
 var h=new System.Windows.Interop.WindowInteropHelper(w).Handle;if(h==IntPtr.Zero)return -1;
 int value=currentDark==true?1:0;
 try{return DwmSetWindowAttribute(h,20,ref value,4);}catch{return -1;}
 }
 static bool SystemDark(){

 try{return Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;}catch{return false;}
 }
 static string ReadMode(){
 var s=Preference("theme");return s=="Light"||s=="Dark"?s:"Auto";
 }
 static void Apply(){
 bool dark=mode=="Dark"||(mode=="Auto"&&SystemDark());
 if(currentDark==dark)return;
 var dictionaries=Application.Current.Resources.MergedDictionaries;
 using(var stream=typeof(Manager).Assembly.GetManifestResourceStream(dark?"dark.xaml":"light.xaml")){
 var palette=(ResourceDictionary)XamlReader.Load(stream);
 if(dictionaries.Count==0)dictionaries.Add(palette);else dictionaries[0]=palette;}
 Application.Current.Resources[SystemColors.InactiveSelectionHighlightTextBrushKey]=Application.Current.Resources["SelectedInk"];
 Application.Current.Resources[SystemColors.HighlightTextBrushKey]=Application.Current.Resources["SelectedInk"];
 currentDark=dark;Caption(win);Caption(modal);Backdrop(true);
 }
 static void Choose(object sender,RoutedEventArgs e){
 mode=((RadioButton)sender).Name;Apply();
 if(demo)return;
 try{SavePreference("theme",mode);}
 catch(Exception err){Dialog("未能保存外观设置","本次设置已生效。\n"+err.Message,false);}
 }
 static IntPtr Notice(IntPtr hwnd,int message,IntPtr wp,IntPtr lp,ref bool handled){
 if(message==0x1A||message==0x31A||message==0x31E||message==0x218)win.Dispatcher.BeginInvoke(new Action(SyncAppearance));
 return IntPtr.Zero;
 }
 static void InitTheme(){
 El<RadioButton>(mode).IsChecked=true;
 foreach(string key in new[]{"Auto","Light","Dark"})El<RadioButton>(key).Checked+=Choose;
 win.SourceInitialized+=delegate{Caption(win);Backdrop(true);((System.Windows.Interop.HwndSource)PresentationSource.FromVisual(win)).AddHook(Notice);};
 win.Activated+=delegate{SyncAppearance();};
 watch=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
 watch.Tick+=delegate{SyncAppearance();};watch.Start();
 win.Closed+=delegate{watch.Stop();};
 }
 static bool Dialog(string title,string msg,bool confirm){
 var d=new Window{Owner=win,Title=title,Width=480,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,FontFamily=win.FontFamily,FontSize=14};
 modal=d;d.SourceInitialized+=delegate{Caption(d);};
 d.SetResourceReference(Window.BackgroundProperty,"Surface");d.SetResourceReference(Window.ForegroundProperty,"Ink");
 var panel=new StackPanel{Margin=new Thickness(22)};
 var heading=new TextBlock{Text=title,FontWeight=FontWeights.Bold,FontSize=19,Margin=new Thickness(0,0,0,13)};
 heading.SetResourceReference(TextBlock.ForegroundProperty,"Ink");panel.Children.Add(heading);
 var message=new TextBlock{Text=msg,TextWrapping=TextWrapping.Wrap,LineHeight=23};
 var scroller=new ScrollViewer{Content=message,MaxHeight=Math.Max(100,SystemParameters.WorkArea.Height-220),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Style=null};scroller.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=win.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)];panel.Children.Add(scroller);
 var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)};
 var cancel=new Button{Content=confirm?"取消":"知道了",IsCancel=true,IsDefault=true,Tag="\uE711",Style=(Style)win.Resources[typeof(Button)]};
 cancel.Click+=delegate{d.DialogResult=false;};row.Children.Add(cancel);
 if(confirm){
 var yes=new Button{Content="确认只读扫描",Tag="\uE73E",Margin=new Thickness(10,0,0,0),Style=(Style)win.Resources[typeof(Button)]};
 yes.SetResourceReference(Button.BackgroundProperty,"Chip");yes.SetResourceReference(Button.ForegroundProperty,"Blue");yes.SetResourceReference(Button.BorderBrushProperty,"ChipBorder");
 yes.Click+=delegate{d.DialogResult=true;};row.Children.Add(yes);}
 panel.Children.Add(row);var outer=new Border{Child=panel};outer.SetResourceReference(Border.BackgroundProperty,"Surface");d.Content=outer;
 d.Loaded+=delegate{cancel.Focus();};

 try{return d.ShowDialog()==true;}finally{modal=null;}
 }
 [STAThread]static void Main(string[] args){
 demo=args.Length==1&&args[0]=="--demo";
 try{
 var app=new Application();

 mode=demo?"Auto":ReadMode();Apply();
 using(var stream=typeof(Manager).Assembly.GetManifestResourceStream("view.xaml"))win=(Window)XamlReader.Load(stream);
 using(var icon=typeof(Manager).Assembly.GetManifestResourceStream("mark.png")){
 var image=BitmapFrame.Create(icon,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
 image.Freeze();El<Image>("BrandMark").Source=image;
 }
 win.MinHeight=Math.Min(win.MinHeight,SystemParameters.WorkArea.Height-12);win.MinWidth=Math.Min(win.MinWidth,SystemParameters.WorkArea.Width-12);win.Width=Math.Min(win.Width,SystemParameters.WorkArea.Width-12);win.Height=Math.Min(win.Height,SystemParameters.WorkArea.Height-12);
 grid=El<DataGrid>("List");search=El<TextBox>("Search");hide=El<CheckBox>("Hide");
 InitMaterial(demo);InitTheme();Click("Refresh",Refresh);Click("Open",()=>Open(""));Click("Work",()=>Open("work"));Click("Out",()=>Open("outputs"));Click("Clear",()=>Review("work"));Click("Remove",()=>Review(""));
 Click("Root",ChooseRoot);Click("Bin",Help);
 win.SizeChanged+=delegate{Resize();};grid.SizeChanged+=delegate{Resize();};grid.SelectionChanged+=delegate{Select();};search.TextChanged+=delegate{Filter();};hide.Click+=delegate{Filter();};
 grid.MouseDoubleClick+=(sender,e)=>{if(ItemsControl.ContainerFromElement(grid,e.OriginalSource as DependencyObject) is DataGridRow&&P!=null)try{Review("");}catch(Exception err){Dialog("打开失败",err.Message,false);}};
 win.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)search.Clear();if(e.Key==Key.F5)Refresh();if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control)search.Focus();};
 win.Loaded+=delegate{
 status="尚未授权扫描";Display();
 if(demo){StartDemo();return;}
 win.Dispatcher.BeginInvoke(new Action(ChooseRoot));
 };
 app.Run(win);
 }catch(Exception e){MessageBox.Show(e.Message,"栈间 · 只读预览");Environment.ExitCode=1;}
 }
}

