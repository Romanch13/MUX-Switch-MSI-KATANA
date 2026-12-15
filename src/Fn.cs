using System.Management;

partial class Dashboard{
 static readonly string[] labels=["Esc   Fn Lock","F1   Звук","F2   Тихіше","F3   Голосніше","F4   Тачпад","F5   Мікрофон","F6   Bluetooth","F7   Профілі","F8   Підсвітка","F9   Яскравість −","F10   Яскравість +","F11   Дисплеї","↑   Cooler Boost","↓   Приціл","←   Пуск / пауза","→   Екран"];
 static readonly string mapFile=Path.ChangeExtension(Pref,"json");
 Dictionary<uint,int> bindings=new();
 Action<uint> observe;

 void InitFn(){
 if(!preview&&!trayTest&&File.Exists(mapFile))try{
 var map=System.Text.Json.JsonSerializer.Deserialize<Dictionary<uint,int>>(File.ReadAllText(mapFile));
 foreach(var p in map)if(p.Value>=0&&p.Value<labels.Length&&p.Value!=7&&p.Key!=0x22001D)bindings[p.Key]=p.Value;
 }catch(Exception e){Log(e.Message);}
 }
   void KeyMap(){
 using var f=new Form{Text="Katana   /   Fn",BackColor=Bg,ForeColor=Color.White,Font=Font,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(710,570),AutoScaleMode=AutoScaleMode.Dpi,AutoScaleDimensions=new SizeF(96,96)};
 var box=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),AutoScroll=true};f.Controls.Add(box);
 Line("КЛАВІШІ    /    MS-17L7",14,Color.White,box);
 Line("Оберіть рядок і натисніть комбінацію. Для подій MSI доступна прив’язка анімації. Дії Windows і прошивки залишаються активними.",10,Muted,box).MaximumSize=new Size(610,0);
 var list=new ListBox{BackColor=Card,ForeColor=Color.White,Size=new Size(610,265),BorderStyle=BorderStyle.None};box.Controls.Add(list);box.SetFlowBreak(list,true);
 var status=Line(fn.Checked?"Очікування події MSI":"Спочатку увімкніть Fn у головному вікні",10,Muted,box);
 box.SetFlowBreak(status,true);
 uint? signal=null;
 void Render(int selected){
 list.Items.Clear();
 for(int i=0;i<labels.Length;i++)list.Items.Add("  Fn + "+labels[i]+"     "+(i==7?"• профіль Katana":(i is 0 or 5 or 12 or 13?"• MSI   ":"")+string.Join(" ",bindings.Where(p=>p.Value==i).Select(p=>"• "+p.Key.ToString("X")))));
 list.SelectedIndex=selected;
 }
 Render(0);
 list.SelectedIndexChanged+=(_,_)=>{signal=null;status.Text="Очікування події MSI";};
 observe=c=>{signal=c;status.Text="Сигнал MSI   •   "+c.ToString("X");};
 void Save(){
 int n=list.SelectedIndex;Directory.CreateDirectory(Path.GetDirectoryName(mapFile));File.WriteAllText(mapFile,System.Text.Json.JsonSerializer.Serialize(bindings));Render(n);status.Text="Збережено";
 }
 Btn(box,"Перегляд",()=>osd.Pop(labels[list.SelectedIndex],"Демонстрація",1));
 Btn(box,"Прив’язати",()=>{if(signal is uint c&&NativeFn(c)<0&&list.SelectedIndex!=7){bindings[c]=list.SelectedIndex;Save();}else status.Text="Потрібна вільна подія MSI. F7 зарезервована.";},true);
 Btn(box,"Скинути рядок",()=>{foreach(var k in bindings.Where(p=>p.Value==list.SelectedIndex).Select(p=>p.Key).ToArray())bindings.Remove(k);Save();});
 try{f.ShowDialog(this);}finally{observe=null;}
 }
}
sealed class AimWindow:Form{
 protected override bool ShowWithoutActivation=>true;
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80|0x20|0x80000;return p;}}
 public AimWindow(){
 BackColor=TransparencyKey=Color.Magenta;TopMost=true;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Size=new Size(41,41);
 }
 protected override void OnPaint(PaintEventArgs e){
 using var pen=new Pen(Color.Lime,2);
 for(int i=-1;i<=1;i+=2){e.Graphics.DrawLine(pen,20+i*4,20,20+i*14,20);e.Graphics.DrawLine(pen,20,20+i*4,20,20+i*14);}
 }
 public void Toggle(){if(Visible){Hide();return;}var b=Screen.PrimaryScreen.Bounds;Location=new Point(b.Left+b.Width/2-20,b.Top+b.Height/2-20);Show();}
}
partial class Dashboard{
 readonly AimWindow aim=new();
 long lastSignal=-10000;
 uint lastCode;
 public static int NativeFn(uint c)=>c switch{0x220051=>13,0x220004=>12,0x220078=>6,0x220019=>5,0x22005C=>0,0x22001D=>7,_=>-1};
 public static bool AnimateKey(int key)=>key is 4 or 5 or 6 or 7;
 void Signal(uint code,long time){
 if(code==0x22000B)return;
 int key=NativeFn(code);
 bool repeat=code==lastCode&&time-lastSignal<(key is 5 or 6?450:180);lastSignal=time;lastCode=code;
 if(repeat)return;
 if(observe!=null){observe(code);return;}
 if(key is 5 or 6){DeviceKey(key==6);return;}
 if(profileBusy||changing||busy)return;
 if(code==0x220051&&Enabled){aim.Toggle();return;}
 if(key<0)key=bindings.GetValueOrDefault(code,-1);
 if(AnimateKey(key)&&key is not (5 or 6))osd.Pop(labels[key],"Fn   •   Сигнал MSI",1);
 }
}

