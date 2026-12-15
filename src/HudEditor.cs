using System.Text.Json;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
sealed class HudStyle {
 public int Scale{get;set;}=100;
 public int Alpha{get;set;}=90;
 public int Corner{get;set;}
 public int FontId{get;set;}
 public bool Bold{get;set;}=true;
 public int[] Colors{get;set;}=[0x0D1119,0xF5F7FF,0x65F1CA,0xFF586D,0x44DBDA,0xB69CFF];
 public bool[] Flags{get;set;}=[true,true,true,true,true,true,true,true,true,true];
 public bool Valid()=>Scale is >=70 and <=160&&Alpha is >=25 and <=100&&Corner is >=0 and <4&&FontId is >=0 and <4&&Colors?.Length==6&&Flags?.Length==10&&(Flags[0]||Flags[2]||Flags[3]||Flags[9]);
 public Color Ink(int n)=>Color.FromArgb(Colors[n]|unchecked((int)0xff000000));
 public int W=>Flags[0]&&!Flags[1]&&!Flags[2]&&!Flags[3]&&!Flags[9]?138:380;
 public int H=>14+(Flags[0]?43:0)+(Flags[2]?30:0)+(Flags[3]?30:0)+(Flags[3]&&Flags[8]?28:0)+(Flags[9]?47:0);
}
partial class Dashboard {
 internal HudStyle style=new();
 static readonly string[] Faces=["Nunito","Segoe UI","Consolas","Arial"];
 static string HudFile=>Path.Combine(Path.GetDirectoryName(Pref),"overlay.json");
 void BuildHudEditor(){
 if(!preview&&!trayTest)try{var s=JsonSerializer.Deserialize<HudStyle>(File.ReadAllText(HudFile));if(s?.Valid()==true)style=s;}catch{}
 var top=Row();hudButton=Btn(top,"Увімкнути оверлей",ToggleHud,true);
 keyStatus=Line("Ctrl + Shift + F10   •   Показати / приховати",10,Ice,top);
 keyStatus.Margin=new Padding(14,15,2,2);
 var grid=new TableLayoutPanel{Height=240,Dock=DockStyle.Top,ColumnCount=2,RowCount=1,Margin=new Padding(3,8,3,6)};
 grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,54));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,46));page.Controls.Add(grid);
 var canvas=new Canvas{Dock=DockStyle.Fill,Margin=new Padding(0,0,10,0)};grid.Controls.Add(canvas,0,0);
 canvas.Paint+=(_,e)=>{
 var g=e.Graphics;var rect=canvas.ClientRectangle;if(rect.Width<2||rect.Height<2)return;
 using var bg=new LinearGradientBrush(rect,Color.FromArgb(37,52,75),Color.FromArgb(65,35,55),25f);g.FillRectangle(bg,rect);
 using var lines=new Pen(Color.FromArgb(24,Color.White));for(int i=-rect.Height;i<rect.Width;i+=20)g.DrawLine(lines,i,rect.Height,i+rect.Height,0);
 float unit=canvas.Height/240f;
 TextAt(g,"ПРИКЛАД    /    "+style.Scale+"%",12,7,12*unit,Color.White,true);
 using var img=new Bitmap(style.W*2,style.H*2);using var gr=Graphics.FromImage(img);gr.Clear(style.Ink(0));gr.ScaleTransform(2,2);
 int peak=2535;PaintHud(gr,144,false,"DirectX  •  Гра",ref peak,true);
 float fit=Math.Min((rect.Width-18f)/style.W,(rect.Height-36*unit)/style.H);
 float z=Math.Min(fit,unit*style.Scale/135f);if(z<=0)return;
 int w=(int)(style.W*z),h=(int)(style.H*z);
 using var attrs=new ImageAttributes();attrs.SetColorMatrix(new ColorMatrix{Matrix33=style.Alpha/100f});
 g.DrawImage(img,new Rectangle((rect.Width-w)/2,(int)(14*unit)+(rect.Height-h)/2,w,h),0,0,img.Width,img.Height,GraphicsUnit.Pixel,attrs);
 };
 var controls=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,BackColor=Card,Padding=new Padding(9)};grid.Controls.Add(controls,1,0);
 ComboBox Choice(string[] choices,int idx){
 var box=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Bg,ForeColor=Color.White};
 box.Items.AddRange(choices);box.SelectedIndex=idx;controls.Controls.Add(box);return box;}
 position=Choice(["Зліва вгорі","Справа вгорі","Зліва внизу","Справа внизу"],style.Corner);
 var face=Choice(Faces,style.FontId);
 var bold=new CheckBox{Text="Напівжирний шрифт",Checked=style.Bold,AutoSize=true};controls.Controls.Add(bold);
 bool syncing=false;
 var persist=new System.Windows.Forms.Timer{Interval=350};
 void Save(){
 persist.Stop();if(preview||trayTest)return;
 try{Directory.CreateDirectory(Path.GetDirectoryName(HudFile));File.WriteAllText(HudFile+".tmp",JsonSerializer.Serialize(style));File.Move(HudFile+".tmp",HudFile,true);}
 catch(Exception e){keyStatus.Text="Не вдалося зберегти";Log(e.Message);}
 }
 persist.Tick+=(_,_)=>Save();FormClosed+=(_,_)=>{if(persist.Enabled)Save();persist.Dispose();};
 void Change(){
 if(syncing)return;
 if(hud!=null)hud.Corner=style.Corner;
 canvas.Invalidate();persist.Stop();persist.Start();
 }
 position.SelectedIndexChanged+=(_,_)=>{style.Corner=position.SelectedIndex;Change();};
 face.SelectedIndexChanged+=(_,_)=>{style.FontId=face.SelectedIndex;Change();};
 bold.CheckedChanged+=(_,_)=>{style.Bold=bold.Checked;Change();};
 RgbSlider Slider(string name,int min,int max,int value,Action<int> update){
 var label=Line(name+"   "+value+"%",10,Muted,controls);label.Margin=new Padding(3,1,3,0);
 var bar=new RgbSlider{Minimum=min,Maximum=max,Value=value,Dock=DockStyle.Top,Height=24,Margin=new Padding(3,0,3,1)};
 controls.Controls.Add(bar);bar.ValueChanged+=(_,_)=>{update(bar.Value);label.Text=name+"   "+bar.Value+"%";Change();};return bar;}
 var zoom=Slider("Масштаб",70,160,style.Scale,x=>style.Scale=x);
 var opacity=Slider("Непрозорість",25,100,style.Alpha,x=>style.Alpha=x);
 Line("Кольори",11,Muted,page,true);
 var palette=Row();var swatches=new List<Button>();
 void Repaint(){for(int i=0;i<swatches.Count;i++){swatches[i].BackColor=style.Ink(i);swatches[i].ForeColor=style.Ink(i).GetBrightness()>.53?Bg:Color.White;}}
 foreach(string label in new[]{"Фон","Текст","FPS","CPU","GPU","RAM"}){
 int index=swatches.Count;
 var b=Btn(palette,label,()=>{using var pick=new ColorDialog{FullOpen=true,Color=style.Ink(index)};if(pick.ShowDialog(this)!=DialogResult.OK)return;style.Colors[index]=pick.Color.ToArgb()&0xffffff;Repaint();Change();});
 b.AutoSize=false;b.Size=new Size(104,40);swatches.Add(b);}
 Repaint();
 Line("Показники",11,Muted,page,true);
 var boxes=new List<CheckBox>();var line=Row();
 foreach(var label in new[]{"FPS","Назва гри","CPU","GPU","Температура","Частота","Вати","Завантаження","Пік / макс. GPU","RAM"}){
 int i=boxes.Count;if(i==5)line=Row();
 var b=new CheckBox{Text=label,Checked=style.Flags[i],AutoSize=true,Margin=new Padding(5,5,15,5)};
 boxes.Add(b);line.Controls.Add(b);
 b.CheckedChanged+=(_,_)=>{if(syncing)return;style.Flags[i]=b.Checked;if(!style.Valid()){b.Checked=true;return;}Change();};
 }
 var presets=Row();
 void Set(HudStyle next){
 syncing=true;style=next;face.SelectedIndex=style.FontId;position.SelectedIndex=style.Corner;bold.Checked=style.Bold;
 zoom.Value=style.Scale;opacity.Value=style.Alpha;for(int i=0;i<boxes.Count;i++)boxes[i].Checked=style.Flags[i];
 Repaint();syncing=false;Change();}
 Btn(presets,"Лише FPS",()=>{style.Flags=new bool[10];style.Flags[0]=true;Set(style);});
 Btn(presets,"Компактний",()=>{style.Flags=[true,false,true,true,true,false,false,true,false,false];Set(style);});
 Btn(presets,"Усі показники",()=>{style.Flags=new HudStyle().Flags;Set(style);});
 Btn(presets,"Скинути вигляд",()=>Set(new()));
 Line("Вигляд зберігається автоматично. Якщо гра приховує панель, виберіть «На весь екран без рамок».",10,Muted,page);
 }
 internal void PaintHud(Graphics g,double? fps,bool failed,string app,ref int peak,bool demo=false){
 var s=style;var f=s.Flags;bool ok=demo||Environment.TickCount64-tempTime<3500&&tempTime!=0;
 string V(double? value,string unit)=>ok&&value.HasValue?value.Value.ToString("0")+unit:"—";
 if(!demo&&ok&&gpuMHz.HasValue)peak=Math.Max(peak,gpuMHz.Value);
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 using var family=s.FontId==0?null:new FontFamily(Faces[s.FontId]);
 void T(string text,int x,int y,int width,int size,int ink){
 using var font=new Font(family??Typography.Face,size,s.Bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
 using var brush=new SolidBrush(s.Ink(ink));using var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap,LineAlignment=StringAlignment.Center};
 g.DrawString(text,font,brush,new RectangleF(x,y,width,size+10),fmt);}
 using var edge=new SolidBrush(s.Ink(2));g.FillRectangle(edge,0,0,4,s.H);
 int y=7;
 if(f[0]){T(fps?.ToString("0")??"—",12,y,84,29,2);T("FPS",92,y+7,45,15,1);
 if(f[1])T(failed?"ETW • потрібні права":app,144,y+7,225,14,1);y+=43;}
 void Meter(int i,string title,double? temp,double? clock,double? watts,double? load){
 if(!f[i])return;
 T(title,13,y,58,15,i+1);var parts=new List<string>();
 if(f[4])parts.Add(V(temp," °C"));if(f[5])parts.Add(i==2&&ok?CpuClock.Display(clock):V(clock," МГц"));if(f[6])parts.Add(V(watts," Вт"));if(f[7])parts.Add(V(load,"%"));
 int x=74;foreach(string part in parts){int w=part.Contains("Гц")?97:part.Contains("Вт")?72:69;T(part,x,y,w,14,1);x+=w;}y+=30;}
 Meter(2,"CPU",demo?68:cpuC,demo?4260:cpuMHz,demo?42:cpuWatts,demo?31:cpuLoad);
 Meter(3,"GPU",demo?62:rtxC,demo?2370:gpuMHz,demo?95:gpuWatts,demo?98:gpuLoad);
 if(f[3]&&f[8]){T("Пік  "+(peak>0?peak+" МГц":"—"),13,y,175,14,4);T("Макс.  "+V(demo?3090:gpuLimit," МГц"),196,y,173,14,1);y+=28;}
 if(f[9])try{
 var m=demo?new MemoryInfo{total=16UL<<30,available=6UL<<30,load=63}:Ram();
 T("RAM",13,y,58,15,5);T(Gb(m.total-m.available)+" / "+Gb(m.total),74,y,220,15,1);T(m.load+"%",300,y,70,15,5);
 using var rail=new SolidBrush(Color.FromArgb(65,s.Ink(1)));using var fill=new SolidBrush(s.Ink(5));
 g.FillRectangle(rail,16,y+33,348,4);g.FillRectangle(fill,16,y+33,3.48f*m.load,4);
 }catch{}
 }
}



