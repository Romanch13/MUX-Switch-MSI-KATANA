using System.Text.Json;
partial class Dashboard{
 internal record Theme(string Name,string[] Colors,int Level,int Effect,int Period,int[] Zones=null,bool Reverse=false){
 public override string ToString()=>Name;
 public Color[] Palette(){
 var c=Colors.Select(x=>ColorTranslator.FromHtml("#"+x)).ToArray();
 return c;
 }
  public bool Valid(int count)=>Name is {Length:>0 and <=60}&&(count==4&&Colors?.Length==4)&&Colors.All(x=>x!=null&&x.Length==6&&x.All(Uri.IsHexDigit))&&Level>=(1)&&Level<=100&&Period is >=1 and <=10&&(Effect is >=0 and <=5)&&(Zones==null?Effect!=5:Zones.Length==4&&Zones.All(v=>v is >=0 and <=3));
 }
 internal static Theme[] Library(){
 Theme Make(string name,string palette,int level,int effect=1,int seconds=4){
 var c=palette.Split(' ');
 return new(name,c,level,effect,seconds);}
 Theme[] basic=[
  Make("Робота  •  Денне світло","DDEBFF E8F2FF E8F2FF DDEBFF",55),
 Make("Робота  •  Фокус","63DECF 80C4FF 80C4FF 63DECF",38),
 Make("Вечір  •  Бурштин","FF8833 FFAB50 FFAB50 FF8833",25),
 Make("Ніч  •  Тиха кімната","FF311C BF2616 BF2616 A51910",12),
 Make("Ігри  •  Катана","FF1536 FF3658 FFFFFF FF1536",95),
 Make("Ігри  •  Лід","00DCFF 007BFF 475AFF BA82FF",80),
 Make("Океан","0960E9 15BDFF 26FFE1 00A8BB",65,2,6),
 Make("Пульс","FF1028 FF4040 FF1028 FF4040",85,2,3),
 Make("Сутінки","7026FF EF52BB FF695A FFAD33",70,3,9),
 Make("Спектр","FF3040 40FF48 009AFF B840FF",90,3,5),
 Make("Полярне сяйво","00BF97 26FFCE 0099FF 8945FF",82,4,7),
 Make("Полум’я","9A0F00 FF3500 FF9300 FFCC30",92,4,3),
 Make("Без підсвітки","000000 000000 000000 000000",1,0)];
 Theme[] more=[
  ..new[]{0,1,2,3,4,5}.SelectMany(i=>new[]{(2,4),(3,8),(4,6)}.Select(e=>basic[i] with{Effect=e.Item1,Period=e.Item2})),
  ..new[]{6,7}.SelectMany(i=>new[]{(3,8),(4,6)}.Select(e=>basic[i] with{Effect=e.Item1,Period=e.Item2}))];
 return [..basic,..more];
 }
 void Themes(Control parent,Func<Theme> capture,Action<Theme> choose){
 var line=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Top,Margin=new Padding(1,2,1,6)};parent.Controls.Add(line);
 var pick=new ComboBox{Width=345,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Card,ForeColor=Color.White,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=30,Margin=new Padding(3,8,7,3),MaxDropDownItems=8,IntegralHeight=false,AccessibleName="Профіль RGB"};
 void SizeProfiles(){
 pick.DropDownHeight=pick.ItemHeight*pick.MaxDropDownItems+2;
 pick.DropDownWidth=Math.Max(pick.Width,420*pick.DeviceDpi/96);
 }
 pick.HandleCreated+=(_,_)=>SizeProfiles();
 pick.DpiChangedAfterParent+=(_,_)=>SizeProfiles();
 line.Controls.Add(pick);
 var kinds=new[]{"Вимкнено","Статика","Дихання","Цикл","Хвиля","Зони"};
 pick.DrawItem+=(_,e)=>{
 if(e.Index<0)return;var t=(Theme)pick.Items[e.Index];e.DrawBackground();
 var textArea=new Rectangle(e.Bounds.Left+3,e.Bounds.Top,Math.Max(1,e.Bounds.Width-70),e.Bounds.Height);
 TextRenderer.DrawText(e.Graphics,t.Name+(t.Effect<=1?"":"   /   "+kinds[t.Effect]),e.Font,textArea,e.ForeColor,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
 var palette=t.Palette();for(int i=0;i<palette.Length;i++){using var b=new SolidBrush(palette[i]);e.Graphics.FillRectangle(b,e.Bounds.Right-5-14*(palette.Length-i),e.Bounds.Top+6,12,17);}
 };
 foreach(var t in Library())pick.Items.Add(t);
 pick.SelectionChangeCommitted+=(_,_)=>{if(pick.SelectedItem is Theme t)choose(t);};
 Btn(line,"Зберегти…",()=>{
 using var d=new SaveFileDialog{Filter="Katana RGB (*.json)|*.json",FileName="Keyboard.json"};
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 var theme=capture() with{Name=Path.GetFileNameWithoutExtension(d.FileName)};
 if(!theme.Valid(4)){MessageBox.Show(this,"Перевірте назву та параметри профілю.");return;}
 File.WriteAllText(d.FileName,JsonSerializer.Serialize(theme,new JsonSerializerOptions{WriteIndented=true}));pick.SelectedIndex=pick.Items.Add(theme);
 });
 Btn(line,"Відкрити…",()=>{
 using var d=new OpenFileDialog{Filter="Katana RGB (*.json)|*.json"};
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 try{
 if(new FileInfo(d.FileName).Length>8192)throw new IOException();
 var t=JsonSerializer.Deserialize<Theme>(File.ReadAllText(d.FileName));
 if(t==null||!t.Valid(4))throw new IOException();
 pick.SelectedIndex=pick.Items.Add(t);choose(t);
 }catch{MessageBox.Show(this,"Цей файл не підходить для вибраного пристрою.");}
 });
 pick.SelectedIndex=0;choose((Theme)pick.Items[0]);
 }
 internal static Color PreviewColor(Color[] c,int effect,int level,double phase,int zone){
 phase-=Math.Floor(phase);
 double a=effect==0?0:level/100d;
 if(effect==2)a*=.5-.5*Math.Cos(phase*2*Math.PI);
 double at=effect<3?zone:(phase*c.Length+(effect==4?zone:0))%c.Length;
 int index=(int)at;double u=at-index;
 Color p=c[index],q=c[(index+1)%c.Length];
 int Blend(int x,int y)=>(int)Math.Clamp(Math.Round((x+(y-x)*u)*a),0,255);
 return Color.FromArgb(Blend(p.R,q.R),Blend(p.G,q.G),Blend(p.B,q.B));
 }
}







