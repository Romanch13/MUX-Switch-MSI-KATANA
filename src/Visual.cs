using System.Drawing.Drawing2D;
sealed class Canvas:Panel{public Canvas(){DoubleBuffered=true;ResizeRedraw=true;}}
partial class Dashboard{
 static readonly Color Red=Color.FromArgb(255,66,87),Ice=Color.FromArgb(68,219,218);
 static readonly string[] names=["Огляд","Продуктивність","Вентилятори","Підсвітка RGB","Графіка MUX","Клавіші Fn","Налаштування","Діагностика","Памʼять RAM","Оверлей"];
 static readonly string[] hints=["Стан системи та охолодження","Extreme Performance   /   Balanced   /   Silent","Auto   /   Cooler Boost   /   Власні криві","Клавіатура MSI   /   Кольори та ефекти","Hybrid   /   Discrete","Карта клавіш та анімації","Автозапуск і робота у треї","Обладнання, знімки та журнал","Моніторинг   /   Звільнення памʼяті","Вигляд   /   Показники   /   Розташування"];
 static void TextAt(Graphics g,string s,float x,float y,float size,Color c,bool bold=false){
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 using var font=new Font(Typography.Face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);using var brush=new SolidBrush(c);g.DrawString(s,font,brush,x,y);}
 static void Rotor(Graphics g,float x,float y,float r,Color color,float angle){
 var t=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(r/50,r/50);g.RotateTransform(angle);
 using var p=new Pen(color,1.5f);using var b=new SolidBrush(Color.FromArgb(180,color));
 g.DrawEllipse(p,-49,-49,98,98);
 for(int i=0;i<11;i++){using var blade=new GraphicsPath();blade.AddBezier(0,-12,4,-33,17,-45,28,-33);blade.AddBezier(28,-33,18,-32,7,-22,5,-12);g.FillPath(b,blade);g.RotateTransform(360f/11);}
 g.FillEllipse(b,-9,-9,18,18);g.Restore(t);}
 static void Art(Graphics g,int id,int w){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 using var bg=new LinearGradientBrush(new Point(0,0),new Point(w,0),Color.FromArgb(28,32,43),Color.FromArgb(65,24,38));g.FillRectangle(bg,0,0,w,126);
 var t=g.Save();g.TranslateTransform(w-204,12);
 using var dim=new Pen(Color.FromArgb(45,Red),1);for(int i=-75;i<300;i+=13)g.DrawLine(dim,i,118,i+80,-16);
 using var p=new Pen(Red,3){LineJoin=LineJoin.Round};using var q=new Pen(Color.WhiteSmoke,2);
 switch(id){
 case 0:g.DrawPolygon(q,new Point[]{new(33,14),new(158,14),new(147,82),new(22,82)});g.DrawLines(p,new Point[]{new(5,88),new(157,88),new(144,94),new(18,94)});for(int i=0;i<3;i++)g.DrawLine(p,65+i*15,69,105+i*15,27);break;
 case 1:g.DrawArc(q,48,7,90,90,145,250);g.DrawArc(p,55,14,76,76,145,180);g.DrawLine(p,93,52,127,23);g.DrawEllipse(q,88,47,10,10);break;
 case 2:Rotor(g,64,52,40,Red,0);Rotor(g,140,51,30,Ice,13);break;
 case 3:case 5:for(int i=0;i<12;i++)for(int j=0;j<4;j++){using var pen=new Pen(id==5?(i==7?Red:Color.Silver):new[]{Red,Color.Orange,Ice,Color.MediumPurple}[i/3],2);g.DrawRectangle(pen,25+i*14,22+j*15,10,11);}break;
 case 4:g.DrawRectangle(q,20,19,152,64);Rotor(g,62,51,24,Red,0);Rotor(g,128,51,24,Red,10);g.DrawLine(p,39,89,112,89);break;
 case 6:for(int i=0;i<3;i++){float y=26+24*i,x=i==1?65:119;g.DrawLine(q,34,y,157,y);g.FillEllipse(Brushes.Crimson,x-9,y-9,18,18);g.DrawEllipse(q,x-8,y-8,16,16);}break;
 case 9:g.DrawRectangle(q,17,13,157,79);g.DrawRectangle(p,28,24,80,54);TextAt(g,"FPS",36,27,17,Ice,true);g.DrawLine(q,37,56,94,56);g.DrawLine(p,37,66,79,66);break;
 case 8:g.DrawRectangle(q,15,28,165,52);for(int x=26;x<170;x+=25){g.DrawRectangle(p,x,38,17,29);g.DrawLine(q,x,83,x,89);}break;
 default:g.DrawLines(p,new Point[]{new(10,55),new(46,55),new(60,37),new(79,75),new(93,18),new(113,81),new(130,55),new(169,55)});break;
 }g.Restore(t);TextAt(g,"K A T A N A    /    "+(id+1).ToString("00"),23,15,12,Red,true);TextAt(g,names[id],20,34,30,Color.White,true);TextAt(g,hints[id],23,84,15,Muted);}
 static Canvas Banner(int id){var c=new Canvas{Height=126,Dock=DockStyle.Top,Margin=new Padding(3,3,3,12)};c.Paint+=(_,e)=>{e.Graphics.ScaleTransform(c.Height/126f,c.Height/126f);Art(e.Graphics,id,Math.Max(1,c.Width*126/Math.Max(1,c.Height)));};return c;}
}









