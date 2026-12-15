using System.Drawing.Drawing2D;
using System.Diagnostics;
sealed class Overlay:Form{
 readonly System.Windows.Forms.Timer pulse=new(){Interval=16};
 readonly Stopwatch clock=new();
 string title="",subtitle="";
 int phase,top;
 Color ink;
 protected override bool ShowWithoutActivation=>true;
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80|0x20;return p;}}
 public Overlay(){
 FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;StartPosition=FormStartPosition.Manual;
 BackColor=Color.FromArgb(21,23,30);Opacity=0;
 pulse.Tick+=(_,_)=>{
 double t=clock.Elapsed.TotalMilliseconds;
 double f=Math.Min(1,t/165);
 if(phase!=0)f=Math.Min(f,Math.Max(0,((phase==2?4500:2650)-t)/350));
 if(f==0&&t>250){pulse.Stop();Hide();return;}
 Opacity=.97*f;Top=top-(int)(18*Math.Pow(1-f,2));Invalidate();
 };
 }
 public void Pop(string a,string b,int kind){
 title=a;subtitle=b;phase=kind;
 ink=kind==2?Color.FromArgb(255,176,77):a.Contains("Silent")?Color.FromArgb(94,206,214):a.Contains("Balanced")?Color.FromArgb(119,181,255):Color.FromArgb(255,76,93);
 var box=Screen.FromPoint(Cursor.Position).WorkingArea;
 Width=480;Height=112;Left=box.Left+(box.Width-Width)/2;top=box.Top+32;Top=top;
 clock.Restart();if(!Visible){Opacity=0;Show();}pulse.Start();Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 using var bright=new SolidBrush(ink);using var soft=new SolidBrush(Color.FromArgb(178,187,209));
 using var big=new Font(Typography.Face,22,FontStyle.Bold,GraphicsUnit.Pixel);
 using var small=new Font(Typography.Face,15,FontStyle.Regular,GraphicsUnit.Pixel);
 using var tag=new Font(Typography.Face,12,FontStyle.Bold,GraphicsUnit.Pixel);
 using var ring=new Pen(ink,3){StartCap=LineCap.Round,EndCap=LineCap.Round};
 float ms=(float)clock.Elapsed.TotalMilliseconds;
 g.FillRectangle(bright,0,0,4,112);
 g.DrawArc(ring,21,28,54,54,phase==0?ms*.34f:-90,phase==0?258:Math.Min(359,ms*2));
 if(phase!=1||title.Contains("Fn"))g.DrawString("Fn",tag,bright,40,47);
 else if(title.Contains("Extreme")){
 g.FillPolygon(bright,new Point[]{new(52,36),new(34,57),new(46,57),new(42,74),new(63,50),new(51,50)});
 }else if(title.Contains("Silent")){
 g.FillEllipse(bright,34,41,28,28);using var mask=new SolidBrush(BackColor);g.FillEllipse(mask,42,36,26,26);
 }else{
 for(int i=0;i<3;i++){int h=i==1?26:14;g.FillRectangle(bright,36+i*10,55-h/2,5,h);}
 }
 g.DrawString(title,big,Brushes.White,new RectangleF(92,23,384,36));
 g.DrawString(subtitle,small,soft,new RectangleF(93,61,379,46));
 if(phase==0)g.FillRectangle(bright,(ms*.38f)%565-85,109,85,3);
 else g.FillRectangle(bright,0,109,480*Math.Max(0,1-ms/(phase==2?4500:2650)),3);
 }
 protected override void Dispose(bool disposing){if(disposing)pulse.Dispose();base.Dispose(disposing);}
}



