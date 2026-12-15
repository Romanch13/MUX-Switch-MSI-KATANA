using System.Drawing.Text;
using System.Runtime.InteropServices;
static class Typography {
 static readonly PrivateFontCollection fonts=new();
 static readonly List<byte[]> pinned=new();
 public static readonly FontFamily Face=Load();
 [DllImport("gdi32.dll")]static extern IntPtr AddFontMemResourceEx(IntPtr data,uint size,IntPtr reserved,out uint count);
 static FontFamily Load(){
 try{
 foreach(string style in new[]{"Regular","Bold"}){
 using var stream=typeof(Typography).Assembly.GetManifestResourceStream(style+".ttf");
 int size=checked((int)stream.Length);
 // Both Windows text APIs use the same private faces for the lifetime of the process.
 var data=GC.AllocateArray<byte>(size,pinned:true);
 stream.ReadExactly(data);
 pinned.Add(data);
 var ptr=Marshal.UnsafeAddrOfPinnedArrayElement(data,0);
 if(AddFontMemResourceEx(ptr,(uint)size,IntPtr.Zero,out _)==IntPtr.Zero)throw new InvalidOperationException();
 fonts.AddMemoryFont(ptr,size);
 }
 return fonts.Families.First(f=>f.Name=="Katana Nunito");
 }catch{return new FontFamily("Segoe UI");}
 }
}
sealed class SoftLabel:Label{
 protected override void OnPaint(PaintEventArgs e){
 e.Graphics.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 base.OnPaint(e);
 }
}
sealed class SoftButton:Button{
 protected override void OnPaint(PaintEventArgs e){
 e.Graphics.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
 base.OnPaint(e);
 }
}
