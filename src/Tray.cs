partial class Dashboard {
 NotifyIcon tray;
 ContextMenuStrip menu;
 Icon brand;
 bool quitting, hinted;
 readonly bool preview, trayTest;
 void OpenKatana(){
 if(IsDisposed||quitting)return;
 if(!Visible)Show();
 if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
 Activate();
 }
 void ExitKatana(){
 if(rgbWriting||btBusy||changing||profileBusy||!Enabled||OwnedForms.Any(f=>f.Modal)){
 tray.ShowBalloonTip(2200,"Katana","Завершіть операцію або закрийте діалог перед виходом.",ToolTipIcon.Info);
 return;
 }
 quitting=true;Close();
 }
 void UpdateTray(){
 if(tray!=null)tray.Text="Katana 6.9.8  •  Fn "+(fn.Checked?(watcher!=null?"увімкнено":"лише Windows"):"вимкнено");
 }
 void InstallTray(){
 if(preview)return;
 using var stream=typeof(Dashboard).Assembly.GetManifestResourceStream("Katana.ico");
 using var source=new Icon(stream,32,32);
 brand=(Icon)source.Clone();Icon=brand;
 menu=new ContextMenuStrip();
 menu.Items.Add("Відкрити Katana",null,(_,_)=>OpenKatana());
 var toggle=new ToolStripMenuItem("Fn • клавіші й анімація");
 toggle.Click+=(_,_)=>{if(Enabled&&fn.Enabled&&!busy&&!profileBusy&&!changing)fn.Checked=!fn.Checked;};
 menu.Items.Add(toggle);
 menu.Items.Add("Переглянути анімацію",null,(_,_)=>{if(!profileBusy&&!changing)osd.Pop("Extreme Performance","Демонстрація • Режим не змінено",1);});
 menu.Items.Add(new ToolStripSeparator());
 menu.Items.Add("Закрити Katana",null,(_,_)=>ExitKatana());
 menu.Opening+=(_,_)=>{toggle.Checked=fn.Checked;toggle.Enabled=Enabled&&fn.Enabled&&!busy&&!profileBusy&&!changing&&!OwnedForms.Any(f=>f.Modal);};
 tray=new NotifyIcon{Icon=brand,ContextMenuStrip=menu};
 tray.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)OpenKatana();};
 fn.CheckedChanged+=(_,_)=>UpdateTray();
 UpdateTray();tray.Visible=true;HeatTray();
 if(AtLogin&&!trayTest){
 var retry=new System.Windows.Forms.Timer{Interval=5000};
 retry.Tick+=(_,_)=>{
 retry.Stop();
 if(!quitting&&!IsDisposed){
 tray.Visible=false;tray.Visible=true;
 tray.ShowBalloonTip(2800,"Katana працює у треї","Натисніть червону K або знову відкрийте Katana.",ToolTipIcon.Info);
 }};
 retry.Start();
 FormClosed+=(_,_)=>retry.Dispose();
 }
 FormClosed+=(_,_)=>{tray.Visible=false;tray.Dispose();menu.Dispose();brand.Dispose();};
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
 if(e.CloseReason==CloseReason.UserClosing&&!quitting&&tray!=null&&tray.Visible){
 e.Cancel=true;Hide();
 if(!hinted&&!trayTest){hinted=true;tray.ShowBalloonTip(2500,"Katana працює у треї","Натисніть червону K, щоб відкрити. Для завершення виберіть «Закрити Katana».",ToolTipIcon.Info);}
 return;
 }
 if((changing||profileBusy)&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;quitting=false;return;}
 base.OnFormClosing(e);
 }
 public static int TestTray(){
 using var d=new Dashboard(test:true);
 d.ShowInTaskbar=false;d.Opacity=0;
 int code=1;
 d.Shown+=(_,_)=>d.BeginInvoke(new Action(()=>{
 try{
 if(NativeFn(0x220051)!=13||NativeFn(0x22000B)!=-1)throw new Exception("Fn codes");
 d.cpuBadge.Set(100,4200);d.gpuBadge.Set(54,1732);if(!d.tray.Visible||d.tray.Icon==null)throw new Exception("icon");
 for(int i=0;i<3;i++){
 d.Close();
 if(d.Visible||d.IsDisposed||!d.tray.Visible||!d.IsHandleCreated)throw new Exception("hide");
 d.menu.Items[0].PerformClick();
 if(!d.Visible)throw new Exception("restore");
 }
 d.Close();d.menu.Items[4].PerformClick();
 if(!d.quitting||d.tray.Visible)throw new Exception("exit");
 code=0;
 }catch(Exception e){Console.Error.WriteLine(e.Message);d.quitting=true;d.Close();}
 }));
 Application.Run(d);return code;
 }
}




















