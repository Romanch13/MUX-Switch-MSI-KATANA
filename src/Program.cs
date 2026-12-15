using System.Diagnostics;
using System.Text.Json;
partial class Dashboard:Form{
 static Color Bg=Color.FromArgb(14,17,23),Card=Color.FromArgb(32,39,51),Accent=Color.FromArgb(201,40,59),Muted=Color.FromArgb(174,184,199);
 State state;string target="Discrete";bool busy;
 Label device,details,mode,request,power,components,reason;
 Button hybrid,discrete,scan;
 RichTextBox log;
 TableLayoutPanel page=new(){AutoSize=true,ColumnCount=1,Dock=DockStyle.Top,Padding=new Padding(20)};
 Label Line(string text,int size,Color color,Control parent,bool bold=false){
 var c=new SoftLabel{UseCompatibleTextRendering=true,Text=text,AutoSize=true,ForeColor=color,Font=new Font(Typography.Face,size,bold?FontStyle.Bold:FontStyle.Regular),Margin=new Padding(6,5,6,5),MaximumSize=new Size(810,0)};
 parent.Controls.Add(c);return c;
 }
 FlowLayoutPanel Row(bool panel=false){
 var r=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Fill,BackColor=panel?Card:Bg,Padding=new Padding(panel?9:0),Margin=new Padding(3,5,3,5)};
 page.Controls.Add(r);return r;
 }
 Button Btn(Control r,string caption,Action action,bool red=false){
 var b=new SoftButton{UseCompatibleTextRendering=true,Text=caption,AutoSize=true,Padding=new Padding(10,6,10,6),BackColor=red?Accent:Card,FlatStyle=FlatStyle.Flat,ForeColor=Color.White,Cursor=Cursors.Hand};
 b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>{try{action();}catch(Exception e){Log(e.Message);}};r.Controls.Add(b);return b;
 }
 void Log(string text){log.AppendText($"{DateTime.Now:HH:mm:ss}   {text}\n");log.ScrollToCaret();}
 public Dashboard(bool isPreview=false,bool test=false){preview=isPreview;trayTest=test;
 Text="Katana Control 6.9.8";Font=new Font(Typography.Face,10);BackColor=Bg;ForeColor=Color.White;
 AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;AutoScroll=true;
 StartPosition=FormStartPosition.CenterScreen; ClientSize=new Size(1110,895);MinimumSize=new Size(760,540);
 var side=new Panel{Dock=DockStyle.Left,Width=222,BackColor=Color.FromArgb(21,24,33),AutoScroll=true};
 var body=new Panel{Dock=DockStyle.Fill,AutoScroll=true};Controls.Add(body);Controls.Add(side);body.Controls.Add(page);page.MinimumSize=new Size(760,0);
 var brand=new Canvas{Width=215,Height=91};side.Controls.Add(brand);
 brand.Paint+=(_,e)=>{
 var g=e.Graphics;
 g.ScaleTransform(brand.Width/215f,brand.Height/91f);
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using var crest=new System.Drawing.Drawing2D.GraphicsPath();
 crest.AddPolygon(new PointF[]{new(13,23),new(39,17),new(65,23),new(62,51),new(55,63),new(39,75),new(23,63),new(16,51)});
 using var ruby=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(12,16,54,60),Color.FromArgb(255,47,73),Color.FromArgb(160,0,34),65f);
 g.FillPath(ruby,crest);
 using var rim=new Pen(Color.FromArgb(255,86,99),1.3f);
 g.DrawPath(rim,crest);
 g.FillPolygon(Brushes.White,new PointF[]{new(28,30),new(35,30),new(32,45),new(48,30),new(57,30),new(39,46),new(49,58),new(42,63),new(31,49),new(29,58),new(23,53)});
 using var face=new Font(Typography.Face,24,FontStyle.Bold,GraphicsUnit.Pixel);
 using var small=new Font(Typography.Face,12,FontStyle.Bold,GraphicsUnit.Pixel);
 using var light=new SolidBrush(Muted);
 using var badge=new SolidBrush(Color.FromArgb(76,29,44));
 using var versionInk=new SolidBrush(Color.FromArgb(255,128,144));
 using var align=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 var state=g.Save();g.TranslateTransform(79,16);using var lean=new System.Drawing.Drawing2D.Matrix(1,0,-0.14f,1,0,0);g.MultiplyTransform(lean);
 g.DrawString("KATANA",face,Brushes.White,new RectangleF(0,0,127,34),align);g.Restore(state);
 g.DrawString("CONTROL",small,light,new RectangleF(75,49,69,21),align);
 g.FillPolygon(badge,new Point[]{new(153,49),new(207,49),new(202,70),new(148,70)});
 g.DrawString("6.9.8",small,versionInk,new RectangleF(150,49,55,21),align);
 };
 var tabs=new List<Button>();var groups=new Dictionary<Control,int>();int current=0;
 void Group(int n){foreach(Control c in page.Controls)groups.TryAdd(c,n);}
 var hero=Banner(0);page.Controls.Add(hero);Group(-1);
 device=Line("Зчитування даних…",17,Color.White,page,true);details=Line("",10,Muted,page);
 power=Line("",10,Muted,page);Group(0);
 page.Controls.Add(Chart());Group(-2);
 RamCard();Group(-3);
 var quick=Row();tune=Btn(quick,"Налаштувати вентилятори",()=>Go(2),true);Btn(quick,"Оперативна пам’ять",()=>Go(8));Group(0);
 Inline(true);Group(1);Inline(false);Group(2);Lighting();Group(3);
 Controls5();InstallTray();
 var keys=Row();Btn(keys,"Карта Fn та перевірка",KeyMap,true);Btn(keys,"Тест анімації",()=>osd.Pop("Extreme Performance","Демонстрація • Режим не змінено",1));Line("Fn + F5   Мікрофон     /     Fn + F6   Bluetooth     /     Fn + F7   Профілі     /     Fn + ↓   Приціл",11,Muted,page);Group(5);
 Settings();Line("Хрестик згортає Katana у трей. Для виходу натисніть правою кнопкою на K та виберіть «Закрити Katana».",11,Muted,page);Group(6);
 var top=Row(true);mode=Line("Поточний   —",15,Color.White,top,true);request=Line("Запитаний   —",15,Muted,top);
 var archive=Row();Btn(archive,"Відкрити архів MODE",()=>{var folder=Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"MODE"));Process.Start(new ProcessStartInfo(folder.FullName){UseShellExecute=true});});
 Line("АПАРАТНИЙ MUX     /     Цільовий режим",10,Color.White,page,true);
 var choices=Row();
 hybrid=Btn(choices,"Hybrid",()=>SelectTarget("Hybrid"));discrete=Btn(choices,"Discrete",()=>SelectTarget("Discrete"));
 Btn(choices,"Симулювати",Dry,true);
 live=Btn(choices,"Перемкнути GPU",Switch,true);live.Enabled=false;
 reason=Line("Перевірка сумісності…",10,Color.Salmon,page);
 Group(4);components=Line("Компоненти",10,Muted,page);
 var tools=Row();scan=Btn(tools,"Діагностика",Scan);Btn(tools,"Зберегти знімок",Save);Btn(tools,"Звірити знімок",Compare);
 Btn(tools,"Інструкція",()=>Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"README.md")){UseShellExecute=true}));
 Line("ЖУРНАЛ   /   поточний сеанс",9,Muted,page,true);
 log=new RichTextBox{ReadOnly=true,Height=235,Dock=DockStyle.Top,BackColor=Card,ForeColor=Color.WhiteSmoke,BorderStyle=BorderStyle.None,DetectUrls=false};
 page.Controls.Add(log);
 Group(7);MemoryPanel();Group(8);ConfigureHud();Group(9);
 void Go(int n){
 current=section=n;if(n==3)refreshLighting();body.SuspendLayout();page.SuspendLayout();body.AutoScrollPosition=Point.Empty;
 foreach(var kv in groups)kv.Key.Visible=kv.Value==n||kv.Value==-1||(kv.Value==-2&&n<=2)||(kv.Value==-3&&(n==0||n==8));
 for(int i=0;i<tabs.Count;i++){tabs[i].BackColor=i==n?Color.FromArgb(78,30,44):side.BackColor;tabs[i].ForeColor=i==n?Color.White:Muted;}
 refreshCards?.Invoke();hero.Invalidate();page.ResumeLayout(true);body.ResumeLayout(true);
 }
 hero.Paint+=(_,e)=>{e.Graphics.ResetTransform();e.Graphics.ScaleTransform(hero.Height/126f,hero.Height/126f);Art(e.Graphics,current,Math.Max(1,hero.Width*126/Math.Max(1,hero.Height)));};
 for(int i=0;i<names.Length;i++){int j=i;
 var btn=new SoftButton{UseCompatibleTextRendering=true,Text=" "+(i+1).ToString("00")+"   "+names[i],TextAlign=ContentAlignment.MiddleLeft,Font=new Font(Typography.Face,9,FontStyle.Bold),Location=new Point(8,99+i*55),Size=new Size(206,48),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
 btn.FlatAppearance.BorderSize=0;btn.FlatAppearance.MouseOverBackColor=Color.FromArgb(48,52,66);btn.Click+=(_,_)=>Go(j);tabs.Add(btn);side.Controls.Add(btn);}
 Go(0);
 poll.Tick+=(_,_)=>{if(Visible&&WindowState!=FormWindowState.Minimized)RefreshRam();ReadFans();};
 if(!preview&&!trayTest)poll.Start();
 FormClosed+=(_,_)=>poll.Dispose();
 Shown+=(_,_)=>{var area=Screen.FromControl(this).WorkingArea;Width=Math.Min(Width,area.Width);Height=Math.Min(Height,area.Height);CenterToScreen();if(!trayTest&&!AtLogin)Scan();};
 }
 void SelectTarget(string t){target=t;hybrid.BackColor=t=="Hybrid"?Color.Firebrick:Card;discrete.BackColor=t=="Discrete"?Color.Firebrick:Card;}
 async void Scan(){
 if(busy||changing||profileBusy)return;live.Enabled=tune.Enabled=false;busy=true;scan.Enabled=false;state=null;Log("Читання параметрів Windows та UEFI…");
 try{
 var s=await Task.Run(State.Scan).WaitAsync(TimeSpan.FromSeconds(15));if(IsDisposed)return;
 state=s;tune.Enabled=!attempt;metrics.Text=s.Admin?"Криві задають швидкість у шести температурних зонах контролера.":"Запустіть від адміністратора";device.Text=s.Model+"   /   "+s.Board;details.Text=$"BIOS   {s.Bios}     •     EC   {s.EC}\n{s.GPU}";
 mode.Text="Поточний*    "+s.Active;request.Text="    Запитаний*    "+s.Pending;
 power.Text=$"{(s.AC?"Від мережі":"AC не підтверджено")}    •    Заряд {(s.Charge<0?"?":s.Charge)}%    •    Захист BitLocker {s.Encryption}";
 components.Text=s.Components+"   /   MSI UEFI "+(s.Dual?"✓":"—");
 live.Enabled=!attempt&&!s.Issues().Any()&&s.Ready;live.BackColor=live.Enabled?Accent:Card;live.Text=live.Enabled?"Перемкнути GPU":"Запис заблоковано";reason.Text=live.Enabled?"Експериментальний запис • "+s.Status:"Блокування    /    "+string.Join("   •   ",s.Issues());
 SelectTarget(s.Active=="Hybrid"?"Discrete":"Hybrid");
 Log($"* Оцінка за UEFI, фізичний маршрут не перевірено. {s.Bytes.Length} байт, 0x{s.Attr:X}.");
 if(!s.Admin)Log("Для UEFI закрийте вікно й запустіть EXE від адміністратора.");
 }catch(Exception e){if(!IsDisposed){device.Text="Діагностика недоступна";details.Text=mode.Text=request.Text=power.Text=components.Text="—";reason.Text="Live Switch заблоковано";Log(e is TimeoutException?"Час очікування вичерпано":e.Message);}}
 finally{busy=false;if(!IsDisposed){scan.Enabled=true;Access5();LoadFn();ReadFans();if(section==3)refreshLighting();}}
 }
 State Current()=>state??throw new InvalidOperationException("Спершу завершіть діагностику.");
 void Dry(){
 var s=Current();
 if(!s.Format){
 Log("ДЕМО • синтетичний приклад, поточний стан невідомий.");
 s=new State{Model=State.ModelId,Board=State.BoardId,Bios=State.BiosId,Bytes=new byte[21],Attr=7};s.Bytes[5]=(byte)(target=="Hybrid"?53:48);
 }
 var r=Simulation.Run(s,target);
 Log($"Модель в пам’яті • {s.Active} → {r.Mode}\nЗнімок → перевірка → UEFI → EC → підтвердження\nЖодних системних змін. Сумісність запису не підтверджена.");
 }
 void Save(){
 var s=Current();if(!s.Format)throw new InvalidOperationException("Повний знімок потребує доступного UEFI та сумісного формату.");
 using var d=new SaveFileDialog{Filter="Katana snapshot|*.kmux",FileName=$"Katana-{s.Captured:yyyyMMdd-HHmmss}.kmux",AddExtension=true};
 if(d.ShowDialog()!=DialogResult.OK)return;
 var b=s.Pack();using(var f=new FileStream(d.FileName,FileMode.CreateNew,FileAccess.Write))f.Write(b);
 State.Unpack(File.ReadAllBytes(d.FileName));Log("SHA-256 перевірено • "+d.FileName);
 }
 void Compare(){
 var s=Current();using var d=new OpenFileDialog{Title="Відновлення • перевірити знімок без системного запису",Filter="Katana snapshot|*.kmux"};
 if(d.ShowDialog()!=DialogResult.OK)return;
 using var f=File.OpenRead(d.FileName);if(f.Length>1048576)throw new InvalidDataException("Завеликий файл");
 var b=new byte[f.Length];f.ReadExactly(b);var old=State.Unpack(b);
 Log($"Знімок {old.Captured:u} • SHA-256 збігається. {old.Active} → {s.Active}. UEFI: {(old.Bytes.SequenceEqual(s.Bytes)?"збіг":"різниця або немає доступу")}");
 foreach(var key in old.Settings.Keys.Union(s.Settings.Keys).Where(k=>old.Settings.GetValueOrDefault(k)!=s.Settings.GetValueOrDefault(k)))Log("Відмінність • "+key);
 Log("Звірку завершено. Автозапис вимкнено. Див. Recovery.md.");
 }
 Button live;
 bool changing,attempt;
 async void Switch(){
 if(changing||busy||attempt||state==null)return;
 var s=state;var t=target;
 if(s.Issues().Any()||!s.Ready||s.Active==t){Log("Перемикання заборонено. Перевірте діагностику і ціль.");return;}
 if(MessageBox.Show(this,$"Реальний запит {s.Active} → {t}. Запис UEFI та EC. Автовідкат профілів не діє на MUX. Можливі чорний екран і потреба в сервісі.  Продовжити?","Katana • підтвердження",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 changing=true;attempt=true;Access5();tune.Enabled=false;live.Enabled=scan.Enabled=hybrid.Enabled=discrete.Enabled=false;
 try{
 var file=ModePath(t);var b=s.Pack();using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write)){f.Write(b);f.Flush(true);}
 if(!State.Unpack(File.ReadAllBytes(file)).Bytes.SequenceEqual(s.Bytes))throw new IOException("Помилка знімка");
 using var journal=new StreamWriter(new FileStream(file+".log",FileMode.CreateNew,FileAccess.Write)){AutoFlush=true};
 void Record(string line){journal.WriteLine($"{DateTime.UtcNow:u} {line}");Invoke(()=>Log(line));}
 Record("Знімок перевірено • "+s.Active+" → "+t);
 await Task.Run(()=>Msi.Apply(s,t,Record)); MessageBox.Show(this,"Запит підтверджено. Збережіть роботу, перезавантажте Windows вручну та перевірте режим у діагностиці.","Katana • потрібен перезапуск");
 }catch(Exception e){Log("Зупинено • "+e.Message+". Можливе часткове застосування. Не повторюйте запис.");}
 finally{changing=false;scan.Enabled=true;state=null;reason.Text="Запустіть діагностику. Повторний запис у цьому сеансі вимкнений.";}
 }
 

 [STAThread] static int Main(string[] args){
 ApplicationConfiguration.Initialize();if(ElevateLogin())return 0;
 if(args is ["--tests"] or ["--diagnose"] or ["--rgb-probe"])Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new System.Text.UTF8Encoding(false)){AutoFlush=true});
 try{
 if(args is ["--ram-test"]){using var win=new Form{Opacity=0,Text="Katana RAM test"};win.Show();Application.DoEvents();using var me=Process.GetCurrentProcess();var item=new AppRow(me.Id,me.StartTime.ToUniversalTime().ToFileTimeUtc(),"Katana",me.WorkingSet64);return !Trim(item with{start=0})&&ReleaseRam(true).done==1?0:1;}
 if(args is ["--clock-test"]){
 using var output=new StreamWriter(new FileStream(Path.Combine(AppContext.BaseDirectory,"Clock.txt"),FileMode.CreateNew,FileAccess.Write)){AutoFlush=true};
 CpuClock.Read();output.WriteLine("Base MHz "+CpuClock.Nominal);
 int good=0;
 for(int k=0;k<12;k++){Thread.Sleep(1000);var mhz=CpuClock.Read(out var w,out var load);
 output.WriteLine($"{DateTime.UtcNow:HH:mm:ss.fff} UTC   {CpuClock.Display(mhz)}   {load:F1}%   {w:F1} W");if(mhz.HasValue)good++;}
 CpuClock.Close();return good>=10?0:1;}
 if(args is ["--hud-test"])return HudTest();
 if(args is ["--heat-test"]){
 using var d=new Dashboard(test:true);
 d.Opacity=0;d.ShowInTaskbar=false;
 int rc=1;
 d.Shown+=async (_,_)=>{
 d.Hide();
 try{
 using var file=new StreamWriter(new FileStream(Path.Combine(AppContext.BaseDirectory,"Heat.txt"),FileMode.CreateNew,FileAccess.Write));
 var st=State.Scan();
 if(st.Board!=State.BoardId||st.Model!=State.ModelId||st.Bios!=State.BiosId)return;
 for(int i=0;i<5;i++){
 var data=await Task.Run(()=>{var t=GpuTherm.Nvidia(out var f);return(Msi.CpuTemp(),t,CpuClock.Read(),f);});
 (d.cpuC,d.rtxC,d.cpuMHz,d.gpuMHz)=data;
 d.UpdateHeat(true);
 file.WriteLine($"CPU {d.cpuC} °C {d.cpuMHz} MHz   RTX {d.rtxC} °C {d.gpuMHz} MHz");
 await Task.Delay(1000);
 }
 rc=d.cpuC!=null&&d.rtxC!=null&&d.cpuMHz!=null&&d.gpuMHz!=null?0:1;
 }finally{d.quitting=true;d.Close();}
 };
 Application.Run(d);return rc;
 }
 if(args is ["--temp-test"]){var st=State.Scan();if(st.Board!=State.BoardId||st.Model!=State.ModelId||st.Bios!=State.BiosId)return 2;using var f=new StreamWriter(new FileStream(Path.Combine(AppContext.BaseDirectory,"temperatures.txt"),FileMode.CreateNew,FileAccess.Write)){AutoFlush=true};for(int i=0;i<5;i++){f.WriteLine($"CPU {Msi.CpuTemp()} RTX EC {Msi.RtxTemp()} NVIDIA {GpuTherm.Nvidia()} Intel {GpuTherm.Intel()}");Thread.Sleep(1000);}return 0;}if(args is ["--rpm-test"]){using var file=new StreamWriter(new FileStream(Path.Combine(AppContext.BaseDirectory,"fan-check.txt"),FileMode.CreateNew,FileAccess.Write)){AutoFlush=true};try{for(int i=0;i<4;i++){file.WriteLine(DateTime.Now.ToString("HH:mm:ss")+" "+(i==0?Msi.ReadCooling().Info:Msi.Speeds().ToString()));Thread.Sleep(1000);}return 0;}catch(Exception ex){file.WriteLine(ex.Message);return 1;}}if(args is ["--tray-test"])return TestTray();if(args is ["--rgb-probe"]){Console.WriteLine(Rgb.Probe());return 0;}if(args is ["--tests"]){Console.WriteLine(Simulation.Tests());return 0;}
 if(args is ["--diagnose"] or ["--report"]){var s=State.Scan();var report=JsonSerializer.Serialize(new{s.Model,s.Board,s.Bios,s.EC,s.GPU,s.Encryption,s.Conflict,s.Components,s.Modules,s.Dual,s.Ready,s.Status,s.AC,s.Charge,s.Error,s.Active,s.Pending,s.Admin,s.Attr,Length=s.Bytes.Length},new JsonSerializerOptions{WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
 if(args[0]=="--report"){using var f=new FileStream(Path.Combine(AppContext.BaseDirectory,"ReadOnly.json"),FileMode.CreateNew,FileAccess.Write);f.Write(System.Text.Encoding.UTF8.GetBytes(report));}
 else Console.WriteLine(report);return 0;}
 using var mutex=new Mutex(true,args is ["--preview"]?"KatanaVisualTest":@"Global\KatanaMux17L7",out bool owner);
 using var showSignal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Katana17L7Show");
 if(!owner){if(AtLogin)return 0;if(args.Length==0){showSignal.Set();return 0;}MessageBox.Show("Katana вже працює. Натисніть червону K біля годинника або в прихованих значках.");return 1;}
 if(args is ["--preview"] or ["--fan-preview"]){using var d=new Dashboard(isPreview:true);d.ShowInTaskbar=false;d.Opacity=0;d.Shown+=async (_,_)=>{while(d.busy)await Task.Delay(50);if(args[0]=="--fan-preview"){d.livePreview=true;d.ReadFans();d.poll.Start();await Task.Delay(8500);d.poll.Stop();}using var b=new Bitmap(d.Width,d.Height);d.DrawToBitmap(b,d.ClientRectangle);b.Save("preview.png");foreach(Button btn in d.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<Button>()).Where((_,i)=>i<4||i==6||i>=8)){btn.PerformClick();if(btn.Text.Contains("Вентилятори")){d.pickedFan=3;d.refreshCards();}d.PerformLayout();d.DrawToBitmap(b,d.ClientRectangle);b.Save("tab"+btn.Top+".png");}d.Close();};Application.Run(d);return args[0]=="--fan-preview"&&d.history.Count<4?1:0;}
 using var main=new Dashboard();
 using var listen=new System.Windows.Forms.Timer{Interval=500};
 listen.Tick+=(_,_)=>{if(showSignal.WaitOne(0))main.OpenKatana();};
 listen.Start();
 if(AtLogin){
 using var context=new ApplicationContext();
 main.FormClosed+=(_,_)=>context.ExitThread();
 _=main.Handle;
 main.BeginInvoke(new Action(main.Scan));
 Application.Run(context);
 }else Application.Run(main);
 return 0;
 }catch(Exception e){if(args.Length>0)Console.Error.WriteLine(e.Message);else MessageBox.Show(e.Message);return 1;}
 }
}












































