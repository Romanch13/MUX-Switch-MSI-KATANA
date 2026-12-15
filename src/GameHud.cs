using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;
using System.Runtime.InteropServices;
using System.IO.MemoryMappedFiles;
using System.Diagnostics;
using System.Text;
sealed class Frames:IDisposable {
 static readonly Guid dx=new("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9"),nine=new("783ACA0A-790E-4D7F-8451-AA850511C6B9");
 TraceEventSession session;
 System.Threading.Timer flush;
 readonly object gate=new();
 readonly Dictionary<long,Queue<double>> chains=new();
 volatile int pid;
 public volatile bool failed;
 public double? Fps{
 get{lock(gate){
 double now=Stopwatch.GetTimestamp()*1000d/Stopwatch.Frequency;
 Queue<double> best=null;
 foreach(var q in chains.Values){
 while(q.Count>0&&q.Peek()<now-1250)q.Dequeue();
 if(q.Count>=2&&now-q.Last()<550&&(best==null||q.Count>best.Count))best=q;
 }
 if(best==null)return null;
 var dt=best.Last()-best.Peek();
 return dt>0?1000*(best.Count-1)/dt:null;
 }}}
 public void Target(int id){if(pid==id)return;lock(gate){chains.Clear();pid=id;}}
 public Frames(){
 try{
 session=new TraceEventSession("KatanaFPS-"+Environment.ProcessId){StopOnDispose=true,BufferQuantumKB=64};
 var source=session.Source;
 source.AllEvents+=e=>{
 if(e.ProcessID!=pid||pid<=0)return;
 bool modern=e.ProviderGuid==dx;
 if(!(modern&&(int)e.ID==42||e.ProviderGuid==nine&&(int)e.ID==1))return;
 var data=e.EventData();
 if(data.Length<8||modern&&data.Length>=12&&(BitConverter.ToUInt32(data,8)&1)!=0)return;
 long chain=BitConverter.ToInt64(data,0);
 #pragma warning disable CS0618
 double ms=e.TimeStampQPC*1000d/Stopwatch.Frequency;
 #pragma warning restore CS0618
 lock(gate){
 if(e.ProcessID!=pid)return;
 if(!chains.TryGetValue(chain,out var q)){
 if(chains.Count>=64)chains.Clear();
 chains[chain]=q=new();
 }
 q.Enqueue(ms);while(q.Count>2048||q.Peek()<ms-1500)q.Dequeue();
 }
 };
 session.EnableProvider(dx,TraceEventLevel.Verbose,2);
 session.EnableProvider(nine,TraceEventLevel.Verbose,2);
 flush=new System.Threading.Timer(_=>{try{session?.Flush();}catch{}},null,200,200);
 Task.Factory.StartNew(()=>{try{source.Process();}catch{failed=true;}},TaskCreationOptions.LongRunning);
 }catch{failed=true;Dispose();}
 }
 public void Dispose(){flush?.Dispose();try{session?.Dispose();}catch{}session=null;}
}
sealed class GameHud:Form {
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr w,out int id);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr w,IntPtr z,int x,int y,int width,int height,uint flags);
 readonly System.Windows.Forms.Timer pulse=new(){Interval=250};
 internal readonly Frames frames=new();
 readonly IntPtr testWindow;
 readonly Dashboard owner;
 int target,peak;
 string title="KATANA";
 internal int Corner;
 protected override bool ShowWithoutActivation=>true;
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}}
 public GameHud(Dashboard app,int corner,IntPtr test=default){
 testWindow=test;
 owner=app;Corner=corner;
 FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;StartPosition=FormStartPosition.Manual;
 BackColor=Color.FromArgb(13,17,25);Opacity=.89;
 pulse.Tick+=(_,_)=>RefreshHud();pulse.Start();RefreshHud();
 }
 void RefreshHud(){
 var w=testWindow==IntPtr.Zero?GetForegroundWindow():testWindow;GetWindowThreadProcessId(w,out int pid);
 if(target!=pid){
 target=pid;frames.Target(pid);
 try{using var p=Process.GetProcessById(pid);title=testWindow==IntPtr.Zero?p.ProcessName:"DirectX 11 • тест";}catch{title="KATANA";}
 }
 var bounds=Screen.FromHandle(w).Bounds;
 var scale=DeviceDpi/96f*owner.style.Scale/100f;
 BackColor=owner.style.Ink(0);Opacity=owner.style.Alpha/100d;
 Size=new Size((int)(owner.style.W*scale),(int)(owner.style.H*scale));
 Location=new Point((Corner%2==0?bounds.Left+16:bounds.Right-Width-16),(Corner<2?bounds.Top+16:bounds.Bottom-Height-16));
 if(Visible)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
 Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.ScaleTransform(Width/(float)owner.style.W,Height/(float)owner.style.H);
 owner.PaintHud(g,frames.Fps,frames.failed,title,ref peak);
 }
 protected override void Dispose(bool disposing){if(disposing&&!IsDisposed){pulse.Dispose();frames.Dispose();}base.Dispose(disposing);}
}
partial class Dashboard {
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 const int hudKey=7327;
 GameHud hud;
 volatile bool hudActive;
 double? cpuWatts,gpuWatts,cpuLoad;
 int? gpuLimit,gpuLoad;
 ComboBox position;
 Button hudButton;
 ToolStripMenuItem hudItem;
 Label keyStatus;
 void ConfigureHud(){
 BuildHudEditor();
 if(preview||trayTest)return;
 hudItem=new ToolStripMenuItem("Ігровий оверлей   •   Ctrl + Shift + F10",null,(_,_)=>ToggleHud());
 menu.Items.Insert(3,hudItem);
 void RegisterHud(){if(!RegisterHotKey(Handle,hudKey,0x4006,(uint)Keys.F10))keyStatus.Text="Ctrl + Shift + F10 недоступна. Скористайтеся кнопкою або треєм.";}
 HandleCreated+=(_,_)=>RegisterHud();if(IsHandleCreated)RegisterHud();
 FormClosed+=(_,_)=>{if(IsHandleCreated)UnregisterHotKey(Handle,hudKey);hud?.Dispose();};
 }
 protected override void WndProc(ref Message m){
 if(m.Msg==0x312&&m.WParam.ToInt32()==hudKey){ToggleHud();return;}
 base.WndProc(ref m);
 }
 void ToggleHud(){
 if(preview||trayTest||quitting)return;
 if(hud!=null){hudActive=false;hud.Dispose();hud=null;}
 else{hud=new GameHud(this,position.SelectedIndex);hudActive=true;hud.Show();}
 hudButton.Text=hudActive?"Вимкнути оверлей":"Увімкнути оверлей";hudItem.Checked=hudActive;
 }
}
