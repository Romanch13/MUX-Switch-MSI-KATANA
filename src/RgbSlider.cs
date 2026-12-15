using System.Drawing.Drawing2D;
sealed class RgbSlider:Control{
 public int Minimum{get;set;}
 public int Maximum{get;set;}=100;
 int current;
 public event EventHandler ValueChanged;
 public int Value{get=>current;set{
 int v=Math.Clamp(value,Minimum,Maximum);if(v==current)return;
 current=v;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);
 }}
 public RgbSlider(){DoubleBuffered=true;ResizeRedraw=true;TabStop=true;Height=34;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;}
 int Edge=>Math.Max(9,Height/4+2);
 int Span=>Math.Max(1,Width-2*Edge);
 internal static int Map(int x,int margin,int width,int min,int max)=>min+(int)Math.Round(Math.Clamp((x-margin)/(double)Math.Max(1,width-2*margin),0,1)*(max-min),MidpointRounding.AwayFromZero);
 void Pick(int x)=>Value=Map(x,Edge,Width,Minimum,Maximum);
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;Pick(e.X);}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)Pick(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){if(e.Button==MouseButtons.Left&&Capture){Pick(e.X);Capture=false;}base.OnMouseUp(e);}
 protected override bool IsInputKey(Keys key)=>key is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End||base.IsInputKey(key);
 protected override void OnKeyDown(KeyEventArgs e){
 Value=e.KeyCode switch{Keys.Left or Keys.Down=>Value-1,Keys.Right or Keys.Up=>Value+1,Keys.Home=>Minimum,Keys.End=>Maximum,_=>Value};base.OnKeyDown(e);}
 internal static bool ClickTest(int width){
 using var slider=new RgbSlider{Minimum=1,Maximum=10,Width=width};
 MouseEventArgs At(int x)=>new MouseEventArgs(MouseButtons.Left,1,x,12,0);
 foreach(int n in new[]{10,1,7,3,9,2,6,8,4,5}){
 var e=At(slider.Edge+(int)Math.Round(slider.Span*(n-1)/9d));
 slider.OnMouseDown(e);slider.OnMouseUp(e);if(slider.Value!=n)return false;}
 slider.OnMouseDown(At(0));slider.OnMouseMove(At(width));bool ok=slider.Value==10;
 slider.OnMouseMove(At(0));slider.OnMouseUp(At(0));return ok&&slider.Value==1;
 }
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 float y=Height/2f,x=Edge+Span*(Value-Minimum)/(float)(Maximum-Minimum);
 Color accent=Enabled?Color.FromArgb(240,51,78):Color.SlateGray;
 using var rail=new Pen(Color.FromArgb(74,83,98),5){StartCap=LineCap.Round,EndCap=LineCap.Round};
 using var fill=new Pen(accent,5){StartCap=LineCap.Round,EndCap=LineCap.Round};
 g.DrawLine(rail,Edge,y,Edge+Span,y);g.DrawLine(fill,Edge,y,x,y);
 if(Maximum==10)for(int i=0;i<10;i++){float pos=Edge+Span*i/9f;g.FillEllipse(Brushes.LightGray,pos-1.6f,y-1.6f,3.2f,3.2f);}
 using var b=new SolidBrush(accent);float r=Height*.24f;
 g.FillEllipse(b,x-r,y-r,2*r,2*r);g.FillEllipse(Brushes.White,x-r/2,y-r/2,r,r);
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
 }
}
sealed class RgbPhase{
 double phase;long start=Environment.TickCount64;int period;
 internal RgbPhase(int seconds){period=seconds;}
 public double Value=>(phase+(Environment.TickCount64-start)/(period*1000d))%1;
 public void Change(int seconds){phase=Value;start=Environment.TickCount64;period=seconds;}
}

