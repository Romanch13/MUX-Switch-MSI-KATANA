static class Simulation {
 public static readonly string[] Steps=["Копія","Служба","Реєстр","EC","Підтвердження EC","UEFI","Перевірка","Прибирання"];
 public record Result(string Mode,bool Service,int Registry,bool Complete,string Trace);
 public static Result Run(State s,string target,int fail=-1){
 if(!s.Format||s.Pending!=s.Active||s.Active is not ("Hybrid" or "Discrete")||target is not ("Hybrid" or "Discrete")||target==s.Active)
 throw new InvalidOperationException("Потрібні коректні вихідні дані та інший цільовий режим.");
 var trace=new List<string>();string mode=s.Active;bool service=false;int reg=0;
 for(int i=0;i<Steps.Length;i++){
 trace.Add(Steps[i]);
 if(i==fail)return new(i>=4?"Невідомо":mode,false,0,false,string.Join(" → ",trace)+" • відкат моделі Windows");
 if(i==1)service=true;if(i==2)reg=1;if(i==5)mode=target;if(i==7)service=false;
 }
 return new(mode,service,reg,true,string.Join(" → ",trace));
 }
 public static string Tests(){
 var log=new List<string>();
 void Test(string name,bool ok){if(!ok)throw new Exception(name);log.Add("PASS  "+name);}
 Test("MSI 0x30 → 0x31",Msi.Requested(48,"Discrete")==49);Test("MSI 0x35 → 0x34",Msi.Requested(53,"Hybrid")==52);var s=new State{Model=State.ModelId,Board=State.BoardId,Bios=State.BiosId,Bytes=new byte[21],Attr=7,Encryption="вимкнено",Conflict="—",Admin=true,AC=true,Charge=80};
 s.Bytes[5]=48;
 foreach(var x in new[]{(48,"Discrete"),(53,"Hybrid")}){
 s.Bytes[5]=(byte)x.Item1;var saved=s.Pack();var r=Run(s,x.Item2);
 Test(s.Active+" → "+x.Item2,r.Complete&&r.Mode==x.Item2&&!r.Service);
 for(int i=0;i<Steps.Length;i++){
 var f=Run(s,x.Item2,i);Test(x.Item2+" / збій: "+Steps[i],!f.Complete&&!f.Service&&f.Registry==0&&f.Mode==(i>=4?"Невідомо":s.Active));}
 Test("Вхідні дані незмінні "+x.Item2,saved.SequenceEqual(s.Pack()));
 }
 void Invalid(string name,Action<State> mutate){
 var t=State.Unpack(s.Pack());mutate(t);
 try{Run(t,"Hybrid");}catch(InvalidOperationException){Test(name,true);return;}Test(name,false);}
 Invalid("Модель",t=>t.Model="інша");Invalid("Плата",t=>t.Board="?");Invalid("BIOS",t=>t.Bios="?");Invalid("Розмір",t=>t.Bytes=new byte[4096]);Invalid("UEFI не прочитано",t=>t.Bytes=[]);Invalid("Атрибути",t=>t.Attr=3);Invalid("Незавершений запит",t=>t.Bytes[5]=49);Invalid("Повтор",t=>t.Bytes[5]=48);
 Test("Без служб",s.Components.Contains("не виявлено"));
 Test("Невідомий EC блокує LIVE",s.Issues().Count()==1);
 s.Admin=false;s.AC=false;s.Encryption="?";s.Conflict="YAMDCC";Test("Без прав, мережі, невідомий BitLocker та конфлікт",s.Issues().Count()==5);
 byte[] b=s.Pack();b[^1]^=1;bool rejected=false;try{State.Unpack(b);}catch(InvalidDataException){rejected=true;}Test("Пошкодження копії",rejected);
 using var a=new Mutex(true,"Local\\KatanaMock"+Environment.ProcessId,out var first);
 using var z=new Mutex(true,"Local\\KatanaMock"+Environment.ProcessId,out var second);
 Test("Повторний запуск",first&&!second);
 Test("RAM delta",Dashboard.Change(1048576,0)=="-1 МБ"&&Dashboard.Change(0,1048576)=="+1 МБ"&&Dashboard.Change(0,0)=="без змін");Test("RAPL units",CpuClock.Watts(32069)==32.069&&CpuClock.Watts(-1)==null&&CpuClock.Watts(double.NaN)==null&&CpuClock.Watts(null)==null);var layout=new HudStyle{Scale=145,Alpha=55,Corner=3,FontId=2,Bold=false};
 layout.Flags=new bool[10];layout.Flags[0]=true;layout.Colors[2]=0x123456;
 var loaded=System.Text.Json.JsonSerializer.Deserialize<HudStyle>(System.Text.Json.JsonSerializer.Serialize(layout));
 Test("HUD style roundtrip",loaded.Valid()&&loaded.Scale==145&&loaded.Alpha==55&&loaded.Corner==3&&loaded.FontId==2&&!loaded.Bold&&loaded.Colors[2]==0x123456);
 Test("HUD FPS only",loaded.W==138&&loaded.H==57);
 loaded.Flags[0]=false;Test("HUD empty blocked",!loaded.Valid());
 Test("HUD malformed blocked",!new HudStyle{Flags=[]}.Valid()&&!new HudStyle{Colors=null}.Valid()&&!new HudStyle{Scale=0}.Valid());
 Test("CPU boost",CpuClock.Estimate(2200,150)==3300&&CpuClock.Estimate(2200,50)==1100);Test("CPU invalid",CpuClock.Estimate(0,120)==null&&CpuClock.Estimate(2200,double.NaN)==null);Test("Nunito",Typography.Face.Name=="Katana Nunito" && Typography.Face.IsStyleAvailable(FontStyle.Bold));Test("CPU RPM",Msi.Rpm(0,155)==3096);Test("GPU RPM",Msi.Rpm(0,156)==3076);Test("Fan stop",Msi.Rpm(0,0)==0);
 Test("CPU curve",Msi.Valid([35,40,50,60,70,80]));Test("GPU curve",Msi.Valid([0,40,50,60,70,80]));Test("Reject descending",!Msi.Valid([40,30,50,60,70,80]));Test("Reject hot limit",!Msi.Valid([10,30,50,60,70,75]));
 Test("Silent",Msi.Flags(13,false,true)==29);Test("Custom",Msi.Flags(13,true,false)==141);Test("Auto",Msi.Flags(157,false,false)==13);Test("Preserve other flags",Enumerable.Range(0,256).All(x=>(Msi.Flags((byte)x,true,false)&111)==(x&111)));
 var t=new Thermal(193,13,6,3000,3000,[35,40,50,60,70,80],[0,40,50,60,70,80]);
 Test("Balanced → Silent",Msi.Next(t)==3);
 Test("Silent → Extreme",Msi.Next(t with{Flags=29})==1);
 Test("Extreme → Balanced",Msi.Next(t with{Shift=196})==2);
 Test("Початковий стан",Msi.IsBase(t));
 Test("Відмова при Cooler Boost",!Msi.IsBase(t with{Boost=134}));
 Test("Виявлення кастомної кривої",!Msi.IsBase(t with{GpuCurve=[35,40,50,60,70,80]}));
 long last=-10000; const string device=@"ACPI\PNP0C14\0_0";
 foreach(var pair in new (uint code,int index)[]{(0x220051,13),(0x220004,12),(0x220019,5),(0x22005C,0),(0x22001D,7),(0x22000B,-1),(0xFFFFFFFF,-1)})Test("MSI "+pair.code.ToString("X"),Dashboard.NativeFn(pair.code)==pair.index);
 Test("Auto activates Balanced",Dashboard.Plan(false,1)==(2,1));
 Test("Auto clears Silent and custom",Msi.Flags(144,false,false)==0);
 Test("Silent explicit",Dashboard.Plan(true,3)==(3,1));
 Test("Extreme Boost",Dashboard.Plan(true,1)==(1,2));
 Test("Custom Balanced",Dashboard.Plan(false,3)==(2,3));
 Test("No extra Fn actions",Enumerable.Range(16,4).All(i=>!Dashboard.AnimateKey(i)));
 foreach(var theme in Dashboard.Library())Test("Keyboard "+theme.Name,theme.Valid(4)&&theme.Palette().Length==4&&!theme.Valid(3));
 Test("Wave shift",Dashboard.PreviewColor([Color.Red,Color.Blue,Color.Black,Color.Green],4,100,.25,0).B==255);
 foreach(int width in new[]{320,390,490,700})Test("Click "+width,Enumerable.Range(0,10).All(i=>RgbSlider.Map(10+(int)Math.Round((width-20)*i/9d),10,width,1,10)==i+1));
 Test("Keyboard slider mouse events",RgbSlider.ClickTest(390));
 Test("Click limits",RgbSlider.Map(-10,10,490,1,10)==1&&RgbSlider.Map(510,10,490,1,10)==10);
 Test("F6 Bluetooth",Dashboard.NativeFn(0x220078)==6);
 foreach(int key in new[]{0,1,2,3,8,9,10,11,12,13,14,15})Test("No OSD "+key,!Dashboard.AnimateKey(key));
 Test("F5 F6 F7 OSD",new[]{5,6,7}.All(Dashboard.AnimateKey));
 Test("Стороння подія",!Dashboard.Match(device,2228235,10,ref last));
 Test("Fn+F7 × 3",new long[]{3447,5545,7609}.All(ms=>Dashboard.Match(device,2228253,ms,ref last)));
 Test("Захист від утримання",Enumerable.Range(1,80).All(i=>!Dashboard.Match(device,2228253,7609+i*33,ref last)));
 int calls=0;
 string ResetMock(){calls++;return "reset";}
 try{Msi.Protect(_=>throw new Exception("preflight"),ResetMock);}catch{}
 Test("До запису відкат не потрібний",calls==0);
 try{Msi.Protect(mark=>{mark();throw new Exception("partial");},ResetMock);}catch{}
 Test("Відкат після часткового запису",calls==1);
 Test("Успіх без відкату",Msi.Protect(mark=>{mark();return "ok";},ResetMock)=="ok"&&calls==1);
 bool failed=false;
 try{Msi.Protect(mark=>{mark();throw new Exception("partial");},()=>throw new Exception("failed"));}catch(Exception e){failed=e.Message.Contains("failed");}
 Test("Збій відкату видимий",failed);

 Test("Extreme + Cooler Boost",Msi.ProfileFan(1)==2);Test("Balanced + Auto",Msi.ProfileFan(2)==1);Test("Silent + Auto",Msi.ProfileFan(3)==1);
 var rgb=Rgb.Effect(1,[Color.Red],50,3);
 Test("HID 64",rgb.Length==64&&rgb[0]==2&&rgb[1]==2&&rgb[2]==1);
 Test("RGB brightness",rgb[11]==127&&rgb[15]==127&&rgb[14]==100);
 Test("RGB duration",rgb[3]==44&&rgb[4]==1);
 var custom=new Dashboard.Theme("Test",["FF0000","00FF00","0000FF","FFFFFF"],80,3,4) with{Effect=5,Zones=[0,1,2,3]};
 var packets=Rgb.Packets(System.Text.Json.JsonSerializer.Deserialize<Dashboard.Theme>(System.Text.Json.JsonSerializer.Serialize(custom))).ToArray();
 Test("Zone effects",packets.Select(b=>(int)b[2]).SequenceEqual(new int[]{1,0,2,1,4,2,8,3}));
 Test("Reverse wave",Rgb.Packets(custom with{Effect=4,Reverse=true}).Last()[9]==0);
 Test("Reject malformed zones",!(custom with{Zones=[5]}).Valid(4));
 Test("Wave",Rgb.Effect(4,[Color.Red,Color.Blue,Color.Green,Color.White],100,5)[26]==100);
 return string.Join(Environment.NewLine,log);
 }
}




















