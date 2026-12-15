using System.Runtime.InteropServices;
using System.Diagnostics;
using Microsoft.Win32.SafeHandles;
partial class Dashboard{
 [StructLayout(LayoutKind.Sequential)]struct MemoryInfo{public uint size,load;public ulong total,available,pageTotal,pageFree,virtualTotal,virtualFree,extra;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref MemoryInfo info);
 [DllImport("kernel32.dll")]static extern SafeProcessHandle OpenProcess(uint rights,bool inherit,int id);
 [DllImport("kernel32.dll")]static extern bool K32EmptyWorkingSet(SafeProcessHandle h);
 [DllImport("kernel32.dll")]static extern bool GetProcessTimes(SafeProcessHandle h,out long start,out long end,out long kernel,out long user);
 static MemoryInfo Ram(){var m=new MemoryInfo{size=(uint)Marshal.SizeOf<MemoryInfo>()};if(!GlobalMemoryStatusEx(ref m)||m.total==0)throw new IOException("Недоступні дані RAM");return m;}
 static string Gb(ulong x)=>(x/1073741824d).ToString("F2")+" ГБ";
 record AppRow(int id,long start,string name,long bytes){public override string ToString()=>$"{name}     •     PID {id}     /     {bytes/1048576} МБ";}
 [DllImport("advapi32.dll")]static extern bool OpenProcessToken(SafeProcessHandle process,uint access,out Microsoft.Win32.SafeHandles.SafeAccessTokenHandle token);
 static bool Trim(AppRow row){
 try{
 using var h=OpenProcess(0x1100,false,row.id);
 if(h.IsInvalid||!GetProcessTimes(h,out var created,out _,out _,out _)||created!=row.start)return false;
 if(!OpenProcessToken(h,8,out var token))return false;
 using(token)using(var identity=new System.Security.Principal.WindowsIdentity(token.DangerousGetHandle()))
 using(var self=System.Security.Principal.WindowsIdentity.GetCurrent()){
 if(!self.User.Equals(identity.User))return false;
 return K32EmptyWorkingSet(h);
 }
 }catch{return false;}
 }
 static (int done,int total) ReleaseRam(bool selfOnly=false){
 using var me=Process.GetCurrentProcess();
 string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\')+"\\";
 int done=0,total=0;
 foreach(var p in Process.GetProcesses())using(p)try{
 if(selfOnly&&p.Id!=me.Id)continue;
 if(p.SessionId!=me.SessionId||p.HasExited)continue;
 var path=p.MainModule?.FileName;
 if(string.IsNullOrEmpty(path)||path.StartsWith(windows,StringComparison.OrdinalIgnoreCase))continue;
 var row=new AppRow(p.Id,p.StartTime.ToUniversalTime().ToFileTimeUtc(),p.ProcessName,p.WorkingSet64);
 total++;if(Trim(row))done++;
 }catch{}
 return(done,total);
 } Canvas ramCard;
 MemoryInfo memory;
 bool cleaning;
 string ramReport="Швидке очищення   /   Програми поточного сеансу";
 Button quickRam;
 Action quickAction;
 void RefreshRam(){
 try{memory=Ram();}catch{memory=default;}
 ramCard?.Invalidate();
 }
 void RamCard(){
 ramCard=new Canvas{BackColor=Card,Dock=DockStyle.Top,Height=136,Margin=new Padding(3,8,3,12)};
 page.Controls.Add(ramCard);
 quickRam=Btn(ramCard,"Очистити RAM",()=>quickAction?.Invoke(),true);
 void Place(){int d=ramCard.Height;quickRam.Location=new Point(Math.Max(0,ramCard.Width-quickRam.Width-d/7),d/4);}
 ramCard.Resize+=(_,_)=>Place();quickRam.SizeChanged+=(_,_)=>Place();Place();
 ramCard.Paint+=(_,e)=>{
 var g=e.Graphics;float scale=ramCard.Height/136f;
 g.ScaleTransform(scale,scale);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using var track=new Pen(Color.FromArgb(56,67,84),8);
 using var arc=new Pen(cleaning?Red:Ice,8){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round};
 g.DrawEllipse(track,22,15,76,76);
 g.DrawArc(arc,22,15,76,76,cleaning?(Environment.TickCount64/4)%360:-90,cleaning?105:memory.load*3.6f);
 string percent=memory.total==0?"—":memory.load+"%";
 TextAt(g,percent,percent.Length==4?31:37,39,20,Color.White,true);
 TextAt(g,"RAM   /   "+Gb(memory.total),123,14,14,Ice,true);
 TextAt(g,memory.total==0?"Дані недоступні":Gb(memory.available)+" доступно",121,33,23,Color.White,true);
 if(memory.total!=0)TextAt(g,"Використано  "+Gb(memory.total-memory.available),123,68,15,Muted);
 TextAt(g,ramReport,19,104,14,cleaning?Color.White:Muted,true);
 };
 RefreshRam();
 }
 internal static string Change(ulong before,ulong after){
 double diff=((long)after-(long)before)/1048576d;
 return Math.Abs(diff)<.5?"без змін":diff.ToString("+0;-0;0")+" МБ";
 }
 void MemoryPanel(){
 Line("Останнє очищення",13,Color.White,page,true);
 var result=Line("Натисніть «Очистити RAM», щоб звільнити пам’ять відкритих і фонових програм.",11,Ice,page);
 Line("Програми залишаються відкритими. Повторне завантаження даних може спричинити короткі затримки, зокрема в іграх.",10,Muted,page);
 var timer=new System.Windows.Forms.Timer{Interval=45};
 timer.Tick+=(_,_)=>ramCard.Invalidate();
 FormClosed+=(_,_)=>timer.Dispose();
 quickAction=async ()=>{
 if(cleaning||preview||trayTest)return;
 cleaning=true;quickRam.Enabled=false;quickRam.Text="Очищення…";
 timer.Start();ramReport="Звільнення пам’яті…";
 try{
 var before=Ram();
 var stats=await Task.Run(()=>ReleaseRam());
 if(IsDisposed)return;
 ramReport="Перевірка доступної пам’яті…";await Task.Delay(1300);
 if(IsDisposed)return;
 var after=Ram();
 ramReport=$"Оброблено {stats.done} із {stats.total}     /     Доступно  {Gb(before.available)}  →  {Gb(after.available)}     /     {Change(before.available,after.available)}";
 result.Text=stats.done==0?"Не вдалося обробити програми.":$"{DateTime.Now:HH:mm:ss}   •   Використання RAM   {before.load}%  →  {after.load}%     /     Пропущено {stats.total-stats.done}";
 Log(ramReport);
 }catch(Exception e){if(!IsDisposed){ramReport="Очищення перервано";result.Text=e.Message;}}
 finally{cleaning=false;if(!IsDisposed){timer.Stop();quickRam.Text="Очистити RAM";quickRam.Enabled=true;RefreshRam();}}
 };
 }
}
