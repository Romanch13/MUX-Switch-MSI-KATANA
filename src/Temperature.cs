using System.Runtime.InteropServices;
using System.Text;
static partial class Msi {
 internal static int? Celsius(int t)=>t is >0 and <=125?t:null;
 internal static int? CpuTemp()=>Celsius(Call("Get_Data",0x68)[1]);
 internal static int? RtxTemp()=>Celsius(Call("Get_Data",0x80)[1]);
}

static class GpuTherm {
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("nvml.dll")]static extern int nvmlInit_v2();
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("nvml.dll")]static extern int nvmlShutdown();
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("nvml.dll")]static extern int nvmlDeviceGetCount_v2(out uint n);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("nvml.dll")]static extern int nvmlDeviceGetHandleByIndex_v2(uint i,out IntPtr d);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("nvml.dll")]static extern int nvmlDeviceGetName(IntPtr d,StringBuilder name,uint size);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("nvml.dll")]static extern int nvmlDeviceGetTemperature(IntPtr d,int sensor,out int temp);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("nvml.dll")]static extern int nvmlDeviceGetClockInfo(IntPtr device,int type,out int mhz);
 [StructLayout(LayoutKind.Sequential)]struct Util{public uint gpu,mem;}
 [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]static extern int nvmlDeviceGetPowerUsage(IntPtr d,out uint mw);
 [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]static extern int nvmlDeviceGetMaxClockInfo(IntPtr d,int kind,out int value);
 [DllImport("nvml.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]static extern int nvmlDeviceGetUtilizationRates(IntPtr d,out Util value);
 public static int? Nvidia()=>Nvidia(out _);
 public static int? Nvidia(out int? clock)=>Nvidia(out clock,false,out _,out _,out _);
 public static int? Nvidia(out int? clock,bool extra,out double? watts,out int? limit,out int? load){
 watts=null;limit=load=null;
 clock=null;
 try{
 if(nvmlInit_v2()!=0)return null;
 try{
 if(nvmlDeviceGetCount_v2(out var n)==0)for(uint i=0;i<n;i++){
 var name=new StringBuilder(128);
 if(nvmlDeviceGetHandleByIndex_v2(i,out var d)==0&&nvmlDeviceGetName(d,name,128)==0&&name.ToString().Contains("RTX 5070 Laptop GPU")){
 if(nvmlDeviceGetClockInfo(d,0,out int speed)==0&&speed is >0 and <10000)clock=speed;
 if(extra)try{
 if(nvmlDeviceGetPowerUsage(d,out var mw)==0&&mw<1000000)watts=mw/1000d;
 if(nvmlDeviceGetMaxClockInfo(d,0,out int max)==0&&max>0)limit=max;
 if(nvmlDeviceGetUtilizationRates(d,out var u)==0&&u.gpu<=100)load=(int)u.gpu;
 }catch{}
 if(nvmlDeviceGetTemperature(d,0,out int temp)==0)return Msi.Celsius(temp);
 }
 }
 }finally{nvmlShutdown();}
 }catch{}
 return null;
 }
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("user32.dll")]static extern bool EnumDisplayDevicesW(IntPtr unused,int i,[In,Out]byte[] device,int flags);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("gdi32.dll")]static extern int D3DKMTOpenAdapterFromGdiDisplayName([In,Out]byte[] data);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("gdi32.dll")]static extern int D3DKMTCloseAdapter(ref int handle);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport("gdi32.dll")]static extern int D3DKMTQueryAdapterInfo(ref Query q);
 [StructLayout(LayoutKind.Sequential)]struct Query{public int Handle,Type;public IntPtr Data;public int Size;}
 public static int? Intel(){
 try{
 for(int i=0;i<32;i++){
 byte[] display=new byte[840];BitConverter.GetBytes(display.Length).CopyTo(display,0);
 if(!EnumDisplayDevicesW(IntPtr.Zero,i,display,0))break;
 if(!Encoding.Unicode.GetString(display,68,256).Contains("Intel(R) UHD"))continue;
 byte[] adapter=new byte[80];Array.Copy(display,4,adapter,0,64);
 if(D3DKMTOpenAdapterFromGdiDisplayName(adapter)!=0)continue;
 int handle=BitConverter.ToInt32(adapter,64);
 try{
 var data=new byte[64];var pin=GCHandle.Alloc(data,GCHandleType.Pinned);
 try{
 var q=new Query{Handle=handle,Type=62,Data=pin.AddrOfPinnedObject(),Size=data.Length};
 if(D3DKMTQueryAdapterInfo(ref q)==0)return Msi.Celsius((int)Math.Round(BitConverter.ToUInt32(data,56)/10d));
 }finally{pin.Free();}
 }finally{D3DKMTCloseAdapter(ref handle);}
 }
 }catch{}
 return null;
 }
}


