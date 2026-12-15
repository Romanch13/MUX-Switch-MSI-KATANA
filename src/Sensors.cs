static partial class Msi{
 public static (int cpu,int gpu) Speeds(){var b=Call("Get_Fan",0);return (Rpm(b[1],b[2]),Rpm(b[3],b[4]));}
}
partial class Dashboard{
 readonly System.Windows.Forms.Timer poll=new(){Interval=1000};
 readonly List<(int cpu,int gpu)> history=new();
 readonly List<Canvas> charts=new();
 int? cpuC,rtxC,intelC;long tempTime;
 bool reading,verified,livePreview;
 int samples;
 long lastRead;
 string message="Підключення до EC…",profile="—";
 Canvas Chart(){
 var c=new Canvas{Height=187,Dock=DockStyle.Top,Margin=new Padding(3,6,3,10)};
 charts.Add(c);c.Disposed+=(_,_)=>charts.Remove(c);
 c.Paint+=(_,e)=>{
 var g=e.Graphics;g.ScaleTransform(c.Height/187f,c.Height/187f);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 int w=c.Width*187/Math.Max(1,c.Height)/2-6;
 bool fresh=lastRead!=0&&Environment.TickCount64-lastRead<3500&&history.Count!=0;
 for(int k=0;k<2;k++){
 var t=g.Save();g.TranslateTransform(k*(w+12),0);
 using var fill=new SolidBrush(Card);g.FillRectangle(fill,0,0,w,154);
 Color col=k==0?Red:Ice;
 int Val((int cpu,int gpu) x)=>k==0?x.cpu:x.gpu;
 int rpm=fresh?Val(history[^1]):0;
 TextAt(g,k==0?"CPU    /    ПРОЦЕСОР":"GPU 1   /   RTX 5070",16,10,14,col,true);
 TextAt(g,fresh?rpm.ToString():"—",13,30,38,Color.White,true);TextAt(g,"об/хв",134,51,15,Muted);
 bool current=tempTime!=0&&Environment.TickCount64-tempTime<3500;
 string Degrees(int? v)=>current&&v.HasValue?v+" °C":"—";
 var heat=k==0?cpuC:rtxC;
 TextAt(g,Degrees(heat),w-181,34,25,col,true);
 var speed=k==0?cpuMHz:gpuMHz;
 TextAt(g,current&&speed.HasValue?(k==0?CpuClock.Display(speed):speed+" МГц"):"—",16,69,14,Color.White,true);
 if(k==1&&w>=340)TextAt(g,"GPU 2   Intel UHD    "+Degrees(intelC),w-208,68,13,Muted);
 Rotor(g,w-50,48,31,col,rpm>0?samples*13:0);
 using var grid=new Pen(Color.FromArgb(46,Color.White));for(int i=0;i<3;i++)g.DrawLine(grid,17,93+i*22,w-17,93+i*22);
 if(fresh){
 using var p=new Pen(col,2.4f);
 float max=Math.Max(6500,history.Max(Val));
 var pts=history.Select((a,i)=>new PointF(w-17-(history.Count-1-i)*(w-34)/59f,137-48*Val(a)/max)).ToArray();
 if(pts.Length>1)g.DrawLines(p,pts);using var dot=new SolidBrush(col);g.FillEllipse(dot,pts[^1].X-3,pts[^1].Y-3,6,6);}
 g.Restore(t);}
 TextAt(g,reading&&!fresh?"Очікування EC…":message,1,159,14,fresh?Ice:Muted);};
 return c;}
 async void ReadFans(){
 if((preview&&!livePreview)||trayTest||IsDisposed)return;
 bool background=!Visible||WindowState==FormWindowState.Minimized;
 if(Environment.TickCount64-tempTime>3500)UpdateHeat(false);
 foreach(var c in charts)c.Invalidate();
 if(profileBusy||changing||attempt){UpdateHeat(false);message="Оновлення призупинено";lastRead=0;verified=false;return;}
 if(reading||busy)return;
 if(state==null||state.Board!=State.BoardId||state.Model!=State.ModelId||state.Bios!=State.BiosId){message="Немає підтвердження сумісності EC";return;}
 reading=true;
 try{
 var temps=await Task.Run(()=>{
 int? cpu=null,gpuClock=null;
 bool extra=hudActive;double? watts=null;int? limit=null,load=null;
 int? rtx=!extra&&background&&SystemInformation.PowerStatus.PowerLineStatus!=PowerLineStatus.Online?null:GpuTherm.Nvidia(out gpuClock,extra,out watts,out limit,out load);
 var cpuClock=CpuClock.Read(out var packageWatts,out var utilization);
 try{cpu=Msi.CpuTemp();}catch{}
 if(rtx==null)try{rtx=Msi.RtxTemp();}catch{}
 
 return (cpu,rtx,background?null:GpuTherm.Intel(),cpuClock,gpuClock,watts,limit,load,packageWatts,utilization);});
 if(IsDisposed)return;
 (cpuC,rtxC,intelC,cpuMHz,gpuMHz,gpuWatts,gpuLimit,gpuLoad,cpuWatts,cpuLoad)=temps;tempTime=Environment.TickCount64;
 UpdateHeat(true);
 if(background){verified=false;poll.Interval=1000;return;}
 bool full=!verified||samples%5==0;Thermal snapshot=null;
 var result=await Task.Run(()=>{if(full){var v=snapshot=Msi.ReadCooling();return (v.Cpu,v.Gpu,v.Profile+"   /   "+v.Fans);}var a=Msi.Speeds();return (a.cpu,a.gpu,(string)null);});
 if(IsDisposed)return;
 if(result.Item3!=null){profile=result.Item3;Receive(snapshot);}
 if(Environment.TickCount64-lastRead>3500)history.Clear();
 
 verified=true;lastRead=Environment.TickCount64;samples++;
 history.Add((result.Item1,result.Item2));if(history.Count>60)history.RemoveAt(0);
 message=$"●   {DateTime.Now:HH:mm:ss}     /     1 с     /     до 60 вимірів          {profile}";
 
 }catch(Exception e){Receive(null);lastRead=0;history.Clear();verified=false;message="EC недоступний • запустіть від адміністратора";if(samples>=0&&!IsDisposed)Log(e.Message);samples=-1;poll.Interval=5000;}
 finally{reading=false;if(verified)poll.Interval=1000;foreach(var c in charts)c.Invalidate();}
 }

}











