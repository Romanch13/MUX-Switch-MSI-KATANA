using System.Management;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

static partial class Msi {
 const string Name="MsiDCVarData",Guid="{DD96BAAF-145E-4F56-B1CF-193256298E99}";
 const string Native="UEFIVaribleDll.dll",Mof="msiapcfg.dll";
 static readonly Dictionary<string,string> Hashes=new(){
 [Native]="0D8BE8521AE3A394EF6604D76C17F7DBC8B8C3FDACCACE2E28DEBF5DE238BA7B",
 [Mof]="A16F8A5875F3DC19678885D13CEA76FD645DF9D7A882B9F09048891F2ED91483"};
 static string FileAt(string n)=>Path.Combine(AppContext.BaseDirectory,"MSI",n);
 static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
 static void Verify(string path,string name){
 using var file=File.OpenRead(path);
 Check(Convert.ToHexString(SHA256.HashData(file))==Hashes[name],"SHA-256 не збігається • "+name);
 }
 [UnmanagedFunctionPointer(CallingConvention.Cdecl,CharSet=CharSet.Ansi)]
 delegate int ReadVar(string name,string guid,[Out] byte[] buf);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl,CharSet=CharSet.Ansi)]
 delegate bool WriteVar(string name,string guid,byte[] buf,int length);
 static T WithNative<T>(Func<IntPtr,T> fn){
 using var guard=File.Open(FileAt(Native),FileMode.Open,FileAccess.Read,FileShare.Read);
 Verify(FileAt(Native),Native);
 var h=NativeLibrary.Load(FileAt(Native),typeof(Msi).Assembly,DllImportSearchPath.System32);
 try{return fn(h);}finally{NativeLibrary.Free(h);}
 }
 static byte[] ReadNative(IntPtr h){
 var get=Marshal.GetDelegateForFunctionPointer<ReadVar>(NativeLibrary.GetExport(h,"GetUEFIVariableEx"));
 byte[] b=new byte[65536];int n=get(Name,Guid,b);Check(n==21,"MSI UEFI • отримано "+n+" байт");return b[..n];
 }
 static readonly object bus=new();
 static byte[] Call(string method,byte? cmd=null,byte value=0,byte[] block=null){lock(bus)return LockedCall(method,cmd,value,block);}
 static byte[] LockedCall(string method,byte? cmd=null,byte value=0,byte[] block=null){
 using var q=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM MSI_ACPI");
 q.Options.Timeout=TimeSpan.FromSeconds(4);
 using var items=q.Get();
 var objs=items.Cast<ManagementObject>().Take(2).ToList();
 Check(objs.Count==1,"Потрібен один екземпляр MSI_ACPI");
 using var obj=objs[0];Check(obj["Active"] is true&&string.Equals(obj["InstanceName"] as string,@"ACPI\PNP0C14\0_0",StringComparison.OrdinalIgnoreCase),"Інший пристрій MSI_ACPI");
 using var input=cmd.HasValue?obj.GetMethodParameters(method):null;
 using var cls=new ManagementClass(@"root\WMI","Package_32",null);
 using var package=cmd.HasValue?cls.CreateInstance():null;
 if(cmd.HasValue){byte[] b=new byte[32];b[0]=cmd.Value;b[1]=value;if(block!=null){Check(method=="Set_Fan"&&block.Length==8,"Формат кривої");block.CopyTo(b,1);}package["Bytes"]=b;input["Data"]=package;}
 using var r=obj.InvokeMethod(method,input,new InvokeMethodOptions{Timeout=TimeSpan.FromSeconds(5)});
 using var data=(ManagementBaseObject)r["Data"];
 var bytes=(byte[])data["Bytes"];
 Check(bytes is {Length:32}&&bytes[0]==1,"MSI_ACPI не підтвердив "+method);return bytes;
 }
 public static void Inspect(State s){
 try{
 foreach(var n in Hashes.Keys)Verify(FileAt(n),n);
 s.Modules=true;
 Check(s.Admin&&s.Format,"Потрібні адмінправа та перевірений формат UEFI");
 Check(WithNative(ReadNative).SequenceEqual(s.Bytes),"Різні результати читання UEFI");
 s.Dual=true;
 var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86),Mof);
 var v=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\WmiAcpi","MofImagePath",null) as string;
 Check((v==null||string.Equals(Environment.ExpandEnvironmentVariables(v),path,StringComparison.OrdinalIgnoreCase))&&File.Exists(path),"Опис MSI_ACPI не підключений у Windows (MofImagePath)");
 Verify(path,Mof);
 using(var c=new ManagementClass(@"root\WMI:MSI_ACPI")){try{c.Get();}catch(ManagementException){throw new InvalidOperationException("Windows не надає клас MSI_ACPI. Запит не передано. Перезавантаження для зміни режиму не потрібне.");}}
 var ver=Call("Get_WMI");Check(ver[1]==2&&ver[2]==8,"Непідтримувана версія MSI WMI");
 var ec=Encoding.ASCII.GetString(Call("Get_EC"),2,28).Trim('\0',' ');
 Check(System.Text.RegularExpressions.Regex.IsMatch(ec,@"^17L7[A-Za-z0-9]{4}\.[A-Za-z0-9]{3}"),"Не підтверджено EC для 17L7");
 Check(ec.StartsWith("17L7EMS1.106",StringComparison.Ordinal),"Інша версія EC");s.EC=ec[..12];
 Check((Call("Get_Device",1)[2]&64)!=0,"EC не підтвердив підтримку GPU Switch");
 Check((Call("Get_AP",0)[2]&3)==0,"EC має незавершений запит");
 s.Ready=true;s.Status="MSI WMI "+ver[1]+"."+ver[2]+" • відповідає";
 }catch(Exception e){s.Status=e.Message;}
 }
 public static byte Requested(byte old,string target)=>target switch{
 "Hybrid"=>(byte)(old&252),"Discrete"=>(byte)((old&252)|1),_=>throw new InvalidOperationException("Режим недоступний")};
 public static void Apply(State initial,string target,Action<string> log){
 var s=State.Scan();
 Check(!s.Issues().Any()&&s.Ready&&s.EC==initial.EC&&s.Bytes.SequenceEqual(initial.Bytes)&&target!=s.Active,"Повторна перевірка не пройдена");
 Check(s.Active is "Hybrid" or "Discrete" && target is "Hybrid" or "Discrete","Невідомий режим");
 var expected=(byte[])s.Bytes.Clone();expected[5]=Requested(expected[5],target);
 var ap=Call("Get_AP",0)[2];Check((ap&3)==0,"EC зайнятий");
 WithNative(h=>{
 Check(ReadNative(h).SequenceEqual(s.Bytes),"UEFI змінився");
 var set=Marshal.GetDelegateForFunctionPointer<WriteVar>(NativeLibrary.GetExport(h,"SetUEFIVariableEx"));
 log("Спроба запису UEFI");
 Check(set(Name,Guid,expected,expected.Length),"MSI не підтвердила запис UEFI");
 Check(ReadNative(h).SequenceEqual(expected),"Не підтверджено запит UEFI");
 return true;});
 log("Запит UEFI збережено. Очікування EC");
 Call("Set_Data",209,(byte)((ap&252)|1));Thread.Sleep(2000);
 Check((Call("Get_AP",0)[2]&2)!=0,"Немає підтвердження EC");
 log("EC підтвердив запит");
 Call("Set_Data",190,2);
 Check(WithNative(ReadNative).SequenceEqual(expected),"Потрібна повторна перевірка UEFI");
 log("Запит підтверджено. Збережіть роботу та виберіть Пуск → Живлення → Перезавантажити. Після запуску перевірте обидва режими.");
 }
}





