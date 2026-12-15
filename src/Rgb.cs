using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
static partial class Rgb{
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_Interface_ListW(ref Guid id,string dev,[Out]char[] list,int len,int flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint mode,uint attrs,IntPtr template);
 [DllImport("hid.dll")]static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
 [DllImport("hid.dll")]static extern bool HidD_FreePreparsedData(IntPtr p);
 [DllImport("hid.dll")]static extern int HidP_GetCaps(IntPtr p,[Out] ushort[] caps);
 [DllImport("hid.dll")]static extern bool HidD_SetFeature(SafeFileHandle h,byte[] buf,int size);
 [DllImport("hid.dll")]static extern bool HidD_GetFeature(SafeFileHandle h,[In,Out] byte[] buf,int size);
 static SafeFileHandle Open(bool writing=false){
 var id=new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");char[] paths=new char[65536];
 if(CM_Get_Device_Interface_ListW(ref id,null,paths,paths.Length,0)!=0)throw new IOException("HID недоступний");
 var matches=new string(paths).Split('\0',StringSplitOptions.RemoveEmptyEntries).Where(x=>x.StartsWith(@"\\?\hid#vid_1462&pid_1601#",StringComparison.OrdinalIgnoreCase)).ToArray();
 if(matches.Length!=1)throw new IOException("Потрібна одна клавіатура MSI 1462:1601");
 var h=CreateFileW(matches[0],writing?0xc0000000U:0U,3,IntPtr.Zero,3,0,IntPtr.Zero);
 if(!h.IsInvalid&&HidD_GetPreparsedData(h,out var p)){
 try{ushort[] caps=new ushort[64];if(HidP_GetCaps(p,caps)==0x110000&&caps[0]==1&&caps[1]==0xff&&caps[2]==64&&caps[3]==64&&caps[4]==64)return h;}finally{HidD_FreePreparsedData(p);}
 }
 h.Dispose();throw new IOException("Не підтверджено формат HID MSI");
 }
 public static string Probe(){try{using var h=Open();return Mystic.Connected()?"MSI Mystic Light   /   1462:1601   •   4 зони   /   MSI HID":"MSI Mystic Light   /   4 зони   /   Windows HID";}catch(Exception e){return e.Message;}}
 public static byte[] Effect(int effect,Color[] colors,int level,int seconds){
 var b=new byte[64];b[0]=2;b[1]=2;b[2]=(byte)effect;b[3]=(byte)(seconds*100);b[4]=(byte)(seconds*100>>8);b[7]=15;b[8]=1;b[9]=1;
 for(int i=0;i<=colors.Length;i++){var c=colors[i%colors.Length];int j=10+4*i;b[j]=(byte)(100*i/colors.Length);b[j+1]=(byte)(c.R*level/100);b[j+2]=(byte)(c.G*level/100);b[j+3]=(byte)(c.B*level/100);}
 return b;
 }
 public static void Apply(Dashboard.Theme t){
 using var h=Open(true);
 void Send(byte[] packet){
 var ack=new byte[64];ack[0]=1;
 if(!HidD_SetFeature(h,packet,64)||!HidD_GetFeature(h,ack,64))throw new IOException("Немає відповіді HID. Можлива часткова зміна.");
 }
 foreach(var packet in Packets(t))Send(packet);
 }
 public static IEnumerable<byte[]> Packets(Dashboard.Theme t){
 if(!t.Valid(4))throw new ArgumentException();
 var colors=t.Palette();
 bool separate=t.Effect is 1 or 2 or 5;
 for(int i=0;i<(separate?4:1);i++){
 int effect=t.Effect==5?t.Zones[i]:t.Effect;
 var b=new byte[64];b[0]=2;b[1]=1;b[2]=separate?(byte)(1<<i):(byte)255;
 yield return b;
 var p=Effect(effect,effect is 1 or 2?[colors[i]]:colors,t.Level,t.Period);
 if(effect==4&&t.Reverse)p[9]=0;
 yield return p;
 }
 }
}
