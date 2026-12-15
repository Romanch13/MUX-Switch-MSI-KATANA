using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
record Thermal(byte Shift,byte Flags,byte Boost,int Cpu,int Gpu,byte[] CpuCurve,byte[] GpuCurve){
 public string Profile=>Shift switch{196=>"Extreme • Sport",193 when (Flags&16)!=0=>"Silent",193=>"Balanced",192=>"Comfort",_=>$"Інший (0x{Shift:X2})"};
 public string Fans=>(Boost&128)!=0?"Cooler Boost":(Flags&128)!=0?"Власна крива":"Auto";
 public string Info=>$"{Profile}   /   {Fans}      CPU  {Cpu} об/хв     GPU  {Gpu} об/хв";
}
static partial class Msi{
 [DllImport("powrprof.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern uint PowerSetUserConfiguredACPowerMode(ref Guid mode);
 public static int Rpm(byte hi,byte lo){int d=hi*256+lo;return d==0?0:480000/d;}
 public static byte Flags(byte previous,bool custom,bool silent)=>(byte)((previous&0x6f)|(custom?128:0)|(silent?16:0));
 public static bool Valid(byte[] curve)=>curve is {Length:6} && curve.All(x=>x<=100)&&curve.SequenceEqual(curve.Order())&&curve[1]>=30&&curve[4]>=70&&curve[5]>=80;
 public static Thermal ReadCooling(){
 var w=Call("Get_WMI");Check(w[1]==2&&w[2]==8,"Потрібен MSI WMI 2.8");
 Check(Encoding.ASCII.GetString(Call("Get_EC"),2,12)=="17L7EMS1.106","Інша версія EC");
 var rpm=Call("Get_Fan",0);
 return new(Call("Get_AP",0)[3],Call("Get_AP",1)[1],Call("Get_Thermal",3)[1],Rpm(rpm[1],rpm[2]),Rpm(rpm[3],rpm[4]),Call("Get_Fan",1)[2..8],Call("Get_Fan",2)[2..8]);
 }
 static void Curve(byte id,byte[] curve){
 Check(id is 1 or 2 && Valid(curve),"Некоректна крива");
 var p=Call("Get_Fan",id)[1..9];
 curve.CopyTo(p,1);Call("Set_Fan",id,block:p);
 Check(Call("Get_Fan",id)[2..8].SequenceEqual(curve),"EC не підтвердив криву");
 }
 static string TuneCore(int profile,int fan,byte[] cpu,byte[] gpu,Thermal was,string path,Action mark){
 var s=State.Scan();
 Check(s.Admin&&s.Format&&s.AC&&s.Charge>=50&&s.Conflict=="—"&&s.Active==s.Pending&&s.Modules,"Перевірте живлення, стан MUX, права й конфлікти");
 var b=ReadCooling();
 Check(was.Shift==b.Shift&&was.Flags==b.Flags&&was.Boost==b.Boost&&was.CpuCurve.SequenceEqual(b.CpuCurve)&&was.GpuCurve.SequenceEqual(b.GpuCurve),"Стан змінився. Оновіть дані.");
 Check(profile is >=0 and <=3 && fan is >=0 and <=3 && (profile!=0||fan!=0),"Оберіть зміни");
 Check(b.Shift is 192 or 193 or 196,"Виявлено інший режим EC");
 Check(fan!=3||Valid(cpu)&&Valid(gpu),"Перевірте шість точок обох кривих");
 Check(profile!=3||fan==1,"Silent використовує Auto");
 if(profile==0&&fan==1)profile=2;
 bool silent=profile==3;
 bool custom=fan==3||fan==0&&(b.Flags&128)!=0;
 bool boost=fan==2||fan==0&&(b.Boost&128)!=0;
 byte shift=profile switch{1=>196,2 or 3=>193,_=>b.Shift};
 using var journal=new StreamWriter(new FileStream(path,FileMode.CreateNew,FileAccess.Write)){AutoFlush=true};
 journal.WriteLine(JsonSerializer.Serialize(new{before=b,profile,fan,cpu,gpu,utc=DateTime.UtcNow}));
 void Write(byte id,byte v){
 Check(SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Online,"Живлення відключене");
 journal.WriteLine($"Запит EC {id} • {v}");mark();Call("Set_Data",id,v);
 }
 if(shift!=b.Shift)Write(210,shift);
 if(fan==3){
 Check(SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Online,"Потрібен адаптер");
 journal.WriteLine("CPU");mark();Curve(1,cpu);journal.WriteLine("GPU");Curve(2,gpu);
 }
 byte flags=Call("Get_AP",1)[1],next=Flags(flags,custom,silent);
 if(flags!=next)Write(212,next);
 byte old=Call("Get_Thermal",3)[1],val=(byte)((old&127)|(boost?128:0));
 if(val!=old)Write(152,val);
 Thread.Sleep(400);
 var after=ReadCooling();
 Check(after.Shift==shift&&(after.Flags&144)==(next&144)&&(after.Boost&128)==(val&128),"EC не підтвердив усі параметри");
 journal.WriteLine(JsonSerializer.Serialize(after));
 string msg="EC підтвердив • "+after.Info;
 if(profile!=0){
 var mode=profile==1?new Guid("ded574b5-45a0-4f42-8737-46345c09c238"):System.Guid.Empty;
 mark();var code=PowerSetUserConfiguredACPowerMode(ref mode);Check(code==0,"Windows AC код "+code);msg+=" • Windows AC ✓";
 
 }
 journal.WriteLine(msg);return msg;
 }
}



