using System.Text.Json;
static partial class Msi{
 public static readonly byte[] BaseCpu=[35,40,50,60,70,80], BaseGpu=[0,40,50,60,70,80];
 public static bool IsBase(Thermal t)=>t.Shift==193&&(t.Flags&144)==0&&(t.Boost&128)==0&&t.CpuCurve.SequenceEqual(BaseCpu)&&t.GpuCurve.SequenceEqual(BaseGpu);
 public static int ProfileFan(int p)=>p==1?2:1;
 public static int Next(Thermal t)=>t.Shift switch{196=>2,193 when (t.Flags&16)!=0=>1,193=>3,192=>3,_=>throw new InvalidOperationException("Невідомий профіль")};
 public static string LogPath(){
 var dir=Path.Combine(AppContext.BaseDirectory,"Logs");Directory.CreateDirectory(dir);
 return Path.Combine(dir,$"EC-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{System.Guid.NewGuid():N}.txt");
 }
 public static string RestoreBase(){
 var s=State.Scan();
 Check(s.Admin&&s.Format&&s.AC&&s.Conflict=="—"&&s.Active==s.Pending&&s.Modules,"Відкат заблоковано. Перевірте живлення, сумісність і конфлікти.");
 var b=ReadCooling();
 using var log=new StreamWriter(new FileStream(LogPath(),FileMode.CreateNew,FileAccess.Write)){AutoFlush=true};
 log.WriteLine(JsonSerializer.Serialize(new{before=b,action="Balanced + Auto"}));
 void Supply(){Check(SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Online,"Підключіть живлення");}
 void Write(byte id,byte value){Supply();log.WriteLine($"EC {id} • {value}");Call("Set_Data",id,value);}
 if(b.Shift!=193)Write(210,193);
 void Auto(){var f=Call("Get_AP",1)[1];if((f&144)!=0)Write(212,Flags(f,false,false));}
 Auto();
 if(!b.CpuCurve.SequenceEqual(BaseCpu)){Supply();Curve(1,BaseCpu);}
 if(!b.GpuCurve.SequenceEqual(BaseGpu)){Supply();Curve(2,BaseGpu);}
 Auto();
 var boost=Call("Get_Thermal",3)[1];
 if((boost&128)!=0)Write(152,(byte)(boost&127));
 Thread.Sleep(450);
 var now=ReadCooling();log.WriteLine(JsonSerializer.Serialize(now));
 Check(IsBase(now),"Не всі початкові значення підтверджено. Перевірте оберти та підключення.");
 var mode=System.Guid.Empty;
 Check(PowerSetUserConfiguredACPowerMode(ref mode)==0,"EC відновлено. Windows не підтвердила Balanced.");
 return "Відновлено • "+now.Info;
 }
 public static string Protect(Func<Action,string> operation,Func<string> restore){
 bool started=false;
 try{return operation(()=>started=true);}
 catch(Exception err) when(started){
 string result;
 try{result=restore();}catch(Exception failure){result="Відкат не підтверджено • "+failure.Message;}
 throw new InvalidOperationException(err.Message+"\n"+result,err);
 }
 }
 public static string Tune(int p,int fan,byte[] cpu,byte[] gpu,Thermal was,string path)=>
 Protect(mark=>TuneCore(p,fan,cpu,gpu,was,path,mark),RestoreBase);
}

