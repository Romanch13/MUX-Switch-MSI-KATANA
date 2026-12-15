using System.Diagnostics;
using System.Security.Principal;
partial class Dashboard{
 static readonly string Pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Katana6","fn.txt");
 static readonly string Link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Katana 6.lnk");
 static bool AtLogin=>Environment.GetCommandLineArgs().Contains("--startup");
 bool restoreKeys,loading;
 static bool ElevateLogin(){
 if(!AtLogin&&Environment.GetCommandLineArgs().Length!=1)return false;
 if(new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))return false;
 try{
 Process.Start(new ProcessStartInfo(Environment.ProcessPath,AtLogin?"--startup":""){WorkingDirectory=AppContext.BaseDirectory,UseShellExecute=true,Verb="runas"});
 }catch(System.ComponentModel.Win32Exception e)when(e.NativeErrorCode==1223){
 return !AtLogin;
 }catch(Exception e){MessageBox.Show(e.Message,"Katana");return !AtLogin;}
 return true;
 } void Settings(){
 var panel=Row(true);
 var auto=new CheckBox{Text="Запуск із Windows",Margin=new Padding(8,10,26,8),AutoSize=true,Checked=File.Exists(Link)};
 panel.Controls.Add(auto);
 auto.Click+=(_,_)=>{
 try{
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(Link);
 if(auto.Checked){
 if(File.Exists(Link))throw new IOException("Ярлик уже існує.");
 link.TargetPath=Environment.ProcessPath;link.Arguments="--startup";link.WorkingDirectory=AppContext.BaseDirectory;link.Save();
 }else{
 if(!string.Equals((string)link.TargetPath,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))throw new IOException("Ярлик іншої копії Katana.");
 File.Delete(Link);}
 Log(auto.Checked?"Запуск після входу у Windows. Підтвердьте UAC.":"Автозапуск вимкнено.");
 }catch(Exception e){Log(e.Message);}
 auto.Checked=File.Exists(Link);
 };
 panel.Controls.Add(fn);Btn(panel,"Карта Fn",KeyMap);
 panel.Controls.Add(reset);
 fn.CheckedChanged+=(_,_)=>{
 if(loading||!fn.Enabled||preview||trayTest)return;
 try{Directory.CreateDirectory(Path.GetDirectoryName(Pref));File.WriteAllText(Pref,fn.Checked?"1":"0");}
 catch(Exception e){Log(e.Message);}
 };
 restoreKeys=!preview&&!trayTest;
 }
 void LoadFn(){
 if(!restoreKeys||!fn.Enabled)return;
 restoreKeys=false;loading=true;
 try{if(File.Exists(Pref)&&File.ReadAllText(Pref)=="1")fn.Checked=true;}
 catch(Exception e){Log(e.Message);}finally{loading=false;}
 }
 public static string ModePath(string target){
 var root=Path.Combine(AppContext.BaseDirectory,"MODE");
 var dir=Path.Combine(root,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
 Directory.CreateDirectory(dir);
 return Path.Combine(dir,target switch{"Discrete"=>"DSCRETE.kmux","Hybrid"=>"HYBRID.kmux",_=>throw new ArgumentException()});
 }
 Action refreshLighting;
 bool rgbWriting;
 void Lighting(){
 var stack=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Top,ColumnCount=1,Padding=new Padding(5)};
 page.Controls.Add(stack);
  FlowLayoutPanel Bar(){var r=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,Padding=new Padding(2)};stack.Controls.Add(r);return r;}
 var status=Line("Перевірка клавіатури…",10,Ice,stack);
 var rack=new Panel{Height=57,Dock=DockStyle.Top};stack.Controls.Add(rack);
 var board=new Canvas{Dock=DockStyle.Top,Height=98,BackColor=Card,Cursor=Cursors.Hand};
 stack.Controls.Add(board);
 Line("Оберіть зону клавіатури або натисніть колір під нею",10,Muted,stack); var zones=Bar();Color[] colors=[Color.Crimson,Color.DarkOrange,Color.DeepSkyBlue,Color.MediumPurple];
 var buttons=new List<Button>();
 void PaintKeys(){board.Invalidate();for(int i=0;i<4;i++){buttons[i].BackColor=colors[i];buttons[i].ForeColor=(colors[i].R*299+colors[i].G*587+colors[i].B*114)>145000?Color.Black:Color.White;buttons[i].Text=$"Зона {i+1}\n{ColorTranslator.ToHtml(Color.FromArgb(colors[i].ToArgb()))}";}}
 for(int i=0;i<4;i++){int index=i;var b=Btn(zones,"",()=>{using var pick=new ColorDialog{FullOpen=true,Color=colors[index]};if(pick.ShowDialog(this)==DialogResult.OK){colors[index]=pick.Color;PaintKeys();}});b.AutoSize=false;b.Size=new Size(160,74);buttons.Add(b);}
 PaintKeys();
 var individual=Bar();
 var combos=buttons.Select(btn=>{
 var box=new ComboBox{Width=btn.Width,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Card,ForeColor=Color.White,Margin=btn.Margin};
 box.Items.AddRange(["Вимкнути","Статика","Дихання","Цикл кольорів"]);box.SelectedIndex=1;
 box.SelectedIndexChanged+=(_,_)=>board.Invalidate();individual.Controls.Add(box);return box;}).ToArray();
 var presets=Bar();Btn(presets,"Один колір",()=>{Array.Fill(colors,colors[0]);PaintKeys();});
 var effects=new ComboBox{Width=280,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Card,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
 effects.Items.AddRange(["Вимкнути","Статичний колір","Дихання","Цикл кольорів","Хвиля","Окремі ефекти зон"]);effects.SelectedIndex=1;presets.Controls.Add(effects);
 var reverse=new CheckBox{Text="Зворотна хвиля",AutoSize=true};presets.Controls.Add(reverse);
 RgbSlider Range(string name,int max,int value,string unit){var row=Bar();var label=Line(name,10,Muted,row);label.AutoSize=true;label.MinimumSize=new Size(194,32);label.TextAlign=ContentAlignment.MiddleLeft;var t=new RgbSlider{Minimum=1,Maximum=max,Value=value,Width=390,AutoSize=false,Height=32};row.Controls.Add(t);t.ValueChanged+=(_,_)=>label.Text=name+"   "+t.Value+unit;label.Text=name+"   "+value+unit;return t;}
 var level=Range("Яскравість",100,80,"%");var speed=Range("Період",10,3," с");
 var actions=Bar();var apply=Btn(actions,"Застосувати RGB",()=>{},true);
 Btn(actions,"Перевірити підключення",()=>refreshLighting());
 var msg=Line("Попередній перегляд. Кольори зміняться після застосування.",10,Muted,stack);
 void EffectChanged(){
 individual.Visible=effects.SelectedIndex==5;reverse.Visible=effects.SelectedIndex==4;bool enabled=effects.SelectedIndex>0;
 level.Enabled=enabled;speed.Enabled=effects.SelectedIndex>=2;
 board.Invalidate();
 }
 effects.SelectedIndexChanged+=(_,_)=>EffectChanged();level.ValueChanged+=(_,_)=>board.Invalidate();EffectChanged();
 Theme Capture()=>new Theme("MSI",colors.Select(c=>c.ToArgb().ToString("X8")[2..]).ToArray(),level.Value,effects.SelectedIndex,speed.Value,combos.Select(b=>b.SelectedIndex).ToArray(),reverse.Checked);
 void Choose(Theme t){
 colors=t.Palette();level.Value=t.Level;speed.Value=t.Period;effects.SelectedIndex=t.Effect;
 for(int i=0;i<4;i++)combos[i].SelectedIndex=t.Zones?[i]??1;
 reverse.Checked=t.Reverse;PaintKeys();}
 Themes(rack,Capture,Choose);
 var slots=Bar();stack.Controls.SetChildIndex(slots,1);
 string folder=Path.Combine(Path.GetDirectoryName(Pref),"Lighting");
 int slot=1;
 string SlotFile()=>Path.Combine(folder,slot+".json");
 Theme initial=Capture();
 Theme saved=initial;
 var tabs=new List<Button>();
 void SelectSlot(int n){
 try{
 string path=Path.Combine(folder,n+".json");
 var t=File.Exists(path)?System.Text.Json.JsonSerializer.Deserialize<Theme>(File.ReadAllText(path)):initial;
 if(t==null||!t.Valid(4))throw new InvalidDataException();
 slot=n;saved=t;Choose(t);
 for(int j=0;j<tabs.Count;j++)tabs[j].BackColor=j==n-1?Color.Crimson:Card;
 msg.Text="Профіль "+n+"   /   Попередній перегляд";
 }catch(Exception e){msg.Text=e.Message;}
 }
 for(int i=1;i<=3;i++){int n=i;tabs.Add(Btn(slots,"Профіль "+i,()=>SelectSlot(n)));}
 Btn(slots,"Зберегти",()=>{
 try{var t=Capture();Directory.CreateDirectory(folder);File.WriteAllText(SlotFile(),System.Text.Json.JsonSerializer.Serialize(t));saved=t;msg.Text="Збережено профіль "+slot;}
 catch(Exception e){msg.Text=e.Message;}});
 Btn(slots,"Скасувати",()=>{Choose(saved);msg.Text="Зміни в редакторі скасовано.";});
 SelectSlot(1); var phase=new RgbPhase(speed.Value);speed.ValueChanged+=(_,_)=>phase.Change(speed.Value);
 var anim=new System.Windows.Forms.Timer{Interval=33};
 void Animate()=>anim.Enabled=board.Visible&&WindowState!=FormWindowState.Minimized&&effects.SelectedIndex>=2;
 anim.Tick+=(_,_)=>board.Invalidate();board.VisibleChanged+=(_,_)=>Animate();Resize+=(_,_)=>Animate();effects.SelectedIndexChanged+=(_,_)=>Animate();FormClosed+=(_,_)=>anim.Dispose();
 board.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)buttons[Math.Clamp((e.X-14)*4/Math.Max(1,board.Width-28),0,3)].PerformClick();};
 board.Paint+=(_,e)=>{
 var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 double stamp=phase.Value;
 float dx=(board.Width-28)/20f,dy=(board.Height-22)/5f;
 for(int y=0;y<5;y++)for(int x=0;x<20;x++){
 int a=effects.SelectedIndex==0?0:level.Value;
 int mode=effects.SelectedIndex==5?combos[x/5].SelectedIndex:effects.SelectedIndex;var col=PreviewColor(colors,mode,level.Value,mode==4&&reverse.Checked?-stamp:stamp,x/5);
 using var pen=new Pen(a==0?Color.DimGray:col,1.7f);
 using var glow=new SolidBrush(Color.FromArgb(52,col));
 float left=16+x*dx,top=13+y*dy;
 g.FillRectangle(glow,left,top,dx-5,dy-5);g.DrawRectangle(pen,left,top,dx-5,dy-5);
 }
 };
 refreshLighting=()=>{
 string probe=Rgb.Probe();bool match=state?.Model==State.ModelId&&state.Board==State.BoardId;
 apply.Enabled=probe.StartsWith("MSI Mystic Light")&&match&&!rgbWriting;
 status.ForeColor=apply.Enabled?Ice:Color.Salmon;
 status.Text=probe+(match?"":"   •   Очікування підтвердження моделі");
 };
 apply.Click+=async(_,_)=>{
 if(rgbWriting||!apply.Enabled||state?.Model!=State.ModelId||state.Board!=State.BoardId)return;
 rgbWriting=true;stack.Enabled=false;
 try{var theme=Capture();await Task.Run(()=>Rgb.Apply(theme));msg.Text="Контролер відповів. Перевірте кольори на клавіатурі.";}
 catch(Exception e){msg.Text=e.Message;}
 finally{rgbWriting=false;if(!IsDisposed){stack.Enabled=true;refreshLighting();}}
 };
 }
}











