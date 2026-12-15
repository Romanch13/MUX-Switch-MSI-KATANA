using NAudio.CoreAudioApi;
using Windows.Devices.Radios;
partial class Dashboard{
 bool micBusy,btBusy;
 static async Task<Radio> Bluetooth(){
 var access=await Radio.RequestAccessAsync();
 if(access!=RadioAccessStatus.Allowed)throw new InvalidOperationException("Windows • "+access);
 var radios=(await Radio.GetRadiosAsync()).Where(r=>r.Kind==RadioKind.Bluetooth).ToList();
 if(radios.Count!=1)throw new InvalidOperationException("Потрібен один адаптер Bluetooth");
 return radios[0];
 }
 static async Task SetBluetooth(Radio radio,RadioState target){
 if(radio.State==target)return;
 var access=await radio.SetStateAsync(target);
 if(access!=RadioAccessStatus.Allowed)throw new InvalidOperationException("Windows • "+access);
 for(int i=0;i<50&&radio.State!=target;i++)await Task.Delay(100);
 if(radio.State!=target)throw new InvalidOperationException("Стан Bluetooth не підтверджено");
 }
 static void SetMic(MMDevice mic,bool muted){
 mic.AudioEndpointVolume.Mute=muted;
 if(mic.AudioEndpointVolume.Mute!=muted)throw new InvalidOperationException("Windows не підтвердила стан мікрофона");
 }
 async void DeviceKey(bool bt){
 if(bt?btBusy:micBusy)return;
 if(bt)btBusy=true;else micBusy=true;
 string name=bt?"Bluetooth":"Мікрофон";
 try{
 bool on;
 if(bt){
 var radio=await Bluetooth();
 if(IsDisposed||!fn.Checked)return;
 if(radio.State is not (RadioState.On or RadioState.Off))throw new InvalidOperationException("Адаптер недоступний");
 on=radio.State==RadioState.Off;
 await SetBluetooth(radio,on?RadioState.On:RadioState.Off);
 }else{
 using var en=new MMDeviceEnumerator();using var mic=en.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Multimedia);
 on=mic.AudioEndpointVolume.Mute;
 SetMic(mic,!on);Log(mic.FriendlyName);
 }
 if(IsDisposed)return;
 string msg=on?"Увімкнено":"Вимкнено";
 Log(name+" • "+msg);if(fn.Checked)osd.Pop(name,msg,1);
 }catch(Exception e){if(!IsDisposed){Log(name+" • "+e.Message);if(fn.Checked)osd.Pop(name,"Помилка • Перевірте журнал Katana",2);}}
 finally{if(bt)btBusy=false;else micBusy=false;}
 }
}
