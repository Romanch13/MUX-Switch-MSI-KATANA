using System.Runtime.InteropServices;
using System.Diagnostics;
partial class Dashboard {
 [StructLayout(LayoutKind.Sequential)]struct ChainDesc{
 public uint width,height,num,denom,format,scan,scaling,samples,quality,usage,count;
 public IntPtr window;
 public uint windowed,swap,flags;
 }
 [DllImport("d3d11.dll"),DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int D3D11CreateDeviceAndSwapChain(IntPtr adapter,int driver,IntPtr sw,uint flags,IntPtr levels,uint n,uint sdk,ref ChainDesc desc,out IntPtr chain,out IntPtr device,out int level,out IntPtr context);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int PresentFrame(IntPtr chain,uint sync,uint flags);
 static int HudTest(){
 using var report=File.CreateText(Path.Combine(AppContext.BaseDirectory,"hud-test.txt"));
 try{
 using var win=new Form{ShowInTaskbar=false,ClientSize=new Size(90,90),Opacity=0};
 win.Show();Application.DoEvents();

 var desc=new ChainDesc{width=90,height=90,num=60,denom=1,format=28,samples=1,usage=32,count=1,window=win.Handle,windowed=1};
 Marshal.ThrowExceptionForHR(D3D11CreateDeviceAndSwapChain(IntPtr.Zero,1,IntPtr.Zero,0,IntPtr.Zero,0,7,ref desc,out var chain,out var dev,out _,out var ctx));
 try{
 var present=Marshal.GetDelegateForFunctionPointer<PresentFrame>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(chain),8*IntPtr.Size));
 using var d=new Dashboard(isPreview:true);
 var st=State.Scan();
 using var overlay=new GameHud(d,0,win.Handle){Opacity=0.01};
 overlay.Show();Application.DoEvents();
 var frames=overlay.frames;
 CpuClock.Read();
 var sw=Stopwatch.StartNew();int sent=0;
 while(sw.ElapsedMilliseconds<4000){
 Marshal.ThrowExceptionForHR(present(chain,0,0));sent++;
 Application.DoEvents();Thread.Sleep(16);
 }
 var actual=sent/sw.Elapsed.TotalSeconds;
 var measured=frames.Fps;
 report.WriteLine($"D3D11 {actual:F1}   ETW {measured:F1}   Error {frames.failed}");
 d.rtxC=GpuTherm.Nvidia(out var speed,true,out var watts,out var limit,out var load);
 (d.gpuMHz,d.gpuWatts,d.gpuLimit,d.gpuLoad)=(speed,watts,limit,load);
 d.cpuMHz=CpuClock.Read(out var cpuPower,out var usage);
 d.cpuWatts=cpuPower;d.cpuLoad=usage;
 report.WriteLine($"Windows RAPL {cpuPower:F2} W   CPU load {usage:F1}%   NVML {watts:F1} W"); if(st.Board==State.BoardId&&st.Model==State.ModelId&&st.Bios==State.BiosId)d.cpuC=Msi.CpuTemp();
 d.tempTime=Environment.TickCount64;
 using var bmp=new Bitmap(overlay.Width,overlay.Height);
 overlay.DrawToBitmap(bmp,overlay.ClientRectangle);bmp.Save(Path.Combine(AppContext.BaseDirectory,"HUD.png"));
 overlay.Close();report.WriteLine("Overlay disposed: "+overlay.IsDisposed);
 return cpuPower>0&&usage!=null&&overlay.IsDisposed&&measured.HasValue&&Math.Abs(measured.Value-actual)<actual*.2?0:1;
 }finally{Marshal.Release(ctx);Marshal.Release(dev);Marshal.Release(chain);}
 }catch(Exception e){report.WriteLine(e);return 2;}
 }
}



