using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Xml;

namespace HamageShot {
 static class PopupMenus {
  // WinForms still uses the dropdown handle after firing Closed.
  public static void Show(ContextMenuStrip menu,Control anchor,Point position){
   bool disposedQueued=false;
   menu.Closed+=(sender,args)=>{
    if(disposedQueued)return;
    disposedQueued=true;
    if(!anchor.IsDisposed&&anchor.IsHandleCreated)
     anchor.BeginInvoke(new MethodInvoker(()=>{if(!menu.IsDisposed)menu.Dispose();}));
   };
   menu.Show(anchor,position);
  }
  public static void AfterClose(Control owner,Action action){
   if(!owner.IsDisposed&&owner.IsHandleCreated)
    owner.BeginInvoke(new MethodInvoker(()=>{if(!owner.IsDisposed)action();}));
  }
 }
 static class UserOptions {
  public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HamageSoft","ShotStudio");
  public static int Read(string name,int fallback){
   try{string path=Path.Combine(Folder,name);int value;if(File.Exists(path)&&new FileInfo(path).Length<24&&Int32.TryParse(File.ReadAllText(path),out value))return value;}
   catch(IOException){}catch(UnauthorizedAccessException){}
   return fallback;
  }
  public static void Save(string name,int value){
   try{Directory.CreateDirectory(Folder);File.WriteAllText(Path.Combine(Folder,name),value.ToString(System.Globalization.CultureInfo.InvariantCulture));}
   catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }

 sealed class SavedStyle {
  public readonly string Name;
  public readonly int[] Values;
  public SavedStyle(string name,int[] values){Name=name;Values=values;}
  public override string ToString(){return Name;}
 }
 static class PresetStore {
  public const int Fields=20;
  static string PathName{get{return Path.Combine(UserOptions.Folder,"presets.xml");}}
  public static List<SavedStyle> Load(){return Load(PathName);}
  public static List<SavedStyle> Load(string path){
   var list=new List<SavedStyle>();
   try{
    if(!File.Exists(path)||new FileInfo(path).Length>102400)return list;
    using(var reader=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=102400})){
     while(reader.Read()&&list.Count<40){
      if(reader.NodeType!=XmlNodeType.Element||reader.Name!="preset")continue;
      string name=reader.GetAttribute("name"),values=reader.GetAttribute("values");
      if(String.IsNullOrWhiteSpace(name)||name.Length>45||values==null)continue;
      var raw=values.Split(',');if(raw.Length!=Fields)continue;
      var numbers=new int[Fields];bool ok=true;
      for(int i=0;i<numbers.Length;i++)if(!Int32.TryParse(raw[i],System.Globalization.NumberStyles.Integer,System.Globalization.CultureInfo.InvariantCulture,out numbers[i])){ok=false;break;}
      if(ok)list.Add(new SavedStyle(name,numbers));
     }
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(XmlException){}
   return list;
  }
  public static void Save(List<SavedStyle> presets){
   Directory.CreateDirectory(UserOptions.Folder);Save(PathName,presets);
  }
  public static void Save(string path,List<SavedStyle> presets){
   string tmp=path+"."+Guid.NewGuid().ToString("N");
   try{
    using(var writer=XmlWriter.Create(tmp)){
     writer.WriteStartElement("presets");
     foreach(var p in presets){
      writer.WriteStartElement("preset");writer.WriteAttributeString("name",p.Name);
      writer.WriteAttributeString("values",String.Join(",",Array.ConvertAll(p.Values,v=>v.ToString(System.Globalization.CultureInfo.InvariantCulture))));writer.WriteEndElement();
     }
     writer.WriteEndElement();
    }
    if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
   }finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch(IOException){}}
  }
 }

 static class CaptureSource {
  [DllImport("user32.dll",SetLastError=true)] public static extern bool RegisterHotKey(IntPtr hWnd,int id,uint modifiers,uint key);
  [DllImport("user32.dll",SetLastError=true)] public static extern bool UnregisterHotKey(IntPtr hWnd,int id);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint process);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out NativeRect rect);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window,int attr,out NativeRect value,int size);
  [StructLayout(LayoutKind.Sequential)] struct NativeRect{public int L,T,R,B;}
  public static Rectangle ActiveBounds(IntPtr window){
   NativeRect r;
   if(window==IntPtr.Zero||!IsWindowVisible(window)||IsIconic(window))return Rectangle.Empty;
   if(DwmGetWindowAttribute(window,9,out r,16)!=0&&!GetWindowRect(window,out r))return Rectangle.Empty;
   return Rectangle.Intersect(Rectangle.FromLTRB(r.L,r.T,r.R,r.B),SystemInformation.VirtualScreen);
  }
  public static Rectangle ForegroundBounds(uint excludedProcess){
   var window=GetForegroundWindow();uint owner;
   if(window==IntPtr.Zero||GetWindowThreadProcessId(window,out owner)==0||owner==excludedProcess)return Rectangle.Empty;
   var bounds=ActiveBounds(window);
   return GetForegroundWindow()==window?bounds:Rectangle.Empty;
  }
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
  public static bool VerifyNativeCapture(){
   var sample=Color.FromArgb(91,49,185);
   using(var fixture=new Form{Text="Shot Studio capture test",BackColor=sample,FormBorderStyle=FormBorderStyle.None,
    StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(132,96),ShowInTaskbar=false,TopMost=true}){
    fixture.Show();fixture.Refresh();Application.DoEvents();
    var pinned=fixture.PointToScreen(new Point(fixture.ClientSize.Width/2,fixture.ClientSize.Height/2));
    if(WindowFromPoint(pinned)!=fixture.Handle)
     throw new InvalidOperationException("Capture fixture is not visible. No pixels copied.");
    if(!ActiveBounds(fixture.Handle).Contains(pinned))return false;
    using(var captured=Read(new Rectangle(pinned,new Size(1,1))))
     return captured.GetPixel(0,0).ToArgb()==sample.ToArgb();
   }
  }
  public static Bitmap Read(Rectangle bounds){
   if(bounds.Width<1||bounds.Height<1||(long)bounds.Width*bounds.Height>30000000)
    throw new InvalidOperationException(Lex.T("Yakalanacak alan çok büyük veya geçersiz."));
   var bitmap=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format24bppRgb);
   try{
    using(var g=Graphics.FromImage(bitmap))g.CopyFromScreen(bounds.Location,Point.Empty,bounds.Size,CopyPixelOperation.SourceCopy);
    return bitmap;
   }catch{bitmap.Dispose();throw;}
  }
 }
 sealed class CaptureArea:Form {
  readonly Bitmap screenshot;
  Point a,b;bool dragging;
  public Rectangle SelectedRegion{get;private set;}
  public CaptureArea(Rectangle desktop,Bitmap screenshot){
   this.screenshot=screenshot;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
   StartPosition=FormStartPosition.Manual;TopMost=true;DoubleBuffered=true;KeyPreview=true;
   Bounds=desktop;Cursor=Cursors.Cross;
  }
  Rectangle Current{
   get{return Rectangle.Intersect(ClientRectangle,Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y)));}
  }
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.DrawImageUnscaled(screenshot,0,0);
   var area=Current;
   using(var outside=new Region(ClientRectangle))
   using(var tint=new SolidBrush(Color.FromArgb(140,14,17,27))){outside.Exclude(area);e.Graphics.FillRegion(tint,outside);}
   if(!area.IsEmpty)using(var pen=new Pen(Color.White,2))e.Graphics.DrawRectangle(pen,area);
   if(!dragging){
    var bounds=new Rectangle(0,0,Width,Math.Min(Height,120));
    TextRenderer.DrawText(e.Graphics,Lex.T("Alanı sürükleyerek seç · Esc: iptal"),Font,bounds,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   }
  }
  protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){a=b=e.Location;dragging=true;Capture=true;Invalidate();}}
  protected override void OnMouseMove(MouseEventArgs e){if(dragging){b=e.Location;Invalidate();}}
  protected override void OnMouseUp(MouseEventArgs e){
   if(e.Button==MouseButtons.Right){DialogResult=DialogResult.Cancel;return;}
   if(!dragging||e.Button!=MouseButtons.Left)return;
   b=e.Location;dragging=false;Capture=false;SelectedRegion=Current;
   if(SelectedRegion.Width>2&&SelectedRegion.Height>2)DialogResult=DialogResult.OK;
   else{a=b=Point.Empty;Invalidate();}
  }
  public bool VerifySelection(){
   var start=new Point(12,14);var finish=new Point(59,52);
   OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,start.X,start.Y,0));
   OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,finish.X,finish.Y,0));
   OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,finish.X,finish.Y,0));
   return DialogResult==DialogResult.OK&&SelectedRegion==Rectangle.FromLTRB(12,14,59,52);
  }
  protected override bool ProcessCmdKey(ref Message msg,Keys key){if(key==Keys.Escape){DialogResult=DialogResult.Cancel;return true;}return base.ProcessCmdKey(ref msg,key);}
 }
}
