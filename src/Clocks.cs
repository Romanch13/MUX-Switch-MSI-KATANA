using System.Runtime.InteropServices;
using System.Management;
static class CpuClock {
 [DllImport("pdh.dll",CharSet=CharSet.Unicode)] static extern uint PdhOpenQueryW(string source,IntPtr data,out IntPtr query);
 [DllImport("pdh.dll",CharSet=CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr query,string path,IntPtr data,out IntPtr counter);
 [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr query);
 [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr counter,uint flags,IntPtr type,out Value value);
 [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr query);
 [StructLayout(LayoutKind.Sequential)]struct Value{public uint status;public double percent;}
 static IntPtr query,counter,power,usage;
 static double? ValueOf(IntPtr h){
 if(h==IntPtr.Zero||PdhGetFormattedCounterValue(h,0x8200,IntPtr.Zero,out var v)!=0||v.status>1||!double.IsFinite(v.percent))return null;
 return v.percent;
 }
 internal static double? Watts(double? mw)=>mw is >0 and <1000000?mw/1000d:null;
 static int nominal;
 internal static int Nominal=>nominal;
 static int BaseMHz(){
 using var q=new ManagementObjectSearcher("SELECT MaxClockSpeed FROM Win32_Processor");
 q.Options.Timeout=TimeSpan.FromSeconds(3);
 using var cpus=q.Get();
 int result=0;
 foreach(ManagementObject cpu in cpus)using(cpu){
 int mhz=Convert.ToInt32(cpu["MaxClockSpeed"]);
 if(mhz is >0 and <10000)result=Math.Max(result,mhz);
 }
 return result;
 }
 internal static int? Estimate(int basis,double percent){
 if(basis<=0||!double.IsFinite(percent)||percent<=0)return null;
 var speed=Math.Round(basis*percent/100);
 return speed is >0 and <10000?(int)speed:null;
 }
 internal static string Display(double? mhz)=>mhz is >0?(mhz.Value/1000d).ToString("F2")+" ГГц":"—";
 public static int? Read()=>Read(out _,out _);
 public static int? Read(out double? watts,out double? load){
 watts=load=null;
 lock(typeof(CpuClock))try{
 if(query==IntPtr.Zero){
 try{nominal=BaseMHz();}catch{nominal=0;}
 if(PdhOpenQueryW(null,IntPtr.Zero,out query)!=0)return null;
 if(PdhAddEnglishCounterW(query,@"\Energy Meter(RAPL_Package0_PKG)\Power",IntPtr.Zero,out power)!=0)power=IntPtr.Zero;
 if(PdhAddEnglishCounterW(query,@"\Processor(_Total)\% Processor Time",IntPtr.Zero,out usage)!=0)usage=IntPtr.Zero;
 if(PdhAddEnglishCounterW(query,@"\Processor Information(_Total)\% Processor Performance",IntPtr.Zero,out counter)!=0){Close();return null;}
 }
 if(PdhCollectQueryData(query)!=0){Close();return null;}
 watts=Watts(ValueOf(power));
 var activity=ValueOf(usage);
 if(activity is >=0 and <=100)load=activity;
 if(PdhGetFormattedCounterValue(counter,0x8200,IntPtr.Zero,out var v)!=0||v.status>1)return null;
 return Estimate(nominal,v.percent);
 }catch{return null;}
 }
 public static void Close(){lock(typeof(CpuClock)){if(query!=IntPtr.Zero)PdhCloseQuery(query);query=IntPtr.Zero;}}
}
partial class Dashboard {
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 sealed class HeatIcon:IDisposable {
 readonly NotifyIcon icon;
 readonly string name;
 readonly Color color;
 string last;
 public HeatIcon(Dashboard app,string label,Color ink){
 name=label;color=ink;
 icon=new NotifyIcon{ContextMenuStrip=app.menu};
 icon.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)app.OpenKatana();};
 Set(null,null);icon.Visible=true;
 }
 public void Set(int? temp,int? mhz){
 string s=temp?.ToString()??"–";
 string tip=name+"   "+s+" °C"+(mhz.HasValue?"   •   "+(name=="CPU"?CpuClock.Display(mhz):mhz+" МГц"):"");
 if(icon.Text!=tip)icon.Text=tip;
 if(last==s)return;
 using var bmp=new Bitmap(32,32);
 using(var g=Graphics.FromImage(bmp)){
 g.Clear(Color.FromArgb(20,25,34));
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 using var font=new Font("Arial",s.Length>2?18:26,FontStyle.Bold,GraphicsUnit.Pixel);
 using var b=new SolidBrush(color);
 using var fmt=new StringFormat(StringFormat.GenericTypographic){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip};
 g.DrawString(s,font,b,new RectangleF(0,0,32,32),fmt);
 }
 var h=bmp.GetHicon();
 try{using var wrap=Icon.FromHandle(h);var old=icon.Icon;icon.Icon=(Icon)wrap.Clone();old?.Dispose();last=s;}
 finally{DestroyIcon(h);}
 }
 public void Dispose(){var current=icon.Icon;icon.Dispose();current?.Dispose();}
 }
 HeatIcon cpuBadge,gpuBadge;
 int? cpuMHz,gpuMHz;
 void HeatTray(){
 cpuBadge=new HeatIcon(this,"CPU",Color.FromArgb(255,104,121));
 gpuBadge=new HeatIcon(this,"GPU 1 • RTX 5070",Ice);
 FormClosed+=(_,_)=>{cpuBadge.Dispose();gpuBadge.Dispose();CpuClock.Close();};
 }
 void UpdateHeat(bool valid){
 if(quitting||IsDisposed)return;
 cpuBadge?.Set(valid?cpuC:null,valid?cpuMHz:null);
 gpuBadge?.Set(valid?rtxC:null,valid?gpuMHz:null);
 }
}


