using System.Drawing.Drawing2D;
partial class Dashboard{
 Label metrics=new();
 Button tune;
 Thermal thermal;
 readonly byte[][] curves=[Msi.BaseCpu.ToArray(),Msi.BaseGpu.ToArray()];
 bool dirty;
 int pickedProfile,pickedFan,section;
 Action refreshCards;
 readonly List<Canvas> plots=new();
 public static (int profile,int fan) Plan(bool perf,int choice)=> (perf,choice) switch{
 (true,>=1 and <=3)=>(choice,Msi.ProfileFan(choice)),(false,1)=>(2,1),(false,2)=>(0,2),(false,3)=>(2,3),_=>throw new ArgumentException()};
 void Receive(Thermal t){
 thermal=t;
 if(t!=null&&!dirty){curves[0]=t.CpuCurve.ToArray();curves[1]=t.GpuCurve.ToArray();}
 refreshCards?.Invoke();
 }
 static void Glyph(Graphics g,int kind,Color color){
 using var p=new Pen(color,3){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
 using var brush=new SolidBrush(color);
 switch(kind){
 case 1:g.FillPolygon(brush,new Point[]{new(24,0),new(4,24),new(17,24),new(12,44),new(37,16),new(23,16)});break;
 case 2:g.DrawArc(p,0,3,40,40,145,250);g.DrawLine(p,20,23,31,11);g.FillEllipse(brush,17,20,6,6);break;
 case 3:using(var path=new GraphicsPath()){path.AddBezier(25,2,-7,4,0,52,39,34);path.AddBezier(39,34,19,32,14,13,25,2);g.FillPath(brush,path);}break;
 case 4:g.DrawArc(p,1,1,39,39,-50,290);g.DrawLines(p,new Point[]{new(0,5),new(11,4),new(10,15)});g.DrawString("A",SystemFonts.DefaultFont,brush,14,13);break;
 case 5:Rotor(g,21,21,21,color,10);break;
 default:for(int i=0;i<3;i++){int x=i*15+5,y=28-i*9;g.DrawLine(p,x,3,x,39);g.FillEllipse(brush,x-5,y-5,10,10);}break;
 }}
 void Inline(bool perf){
 string[] titles=perf?["Extreme Performance","Balanced","Silent"]:["Auto","Cooler Boost","Власні криві"];
 string[] desc=perf?["Максимум  /  Cooler Boost","Баланс  /  Auto","Тихий режим  /  Auto"]:["Balanced  /  За температурою","Максимальні оберти","CPU та GPU  /  6 зон"];
 var row=new TableLayoutPanel{Height=114,Dock=DockStyle.Top,ColumnCount=3,RowCount=1,Margin=new Padding(0)};
 page.Controls.Add(row);
 int Choice()=>perf?pickedProfile:pickedFan;
 int Active()=>thermal==null?0:perf?thermal.Shift==196?1:thermal.Shift==193?(thermal.Flags&16)!=0?3:2:0:(thermal.Boost&128)!=0?2:(thermal.Flags&128)!=0?3:1;
 var cards=new List<Button>();
 var editor=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Top,ColumnCount=1,Margin=new Padding(0)};
 var extras=new List<Button>();
 for(int i=0;i<3;i++){
 int k=i+1;row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/3));
 var b=new Button{Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,Margin=new Padding(4),Cursor=Cursors.Hand,AccessibleName=titles[i],BackColor=Card};
 b.FlatAppearance.BorderSize=0;cards.Add(b);row.Controls.Add(b,i,0);
 b.Paint+=(_,e)=>{
 var g=e.Graphics;var t=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;float scale=b.Height/106f;g.ScaleTransform(scale,scale);float w=b.Width/scale;
 bool active=Active()==k,chosen=Choice()==k;
 var tint=(perf?k:4-k) switch{1=>Red,2=>Color.FromArgb(111,173,255),_=>Ice};
 if(!perf)tint=k==2?Red:k==1?Ice:Color.FromArgb(153,144,255);
 using var fill=new LinearGradientBrush(new Point(0,0),new Point((int)w+1,106),Color.FromArgb(chosen?80:30,tint),Card);g.FillRectangle(fill,0,0,w,106);
 using var border=new Pen(chosen?tint:Color.FromArgb(62,71,86),chosen?3:1);g.DrawRectangle(border,1,1,w-2,103);
 var a=g.Save();g.TranslateTransform(16,12);g.ScaleTransform(.78f,.78f);Glyph(g,perf?k:k+3,tint);g.Restore(a);
 TextAt(g,active?"●  АКТИВНО":chosen?"ОБРАНО":"0"+k,w-94,17,12,active?Ice:chosen?tint:Muted,true);
 TextAt(g,titles[k-1],13,49,Math.Min(18,w/12),Color.White,true);TextAt(g,desc[k-1],14,77,Math.Min(13,w/17),Muted);g.Restore(t);
 };
 b.Click+=(_,_)=>{if(perf)pickedProfile=k;else pickedFan=k;refreshCards();};
 }
 if(!perf){
 page.Controls.Add(editor);
 var duo=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=2,Height=176,Margin=new Padding(0)};
 editor.Controls.Add(duo);
 for(int i=0;i<2;i++){duo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));duo.Controls.Add(Plot(i),i,0);}
 var tools=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Top};editor.Controls.Add(tools);
 extras.Add(Btn(tools,"Мінімум 40% для обох",()=>{foreach(var curve in curves)for(int j=0;j<6;j++)curve[j]=Math.Max((byte)40,curve[j]);dirty=true;refreshCards();}));
 extras.Add(Btn(tools,"Зчитані значення",()=>{dirty=false;Receive(thermal);}));
 }
 var buttons=Row();var apply=Btn(buttons,"Застосувати",()=>{},true);
 Btn(buttons,"Оновити",()=>{verified=false;ReadFans();});
 var note=Line("",10,Muted,page);
 var result=Line("",10,Ice,page);
 void Sync(){
 foreach(var b in cards)b.Invalidate();
 if(!perf){editor.Visible=section==2&&pickedFan==3;foreach(var plot in plots){plot.Enabled=thermal!=null;plot.Invalidate();}foreach(var b in extras)b.Enabled=thermal!=null;}
 bool valid=perf||pickedFan!=3||curves.All(Msi.Valid);
 bool allowed=thermal!=null&&state?.Admin==true&&state.Format&&state.AC&&state.Charge>=50&&state.Conflict=="—"&&state.Active==state.Pending&&!attempt;
 apply.Enabled=allowed&&valid&&Choice()!=0&&!profileBusy;
 note.Text=!allowed?"Перевірте права адміністратора, живлення, заряд ≥ 50% та діагностику.":!valid?"Крива має зростати. Мінімум у зонах 2, 5 та 6 — 30%, 70% і 80%.":perf?"Оберіть профіль. Після застосування підтвердьте зміни за 30 секунд.":pickedFan switch{3=>"Перетягуйте точки або використовуйте стрілки. Відсотки задають керування, а не фіксовані оберти. Профіль Balanced.",2=>"Cooler Boost вмикає максимальне охолодження.",_=>"Auto вмикає Balanced. За низької температури контролер може зупинити вентилятор GPU."};
 }
 refreshCards+=Sync;
 apply.Click+=async(_,_)=>{
 if(profileBusy||busy||attempt||changing||thermal==null||!apply.Enabled)return;
 var snapshot=thermal;var (p,fan)=Plan(perf,Choice());var x=curves[0].ToArray();var y=curves[1].ToArray();
 if(MessageBox.Show(this,titles[Choice()-1]+(perf?"":fan==2?"":"   /   Balanced")+"\nЗаписати в EC? Без підтвердження за 30 с повернеться Balanced + Auto з початковими кривими.","Підтвердження",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 profileBusy=true;page.Enabled=false;result.Text="Застосування…";
 try{
 while(reading)await Task.Delay(40);
 result.Text=await Task.Run(()=>Msi.Tune(p,fan,x,y,snapshot,Msi.LogPath()));
 if(!Keep(this))result.Text=await Task.Run(Msi.RestoreBase);
 pickedFan=pickedProfile=0;dirty=false;
 }catch(Exception ex){result.Text=ex.Message;}
 finally{Log(result.Text);page.Enabled=true;profileBusy=false;verified=false;Receive(null);Access5();ReadFans();}
 };
 Sync();
 }
 Canvas Plot(int z){
 var c=new Canvas{Dock=DockStyle.Fill,BackColor=Card,Margin=new Padding(4),Cursor=Cursors.Hand,TabStop=true,AccessibleName=z==0?"Крива CPU":"Крива GPU"};
 plots.Add(c);int selected=0;bool drag=false;
 float X(int i)=>37+i*(c.Width-64)/5f;
 float Y(int n)=>c.Height-24-(c.Height-72)*n/100f;
 void Set(int n){if(thermal==null)return;curves[z][selected]=(byte)Math.Clamp(n,0,100);dirty=true;refreshCards();}
 void MoveTo(int y)=>Set((int)Math.Round((c.Height-24-y)*100d/Math.Max(1,c.Height-72)));
 c.MouseDown+=(_,e)=>{if(e.Button!=MouseButtons.Left)return;c.Focus();selected=Enumerable.Range(0,6).MinBy(i=>Math.Abs(X(i)-e.X));drag=true;c.Capture=true;MoveTo(e.Y);};
 c.MouseMove+=(_,e)=>{if(drag&&c.Capture)MoveTo(e.Y);};c.MouseCaptureChanged+=(_,_)=>drag=false;c.MouseUp+=(_,_)=>{drag=false;c.Capture=false;};
 c.PreviewKeyDown+=(_,e)=>{if(e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down)e.IsInputKey=true;};
 c.KeyDown+=(_,e)=>{int v=curves[z][selected];switch(e.KeyCode){case Keys.Left:selected=Math.Max(0,selected-1);break;case Keys.Right:selected=Math.Min(5,selected+1);break;case Keys.Up:Set(v+1);break;case Keys.Down:Set(v-1);break;default:return;}e.Handled=true;c.Invalidate();};
 c.Paint+=(_,e)=>{
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;Color tint=z==0?Red:Ice;
 TextAt(g,z==0?"CPU    /    ПРОЦЕСОР":"GPU    /    ВІДЕОКАРТА",11,7,13,tint,true);
 if(thermal==null){TextAt(g,"Очікування EC…",16,65,14,Muted);return;}
 using var grid=new Pen(Color.FromArgb(42,Color.White));using var line=new Pen(tint,2.6f);using var brush=new SolidBrush(tint);
 foreach(int v in new[]{0,50,100}){g.DrawLine(grid,34,Y(v),c.Width-12,Y(v));TextAt(g,v.ToString(),4,Y(v)-7,11,Muted);}
 var points=Enumerable.Range(0,6).Select(i=>new PointF(X(i),Y(curves[z][i]))).ToArray();
 using var fade=new LinearGradientBrush(new Point(0,40),new Point(0,c.Height),Color.FromArgb(90,tint),Color.Transparent);
 g.FillPolygon(fade,[..points,new PointF(X(5),Y(0)),new PointF(X(0),Y(0))]);g.DrawLines(line,points);
 for(int i=0;i<6;i++){var pt=points[i];g.FillEllipse(brush,pt.X-5,pt.Y-5,10,10);if(c.Focused&&i==selected)g.DrawEllipse(Pens.White,pt.X-8,pt.Y-8,16,16);TextAt(g,curves[z][i]+"%",pt.X-14,pt.Y-22,12,Color.White,true);TextAt(g,"Z"+(i+1),pt.X-8,c.Height-19,11,Muted);}
 };
 return c;
 }
}

