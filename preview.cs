using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.Collections.Generic;

partial class Manager {
 const string prefs=@"HKEY_CURRENT_USER\Software\ZhanjianPreview";
 static string Preference(string name){return Convert.ToString(Registry.GetValue(prefs,name,""));}
 static void SavePreference(string name,string value){if(!demo)Registry.SetValue(prefs,name,value);}
 static List<Project> Examples(){
 var items=new List<Project>();
 string[] names={"光影练习","城市步道","星图笔记","纸飞机","颜色实验室","日历样稿","山谷图鉴","空白草稿"};
 int[] sizes={420,265,190,115,67,37,11,0};
 for(int i=0;i<names.Length;i++){
 long n=sizes[i]*1048576L;
 items.Add(new Project{Day="2025-03-0"+(8-i),Title=names[i],Folder=names[i],Dir="演示工作区 / "+names[i],Size=n,W=n*5/8,O=n/4,Files=sizes[i]*2,WFiles=sizes[i],OFiles=sizes[i]/2,Recent=i==1,Git=i==2,HasWork=i<7,HasOut=i<7,Source=i==0});
 }
 status="合成示例  ·  未扫描本机  ·  仅供演示";
 return Sorted(items);
 }
 static void StartDemo(){
 demo=true;root=null;win.Title="栈间 · 演示";Label("RootPath","演示工作区   /   合成数据");data=Examples();Display();
 }
 static void Help(){
 Dialog("栈间 · Zhanjian","这是独立第三方只读预览。只处理已确认的日期目录下的项目，不查询聊天或会话数据库。\n\n双击项目查看风险。work 可能包含源码；outputs 可能是唯一成果。未核实活动状态、版本控制和备份，所有项目均禁止清理。\n\n统计采用可见文件的逻辑大小，跳过链接、.git 和权限受限项。演示模式不会访问工作区，重启可退出。",false);
 }
 static void Review(string part){
 if(P!=null&&!busy)Dialog("风险预览 · 只读",Risks(P,part,demo&&P.Title=="光影练习"?(int?)2:null),false);
 }
 static void Open(string part){
 if(P==null||busy)return;
 if(part==""){if(!demo)Clipboard.SetText(P.Dir);return;}
 bool work=part=="work";
 Dialog(work?"工作文件 · work":"成果文件 · outputs",P.Dir+" / "+part+"\n\n"+(work?P.WText:P.OText)+"    "+(work?P.WFiles:P.OFiles)+" 个可读文件\n\n"+(work?"可能包含源码、原始数据或中间文件。":"请确认已有独立备份。")+(P.Bad?"\n该项目统计不完整。":""),false);
 }
 static void ChooseRoot(){
 if(demo||busy)return;
 var d=new Window{Owner=win,Title="选择本机工作区",Width=560,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,FontFamily=win.FontFamily,FontSize=14};
 modal=d;d.SourceInitialized+=delegate{Caption(d);};
 d.SetResourceReference(Window.BackgroundProperty,"Surface");d.SetResourceReference(Window.ForegroundProperty,"Ink");
 var panel=new StackPanel{Margin=new Thickness(22)};
 panel.Children.Add(new TextBlock{Text="确认后才会扫描",FontSize=20,FontWeight=FontWeights.Bold});
 panel.Children.Add(new TextBlock{Text="请输入本机独立工作区的完整路径。仅扫描其中「年-月-日 / 项目」结构。请勿选择他人目录、共享目录或同步盘。",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,14)});
 var docs=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments,Environment.SpecialFolderOption.DoNotVerify);
 var input=new TextBox{Text=root??(docs==""?"":Path.Combine(docs,"Codex")),Padding=new Thickness(8),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
 input.SetResourceReference(TextBox.BackgroundProperty,"Subtle");input.SetResourceReference(TextBox.ForegroundProperty,"Ink");input.SetResourceReference(TextBox.CaretBrushProperty,"Ink");panel.Children.Add(input);
 panel.Children.Add(new TextBlock{Text="推荐目录仅是建议。支持固定 NTFS 磁盘，不跟随联接或符号链接。",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,9,0,18)});
 var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
 bool example=false;
 var cancel=new Button{Content="取消",IsCancel=true,IsDefault=true,Tag="\uE711",Style=(Style)win.Resources[typeof(Button)]};
 var sample=new Button{Content="试用演示",Tag="\uE7C3",Margin=new Thickness(0,0,8,0),Style=(Style)win.Resources[typeof(Button)]};
 var next=new Button{Content="核对路径",Tag="\uE72A",Margin=new Thickness(8,0,0,0),Style=(Style)win.Resources[typeof(Button)]};
 sample.Click+=delegate{example=true;d.DialogResult=false;};next.Click+=delegate{d.DialogResult=true;};
 row.Children.Add(sample);row.Children.Add(cancel);row.Children.Add(next);panel.Children.Add(row);d.Content=panel;
 bool ok=d.ShowDialog()==true;modal=null;
 if(example){StartDemo();return;}
 if(!ok)return;
 try{
 var choice=CleanPath(input.Text);
 if(!Approved(choice,Dialog("授权只读统计",choice+"\n\n请确认你有权查看此目录及其所有项目。程序会检查本机共享路径，读取目录名称、属性与文件大小。不会上传或移除资料。",true)))return;
 root=choice;Label("RootPath",root);data.Clear();search.Clear();Filter();Refresh();
 }catch(Exception e){Dialog("未开始扫描",e.Message,false);}
 }
}
