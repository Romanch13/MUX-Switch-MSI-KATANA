using Microsoft.Win32;
using System.Diagnostics;
using System.Management;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Security.Principal;

public class State {
 public bool Modules{get;set;} public bool Dual{get;set;} public bool Ready{get;set;} public string Status{get;set;}="Немає даних EC";
 public const string ModelId="Katana 17 HX B14WGK",BoardId="MS-17L7",BiosId="E17L7IMS.108";
 public string Model{get;set;} public string Board{get;set;} public string Bios{get;set;}
 public string EC{get;set;} public string GPU{get;set;} public string Encryption{get;set;}
 public string Conflict{get;set;} public string Error{get;set;}="";
 public bool Admin{get;set;} public bool AC{get;set;} public int Charge{get;set;}
 public byte[] Bytes{get;set;}=[]; public uint Attr{get;set;}
 public DateTime Captured{get;set;}=DateTime.UtcNow;
 public Dictionary<string,string> Settings{get;set;}=new();
 public bool Format=>Model==ModelId&&Board==BoardId&&Bios==BiosId&&Bytes?.Length==21&&Attr==7&&(Bytes[5]&0x50)==16&&(Bytes[5]&3)<3&&((Bytes[5]>>2)&3)<3;
 public string Active=>Format?Name((Bytes[5]>>2)&3):"Невідомо";
 public string Pending=>Format?Name(Bytes[5]&3):"Невідомо";
 static string Name(int i)=>new[]{"Hybrid","Discrete","Eco (?)"}[i];
 public IEnumerable<string> Issues(){
 if(!Admin)yield return "Для читання UEFI потрібен запуск від адміністратора";
 if(Admin&&!Format)yield return Error.Length>0?Error:"Модель, BIOS або формат UEFI не збігаються";
 if(Active!=Pending)yield return "Є незавершений запит";
 if(!AC||Charge<50)yield return "Потрібні мережа й заряд ≥50% (поріг програми)";
 if(Encryption!="вимкнено")yield return "BitLocker • "+Encryption;
 if(Conflict!="—")yield return "Можливий конфлікт • "+Conflict;
 if(!Ready||!Modules||!Dual)yield return Status;
 if(Active=="Eco (?)")yield return "Eco не перевірений";
 }
 static string Query(string scope,string query,Func<ManagementObject,string> read){
 try{using var q=new ManagementObjectSearcher(scope,query);q.Options.Timeout=TimeSpan.FromSeconds(4);
 using var rows=q.Get();var values=new List<string>();
 foreach(ManagementObject row in rows){using(row)values.Add(read(row));}
 if(values.Count>0)return string.Join("  /  ",values);
 }catch(Exception e){return $"невідомо (0x{e.HResult:X})";}return "невідомо";
 }
 public static State Scan(){
 var s=new State();
 s.Admin=new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
 using var bios=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");
 string Get(string key)=>bios?.GetValue(key)?.ToString()??"?";
 s.Model=Get("SystemProductName");s.Board=Get("BaseBoardProduct");s.Bios=Get("BIOSVersion");
 s.EC=Get("ECFirmwareMajorRelease")+"."+Get("ECFirmwareMinorRelease");
 if(s.EC.Contains("255")||s.EC.Contains('?'))s.EC="невідомо ("+s.EC+")";
 var p=SystemInformation.PowerStatus;s.AC=p.PowerLineStatus==PowerLineStatus.Online;
 s.Charge=p.BatteryLifePercent is >=0 and <=1 && p.BatteryChargeStatus!=BatteryChargeStatus.Unknown?(int)Math.Round(100*p.BatteryLifePercent):-1;
 if(s.Admin&&s.Model==ModelId&&s.Board==BoardId&&s.Bios==BiosId)UefiVariable.Read(s);
 s.GPU=Query(@"root\cimv2","SELECT Name FROM Win32_VideoController",r=>r["Name"].ToString());

 if(s.GPU.StartsWith("невідомо")){
 using var gpu=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
 if(gpu!=null){
 var cards=new List<string>();
 foreach(var n in gpu.GetSubKeyNames().Where(n=>int.TryParse(n,out _))){using var g=gpu.OpenSubKey(n);if(g?.GetValue("DriverDesc") is string name)cards.Add(name);}
 if(cards.Count>0)s.GPU="Драйвери • "+string.Join(" / ",cards.Distinct());
 }}
 var drive=Path.GetPathRoot(Environment.SystemDirectory)[..2];
 s.Encryption=Query(@"root\CIMV2\Security\MicrosoftVolumeEncryption","SELECT ProtectionStatus FROM Win32_EncryptableVolume WHERE DriveLetter='"+drive+"'",r=>r["ProtectionStatus"]?.ToString() switch {"0"=>"вимкнено","1"=>"увімкнено",_=>"невідомо"});
 var names=new List<string>();
 foreach(var proc in Process.GetProcesses())using(proc){try{var n=proc.ProcessName;if(new[]{"OmApSvcBroker","MSI_NBFoundation","MSI Center","MSI.Central","MSIAPService","Feature Manager","YAMDCC","MSI GPUSwitch","Dragon Center","MSI.True","MSI NB","MSI.Case","MSI.Terminal","MSI.CentralServer"}.Any(v=>n.Contains(v,StringComparison.OrdinalIgnoreCase)))names.Add(n);}catch{}}
 s.Conflict=names.Count==0?"—":string.Join(", ",names.Distinct());
 void Capture(string path,params string[] keys){
 using var k=Registry.LocalMachine.OpenSubKey(path);
 foreach(string key in keys){
 var v=k?.GetValue(key,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
 s.Settings[path+"\\"+key]=v==null?"відсутнє":k.GetValueKind(key)+" "+JsonSerializer.Serialize(v);
 }}
 const string root=@"SYSTEM\CurrentControlSet\Services\";
 Capture(root+"WmiAcpi","MofImagePath");
 Capture(@"SOFTWARE\WOW6432Node\MSI\Feature Manager\Component\Base Module\User Scenario","FW_GPU_CH","FW_CurrentNewGPU");
 using var services=Registry.LocalMachine.OpenSubKey(root.TrimEnd('\\'));
 foreach(string n in services.GetSubKeyNames().Where(n=>n.StartsWith("MSI",StringComparison.OrdinalIgnoreCase)&&!new[]{"msiserver","MSiSCSI"}.Contains(n,StringComparer.OrdinalIgnoreCase)||n.Contains("Feature Manager")).Append("MSI Foundation Service").Distinct())
 Capture(root+n,"ImagePath","Start","Type","DisplayName","DelayedAutoStart");
 s.Settings["msiapcfg.dll"]=File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86),"msiapcfg.dll"))?"є":"відсутнє";
 Msi.Inspect(s); return s;
 }
 public string Components=>"MSI Foundation • "+(Settings.Any(k=>k.Key.EndsWith(@"MSI Foundation Service\ImagePath")&&k.Value!="відсутнє")?"є":"не виявлено")+"    /    msiapcfg.dll • "+Settings.GetValueOrDefault("msiapcfg.dll","?");
 public byte[] Pack(){
 byte[] b=JsonSerializer.SerializeToUtf8Bytes(this,new JsonSerializerOptions{WriteIndented=true});
 return [..SHA256.HashData(b),..b];
 }
 public static State Unpack(byte[] b){
 if(b.Length<34||!SHA256.HashData(b.AsSpan(32)).SequenceEqual(b.Take(32)))throw new InvalidDataException("Пошкоджена копія SHA-256");
 var s=JsonSerializer.Deserialize<State>(b.AsSpan(32));
 if(s?.Format!=true||s.Settings==null)throw new InvalidDataException("Несумісна копія");return s;
 }
}


