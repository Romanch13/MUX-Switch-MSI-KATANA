using System.Management;
partial class Dashboard{
 ManagementEventWatcher watcher;
 CheckBox fn;
 Button reset;
 readonly Overlay osd=new();
 bool profileBusy;
 long previousKey=-10000;
 public static bool Match(string device,uint code,long now,ref long previous){
 if(!string.Equals(device,@"ACPI\PNP0C14\0_0",StringComparison.OrdinalIgnoreCase)||code!=0x22001D)return false;
 bool ok=now-previous>=850;previous=now;return ok;
 }
 void StopListening(){
 var old=watcher;watcher=null;
 try{old?.Stop();}catch{}finally{old?.Dispose();}
 osd.Hide();
 }
 void Controls5(){
 
 fn=new CheckBox{Text="Fn   •   клавіші й анімація",AutoSize=true,Margin=new Padding(8,13,16,6),Enabled=false};
 
 reset=Btn(new FlowLayoutPanel(),"Відновити Balanced + Auto",()=>ChangeProfile(true));
 reset.Enabled=false;
 InitFn();fn.CheckedChanged+=(_,_)=>{
 StopListening();
 if(!fn.Checked){aim.Hide();return;} 
 try{
 var w=new ManagementEventWatcher(@"root\WMI","SELECT * FROM MSI_Event");
 watcher=w;
 w.EventArrived+=(_,e)=>{
 try{
 var item=e.NewEvent;
 var device=item["InstanceName"] as string;var code=Convert.ToUInt32(item["MSIEvt"]);
 long time=Environment.TickCount64;
 BeginInvoke(new Action(()=>{
 if(watcher!=w||!fn.Checked||Environment.TickCount64-time>1200||!string.Equals(device,@"ACPI\PNP0C14\0_0",StringComparison.OrdinalIgnoreCase))return;
 if(code!=0x22001D){Signal(code,time);return;}
 if(observe!=null){observe(code);return;}
 if(!Match(device,code,time,ref previousKey)||!reset.Enabled)return;
 if(Enabled&&!changing&&!busy&&!attempt&&!profileBusy)ChangeProfile(false);
 }));
 }catch{}
 };
 w.Start();
 osd.Pop("Fn увімкнено","Extreme  /  Balanced  /  Silent",1);
 Log("Fn увімкнено. Вибір збережеться. Extreme → Balanced → Silent → Extreme. Extreme з Cooler Boost, решта з Auto.");
 }catch(Exception e){watcher?.Dispose();watcher=null;Log("MSI_Event • "+e.Message);}
 };
 FormClosed+=(_,_)=>{StopListening();aim.Dispose();osd.Dispose();};
 }
 void Access5(){
 bool ok=!profileBusy&&!busy&&!attempt&&!changing&&state?.Admin==true&&state.Format&&state.Active==state.Pending&&state.Modules;
 reset.Enabled=ok;fn.Enabled=!busy&&!profileBusy&&!changing;
 if(ok&&fn.Checked&&watcher==null){loading=true;try{fn.Checked=false;fn.Checked=true;}finally{loading=false;}}
 }
 async void ChangeProfile(bool restore){
 if(profileBusy||busy||changing||attempt||state==null||!Enabled)return;
 if(restore&&MessageBox.Show(this,"Повернути Balanced, Auto і початкові криві CPU та GPU? Режим MUX не зміниться.","Відновити профіль",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 profileBusy=true;page.Enabled=false;if(!restore)osd.Pop("Перемикання…","Сигнал Fn+F7 отримано",0);
 try{
 var msg=await Task.Run(()=>{
 if(restore)return Msi.RestoreBase();
 var before=Msi.ReadCooling();
 var p=Msi.Next(before);return Msi.Tune(p,Msi.ProfileFan(p),before.CpuCurve,before.GpuCurve,before,Msi.LogPath());
 });
 Log(msg);var info=await Task.Run(Msi.ReadCooling);metrics.Text=info.Info;
 if(!restore)osd.Pop(info.Shift==196?"Extreme Performance":info.Profile,info.Fans+"   •   Підтверджено EC",1);
 }catch(Exception e){Log(e.Message);metrics.Text="Перевірте журнал";if(!restore)osd.Pop("Перевірте профіль","Деталі в журналі Katana",2);}
 finally{profileBusy=false;page.Enabled=true;verified=false;Access5();ReadFans();}
 }
 static bool Keep(Form owner){
 using var d=new Form{Text="Підтвердження профілю",BackColor=Bg,ForeColor=Color.White,Font=owner.Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(500,176),AutoScaleMode=AutoScaleMode.Dpi,AutoScaleDimensions=new SizeF(96,96)};
 var label=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
 var yes=new Button{Text="Залишити",Dock=DockStyle.Bottom,Height=42,FlatStyle=FlatStyle.Flat,BackColor=Accent,DialogResult=DialogResult.Yes};
 var no=new Button{Text="Відновити зараз",Dock=DockStyle.Bottom,Height=42,FlatStyle=FlatStyle.Flat,BackColor=Card,DialogResult=DialogResult.No};
 d.Controls.AddRange([label,yes,no]);d.CancelButton=no;
 using var timer=new System.Windows.Forms.Timer{Interval=200};
 var end=Environment.TickCount64+30000;
 void Tick(){
 var seconds=(int)Math.Ceiling((end-Environment.TickCount64)/1000d);
 label.Text=$"Залишити нові параметри?\nЧерез {seconds} с буде відновлено Balanced + Auto і початкові криві.";
 if(seconds<=0){d.DialogResult=DialogResult.No;d.Close();}
 }
 timer.Tick+=(_,_)=>Tick();Tick();timer.Start();return d.ShowDialog(owner)==DialogResult.Yes;
 }
}








