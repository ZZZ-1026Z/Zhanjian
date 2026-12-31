using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
using Microsoft.Win32;

partial class Manager {
 [StructLayout(LayoutKind.Sequential)] struct Margins {public int left,right,top,bottom;public Margins(int n){left=right=top=bottom=n;}}
 [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr h,ref Margins m);
 [DllImport("dwmapi.dll")] static extern int DwmIsCompositionEnabled(out bool on);
 static string material="Acrylic",matPath,signature,reason;
 static int actual=1,lastSet,lastGet;
 static bool simulateOff=false;
 static string ReadMaterial(){
 try{var s=Preference(matPath);if(s=="Solid"||s=="Mica")return s;}catch{}return "Acrylic";
 }
 static string Blocked(){
 try{
 if(simulateOff||Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","EnableTransparency",0))!=1)return "系统已关闭透明效果";
 if(SystemParameters.HighContrast)return "高对比度模式";
 if(SystemParameters.IsRemoteSession)return "远程桌面会话";
 int build;if(!int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuild","0")),out build)||build<22621)return "系统版本不支持";
 bool on;if(DwmIsCompositionEnabled(out on)!=0||!on)return "桌面合成不可用";
 return "";
 }catch{return "无法读取系统材质设置";}
 }
 static void Backdrop(bool force=false){
 if(win==null)return;
 var src=PresentationSource.FromVisual(win) as HwndSource;
 if(src==null||src.CompositionTarget==null)return;
 string block=material=="Solid"?"":Blocked();
 var key=material+currentDark+block;
 if(!force&&key==signature)return;
 signature=key;reason=block;actual=1;int requested=material=="Solid"||block!=""?1:material=="Mica"?2:3;
 IntPtr h=src.Handle;
 if(requested!=1){
 try{
 var margins=new Margins(-1);
 if(DwmExtendFrameIntoClientArea(h,ref margins)!=0)throw new Exception("无法扩展窗口边框");
 lastSet=DwmSetWindowAttribute(h,38,ref requested,4);
 int read;lastGet=DwmGetWindowAttribute(h,38,out read,4);
 if(lastSet!=0||lastGet!=0||read!=requested)throw new Exception("系统未接受材质请求");
 actual=read;
 }catch(Exception ex){reason=ex.Message;}
 }
 if(actual==1){
 try{int off=1;DwmSetWindowAttribute(h,38,ref off,4);var zero=new Margins(0);DwmExtendFrameIntoClientArea(h,ref zero);}catch{}
 win.SetResourceReference(Window.BackgroundProperty,"Window");
 El<Border>("Canvas").SetResourceReference(Border.BackgroundProperty,"Window");
 src.CompositionTarget.BackgroundColor=((SolidColorBrush)win.FindResource("Window")).Color;
 }else{
 src.CompositionTarget.BackgroundColor=Colors.Transparent;
 win.Background=Brushes.Transparent;
 var tint=((SolidColorBrush)win.FindResource("Window")).Color;
 tint.A=(byte)(actual==3?(currentDark==true?128:110):36);
 El<Border>("Canvas").Background=new SolidColorBrush(tint);
 }
 var fill=((SolidColorBrush)win.FindResource("Surface")).Color;
 fill.A=(byte)(actual==3?175:actual==2?205:255);
 var glass=new SolidColorBrush(fill);glass.Freeze();
 var cards=El<System.Windows.Controls.Primitives.UniformGrid>("Metrics");
 for(int i=1;i<cards.Children.Count;i++)((Border)cards.Children[i]).Background=glass;
 var hint=El<TextBlock>("MaterialState");
 hint.Text=reason==""?"窗口材质":"已回退实色";hint.ToolTip=reason==""?"系统可能在节电或窗口失焦时临时简化效果":reason;
 }
 static void MaterialChanged(object sender,RoutedEventArgs e){
 material=((RadioButton)sender).Name;Backdrop(true);
 if(demo)return;
 try{SavePreference(matPath,material);}
 catch(Exception err){Dialog("未能保存材质设置","本次设置已生效。\n"+err.Message,false);}
 }
 static void InitMaterial(bool test){
 matPath="material";
 material=test?"Acrylic":ReadMaterial();
 El<RadioButton>(material).IsChecked=true;
 foreach(var key in new[]{"Acrylic","Mica","Solid"})El<RadioButton>(key).Checked+=MaterialChanged;
 win.Loaded+=delegate{Backdrop(true);};
 }
 static void SyncAppearance(){if(mode=="Auto")Apply();Backdrop();}
}


