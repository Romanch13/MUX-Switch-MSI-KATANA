using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Reflection;
static class Mystic {
 static readonly Lazy<Type> controller=new(Load);
 static Type Load(){
 string Check(string name,string hash){
 var path=Path.Combine(AppContext.BaseDirectory,"Mystic Light",name);
 using var stream=File.OpenRead(path);
 if(Convert.ToHexString(SHA256.HashData(stream))!=hash)throw new InvalidDataException(name);
 return path;
 }
 var asm=Assembly.Load(File.ReadAllBytes(Check("UC_Mystic Light.dll","74EB14571AF5F319F5A58B8F65D649561D1956E3A0D608984C89965C9AD62D40")));
 var native=new Lazy<IntPtr>(()=>NativeLibrary.Load(Check("MsiHid_x64.dll","6F24839D27C514068B75BE50F4C7C487684D829C183B02905D11033C3B56DA5F")));
 NativeLibrary.SetDllImportResolver(asm,(name,_,_)=>Path.GetFileName(name)=="MsiHid_x64.dll"?native.Value:throw new DllNotFoundException(name));
 var t=asm.GetType("UC_Mystic_Light.Class_4Zone",true);
 if(string.Join(",",Enum.GetNames(t.GetNestedType("Enum_LED_Effect_CMD")))!="Off,Steady,Breath,ColorCycle,Wave")throw new InvalidDataException();
 return t;
 }
 public static bool Connected(){
 var t=controller.Value;
 return (bool)t.GetMethod("IsDeviceConnected").Invoke(null,null)&&(string)t.GetField("DeviceID").GetValue(null)=="VID_1462&PID_1601";
 }
}
