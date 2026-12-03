using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("Hamage Shot Studio")]
[assembly: AssemblyProduct("Hamage Shot Studio")]
[assembly: AssemblyCompany("HamageSoft")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace HamageShot {

 static class Lex {
  public static readonly string[] Codes={"tr","en","zh","hi","es","ar","fr","bn","pt","ru","ur"};
  public static readonly string[] Names={"Türkçe","English","简体中文","हिन्दी","Español","العربية","Français","বাংলা","Português","Русский","اردو"};
  static readonly Dictionary<string,string[]> Words=new Dictionary<string,string[]>(StringComparer.Ordinal);
  static int index=1;
  static string Preference{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HamageSoft","ShotStudio","language.txt");}}
  static Lex(){
   using(var stream=typeof(Lex).Assembly.GetManifestResourceStream("HamageShot.Locales"))
   if(stream!=null)using(var reader=new StreamReader(stream,System.Text.Encoding.UTF8)){
    string line;
    while((line=reader.ReadLine())!=null){
     var cells=line.Split('~');if(cells.Length==Codes.Length)Words.Add(cells[0],cells);
    }
   }
   try{if(File.Exists(Preference)&&new FileInfo(Preference).Length<64){int saved=Array.IndexOf(Codes,File.ReadAllText(Preference).Trim());if(saved>=0){index=saved;return;}}}catch(IOException){}catch(UnauthorizedAccessException){}
   Select(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
  }
  public static int Index{get{return index;}}
  public static bool Rtl{get{return Codes[index]=="ar"||Codes[index]=="ur";}}
  public static RightToLeft Direction{get{return Rtl?RightToLeft.Yes:RightToLeft.No;}}
  public static MessageBoxOptions DialogDirection{get{return Rtl?(MessageBoxOptions.RtlReading|MessageBoxOptions.RightAlign):0;}}
  public static string T(string key){string[] value;return key!=null&&Words.TryGetValue(key,out value)?value[index]:key;}
  public static string Ltr(string text){return Rtl?"\u200e"+text+"\u200e":text;}
  public static string Format(string key,params object[] args){return String.Format(T(key).Replace("{0} × {1}",Ltr("{0} × {1}")),args);}
  public static string Item(string key){int i=key.IndexOf(" · ",StringComparison.Ordinal);return i<0?T(key):T(key.Substring(0,i))+" · "+Ltr(key.Substring(i+3));}
  public static string Accessible(string key){
   switch(key){
    case "Çizgi kalınlığı (kaynak piksel)":return T("Kalınlık (px)");
    case "Seçili öğe boyutu (%)":return T("Boyut (%)");
    case "Seçili öğe opaklığı (%)":return T("Opaklık (%)");
    case "Görsele eklenecek metin":return T("Metin");
    case "Öğeyi köşeye hizala":return T("Hizala");
    case "Görsel düzenleme alanı":return T("Ekran görüntüsü düzenleyici");
    case "HamageSoft logosu":return "HamageSoft "+T("Logo");
    default:return T(key);
   }
  }
  public static void Select(string code){int desired=Array.IndexOf(Codes,code);index=desired<0?1:desired;}
  public static void Save(){
   try{Directory.CreateDirectory(Path.GetDirectoryName(Preference));File.WriteAllText(Preference,Codes[index]);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
  public static bool Verify(){
   if(Words.Count<70||Names.Length!=Codes.Length)return false;
   foreach(var row in Words.Values){
    for(int n=0;n<row.Length;n++){
     if(String.IsNullOrWhiteSpace(row[n]))return false;
     String.Format(row[n],0,1,2,3,4);
    }
   }
   return true;
  }
 }
 static class Engine {
  public static readonly Size[] Sizes={Size.Empty,new Size(1280,800),new Size(640,400),new Size(1920,1080),new Size(1080,1080),new Size(1080,1920)};
  public static readonly Color Matte=Color.FromArgb(15,23,40);
  public static Rectangle Fit(Size src, Rectangle box) {
   if(src.Width<1 || box.Width<1 || box.Height<1) return Rectangle.Empty;
   double s=Math.Min((double)box.Width/src.Width,(double)box.Height/src.Height);
   int w=Math.Max(1,(int)Math.Round(s*src.Width)), h=Math.Max(1,(int)Math.Round(s*src.Height));
   return new Rectangle(box.X+(box.Width-w)/2,box.Y+(box.Height-h)/2,w,h);
  }
  public static Rectangle FitPreview(Size src,Rectangle box) {
   if(box.Width<1 || box.Height<1)return Rectangle.Empty;
   if(src.Width<=box.Width&&src.Height<=box.Height)
    return new Rectangle(box.X+(box.Width-src.Width)/2,box.Y+(box.Height-src.Height)/2,src.Width,src.Height);
   return Fit(src,box);
  }
  public static Rectangle Selection(Point a,Point b,Rectangle view,Size original) {
   if(view.IsEmpty) return Rectangle.Empty;
   double left=Math.Min(a.X,b.X)-view.X, top=Math.Min(a.Y,b.Y)-view.Y;
   double right=Math.Max(a.X,b.X)-view.X, bottom=Math.Max(a.Y,b.Y)-view.Y;
   return Rectangle.Intersect(new Rectangle(Point.Empty,original),Rectangle.FromLTRB(
    (int)Math.Floor(left*original.Width/view.Width),(int)Math.Floor(top*original.Height/view.Height),
    (int)Math.Ceiling(right*original.Width/view.Width),(int)Math.Ceiling(bottom*original.Height/view.Height)));
  }
  public static Bitmap Own(Image img) {
   if((long)img.Width*img.Height>30000000) throw new ArgumentException(Lex.T("En fazla 30 megapiksel bir görsel seç."));
   Bitmap b=new Bitmap(img.Width,img.Height,PixelFormat.Format32bppArgb);
   try { using(Graphics g=Graphics.FromImage(b)){g.CompositingMode=CompositingMode.SourceCopy;g.DrawImageUnscaled(img,0,0);} return b; }
   catch {b.Dispose();throw;}
  }
  public static Bitmap Read(string path) {
   using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
   using(var im=Image.FromStream(f,true,true)){
    if(Array.IndexOf(im.PropertyIdList,0x112)>=0){
     byte[] orientation=im.GetPropertyItem(0x112).Value;
     if(orientation.Length>=2){
      int n=BitConverter.ToUInt16(orientation,0);
      RotateFlipType[] rotate={RotateFlipType.RotateNoneFlipNone,RotateFlipType.RotateNoneFlipNone,RotateFlipType.RotateNoneFlipX,RotateFlipType.Rotate180FlipNone,RotateFlipType.Rotate180FlipX,RotateFlipType.Rotate90FlipX,RotateFlipType.Rotate90FlipNone,RotateFlipType.Rotate270FlipX,RotateFlipType.Rotate270FlipNone};
      if(n>1 && n<rotate.Length) im.RotateFlip(rotate[n]);
     }
    }
    return Own(im);
   }
  }
  public static void WritePng(Bitmap bitmap,Stream output) {
   using(var encoded=new MemoryStream()){
    bitmap.Save(encoded,ImageFormat.Png);
    byte[] data=encoded.GetBuffer();int end=(int)encoded.Length;
    output.Write(data,0,8);
    for(int i=8;i+12<=end;){
     long n=((long)data[i]<<24)|((long)data[i+1]<<16)|((long)data[i+2]<<8)|data[i+3];
     if(n>end-i-12) throw new InvalidDataException("PNG chunk");
     string tag=System.Text.Encoding.ASCII.GetString(data,i+4,4);
     if(tag=="IHDR"||tag=="IDAT"||tag=="IEND") output.Write(data,i,(int)n+12);
     i+=(int)n+12;
     if(tag=="IEND")return;
    }
    throw new InvalidDataException("PNG IEND");
   }
  }
  public static bool TrySize(string w,string h,out Size target) {
   int x,y;target=Size.Empty;
   if(!Int32.TryParse(w,out x)||!Int32.TryParse(h,out y)||x<1||y<1||x>8192||y>8192||(long)x*y>30000000)return false;
   target=new Size(x,y);return true;
  }
  public static Bitmap Render(Bitmap source,IList<Rectangle> marks,Size target) {
   using(Bitmap clean=new Bitmap(source.Width,source.Height,PixelFormat.Format24bppRgb)){
    using(Graphics g=Graphics.FromImage(clean)){
     g.Clear(Matte);g.DrawImageUnscaled(source,0,0);
     foreach(Rectangle rect in marks) if(rect.Width>0 && rect.Height>0) g.FillRectangle(Brushes.Black,rect);
    }
    if(target.IsEmpty) return (Bitmap)clean.Clone();
    Bitmap output=new Bitmap(target.Width,target.Height,PixelFormat.Format24bppRgb);
    try {using(Graphics g=Graphics.FromImage(output)){
     g.Clear(Matte);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
     using(var attr=new ImageAttributes()){attr.SetWrapMode(WrapMode.TileFlipXY);g.DrawImage(clean,Fit(clean.Size,new Rectangle(Point.Empty,target)),0,0,clean.Width,clean.Height,GraphicsUnit.Pixel,attr);}
    }return output;}catch{output.Dispose();throw;}
   }
  }
 }

 sealed class Layer {
  public string Text="";
  public Bitmap Logo;
  public Color Color=Color.White;
  public float X=1,Y=1;
  public int SizePct,Alpha;
  readonly bool isLogo;
  public const int DefaultSize=15;
  public Layer(bool image){isLogo=image;SizePct=DefaultSize;Alpha=image?80:100;}
  public bool Present {get{return isLogo?Logo!=null:!String.IsNullOrWhiteSpace(Text);}}
  public const int NumericMaximum=Int32.MaxValue;
  GraphicsPath TextPath(){
   var path=new GraphicsPath();
   using(var family=new FontFamily("Segoe UI"))
   using(var fmt=(StringFormat)StringFormat.GenericTypographic.Clone()){
    fmt.FormatFlags|=StringFormatFlags.NoWrap;
    path.AddString(Text.Trim(),family,(int)FontStyle.Bold,1000,PointF.Empty,fmt);
   }
   return path;
  }
  static float Unit(float value){return Math.Max(0,Math.Min(1,value));}
  public RectangleF Bounds(Rectangle frame){
   if(!Present||frame.Width<1||frame.Height<1)return RectangleF.Empty;
   float basis=Math.Min(frame.Width,frame.Height),w,h;
   if(isLogo){float scale=basis*SizePct/100f/Math.Max(Logo.Width,Logo.Height);w=Logo.Width*scale;h=Logo.Height*scale;}
   else using(var path=TextPath()){
    var b=path.GetBounds();w=b.Width*basis*SizePct/100000f;h=b.Height*basis*SizePct/100000f;
   }
   if(w<=0||h<=0)return RectangleF.Empty;
   return new RectangleF(frame.Left+X*(frame.Width-w),frame.Top+Y*(frame.Height-h),w,h);
  }
  public void Place(Rectangle frame, PointF p){
   var b=Bounds(frame);
   if(b.IsEmpty)return;
   if(Math.Abs(frame.Width-b.Width)>.01f)X=Unit((p.X-frame.Left)/(frame.Width-b.Width));
   if(Math.Abs(frame.Height-b.Height)>.01f)Y=Unit((p.Y-frame.Top)/(frame.Height-b.Height));
  }
  public RectangleF VisibleBounds(Rectangle frame){return RectangleF.Intersect(Bounds(frame),frame);}
  public void Corner(int index){X=index%2==0?.97f:.03f;Y=index<2?.97f:.03f;}

  static List<PointF> ClipEdge(List<PointF> points,int edge,float boundary){
   var output=new List<PointF>();if(points.Count==0)return output;
   PointF previous=points[points.Count-1];
   bool horizontal=edge<2,greater=(edge%2==0);
   float pv=horizontal?previous.X:previous.Y;
   bool pin=greater?pv>=boundary:pv<=boundary;
   foreach(var p in points){
    float v=horizontal?p.X:p.Y;bool inside=greater?v>=boundary:v<=boundary;
    if(pin!=inside){
     double t=((double)boundary-pv)/((double)v-pv);
     output.Add(horizontal?new PointF(boundary,(float)(previous.Y+t*((double)p.Y-previous.Y))):
      new PointF((float)(previous.X+t*((double)p.X-previous.X)),boundary));
    }
    if(inside)output.Add(p);previous=p;pv=v;pin=inside;
   }
   return output;
  }
  static GraphicsPath ClipInk(GraphicsPath path,RectangleF ink,RectangleF bounds,Rectangle viewport){
   path.Flatten(null,.1f);
   var points=path.PathPoints;var types=path.PathTypes;
   var clipped=new GraphicsPath(path.FillMode);
   var contour=new List<PointF>();
   for(int i=0;i<points.Length;i++){
    contour.Add(new PointF((float)(bounds.X+((double)points[i].X-ink.X)*bounds.Width/ink.Width),
     (float)(bounds.Y+((double)points[i].Y-ink.Y)*bounds.Height/ink.Height)));
    if((types[i]&128)==0&&i+1<points.Length&&(types[i+1]&7)!=0)continue;
    var visible=ClipEdge(ClipEdge(ClipEdge(ClipEdge(contour,0,viewport.Left),1,viewport.Right),2,viewport.Top),3,viewport.Bottom);
    if(visible.Count>=3)clipped.AddPolygon(visible.ToArray());
    contour.Clear();
   }
   return clipped;
  }
  public void Draw(Graphics g,Rectangle frame){
   RectangleF b=Bounds(frame),visible=RectangleF.Intersect(b,frame);if(visible.Width<=0||visible.Height<=0)return;
   var state=g.Save();
   try{
    g.SetClip(frame,CombineMode.Intersect);
    g.CompositingMode=CompositingMode.SourceOver;
    if(isLogo){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     using(var attr=new ImageAttributes()){
      var matrix=new ColorMatrix();matrix.Matrix33=Alpha/100f;attr.SetColorMatrix(matrix);attr.SetWrapMode(WrapMode.TileFlipXY);
      var crop=new RectangleF((float)(((double)visible.Left-b.Left)*Logo.Width/b.Width),
       (float)(((double)visible.Top-b.Top)*Logo.Height/b.Height),visible.Width/b.Width*Logo.Width,visible.Height/b.Height*Logo.Height);
      g.DrawImage(Logo,new[]{new PointF(visible.Left,visible.Top),new PointF(visible.Right,visible.Top),new PointF(visible.Left,visible.Bottom)},crop,GraphicsUnit.Pixel,attr);
     }
    }else using(var path=TextPath())using(var brush=new SolidBrush(Color.FromArgb((int)Math.Round(Alpha*255f/100f),Color))) {
     var geometry=path.GetBounds();
     g.SmoothingMode=SmoothingMode.AntiAlias;
     if(b.Width>32768||b.Height>32768){
      using(var clipped=ClipInk(path,geometry,b,frame))if(clipped.PointCount>0)g.FillPath(brush,clipped);
     }else{
      g.TranslateTransform(b.X,b.Y);g.ScaleTransform(b.Width/geometry.Width,b.Height/geometry.Height);
      g.TranslateTransform(-geometry.X,-geometry.Y);g.FillPath(brush,path);
     }
    }
   }finally{g.Restore(state);}
  }
 }


 enum Glyph { None, Folder, Clipboard, Undo, Trash, Eye, Download, Image, Tuning, Layers, Palette, X }
 static class Skin {
  public static readonly Color Background=Color.FromArgb(240,242,247), Card=Color.White, Canvas=Color.FromArgb(229,233,241),
   Ink=Color.FromArgb(26,31,45), Muted=Color.FromArgb(83,92,111), Border=Color.FromArgb(210,216,229),
   Accent=Color.FromArgb(84,53,164), AccentHover=Color.FromArgb(69,43,139), Tint=Color.FromArgb(240,236,252);
  public static GraphicsPath Rounded(RectangleF r,float radius){
   var p=new GraphicsPath();if(r.Width<=0||r.Height<=0)return p;
   float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));
   if(d<=1){p.AddRectangle(r);return p;}
   p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
   p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
  }
  public static void Surface(Graphics g,Rectangle rect,float radius,Color fill,Color stroke){
   if(rect.Width<3||rect.Height<3)return;
   var old=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var p=Rounded(new RectangleF(rect.X+.5f,rect.Y+.5f,rect.Width-1,rect.Height-1),radius))
   using(var b=new SolidBrush(fill))using(var pen=new Pen(stroke)){g.FillPath(b,p);g.DrawPath(pen,p);}
   g.Restore(old);
  }
  public static void Symbol(Graphics g,Glyph icon,RectangleF r,Color color){
   if(icon==Glyph.None)return;
   var saved=g.Save();g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/20,r.Height/20);g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var p=new Pen(color,1.55f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
    switch(icon){
     case Glyph.Folder:
      g.DrawLines(p,new[]{new Point(2,15),new Point(2,5),new Point(7,5),new Point(9,7),new Point(17,7),new Point(17,9)});
      g.DrawPolygon(p,new[]{new Point(2,15),new Point(6,9),new Point(19,9),new Point(16,15)});break;
     case Glyph.Clipboard:
      g.DrawLines(p,new[]{new Point(7,4),new Point(4,4),new Point(4,17),new Point(16,17),new Point(16,4),new Point(13,4)});
      g.DrawRectangle(p,7,2,6,4);g.DrawLine(p,7,10,13,10);g.DrawLine(p,7,13,12,13);break;
     case Glyph.Undo:
      g.DrawLines(p,new[]{new Point(7,4),new Point(3,8),new Point(7,12)});g.DrawBezier(p,3,8,19,-1,22,18,10,17);break;
     case Glyph.Trash:
      g.DrawLine(p,3,5,17,5);g.DrawLines(p,new[]{new Point(7,4),new Point(7,2),new Point(13,2),new Point(13,4)});
      g.DrawLines(p,new[]{new Point(5,5),new Point(6,17),new Point(14,17),new Point(15,5)});g.DrawLine(p,9,8,9,14);g.DrawLine(p,11,8,11,14);break;
     case Glyph.Eye:
      g.DrawBezier(p,2,10,6,3,14,3,18,10);g.DrawBezier(p,18,10,14,17,6,17,2,10);g.DrawEllipse(p,8,8,4,4);break;
     case Glyph.Download:
      g.DrawLine(p,10,2,10,12);g.DrawLines(p,new[]{new Point(6,8),new Point(10,12),new Point(14,8)});
      g.DrawLines(p,new[]{new Point(3,12),new Point(3,17),new Point(17,17),new Point(17,12)});break;
     case Glyph.Image:
      using(var path=Rounded(new RectangleF(2.5f,3.5f,15,13),2)){g.DrawPath(p,path);}
      g.DrawEllipse(p,6,6,2.5f,2.5f);g.DrawLines(p,new[]{new Point(3,14),new Point(8,10),new Point(11,13),new Point(14,10),new Point(17,13)});break;
     case Glyph.Tuning:
      for(int i=0;i<3;i++){int y=5+i*5,x=i==1?12:7;g.DrawLine(p,3,y,x-2,y);g.DrawLine(p,x+2,y,17,y);g.DrawLine(p,x,y-2,x,y+2);}break;
     case Glyph.Layers:
      g.DrawPolygon(p,new[]{new Point(10,2),new Point(18,6),new Point(10,10),new Point(2,6)});
      g.DrawLines(p,new[]{new Point(2,10),new Point(10,14),new Point(18,10)});g.DrawLines(p,new[]{new Point(2,14),new Point(10,18),new Point(18,14)});break;
     case Glyph.Palette:
      g.DrawEllipse(p,3,3,14,14);g.DrawEllipse(p,7,6,1,1);g.DrawEllipse(p,11,6,1,1);g.DrawEllipse(p,13,10,1,1);g.DrawEllipse(p,7,12,2,2);break;
     case Glyph.X:g.DrawLine(p,5,5,15,15);g.DrawLine(p,15,5,5,15);break;
    }
   }
   g.Restore(saved);
  }
 }


 sealed class HeaderWordmark:Control {
  const string Title="Shot Studio";
  static string Subtitle{get{return Lex.T("Ekran görüntüsü düzenleyici");}}
  readonly Font titleFont=new Font("Segoe UI",18,FontStyle.Bold),subtitleFont=new Font("Segoe UI",10);
  public HeaderWordmark(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
   BackColor=Skin.Background;AccessibleName=Title;AccessibleDescription=Subtitle;AccessibleRole=AccessibleRole.StaticText;TabStop=false;
  }
  static StringFormat FontLayout(bool rtl){
   var format=(StringFormat)StringFormat.GenericDefault.Clone();
   format.FormatFlags|=StringFormatFlags.NoWrap|StringFormatFlags.NoClip;
   format.Trimming=StringTrimming.None;
   if(rtl){format.FormatFlags|=StringFormatFlags.DirectionRightToLeft;format.Alignment=StringAlignment.Far;}
   return format;
  }
  void Rows(Graphics g,Size size,int left,out RectangleF title,out RectangleF sub){
   float upper=(float)Math.Ceiling(titleFont.GetHeight(g)), lower=(float)Math.Ceiling(subtitleFont.GetHeight(g));
   float gap=(float)Math.Ceiling(3*g.DpiY/96f), pad=(float)Math.Ceiling(8*g.DpiY/96f);
   float top=Math.Max(0,(float)Math.Floor((size.Height-upper-lower-gap-pad)/2));
   float width=Math.Max(1,size.Width-left);
   title=new RectangleF(left,top,width,upper+pad);
   // No line-height-sized clipping rectangle: descenders and fallback fonts can
   // extend below the nominal line box. Use the full remaining header band.
   float y=top+upper+gap;
   sub=new RectangleF(left,y,width,Math.Max(lower+pad,size.Height-y));
  }
  void PaintRows(Graphics g,Size size,int left,string subtitle,bool rtl){
   using(var bg=new SolidBrush(BackColor))g.FillRectangle(bg,0,0,size.Width,size.Height);
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   RectangleF title,sub;Rows(g,size,left,out title,out sub);
   using(var normal=FontLayout(false))using(var small=FontLayout(rtl))
   using(var ink=new SolidBrush(Skin.Ink))using(var subInk=new SolidBrush(Skin.Muted)){
    g.DrawString(Title,titleFont,ink,title,normal);g.DrawString(subtitle,subtitleFont,subInk,sub,small);
   }
  }
  protected override void OnPaint(PaintEventArgs e){PaintRows(e.Graphics,ClientSize,Padding.Left,Subtitle,Lex.Rtl);}
  static int LastInk(Bitmap bitmap,int start,int left,int right){
   for(int y=bitmap.Height-1;y>=start;y--)for(int x=left;x<right;x++)if(bitmap.GetPixel(x,y).R<170)return y;
   return -1;
  }
  public bool VerifyRows(){
   if(Width<30||Height<30)return false;
   using(var bmp=new Bitmap(Width,Height))using(var g=Graphics.FromImage(bmp)){
    RectangleF a,b;Rows(g,ClientSize,0,out a,out b);
    PaintRows(g,ClientSize,0,Subtitle,Lex.Rtl);
    int last=LastInk(bmp,(int)b.Y,0,Width);
    return last>(int)b.Y&&last<Height-1;
   }
  }
  public bool VerifyDescenders(){
   foreach(int dpi in new[]{96,120,144,192}){
    var size=new Size(360*dpi/96,78*dpi/96);
    using(var rendered=new Bitmap(size.Width,size.Height))
    using(var guide=new Bitmap(size.Width,size.Height+32)){
     rendered.SetResolution(dpi,dpi);guide.SetResolution(dpi,dpi);
     using(var g=Graphics.FromImage(rendered))using(var reference=Graphics.FromImage(guide))
     using(var fmt=FontLayout(false))using(var ink=new SolidBrush(Skin.Muted)){
      RectangleF a,b;Rows(g,size,6,out a,out b);int y0=(int)b.Y;
      reference.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
      reference.Clear(BackColor);reference.DrawString("o",subtitleFont,ink,new PointF(b.X,b.Y),fmt);
      int baseline=LastInk(guide,y0,6,guide.Width);
      if(baseline<=y0)return false;
      foreach(var probe in new[]{"g","y","Ekran görüntüsü düzenleyici"}){
       PaintRows(g,size,6,probe,false);
       reference.Clear(BackColor);reference.DrawString(probe,subtitleFont,ink,new PointF(b.X,b.Y),fmt);
       int expected=LastInk(guide,y0,6,guide.Width);
       if(expected<=baseline||expected>=rendered.Height-2)return false;
       for(int y=y0;y<=expected+1;y++)for(int x=6;x<Math.Min(360,guide.Width);x++)
        if(rendered.GetPixel(x,y).ToArgb()!=guide.GetPixel(x,y).ToArgb())return false;
      }
     }
    }
   }
   return true;
  }
  protected override void Dispose(bool disposing){if(disposing){titleFont.Dispose();subtitleFont.Dispose();}base.Dispose(disposing);}
 }
 sealed class StudioButton:Button {
  readonly bool primary;
  readonly Glyph glyph;
  bool hover,pressed;
  public StudioButton(bool primary,Glyph glyph){
   this.primary=primary;this.glyph=glyph;
   SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
   FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;BackColor=Skin.Card;
   AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;
  }
  public override Size GetPreferredSize(Size proposed){
   int height=Math.Max(34,Font.Height+17), icon=glyph==Glyph.None?0:Font.Height+6;
   var w=TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
   return new Size(w+icon+22,height);
  }
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;pressed=false;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=e.Button==MouseButtons.Left;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;bool hc=SystemInformation.HighContrast;
   // Paint the outside of the rounded path too: do not inherit a transparent back buffer.
   using(var surface=new SolidBrush(hc?SystemColors.Control:BackColor))g.FillRectangle(surface,ClientRectangle);
   var bg=hc?SystemColors.Control:!Enabled?(primary?Color.FromArgb(228,224,242):Color.FromArgb(246,247,250)):
       primary?(hover||pressed?Skin.AccentHover:Skin.Accent):(pressed?Color.FromArgb(231,225,246):hover?Skin.Tint:Skin.Card);
   var fg=hc?(Enabled?SystemColors.ControlText:SystemColors.GrayText):Enabled?(primary?Color.White:Skin.Ink):Color.FromArgb(91,95,115);
   var stroke=hc?SystemColors.ControlText:Enabled&&primary?bg:Skin.Border;
   Skin.Surface(g,ClientRectangle,Math.Max(6,Height*.22f),bg,stroke);
   int iconSize=glyph==Glyph.None?0:Math.Min(Height-12,Font.Height),gap=iconSize==0?0:7;
   int w=TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
   int left=Math.Max(5,(Width-w-iconSize-gap)/2);
   if(iconSize>0)Skin.Symbol(g,glyph,new RectangleF(left,(Height-iconSize)/2f,iconSize,iconSize),fg);
   int textX=left+iconSize+gap;
   TextRenderer.DrawText(g,Text,Font,new Rectangle(textX,0,Math.Max(1,Width-textX-4),Height),fg,
    TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft:0));
   if(Focused&&ShowFocusCues){var focus=Rectangle.Inflate(ClientRectangle,-4,-4);ControlPaint.DrawFocusRectangle(g,focus,fg,bg);}
  }
 }
 sealed class StudioCard:TableLayoutPanel {
  public StudioCard(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);}
  protected override void OnPaintBackground(PaintEventArgs e){
   base.OnPaintBackground(e);if(SystemInformation.HighContrast)return;
   Skin.Surface(e.Graphics,ClientRectangle,12,Skin.Card,Skin.Border);
  }
 }
 enum DrawTool { Mask, Layers, Pen, Line, Arrow, Rectangle, Ellipse }
 sealed class Annotation {
  public readonly DrawTool Kind;
  readonly Color color;
  readonly float width;
  readonly List<PointF> points=new List<PointF>();
  PointF end;
  public Annotation(DrawTool kind,Color color,float width,PointF origin){
   Kind=kind;this.color=color;this.width=width;points.Add(origin);end=origin;
  }
  public void To(PointF at){
   end=at;if(Kind!=DrawTool.Pen||points[points.Count-1]==at)return;
   points.Add(at);
  }
  public bool IsVisible {
   get{
    var a=points[0];
    if(Kind==DrawTool.Pen)return true;
    if(Kind==DrawTool.Rectangle||Kind==DrawTool.Ellipse)return a.X!=end.X&&a.Y!=end.Y;
    return a!=end;
   }
  }

  static bool NearSegment(PointF p,PointF a,PointF b,float limit){
   double dx=b.X-a.X,dy=b.Y-a.Y,total=dx*dx+dy*dy;
   double t=total==0?0:Math.Max(0,Math.Min(1,((p.X-a.X)*dx+(p.Y-a.Y)*dy)/total));
   double x=p.X-a.X-t*dx,y=p.Y-a.Y-t*dy;return x*x+y*y<=limit*limit;
  }
  public bool Near(PointF point,float tolerance){
   if(!IsVisible)return false;
   float limit=width*.5f+tolerance;
   if(Kind==DrawTool.Pen){
    if(points.Count==1)return NearSegment(point,points[0],points[0],limit);
    for(int i=1;i<points.Count;i++)if(NearSegment(point,points[i-1],points[i],limit))return true;
    return false;
   }
   if(Kind==DrawTool.Line||Kind==DrawTool.Arrow)return NearSegment(point,points[0],end,Kind==DrawTool.Arrow?limit+width:limit);
   var a=points[0];
   var rect=RectangleF.FromLTRB(Math.Min(a.X,end.X),Math.Min(a.Y,end.Y),Math.Max(a.X,end.X),Math.Max(a.Y,end.Y));
   using(var outline=new GraphicsPath())using(var hit=new Pen(Color.Black,limit*2)){
    if(Kind==DrawTool.Ellipse)outline.AddEllipse(rect);else outline.AddRectangle(rect);
    return outline.IsOutlineVisible(point,hit);
   }
  }
  public void Paint(Graphics g){
   if(!IsVisible)return;
   var a=points[0];var b=end;
   using(var pen=new Pen(color,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
   using(var brush=new SolidBrush(color)){
    if(Kind==DrawTool.Pen){
     if(points.Count==1)g.FillEllipse(brush,a.X-width/2,a.Y-width/2,width,width);else g.DrawLines(pen,points.ToArray());
    }else if(Kind==DrawTool.Rectangle||Kind==DrawTool.Ellipse){
     var r=RectangleF.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
     if(Kind==DrawTool.Rectangle)g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);
     else g.DrawEllipse(pen,r);
    }else if(Kind==DrawTool.Arrow){
     float x=b.X-a.X,y=b.Y-a.Y,length=(float)Math.Sqrt(x*x+y*y);
     if(length<=.001f)return;
     float head=Math.Min(length*.55f,Math.Max(12,width*4));x/=length;y/=length;
     var root=new PointF(b.X-x*head,b.Y-y*head);float wing=head*.52f;
     pen.EndCap=LineCap.Flat;
     g.DrawLine(pen,a,new PointF(root.X+x*head*.35f,root.Y+y*head*.35f));
     g.FillPolygon(brush,new[]{b,new PointF(root.X-y*wing,root.Y+x*wing),new PointF(root.X+y*wing,root.Y-x*wing)});
    }else g.DrawLine(pen,a,b);
   }
  }
 }
 sealed class Canvas:Panel {

  public Color DrawColor=Color.FromArgb(76,96,245);
  public int DrawWidth=5;
  DrawTool tool;
  Annotation pending;

  sealed class Entry {
   public readonly Rectangle Mask;
   public readonly Annotation Ink;
   public readonly Layer Overlay;
   public Entry(Rectangle mask){Mask=mask;}
   public Entry(Annotation ink){Ink=ink;}
   public Entry(Layer overlay){Overlay=overlay;}
   public bool IsMask{get{return Overlay==null&&Ink==null;}}
  }
  readonly List<Entry> stack=new List<Entry>();
  readonly List<Entry> history=new List<Entry>();
  ContextMenuStrip menu;
  public int DrawingCount{get{return stack.FindAll(item=>item.Ink!=null).Count;}}
  public bool CanUndo{get{return history.Count>0;}}
  void Add(Entry item){stack.Add(item);if(item.Overlay==null)history.Add(item);}
  public void PromoteLayer(Layer layer){
   DropLayer(layer);if(layer.Present)Add(new Entry(layer));Invalidate();
  }
  public void DropLayer(Layer layer){stack.RemoveAll(item=>item.Overlay==layer);if(hover==layer)hover=null;Invalidate();}
  void EnsureLayer(Layer layer){
   if(layer.Present&&!stack.Exists(item=>item.Overlay==layer))Add(new Entry(layer));
  }
  void EnsureLayers(){EnsureLayer(LogoLayer);EnsureLayer(CaptionLayer);}
  void Reorder(Entry item,bool front){
   if(!stack.Remove(item))return;
   if(front)stack.Add(item);else stack.Insert(0,item);
   if(item.Overlay!=null)Selected=item.Overlay;
   Changed();
  }
  string EntryName(Entry item){
   if(item.IsMask)return Lex.T("Maske");
   if(item.Overlay!=null)return Lex.T(item.Overlay==CaptionLayer?"Metin":"Logo");
   switch(item.Ink.Kind){
    case DrawTool.Pen:return Lex.T("Kalem");
    case DrawTool.Line:return Lex.T("Çizgi");
    case DrawTool.Arrow:return Lex.T("Ok");
    case DrawTool.Rectangle:return Lex.T("Dikdörtgen");
    default:return Lex.T("Elips");
   }
  }
  void LayerActions(ToolStripItemCollection items,Entry item){
   var front=new ToolStripMenuItem(Lex.T("En öne getir"));var back=new ToolStripMenuItem(Lex.T("En arkaya gönder"));
   front.Enabled=stack.IndexOf(item)<stack.Count-1;back.Enabled=stack.IndexOf(item)>0;
   front.Click+=(s,e)=>Reorder(item,true);back.Click+=(s,e)=>Reorder(item,false);
   items.Add(front);items.Add(back);
  }
  List<Entry> EntriesAt(Point point,Rectangle frame){
   var result=new List<Entry>();
   if(frame.IsEmpty||!frame.Contains(point))return result;
   EnsureLayers();
   var src=SourcePoint(point,frame);
   float tolerance=4*Source.Width/(float)frame.Width;
   for(int i=stack.Count-1;i>=0;i--){
    var item=stack[i];
    if(item.Overlay!=null?item.Overlay.VisibleBounds(frame).Contains(point):
       item.Ink!=null?item.Ink.Near(src,tolerance):((RectangleF)item.Mask).Contains(src))result.Add(item);
   }
   return result;
  }
  void ShowStackMenu(Point point){
   var hits=EntriesAt(point,Frame());if(hits.Count==0)return;
   if(menu!=null){menu.Dispose();menu=null;}
   menu=new ContextMenuStrip{RightToLeft=Lex.Direction};
   LayerActions(menu.Items,hits[0]);
   if(hits.Count>1){
    var other=new ToolStripMenuItem(Lex.T("Bu noktadaki öğeler"));
    for(int i=0;i<hits.Count;i++){
     var node=new ToolStripMenuItem((i+1)+". "+EntryName(hits[i]));
     LayerActions(node.DropDownItems,hits[i]);other.DropDownItems.Add(node);
    }
    menu.Items.Add(new ToolStripSeparator());menu.Items.Add(other);
   }
   menu.Show(this,point);
  }
  void PaintInk(Graphics g,Rectangle frame,Annotation ink){
   var state=g.Save();
   try{
    g.TranslateTransform(frame.X,frame.Y);g.ScaleTransform(frame.Width/(float)Source.Width,frame.Height/(float)Source.Height);
    g.SmoothingMode=SmoothingMode.AntiAlias;ink.Paint(g);
   }finally{g.Restore(state);}
  }
  public void DrawComposition(Graphics g,Rectangle frame,bool live){
   if(frame.IsEmpty)return;
   EnsureLayers();
   var state=g.Save();
   try{
    g.SetClip(frame,CombineMode.Intersect);
    foreach(var item in stack){
     if(item.IsMask)g.FillRectangle(Brushes.Black,Box(item.Mask,frame));
     else if(item.Ink!=null)PaintInk(g,frame,item.Ink);
     else item.Overlay.Draw(g,frame);
    }
    if(live&&pending!=null)PaintInk(g,frame,pending);
   }finally{g.Restore(state);}
  }
  public bool VerifyStack(){
   var f=Frame();if(f.IsEmpty)return false;
   var where=new Point(f.Left+f.Width/2,f.Top+f.Height/2);
   Func<Bitmap> snapshot=()=>{
    var b=new Bitmap(Width,Height);DrawToBitmap(b,ClientRectangle);return b;
   };
   Func<Bitmap,Color> pixel=b=>b.GetPixel(where.X,where.Y);
   var originalLogo=LogoLayer.Logo;string originalText=CaptionLayer.Text;
   LogoLayer.Logo=null;CaptionLayer.Text="";
   SetTool(DrawTool.Mask);
   TestDraw(new PointF(.20f,.20f),new PointF(.5f,.5f),new PointF(.80f,.80f));
   var mask=EntriesAt(where,f)[0];
   if(!mask.IsMask)return false;
   LogoLayer.Logo=originalLogo;LogoLayer.X=LogoLayer.Y=.5f;LogoLayer.SizePct=55;PromoteLayer(LogoLayer);
   var logo=EntriesAt(where,f)[0];
   using(var b=snapshot())if(logo.Overlay!=LogoLayer||pixel(b).ToArgb()!=Color.Lime.ToArgb())return false;
   CaptionLayer.Text=originalText;CaptionLayer.X=CaptionLayer.Y=.5f;CaptionLayer.SizePct=42;PromoteLayer(CaptionLayer);
   var words=EntriesAt(where,f)[0];
   if(words.Overlay!=CaptionLayer)return false;
   using(var b=snapshot())if(pixel(b).ToArgb()!=Color.Red.ToArgb())return false;
   TestDraw(new PointF(.26f,.23f),new PointF(.5f,.5f),new PointF(.75f,.73f));
   var newMask=EntriesAt(where,f)[0];
   using(var b=snapshot())if(!newMask.IsMask||pixel(b).ToArgb()!=Color.Black.ToArgb())return false;
   Reorder(words,true);
   using(var b=snapshot())if(pixel(b).ToArgb()!=Color.Red.ToArgb())return false;
   Reorder(logo,true);
   using(var b=snapshot())if(pixel(b).ToArgb()!=Color.Lime.ToArgb())return false;
   Reorder(logo,false);
   using(var b=snapshot())if(pixel(b).ToArgb()!=Color.Red.ToArgb())return false;
   Reorder(mask,true);
   using(var b=snapshot())if(pixel(b).ToArgb()!=Color.Black.ToArgb())return false;
   Undo(); // creation history, not current visual order
   return Marks.Count==1&&EntriesAt(where,f)[0]==mask;
  }
  public void SetTool(DrawTool next){
   ResetGesture();tool=next;EditLayers=tool==DrawTool.Layers;Cursor=Source!=null&&!EditLayers?Cursors.Cross:Cursors.Default;Invalidate();
  }
  PointF SourcePoint(Point p,Rectangle frame){
   return new PointF(Math.Max(0,Math.Min(Source.Width,(p.X-frame.Left)*Source.Width/(float)frame.Width)),
    Math.Max(0,Math.Min(Source.Height,(p.Y-frame.Top)*Source.Height/(float)frame.Height)));
  }
  public void TestDraw(PointF a,PointF middle,PointF b){
   var f=Frame();
   Func<PointF,Point> at=p=>Point.Round(new PointF(f.Left+p.X*f.Width,f.Top+p.Y*f.Height));
   var start=at(a);var move=at(middle);var end=at(b);
   OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,start.X,start.Y,0));
   OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,move.X,move.Y,0));
   OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,end.X,end.Y,0));
  }
  public Bitmap Source;
  public readonly List<Rectangle> Marks=new List<Rectangle>();
  public Action Updated;
  Point origin, cursor; bool dragging;
  readonly Font emptyFont=new Font("Segoe UI",16,FontStyle.Bold);
  readonly Font hintFont=new Font("Segoe UI",10);
  public Canvas(){DoubleBuffered=true;ResizeRedraw=true;Dock=DockStyle.Fill;Cursor=Cursors.Default;AccessibleName="Görsel düzenleme alanı";}
  Rectangle Frame(){return Source==null?Rectangle.Empty:Engine.FitPreview(Source.Size,Rectangle.Inflate(ClientRectangle,-24,-24));}
  Rectangle Box(Rectangle r,Rectangle view){
   return Rectangle.FromLTRB(view.Left+(int)Math.Floor((double)r.Left*view.Width/Source.Width),view.Top+(int)Math.Floor((double)r.Top*view.Height/Source.Height),
    view.Left+(int)Math.Ceiling((double)r.Right*view.Width/Source.Width),view.Top+(int)Math.Ceiling((double)r.Bottom*view.Height/Source.Height));
  }
  public void SetSource(Bitmap source){
   ResetGesture();if(Source!=null)Source.Dispose();Source=source;Marks.Clear();stack.RemoveAll(item=>item.Overlay==null);history.Clear();Cursor=EditLayers?Cursors.Default:Cursors.Cross;Changed();
  }
  void Changed(){Invalidate();if(Updated!=null)Updated();}
  public void Undo(){
   ResetGesture();if(!CanUndo)return;
   int last=history.Count-1;var item=history[last];
   if(item.IsMask)Marks.Remove(item.Mask);
   stack.Remove(item);history.RemoveAt(last);Changed();
  }
  public void ResetMarks(){ResetGesture();Marks.Clear();history.RemoveAll(item=>item.IsMask);stack.RemoveAll(item=>item.IsMask);Changed();}

  public readonly Layer CaptionLayer=new Layer(false),LogoLayer=new Layer(true);
  public Layer Selected;
  public bool EditLayers;
  Layer moving;
  PointF grab,restore;

  public Action SizeEdited;
  Layer hover;
  int edgeX,edgeY,savedSize;
  RectangleF dragStart,dragVisible;
  const int EdgeGap=5,HitPad=9;
  void DrawHandles(Graphics g,Rectangle frame){
   Layer active=moving??hover;
   if(!EditLayers||active==null||!active.Present)return;
   var b=active.VisibleBounds(frame);if(b.IsEmpty)return;b.Inflate(EdgeGap,EdgeGap);
   var state=g.Save();
   try{
    g.SetClip(ClientRectangle,CombineMode.Intersect);
    using(var border=new Pen(Color.FromArgb(82,50,145),1)){
     g.DrawRectangle(border,b.X,b.Y,b.Width,b.Height);
     foreach(float x in new[]{b.Left,b.Right}) foreach(float y in new[]{b.Top,b.Bottom}){
      g.FillRectangle(Brushes.White,x-3,y-3,6,6);g.DrawRectangle(border,x-3,y-3,6,6);
     }
    }
   }finally{g.Restore(state);}
  }
  Layer Hit(Point p,Rectangle frame){
   if(hover!=null&&hover.Present){
    var old=hover.VisibleBounds(frame);if(!old.IsEmpty){old.Inflate(HitPad,HitPad);if(old.Contains(p))return hover;}
   }
   EnsureLayers();
   for(int i=stack.Count-1;i>=0;i--){
    var layer=stack[i].Overlay;
    if(layer!=null&&layer.VisibleBounds(frame).Contains(p))return layer;
   }
   return null;
  }
  static void DetectEdges(Point p,RectangleF b,out int x,out int y){
   x=p.X<=b.Left+1?-1:p.X>=b.Right-1?1:0;
   y=p.Y<=b.Top+1?-1:p.Y>=b.Bottom-1?1:0;
  }
  void UpdateHover(Point p){
   Layer next=Hit(p,Frame());if(next!=hover){hover=next;Invalidate();}
   if(next==null){Cursor=Cursors.Default;return;}
   int x,y;DetectEdges(p,next.VisibleBounds(Frame()),out x,out y);
   Cursor=x!=0&&y!=0?(x==y?Cursors.SizeNWSE:Cursors.SizeNESW):x!=0?Cursors.SizeWE:y!=0?Cursors.SizeNS:Cursors.SizeAll;
  }
  public void ResetGesture(){
   bool resized=false;
   if(moving!=null){moving.X=restore.X;moving.Y=restore.Y;resized=moving.SizePct!=savedSize;moving.SizePct=savedSize;moving=null;}
   hover=null;pending=null;dragging=false;Capture=false;Invalidate();
   if(resized&&SizeEdited!=null)SizeEdited();
  }
  void MoveLayer(Point p){
   Rectangle frame=Frame();
   if(edgeX==0&&edgeY==0)moving.Place(frame,new PointF(p.X-grab.X,p.Y-grab.Y));
   else{
    double vx=edgeX*Math.Max(1,dragVisible.Width),vy=edgeY*Math.Max(1,dragVisible.Height);
    double factor=1+((p.X-origin.X)*vx+(p.Y-origin.Y)*vy)/(vx*vx+vy*vy);
    int size=(int)Math.Max(1,Math.Min(Layer.NumericMaximum,Math.Round(savedSize*factor)));
    bool changed=size!=moving.SizePct;moving.SizePct=size;
    var b=moving.Bounds(frame);
    moving.Place(frame,new PointF(
     edgeX<0?dragStart.Right-b.Width:edgeX>0?dragStart.Left:dragStart.Left+(dragStart.Width-b.Width)/2,
     edgeY<0?dragStart.Bottom-b.Height:edgeY>0?dragStart.Top:dragStart.Top+(dragStart.Height-b.Height)/2));
    if(changed&&SizeEdited!=null)SizeEdited();
   }
   Invalidate();
  }
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);Rectangle frame=Frame();
   if(e.Button!=MouseButtons.Left||frame.IsEmpty)return;
   if(EditLayers){
    var hit=Hit(e.Location,frame);
    if(hit==null)return;
    Selected=moving=hover=hit;dragStart=hit.Bounds(frame);dragVisible=hit.VisibleBounds(frame);
    DetectEdges(e.Location,dragVisible,out edgeX,out edgeY);
    grab=new PointF(e.X-dragStart.Left,e.Y-dragStart.Top);restore=new PointF(hit.X,hit.Y);
    savedSize=hit.SizePct;origin=e.Location;
    Capture=true;Changed();return;
   }
   if(!frame.Contains(e.Location))return;
   if(tool>=DrawTool.Pen){pending=new Annotation(tool,DrawColor,DrawWidth,SourcePoint(e.Location,frame));Capture=true;Invalidate();return;}
   origin=cursor=e.Location;dragging=true;Capture=true;
  }
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);
   if(moving!=null)MoveLayer(e.Location);
   else if(pending!=null){var frame=Frame();if(!frame.IsEmpty){pending.To(SourcePoint(e.Location,frame));Invalidate();}}
   else if(dragging){cursor=e.Location;Invalidate();}
   else if(EditLayers)UpdateHover(e.Location);
  }
  protected override void OnMouseLeave(EventArgs e){
   base.OnMouseLeave(e);
   if(hover!=null){hover=null;Invalidate();}
  }
  protected override void OnMouseUp(MouseEventArgs e){
   base.OnMouseUp(e);
   if(e.Button==MouseButtons.Right){ResetGesture();ShowStackMenu(e.Location);return;}
   if(e.Button!=MouseButtons.Left)return;
   if(moving!=null){MoveLayer(e.Location);moving=null;Capture=false;UpdateHover(e.Location);Changed();return;}
   if(pending!=null){
    var frame=Frame();if(!frame.IsEmpty)pending.To(SourcePoint(e.Location,frame));
    if(pending.IsVisible)Add(new Entry(pending));
    pending=null;Capture=false;Changed();return;
   }
   if(!dragging)return;
   dragging=false;Capture=false;
   if(Math.Abs(e.X-origin.X)>2 && Math.Abs(e.Y-origin.Y)>2){
    Rectangle rect=Engine.Selection(origin,e.Location,Frame(),Source.Size);
    if(rect.Width>0&&rect.Height>0){Marks.Add(rect);Add(new Entry(rect));}
   }
   Changed();
  }
  protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture&&(dragging||moving!=null||pending!=null))ResetGesture();}
  public bool VerifyOverflowDrag(Layer layer,Func<int> panelValue){
   layer.X=0;layer.Y=.5f;layer.SizePct=Layer.DefaultSize;Selected=layer;ResetGesture();
   var frame=Frame();var rect=layer.Bounds(frame);
   var center=Point.Round(new PointF(rect.Left+rect.Width/2,rect.Top+rect.Height/2));
   var edge=new Point((int)Math.Round(rect.Right)+EdgeGap,center.Y);
   int first=edge.X+frame.Width,end=edge.X+frame.Width*2;
   OnMouseMove(new MouseEventArgs(MouseButtons.None,0,center.X,center.Y,0));
   OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,edge.X,edge.Y,0));
   OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,first,edge.Y,0));
   int crossed=layer.SizePct;
   OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,end,edge.Y,0));
   if(layer.SizePct<=crossed||panelValue()!=layer.SizePct||layer.Bounds(frame).Width<=frame.Width)return false;
   OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,end,edge.Y,0));
   var visible=layer.VisibleBounds(frame);
   center=Point.Round(new PointF(visible.Left+visible.Width/2,visible.Top+visible.Height/2));
   edge=new Point((int)Math.Round(visible.Right)+EdgeGap,center.Y);
   int before=layer.SizePct;
   OnMouseMove(new MouseEventArgs(MouseButtons.None,0,center.X,center.Y,0));
   OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,edge.X,edge.Y,0));
   OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,edge.X-frame.Width/2,edge.Y,0));
   return layer.SizePct<before&&panelValue()==layer.SizePct;
  }
  public bool VerifyHandles(Layer layer,Func<int> panelValue){
   layer.X=.33f;layer.Y=.4f;layer.SizePct=15;Selected=layer;ResetGesture();
   var frame=Frame();var b=layer.Bounds(frame);
   var center=Point.Round(new PointF(b.Left+b.Width/2,b.Top+b.Height/2));
   var edge=new Point((int)Math.Round(b.Right)+EdgeGap,center.Y);
   int sampleX=(int)Math.Round(b.Right)+EdgeGap,sampleY=center.Y;
   using(var visual=new Bitmap(Width,Height)){
    DrawToBitmap(visual,ClientRectangle);var idle=visual.GetPixel(sampleX,sampleY);
    OnMouseMove(new MouseEventArgs(MouseButtons.None,0,center.X,center.Y,0));
    DrawToBitmap(visual,ClientRectangle);var shown=visual.GetPixel(sampleX,sampleY);
    if(hover!=layer||idle==shown)return false;
    OnMouseLeave(EventArgs.Empty);
    DrawToBitmap(visual,ClientRectangle);
    if(hover!=null||idle!=visual.GetPixel(sampleX,sampleY))return false;
   }
   OnMouseMove(new MouseEventArgs(MouseButtons.None,0,center.X,center.Y,0));
   OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,edge.X,edge.Y,0));
   int delta=Math.Max(5,(int)(b.Width/5));
   OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,edge.X+delta,edge.Y,0));
   if(layer.SizePct<=15||panelValue()!=layer.SizePct)return false;
   OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,edge.X-delta,edge.Y,0));
   if(layer.SizePct>=15||panelValue()!=layer.SizePct)return false;
   ResetGesture();
   return panelValue()==15&&layer.SizePct==15&&layer.X==.33f&&layer.Y==.4f;
  }
  public bool VerifyDrag(Layer expected){
   var frame=Frame();var b=expected.Bounds(frame);var p=Point.Round(new PointF(b.X+b.Width/2,b.Y+b.Height/2));
   var at=new Point(p.X+frame.Width/4,p.Y+frame.Height/5);
   int masks=Marks.Count;
   OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0));
   OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,at.X,at.Y,0));
   OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,at.X,at.Y,0));
   var after=expected.Bounds(frame);
   return Selected==expected&&Marks.Count==masks&&Math.Abs(after.X-b.X-frame.Width/4)<1&&Math.Abs(after.Y-b.Y-frame.Height/5)<1;
  }
  protected override void OnPaint(PaintEventArgs e){

   base.OnPaint(e);var g=e.Graphics;g.Clear(Skin.Background);
   Skin.Surface(g,ClientRectangle,14,Skin.Canvas,Skin.Border);
   Rectangle frame=Frame();
   if(Source==null){
    using(var dots=new SolidBrush(Color.FromArgb(201,208,222)))
     for(int x=20;x<Width-14;x+=22)for(int y=20;y<Height-14;y+=22)g.FillEllipse(dots,x,y,1.5f,1.5f);
    var f=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
    int cx=Width/2,cy=Height/2;var tile=new Rectangle(cx-27,cy-105,54,54);
    Skin.Surface(g,tile,13,Skin.Card,Skin.Border);
    Skin.Symbol(g,Glyph.Image,new RectangleF(cx-14,cy-92,28,28),Skin.Accent);
    TextRenderer.DrawText(g,Lex.T("Bir görselle başla"),emptyFont,new Rectangle(12,cy-36,Math.Max(1,Width-24),38),Skin.Ink,f);
    TextRenderer.DrawText(g,Lex.T("Bir dosya aç, buraya sürükle ya da panodan yapıştır."),hintFont,new Rectangle(20,cy+8,Math.Max(1,Width-40),48),Skin.Muted,
     TextFormatFlags.HorizontalCenter|TextFormatFlags.Top|TextFormatFlags.WordBreak|(Lex.Rtl?TextFormatFlags.RightToLeft:0));
    var keyA=new Rectangle(cx-72,cy+64,66,28);var keyB=new Rectangle(cx+6,cy+64,66,28);
    Skin.Surface(g,keyA,8,Skin.Card,Skin.Border);Skin.Surface(g,keyB,8,Skin.Card,Skin.Border);
    TextRenderer.DrawText(g,"Ctrl+O",hintFont,keyA,Skin.Muted,f);
    TextRenderer.DrawText(g,"Ctrl+V",hintFont,keyB,Skin.Muted,f);
    return;
   }
   if(frame.IsEmpty)return;
   using(var background=new SolidBrush(Engine.Matte))g.FillRectangle(background,frame);g.InterpolationMode=InterpolationMode.HighQualityBicubic;if(frame.Size==Source.Size)g.DrawImageUnscaled(Source,frame.Location);else g.DrawImage(Source,frame);
   foreach(var r in Marks)g.FillRectangle(Brushes.Black,Box(r,frame));
   DrawComposition(g,frame,true);
   if(dragging){
    Rectangle r=Engine.Selection(origin,cursor,frame,Source.Size);
    if(r.Width>0&&r.Height>0){Rectangle p=Box(r,frame);using(var pen=new Pen(Color.FromArgb(126,161,255),2)){g.FillRectangle(Brushes.Black,p);g.DrawRectangle(pen,p);}}
   }
   DrawHandles(g,frame);
  }
  protected override void Dispose(bool disposing){if(disposing){if(Source!=null)Source.Dispose();if(LogoLayer.Logo!=null)LogoLayer.Logo.Dispose();if(menu!=null)menu.Dispose();emptyFont.Dispose();hintFont.Dispose();}base.Dispose(disposing);}
 }
 sealed class Studio:Form {
  readonly Canvas canvas=new Canvas();
  readonly HeaderWordmark wordmark=new HeaderWordmark();
  readonly ComboBox language=new ComboBox();
  Label localBadge;
  readonly Label status=new Label();
  readonly ComboBox preset=new ComboBox(), position=new ComboBox(),tool=new ComboBox(),layerChoice=new ComboBox();
  readonly TextBox xSize=new TextBox(), ySize=new TextBox(), watermarkText=new TextBox();
  readonly NumericUpDown opacity=new NumericUpDown(),layerSize=new NumericUpDown();
  Button export,undo,clear,preview,logoChoose,logoRemove,colorButton;
  Label sizeHint,logoHint;
  TableLayoutPanel customGrid,properties,drawingSettings;
  readonly NumericUpDown strokeWidth=new NumericUpDown();
  Panel drawSwatch;
  bool syncing;
  string inputPath, baseName="Hamage-Shot";
  static readonly Color Ink=Skin.Ink,Muted=Skin.Muted,Border=Skin.Border,Accent=Skin.Accent;
  const int Custom=6;
  public Studio(){
   Text="Hamage Shot Studio";Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);ClientSize=new Size(1130,795);MinimumSize=new Size(760,560);
   StartPosition=FormStartPosition.CenterScreen;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
   Font=new Font("Segoe UI",10);ForeColor=Ink;BackColor=Skin.Background;
   var shell=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(18,14,18,12)};
   shell.RowStyles.Add(new RowStyle(SizeType.Absolute,84));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,34));Controls.Add(shell);
   var header=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,0,0,8),BackColor=Skin.Background};
   shell.Controls.Add(header,0,0);
   var brand=new Panel{Size=new Size(40,40),Location=new Point(0,6),AccessibleName="HamageSoft logosu"};
   brand.Paint+=(s,e)=>PaintBrand(e.Graphics,brand.ClientRectangle);header.Controls.Add(brand);
   header.Controls.Add(wordmark);
   var local=localBadge=new Label{Text="YEREL  ·  1.0.0",AutoSize=false,Size=new Size(116,29),TextAlign=ContentAlignment.MiddleCenter,
    BackColor=Skin.Background,ForeColor=Accent,Font=new Font("Segoe UI",9,FontStyle.Bold),Margin=new Padding(0)};
   local.Paint+=(s,e)=>{Skin.Surface(e.Graphics,local.ClientRectangle,9,Skin.Tint,Skin.Border);
    TextRenderer.DrawText(e.Graphics,local.Text,local.Font,local.ClientRectangle,Accent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);};
   var badgeArea=new Panel{Dock=DockStyle.Right,Width=260,Margin=new Padding(0),BackColor=Skin.Background};
   local.Location=new Point(0,12);badgeArea.Controls.Add(local);
   StyleDrop(language,"Dil");language.Location=new Point(128,12);language.Width=132;language.DropDownWidth=160;
   language.Items.AddRange(Lex.Names);language.SelectedIndex=Lex.Index;badgeArea.Controls.Add(language);header.Controls.Add(badgeArea);
   Action arrangeHeader=()=>{
    int left=brand.Right+11;
    var bounds=new Rectangle(left,0,Math.Max(1,header.ClientSize.Width-left-badgeArea.Width-10),Math.Max(1,header.ClientSize.Height));
    if(wordmark.Bounds!=bounds)wordmark.Bounds=bounds;
   };
   header.Layout+=(s,e)=>arrangeHeader();arrangeHeader();
   var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(0)};
   body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,308));shell.Controls.Add(body,0,1);
   var stage=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=new Padding(0,0,16,0)};
   stage.RowStyles.Add(new RowStyle(SizeType.Absolute,46));stage.RowStyles.Add(new RowStyle(SizeType.Percent,100));body.Controls.Add(stage,0,0);
   var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill,Margin=new Padding(0),WrapContents=false,AutoScroll=true};
   stage.Controls.Add(toolbar,0,0);
   toolbar.Controls.Add(Make("Dosya aç",OpenFile,false,Glyph.Folder));toolbar.Controls.Add(Make("Panodan al",PasteImage,false,Glyph.Clipboard));
   undo=Make("Geri al",canvas.Undo,false,Glyph.Undo);undo.AccessibleDescription="Son çizimi veya maskeyi geri al (Ctrl+Z)";clear=Make("Maskeleri sil",canvas.ResetMarks,false,Glyph.Trash);
   toolbar.Controls.Add(undo);toolbar.Controls.Add(clear);
   foreach(Control button in toolbar.Controls)button.BackColor=Skin.Background;
   canvas.Margin=new Padding(0);stage.Controls.Add(canvas,0,1);

   var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Margin=new Padding(0),Padding=new Padding(0),BackColor=Skin.Background};
   right.RowStyles.Add(new RowStyle(SizeType.Percent,100));right.RowStyles.Add(new RowStyle(SizeType.Absolute,91));right.RowStyles.Add(new RowStyle(SizeType.Absolute,28));body.Controls.Add(right,1,0);
   var scroll=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0),BackColor=Skin.Background,AutoScroll=true};
   right.Controls.Add(scroll,0,0);

   var rail=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,
    BackColor=Skin.Background,Margin=new Padding(0),Padding=new Padding(0,0,3,0)};
   rail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));scroll.Controls.Add(rail);
   var fields=Card(rail,"Çalışma aracı",Glyph.Tuning);
   StyleDrop(tool,"Çalışma aracı");
   tool.Items.AddRange(new object[]{"Maske çiz","Metin ve logoyu taşı","Serbest kalem","Düz çizgi","Ok","Dikdörtgen","Elips"});tool.SelectedIndex=0;Add(fields,tool,0,0);
   drawingSettings=new TableLayoutPanel{ColumnCount=2,RowCount=2,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,BackColor=Color.Transparent};
   drawingSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));drawingSettings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
   drawingSettings.Controls.Add(Caption("Kalınlık (px)",9,false),0,0);drawingSettings.Controls.Add(Caption("Çizim rengi",9,false),1,0);
   strokeWidth.Minimum=1;strokeWidth.Maximum=120;strokeWidth.Value=5;strokeWidth.AccessibleName="Çizgi kalınlığı (kaynak piksel)";strokeWidth.Dock=DockStyle.Fill;
   drawingSettings.Controls.Add(strokeWidth,0,1);
   var palette=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=new Padding(0),BackColor=Color.Transparent};
   drawSwatch=new Panel{Width=14,Height=14,BackColor=canvas.DrawColor,Margin=new Padding(0,10,6,0)};
   palette.Controls.Add(drawSwatch);palette.Controls.Add(Make("Seç",ChooseDrawColor,false));drawingSettings.Controls.Add(palette,1,1);
   Add(fields,drawingSettings,9,0);drawingSettings.Visible=false;

   fields=Card(rail,"Çıktı boyutu",Glyph.Image);StyleDrop(preset,"Çıktı boyutu");
   preset.Items.AddRange(new object[]{"Orijinal","Mağaza · 1280 × 800","Mağaza · 640 × 400","Geniş · 1920 × 1080","Kare · 1080 × 1080","Dikey · 1080 × 1920","Özel ölçü"});
   preset.SelectedIndex=1;Add(fields,preset,0,0);
   var grid=customGrid=new TableLayoutPanel{ColumnCount=2,RowCount=2,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,BackColor=Color.Transparent};
   grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
   grid.Controls.Add(Caption("Genişlik (px)",9,false),0,0);grid.Controls.Add(Caption("Yükseklik (px)",9,false),1,0);
   xSize.Text="1280";ySize.Text="800";
   var w=Field(xSize,"Genişlik (px)",5);w.Dock=DockStyle.Fill;w.Margin=new Padding(0,2,5,1);grid.Controls.Add(w,0,1);
   var h=Field(ySize,"Yükseklik (px)",5);h.Dock=DockStyle.Fill;h.Margin=new Padding(5,2,0,1);grid.Controls.Add(h,1,1);Add(fields,grid,7,0);
   sizeHint=Caption("",9,false);sizeHint.AutoSize=false;sizeHint.Height=24;Add(fields,sizeHint,5,0);

   fields=Card(rail,"Metin ve filigran",Glyph.Layers);
   Add(fields,Caption("Metin",9,true),0,4);Add(fields,Field(watermarkText,"Görsele eklenecek metin",100),0,8);
   var logos=new TableLayoutPanel{ColumnCount=2,RowCount=1,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,BackColor=Color.Transparent};
   logos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,64));logos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,36));
   logoChoose=Make("Logo seç",ChooseLogo,false,Glyph.Image);logoRemove=Make("Kaldır",RemoveLogo,false,Glyph.X);
   logoChoose.Dock=logoRemove.Dock=DockStyle.Fill;logoRemove.Margin=new Padding(0,1,0,3);
   logos.Controls.Add(logoChoose,0,0);logos.Controls.Add(logoRemove,1,0);Add(fields,logos,0,0);
   logoHint=Caption("Logo seçilmedi",9,false);logoHint.Height=24;logoHint.AutoSize=false;logoHint.AutoEllipsis=true;Add(fields,logoHint,1,7);

   Add(fields,Caption("Düzenlenen öğe",9,true),0,4);
   StyleDrop(layerChoice,"Düzenlenen öğe");
   layerChoice.Items.AddRange(new object[]{"Metin","Logo"});layerChoice.SelectedIndex=0;Add(fields,layerChoice,0,8);
   properties=new TableLayoutPanel{ColumnCount=2,RowCount=2,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,BackColor=Color.Transparent};
   properties.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));properties.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
   properties.Controls.Add(Caption("Boyut (%)",9,false),0,0);properties.Controls.Add(Caption("Opaklık (%)",9,false),1,0);
   layerSize.Minimum=1;layerSize.Maximum=Layer.NumericMaximum;layerSize.Value=Layer.DefaultSize;layerSize.AccessibleName="Seçili öğe boyutu (%)";layerSize.Dock=DockStyle.Fill;
   opacity.Minimum=5;opacity.Maximum=100;opacity.Value=100;opacity.AccessibleName="Seçili öğe opaklığı (%)";opacity.Dock=DockStyle.Fill;
   layerSize.Margin=new Padding(0,3,5,0);opacity.Margin=new Padding(5,3,0,0);
   foreach(var input in new[]{strokeWidth,layerSize,opacity}){input.BorderStyle=BorderStyle.FixedSingle;input.BackColor=Color.FromArgb(248,249,252);input.ForeColor=Ink;}
   properties.Controls.Add(layerSize,0,1);properties.Controls.Add(opacity,1,1);Add(fields,properties,0,8);
   var layoutTools=new TableLayoutPanel{ColumnCount=2,RowCount=1,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,BackColor=Color.Transparent};
   layoutTools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,56));layoutTools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,44));
   colorButton=Make("Metin rengi",ChooseColor,false,Glyph.Palette);colorButton.Dock=DockStyle.Fill;layoutTools.Controls.Add(colorButton,0,0);
   StyleDrop(position,"Öğeyi köşeye hizala");position.Items.AddRange(new object[]{"Hizala","Sağ alt","Sol alt","Sağ üst","Sol üst"});position.SelectedIndex=0;
   position.Dock=DockStyle.Fill;position.Margin=new Padding(0,4,0,0);layoutTools.Controls.Add(position,1,0);Add(fields,layoutTools,0,4);
   var reorderHint=Caption("Katman sırası için öğeye sağ tıkla.",9,false);reorderHint.MaximumSize=new Size(250,0);Add(fields,reorderHint,0,0);
   var actions=new TableLayoutPanel{ColumnCount=1,RowCount=2,Dock=DockStyle.Fill,Margin=new Padding(0),Padding=new Padding(0,6,3,0),BackColor=Skin.Background};
   actions.RowStyles.Add(new RowStyle(SizeType.Percent,50));actions.RowStyles.Add(new RowStyle(SizeType.Percent,50));right.Controls.Add(actions,0,1);
   preview=Make("Çıktı önizlemesi",PreviewImage,false,Glyph.Eye);export=Make("PNG kaydet",SaveImage,true,Glyph.Download);preview.Margin=new Padding(0,1,0,4);export.Margin=new Padding(0,1,0,3);preview.BackColor=export.BackColor=Skin.Background;
   preview.Dock=DockStyle.Fill;export.Dock=DockStyle.Fill;actions.Controls.Add(preview,0,0);actions.Controls.Add(export,0,1);
   var site=new LinkLabel{Text="hamagesoft.com",Dock=DockStyle.Fill,BackColor=Skin.Background,LinkColor=Accent,ActiveLinkColor=Ink,VisitedLinkColor=Accent,AutoSize=false,TextAlign=ContentAlignment.MiddleRight,Padding=new Padding(0,0,5,0),Margin=new Padding(0)};
   site.LinkClicked+=(s,e)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://hamagesoft.com/"){UseShellExecute=true});}catch{Notice("Tarayıcı açılamadı.");}};right.Controls.Add(site,0,2);
   status.AutoSize=false;status.Dock=DockStyle.Fill;status.ForeColor=Muted;status.TextAlign=ContentAlignment.MiddleLeft;status.Margin=new Padding(1,0,0,0);shell.Controls.Add(status,0,2);

   foreach(Control control in new Control[]{xSize,ySize})control.TextChanged+=(s,e)=>RefreshState();
   preset.SelectedIndexChanged+=(s,e)=>RefreshState();
   tool.SelectedIndexChanged+=(s,e)=>{
    if(syncing)return;canvas.SetTool((DrawTool)tool.SelectedIndex);drawingSettings.Visible=tool.SelectedIndex>=(int)DrawTool.Pen;
   };
   strokeWidth.ValueChanged+=(s,e)=>canvas.DrawWidth=(int)strokeWidth.Value;
   layerChoice.SelectedIndexChanged+=(s,e)=>{if(syncing)return;SelectLayer(layerChoice.SelectedIndex==1?canvas.LogoLayer:canvas.CaptionLayer);};
   watermarkText.TextChanged+=(s,e)=>{
    var layer=canvas.CaptionLayer;bool wasPresent=layer.Present;layer.Text=watermarkText.Text;
    if(layer.Present){
     if(!wasPresent){layer.SizePct=Layer.DefaultSize;canvas.PromoteLayer(layer);}
     SelectLayer(layer);
    }else{canvas.DropLayer(layer);RefreshState();}
   };
   layerSize.ValueChanged+=(s,e)=>{if(!syncing&&canvas.Selected!=null){canvas.Selected.SizePct=(int)layerSize.Value;canvas.Invalidate();}};
   opacity.ValueChanged+=(s,e)=>{if(!syncing&&canvas.Selected!=null){canvas.Selected.Alpha=(int)opacity.Value;canvas.Invalidate();}};
   position.SelectedIndexChanged+=(s,e)=>{
    if(syncing||position.SelectedIndex<=0||canvas.Selected==null)return;
    canvas.Selected.Corner(position.SelectedIndex-1);position.SelectedIndex=0;canvas.Invalidate();
   };
   canvas.CaptionLayer.Corner(0);canvas.LogoLayer.Corner(2);canvas.Selected=canvas.CaptionLayer;
   canvas.SizeEdited=RefreshLayers;canvas.Updated=RefreshState;canvas.AllowDrop=true;canvas.DragEnter+=(s,e)=>e.Effect=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
   canvas.DragDrop+=(s,e)=>{var list=e.Data.GetData(DataFormats.FileDrop) as string[];if(list!=null&&list.Length>0)LoadImage(list[0]);};
   CollectControls(this);ApplyLanguage();customGrid.Visible=false;
   language.SelectedIndexChanged+=(s,e)=>{if(syncing||language.SelectedIndex<0)return;Lex.Select(Lex.Codes[language.SelectedIndex]);ApplyLanguage();Lex.Save();};
  }
  protected override void OnShown(EventArgs e){base.OnShown(e);RefreshState();}
  static void PaintBrand(Graphics g,Rectangle r){
   var old=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(r.Width/64f,r.Height/64f);
   using(var p=new GraphicsPath()){
    p.AddArc(0,0,24,24,180,90);p.AddArc(40,0,24,24,270,90);p.AddArc(40,40,24,24,0,90);p.AddArc(0,40,24,24,90,90);p.CloseFigure();
    using(var brush=new SolidBrush(Color.FromArgb(33,28,36)))g.FillPath(brush,p);
   }
   using(var ink=new SolidBrush(Color.FromArgb(201,181,239)))g.FillPolygon(ink,new[]{new Point(14,12),new Point(27,12),new Point(27,26),new Point(37,26),new Point(37,12),new Point(50,12),new Point(50,52),new Point(37,52),new Point(37,38),new Point(27,38),new Point(27,52),new Point(14,52)});
   g.Restore(old);
  }

  static TableLayoutPanel Card(TableLayoutPanel rail,string caption,Glyph glyph){
   var card=new StudioCard{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,
    BackColor=Skin.Background,Margin=new Padding(0,0,0,9),Padding=new Padding(13,10,13,10)};
   card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));rail.Controls.Add(card);
   var head=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,BackColor=Color.Transparent};
   var icon=new Panel{Width=18,Height=18,Margin=new Padding(0,1,6,0),BackColor=Color.Transparent};
   icon.Paint+=(s,e)=>Skin.Symbol(e.Graphics,glyph,icon.ClientRectangle,Accent);
   head.Controls.Add(icon);head.Controls.Add(Caption(caption,11,true));Add(card,head,0,8);
   return card;
  }
  static Label Caption(string text,int size,bool bold){
   return new Label{Text=text,Tag=String.IsNullOrEmpty(text)?null:text,AutoSize=true,BackColor=Color.Transparent,ForeColor=bold?Ink:Muted,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),Margin=new Padding(0)};
  }
  static void Add(TableLayoutPanel p,Control c,int top,int bottom){c.Dock=DockStyle.Fill;c.Margin=new Padding(0,top,0,bottom);p.Controls.Add(c);}
  static void StyleDrop(ComboBox b,string title){
   b.DropDownStyle=ComboBoxStyle.DropDownList;b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(246,247,251);b.ForeColor=Ink;b.AccessibleName=title;
   b.DrawMode=DrawMode.OwnerDrawFixed;b.ItemHeight=25;
   b.DrawItem+=(s,e)=>{
    if(e.Index<0)return;
    bool active=(e.State&DrawItemState.Selected)!=0, edit=(e.State&DrawItemState.ComboBoxEdit)!=0;
    var bg=SystemInformation.HighContrast?(active?SystemColors.Highlight:SystemColors.Window):active&&!edit?Skin.Tint:b.BackColor;
    var fg=SystemInformation.HighContrast?(active?SystemColors.HighlightText:SystemColors.WindowText):b.Enabled?Ink:Muted;
    using(var fill=new SolidBrush(bg))e.Graphics.FillRectangle(fill,e.Bounds);
    var rect=Rectangle.Inflate(e.Bounds,-7,0);
    TextRenderer.DrawText(e.Graphics,b.GetItemText(b.Items[e.Index]),b.Font,rect,fg,
     TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|(b.RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
    e.DrawFocusRectangle();
   };
  }
  static Panel Field(TextBox input,string title,int max){
   var outer=new Panel{Height=32,Padding=new Padding(9,6,9,2),BackColor=Skin.Card};
   input.Dock=DockStyle.Top;input.MaxLength=max;input.BorderStyle=BorderStyle.None;input.AccessibleName=title;input.BackColor=Color.FromArgb(248,249,252);input.ForeColor=Ink;
   outer.Controls.Add(input);
   outer.Paint+=(s,e)=>Skin.Surface(e.Graphics,outer.ClientRectangle,7,input.BackColor,input.Focused?Accent:Border);
   input.GotFocus+=(s,e)=>outer.Invalidate();input.LostFocus+=(s,e)=>outer.Invalidate();return outer;
  }
  Button Make(string title,Action action,bool primary,Glyph glyph=Glyph.None){
   var b=new StudioButton(primary,glyph){Text=title,Tag=title,AccessibleName=title,Margin=new Padding(0,1,7,3)};
   b.Click+=(s,e)=>action();return b;
  }

  sealed class LocalControl {
   public Control Control;
   public string Label,Name,Description;
   public string[] Items;
  }
  readonly List<LocalControl> localControls=new List<LocalControl>();
  void CollectControls(Control parent){
   foreach(Control c in parent.Controls){
    var entry=new LocalControl{Control=c,Label=c.Tag as string,Name=c.AccessibleName,Description=c.AccessibleDescription};
    var box=c as ComboBox;
    if(box!=null&&box!=language){
     entry.Items=new string[box.Items.Count];
     for(int i=0;i<entry.Items.Length;i++)entry.Items[i]=box.GetItemText(box.Items[i]);
     entry.Name=c.AccessibleName;
    }
    localControls.Add(entry);
    if(c.Controls.Count>0&&!(c is NumericUpDown))CollectControls(c);
   }
  }
  void ApplyLanguage(){
   SuspendLayout();syncing=true;
   try{
    foreach(var entry in localControls){
     var c=entry.Control;
     if(entry.Label!=null&&(c!=logoHint||canvas.LogoLayer.Logo==null))c.Text=Lex.T(entry.Label);
     if(entry.Name!=null)c.AccessibleName=Lex.Accessible(entry.Name);
     if(entry.Description!=null)c.AccessibleDescription=Lex.T("Geri al")+" (Ctrl+Z)";
     if(c is Label&&c!=localBadge&&!(c is LinkLabel)||c is TextBox||c is StudioButton||c is ComboBox&&c!=language)c.RightToLeft=Lex.Direction;
     if(entry.Items==null)continue;
     var box=(ComboBox)c;int old=box.SelectedIndex;box.BeginUpdate();
     try{box.Items.Clear();foreach(string item in entry.Items)box.Items.Add(Lex.Item(item));box.SelectedIndex=old;}finally{box.EndUpdate();}
    }
    localBadge.Text=Lex.T("YEREL")+"  ·  1.0.0";
    canvas.AccessibleName=Lex.T("Ekran görüntüsü düzenleyici");
    wordmark.AccessibleDescription=Lex.T("Ekran görüntüsü düzenleyici");
    wordmark.Invalidate();canvas.Invalidate();localBadge.Invalidate();
   }finally{syncing=false;ResumeLayout(true);}
   RefreshState();
  }
  public bool VerifyLanguages(){
   int previous=language.SelectedIndex;
   canvas.SetSource(new Bitmap(80,60));
   watermarkText.Text="Sample • لا تغيّر النص";preset.SelectedIndex=2;
   var source=canvas.Source;var text=watermarkText.Text;var selection=tool.SelectedIndex;
   try{
    if(language.Items.Count!=11||!Lex.Verify())return false;
    for(int i=0;i<11;i++){
     Lex.Select(Lex.Codes[i]);ApplyLanguage();
     if(export.Text!=Lex.T("PNG kaydet")||undo.Text!=Lex.T("Geri al")||tool.GetItemText(tool.Items[0])!=Lex.T("Maske çiz"))return false;
     if(tool.SelectedIndex!=selection||preset.SelectedIndex!=2||canvas.Source!=source||watermarkText.Text!=text)return false;
     if(watermarkText.RightToLeft!=Lex.Direction||!wordmark.VerifyRows()||!status.Text.Contains("640"))return false;
     using(var bitmap=Output(new Size(120,100)))if(bitmap.Size!=new Size(120,100))return false;
    }
    return true;
   }finally{Lex.Select(Lex.Codes[previous]);ApplyLanguage();}
  }
  bool ReadTarget(out Size target){
   if(preset.SelectedIndex==Custom)return Engine.TrySize(xSize.Text,ySize.Text,out target);
   target=Engine.Sizes[Math.Max(0,preset.SelectedIndex)];return true;
  }
  void RefreshState(){
   if(export==null)return;
   bool custom=preset.SelectedIndex==Custom, has=canvas.Source!=null; xSize.Enabled=ySize.Enabled=custom;if(customGrid.Visible!=custom&&Visible)customGrid.Visible=custom;
   Size target;bool valid=ReadTarget(out target);
   sizeHint.Text=Lex.T(custom&&!valid?"1–8192 px; en fazla 30 MP.":"En-boy oranı korunur.");
   sizeHint.ForeColor=valid?Muted:Color.FromArgb(156,45,45);
   export.Enabled=preview.Enabled=has&&valid;undo.Enabled=has&&canvas.CanUndo;clear.Enabled=has&&canvas.Marks.Count>0;
   RefreshLayers();
   if(!has){status.Text="Ctrl+O: "+Lex.T("Dosya aç")+"   ·   Ctrl+V: "+Lex.T("Panodan al");return;}
   if(target.IsEmpty)target=canvas.Source.Size;
   status.Text=Lex.Format("Kaynak {0} × {1}   ·   {2} maske, {3} çizim   ·   {4}",canvas.Source.Width,canvas.Source.Height,canvas.Marks.Count,canvas.DrawingCount,valid?Lex.Ltr(String.Format("PNG {0} × {1}",target.Width,target.Height)):Lex.T("Özel ölçüyü düzelt"));
  }

  void SelectLayer(Layer layer){
   canvas.Selected=layer;if(tool.SelectedIndex!=1)tool.SelectedIndex=1;RefreshState();
  }
  void RefreshLayers(){
   if(syncing)return;
   syncing=true;
   try{
    var layer=canvas.Selected;
    bool text=layer==canvas.CaptionLayer;
    bool present=layer!=null&&layer.Present;
    layerChoice.SelectedIndex=text?0:1;
    layerSize.Value=layer==null?Layer.DefaultSize:layer.SizePct;
    opacity.Value=layer==null?100:layer.Alpha;
    properties.Enabled=present;position.Enabled=present;colorButton.Enabled=present&&text;
    logoRemove.Enabled=canvas.LogoLayer.Logo!=null;
   }finally{syncing=false;}
   canvas.Invalidate();
  }
  void ChooseDrawColor(){
   using(var dlg=new ColorDialog{Color=canvas.DrawColor,FullOpen=true}){
    if(dlg.ShowDialog(this)!=DialogResult.OK)return;
    canvas.DrawColor=dlg.Color;drawSwatch.BackColor=dlg.Color;
   }
  }
  void ChooseColor(){
   using(var dlg=new ColorDialog{Color=canvas.CaptionLayer.Color,FullOpen=true}){
    if(dlg.ShowDialog(this)!=DialogResult.OK)return;
    canvas.CaptionLayer.Color=dlg.Color;canvas.Invalidate();
   }
  }
  void ChooseLogo(){
   using(var file=new OpenFileDialog{Title=Lex.T("Filigran için logo seç"),Filter=Lex.T("Görseller")+"|*.png;*.jpg;*.jpeg;*.bmp",CheckFileExists=true}){
    if(file.ShowDialog(this)!=DialogResult.OK)return;
    try{
     var layer=canvas.LogoLayer;var next=Engine.Read(file.FileName);
     if(layer.Logo!=null)layer.Logo.Dispose();
     layer.Logo=next;layer.SizePct=Layer.DefaultSize;canvas.PromoteLayer(layer);logoHint.Text=Path.GetFileName(file.FileName);SelectLayer(layer);
    }
    catch(Exception e){Notice(Lex.T("Logo açılamadı.")+" "+e.Message);}
   }
  }
  void RemoveLogo(){
   var layer=canvas.LogoLayer;
   if(layer.Logo!=null)layer.Logo.Dispose();layer.Logo=null;canvas.DropLayer(layer);logoHint.Text=Lex.T("Logo seçilmedi");RefreshState();
  }
  Bitmap Output(Size target){
   var result=Engine.Render(canvas.Source,canvas.Marks,target);
   try{
    using(var g=Graphics.FromImage(result)){
     var frame=Engine.Fit(canvas.Source.Size,new Rectangle(Point.Empty,result.Size));
     canvas.DrawComposition(g,frame,false);
    }
    return result;
   }catch{result.Dispose();throw;}
  }
  void PreviewImage(){
   Size target;if(canvas.Source==null||!ReadTarget(out target))return;
   try{using(var b=Output(target))
   using(var popup=new Form{Text=Lex.Format("Çıktı önizlemesi · {0} × {1} PNG",b.Width,b.Height),StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(800,600),KeyPreview=true})
   using(var view=new PictureBox{Dock=DockStyle.Fill,Image=b,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(37,38,48)}){
    popup.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)popup.Close();};popup.Controls.Add(view);popup.ShowDialog(this);view.Image=null;
   }}catch(Exception e){Notice(Lex.T("Önizleme oluşturulamadı.")+" "+e.Message);}
  }

  public bool VerifyLayers(){
   canvas.SetSource(new Bitmap(480,280));
   using(var g=Graphics.FromImage(canvas.Source))g.Clear(Color.FromArgb(30,30,45));
   canvas.CaptionLayer.X=0.08f;canvas.CaptionLayer.Y=0.10f;
   canvas.LogoLayer.X=0.09f;canvas.LogoLayer.Y=0.62f;
   watermarkText.Text="Hamage";
   if(layerSize.Value!=15||canvas.CaptionLayer.SizePct!=15||canvas.LogoLayer.SizePct!=15)return false;
   if(!canvas.VerifyHandles(canvas.CaptionLayer,()=> (int)layerSize.Value))return false;
   if(!canvas.VerifyOverflowDrag(canvas.CaptionLayer,()=> (int)layerSize.Value))return false;
   layerSize.Value=350;
   if(canvas.CaptionLayer.SizePct!=350)return false;
   layerSize.Value=19;watermarkText.Text="";watermarkText.Text="Hamage";
   if(layerSize.Value!=15||canvas.CaptionLayer.SizePct!=15)return false;
   canvas.CaptionLayer.X=0.08f;canvas.CaptionLayer.Y=0.10f;
   canvas.LogoLayer.Logo=new Bitmap(24,12,PixelFormat.Format32bppArgb);
   using(var g=Graphics.FromImage(canvas.LogoLayer.Logo))g.FillRectangle(Brushes.Lime,3,1,18,10);
   SelectLayer(canvas.CaptionLayer);layerSize.Value=12;opacity.Value=100;canvas.CaptionLayer.Color=Color.Red;
   if(!canvas.EditLayers||!canvas.VerifyDrag(canvas.CaptionLayer)||canvas.CaptionLayer.SizePct!=12)return false;
   SelectLayer(canvas.LogoLayer);layerSize.Value=26;opacity.Value=100;
   if(!canvas.VerifyDrag(canvas.LogoLayer)||canvas.LogoLayer.SizePct!=26||layerChoice.SelectedIndex!=1)return false;
   canvas.Marks.Add(new Rectangle(10,10,35,35));
   Size target=new Size(700,600);var frame=Engine.Fit(canvas.Source.Size,new Rectangle(Point.Empty,target));
   using(var result=Output(target)){
    var text=Rectangle.Ceiling(canvas.CaptionLayer.Bounds(frame));
    var logoBox=canvas.LogoLayer.Bounds(frame);
    var lc=Point.Round(new PointF(logoBox.X+logoBox.Width/2,logoBox.Y+logoBox.Height/2));
    if(result.GetPixel(lc.X,lc.Y).ToArgb()!=Color.Lime.ToArgb())return false;
    int red=0;
    for(int y=text.Top;y<text.Bottom;y++)for(int x=text.Left;x<text.Right;x++){
     var px=result.GetPixel(x,y);if(px.R>200&&px.G<40&&px.B<55)red++;
    }
    if(red<20||result.GetPixel(frame.X+30,frame.Y+30).ToArgb()!=Color.Black.ToArgb())return false;
    opacity.Value=50;
    using(var faded=Output(target)){
     var px=faded.GetPixel(lc.X,lc.Y);if(px.G<125||px.G>160||px.R==0)return false;
    }
   }
   using(var visual=new Bitmap(canvas.Width,canvas.Height)){
    canvas.DrawToBitmap(visual,canvas.ClientRectangle);
    var area=Engine.FitPreview(canvas.Source.Size,Rectangle.Inflate(canvas.ClientRectangle,-24,-24));
    var b=canvas.LogoLayer.Bounds(area);
    var px=visual.GetPixel((int)(b.X+b.Width/2),(int)(b.Y+b.Height/2));
    if(px.G<125||px.G>160)return false;
   }
   return true;
  }
  public bool VerifyOverflowOutput(){
   canvas.SetSource(new Bitmap(480,280));
   using(var g=Graphics.FromImage(canvas.Source))g.Clear(Color.Navy);
   if(canvas.LogoLayer.Logo!=null)canvas.LogoLayer.Logo.Dispose();
   var layer=canvas.LogoLayer;layer.Logo=new Bitmap(32,16,PixelFormat.Format32bppArgb);
   using(var g=Graphics.FromImage(layer.Logo))g.Clear(Color.Lime);
   watermarkText.Text="";SelectLayer(layer);layer.Alpha=100;
   if(!canvas.VerifyOverflowDrag(layer,()=> (int)layerSize.Value))return false;
   layerSize.Value=350;layer.X=layer.Y=.5f;
   if(layer.SizePct!=350)return false;
   var target=new Size(400,400);
   using(var result=Output(target)){
    if(result.GetPixel(200,200).ToArgb()!=Color.Lime.ToArgb()||result.GetPixel(200,10).ToArgb()!=Engine.Matte.ToArgb())return false;
   }
   RemoveLogo();watermarkText.Text="H";SelectLayer(canvas.CaptionLayer);
   canvas.CaptionLayer.X=canvas.CaptionLayer.Y=.5f;canvas.CaptionLayer.Color=Color.Red;layerSize.Value=400;
   using(var result=Output(target)){
    bool red=false;
    for(int y=125;y<275;y++)if(result.GetPixel(200,y).ToArgb()==Color.Red.ToArgb())red=true;
    if(!red||result.GetPixel(200,10).ToArgb()!=Engine.Matte.ToArgb())return false;
   }
   layerSize.Value=1000000;
   using(var result=Output(target))return result.GetPixel(200,10).ToArgb()==Engine.Matte.ToArgb();
  }

  public bool VerifyDrawing(){
   RemoveLogo();watermarkText.Text="";
   canvas.SetSource(new Bitmap(400,200));
   using(var g=Graphics.FromImage(canvas.Source))g.Clear(Color.White);
   canvas.DrawColor=Color.Red;strokeWidth.Value=8;
   Func<float,float,PointF> P=(x,y)=>new PointF(x,y);
   tool.SelectedIndex=(int)DrawTool.Pen;canvas.TestDraw(P(.07f,.24f),P(.12f,.10f),P(.17f,.24f));
   tool.SelectedIndex=(int)DrawTool.Line;canvas.TestDraw(P(.22f,.20f),P(.27f,.20f),P(.32f,.20f));
   tool.SelectedIndex=(int)DrawTool.Arrow;canvas.TestDraw(P(.38f,.20f),P(.44f,.20f),P(.50f,.20f));
   tool.SelectedIndex=(int)DrawTool.Rectangle;canvas.TestDraw(P(.55f,.20f),P(.60f,.26f),P(.67f,.36f));
   tool.SelectedIndex=(int)DrawTool.Ellipse;canvas.TestDraw(P(.73f,.20f),P(.82f,.32f),P(.91f,.44f));
   tool.SelectedIndex=(int)DrawTool.Mask;canvas.TestDraw(P(.10f,.60f),P(.15f,.70f),P(.24f,.80f));
   if(canvas.DrawingCount!=5||canvas.Marks.Count!=1||!undo.Enabled||!clear.Enabled)return false;
   Size size=new Size(800,600);var area=Engine.Fit(canvas.Source.Size,new Rectangle(Point.Empty,size));
   Func<Bitmap,float,float,Color> pixel=(b,x,y)=>b.GetPixel(area.X+(int)(x*area.Width),area.Y+(int)(y*area.Height));
   using(var b=Output(size)){
    var marks=new[]{P(.12f,.10f),P(.27f,.20f),P(.45f,.20f),P(.61f,.20f),P(.82f,.20f)};
    foreach(var p in marks)if(pixel(b,p.X,p.Y).ToArgb()!=Color.Red.ToArgb())return false;
    if(pixel(b,.61f,.28f).ToArgb()!=Color.White.ToArgb()||pixel(b,.82f,.32f).ToArgb()!=Color.White.ToArgb())return false;
    if(pixel(b,.16f,.70f).ToArgb()!=Color.Black.ToArgb()||b.GetPixel(300,15).ToArgb()!=Engine.Matte.ToArgb())return false;
   }
   using(var live=new Bitmap(canvas.Width,canvas.Height)){
    canvas.DrawToBitmap(live,canvas.ClientRectangle);
    var f=Engine.FitPreview(canvas.Source.Size,Rectangle.Inflate(canvas.ClientRectangle,-24,-24));
    if(live.GetPixel(f.Left+(int)(.27*f.Width),f.Top+(int)(.20*f.Height)).ToArgb()!=Color.Red.ToArgb())return false;
   }
   canvas.Undo();if(canvas.DrawingCount!=5||canvas.Marks.Count!=0)return false;
   canvas.TestDraw(P(.10f,.60f),P(.15f,.70f),P(.24f,.80f));
   canvas.ResetMarks();if(!undo.Enabled||clear.Enabled||canvas.Marks.Count!=0||canvas.DrawingCount!=5)return false;
   canvas.Undo();using(var b=Output(size))if(pixel(b,.82f,.20f).ToArgb()!=Color.White.ToArgb())return false;
   for(int i=0;i<4;i++)canvas.Undo();
   return canvas.DrawingCount==0&&!undo.Enabled;
  }
  public bool VerifyOrdering(){
   RemoveLogo();watermarkText.Text="";
   canvas.SetSource(new Bitmap(400,200));
   using(var g=Graphics.FromImage(canvas.Source))g.Clear(Color.White);
   var logo=canvas.LogoLayer;logo.Logo=new Bitmap(20,20);logo.Alpha=100;
   using(var g=Graphics.FromImage(logo.Logo))g.Clear(Color.Lime);
   // Arrange actual overlays with the same routines used by right-click.
   // Initialize model values before the canvas test inserts each layer.
   canvas.CaptionLayer.Text="█";canvas.CaptionLayer.Color=Color.Red;
   if(!canvas.VerifyStack())return false;
   using(var b=Output(new Size(400,200))){
    if(b.GetPixel(200,100).ToArgb()!=Color.Black.ToArgb())return false;
   }
   canvas.ResetMarks();
   return canvas.Marks.Count==0&&canvas.Source.GetPixel(200,100).ToArgb()==Color.White.ToArgb();
  }
  public bool VerifyPolish(){
   PerformLayout();if(!wordmark.VerifyRows()||!wordmark.VerifyDescenders())return false;
   foreach(var button in new[]{preview,export,undo,clear,logoChoose,logoRemove,colorButton}){
    if(button.Width<10||button.Height<10)return false;
    using(var pixels=new Bitmap(button.Width,button.Height)){
     using(var g=Graphics.FromImage(pixels))g.Clear(Color.Black);
     button.DrawToBitmap(pixels,button.ClientRectangle);
     int expected=(SystemInformation.HighContrast?SystemColors.Control:button.BackColor).ToArgb();
     foreach(var p in new[]{new Point(0,0),new Point(button.Width-1,0),new Point(0,button.Height-1),new Point(button.Width-1,button.Height-1)})
      if(pixels.GetPixel(p.X,p.Y).ToArgb()!=expected)return false;
    }
   }
   return true;
  }
  public bool VerifySizing(){
   preset.SelectedIndex=Custom;xSize.Text="1377";ySize.Text="855";Size target;
   if(!ReadTarget(out target)||target!=new Size(1377,855)||!xSize.Enabled||!ySize.Enabled)return false;
   xSize.Text="abc";if(ReadTarget(out target)||export.Enabled)return false;
   preset.SelectedIndex=1;return ReadTarget(out target)&&target==new Size(1280,800)&&!xSize.Enabled&&!canvas.CaptionLayer.Present&&!canvas.LogoLayer.Present;
  }
  void Notice(string text){MessageBox.Show(this,Lex.T(text),"Hamage Shot Studio",MessageBoxButtons.OK,MessageBoxIcon.Information,MessageBoxDefaultButton.Button1,Lex.DialogDirection);}
  void OpenFile(){
   using(var dlg=new OpenFileDialog{Title=Lex.T("Görsel seç"),Filter=Lex.T("Görseller")+"|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff",CheckFileExists=true})
    if(dlg.ShowDialog(this)==DialogResult.OK)LoadImage(dlg.FileName);
  }
  public void LoadImage(string file){
   try{var image=Engine.Read(file);inputPath=Path.GetFullPath(file);baseName=Path.GetFileNameWithoutExtension(file);canvas.SetSource(image);}
   catch(Exception e){Notice(Lex.T("Görsel açılamadı.")+" "+e.Message);}
  }
  void PasteImage(){
   try{using(Image image=Clipboard.GetImage()){
     if(image==null){Notice("Panoda görsel yok. Win+Shift+S ile bir alan yakalayıp tekrar dene.");return;}
     Bitmap copy=Engine.Own(image);inputPath=null;baseName="Hamage-Shot";canvas.SetSource(copy);
   }}catch(Exception){Notice("Pano okunamadı; tekrar dene.");}
  }
  void SaveImage(){
   Size target;if(canvas.Source==null||!ReadTarget(out target))return;
   if(canvas.Marks.Count==0 && MessageBox.Show(this,Lex.T("Bu görselde maske yok. Yine de kaydedilsin mi?"),Lex.T("Maskesiz PNG"),MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2,Lex.DialogDirection)!=DialogResult.Yes)return;
   using(var dlg=new SaveFileDialog{Title=Lex.T("PNG dışa aktar"),Filter=Lex.T("PNG görsel")+"|*.png",DefaultExt="png",AddExtension=true,OverwritePrompt=true,FileName=baseName+"-shot.png"}){
    if(dlg.ShowDialog(this)!=DialogResult.OK)return;
    string dest=Path.GetFullPath(dlg.FileName);
    if(!String.Equals(Path.GetExtension(dest),".png",StringComparison.OrdinalIgnoreCase)){Notice("PNG uzantılı bir dosya adı seç.");return;}
    if(inputPath!=null && String.Equals(dest,inputPath,StringComparison.OrdinalIgnoreCase)){Notice("Orijinali korumak için farklı bir dosya adı seç.");return;}
    string temp=Path.Combine(Path.GetDirectoryName(dest),".hamage-"+Guid.NewGuid().ToString("N")+".tmp");
    try{
     using(var result=Output(target))using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))Engine.WritePng(result,stream);
     if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
     status.Text=Lex.T("PNG kaydedildi:")+" "+Path.GetFileName(dest);
    }catch(Exception e){Notice(Lex.T("Dosya kaydedilemedi.")+" "+e.Message);}
    finally {try{if(File.Exists(temp))File.Delete(temp);}catch{}}
   }
  }
  protected override bool ProcessCmdKey(ref Message msg,Keys k){
   if(k==(Keys.Control|Keys.O)){OpenFile();return true;}
   if(k==(Keys.Control|Keys.V)&&!watermarkText.Focused&&!xSize.Focused&&!ySize.Focused&&!layerSize.ContainsFocus&&!opacity.ContainsFocus&&!strokeWidth.ContainsFocus){PasteImage();return true;}
   if(k==(Keys.Control|Keys.Z)&&!watermarkText.Focused&&!xSize.Focused&&!ySize.Focused){canvas.Undo();return true;}
   if(k==(Keys.Control|Keys.S)){SaveImage();return true;}
   if(k==Keys.Escape){canvas.ResetGesture();return true;}return base.ProcessCmdKey(ref msg,k);
  }
 }
 static class Program {
  [DllImport("user32.dll")] static extern IntPtr GetWindowDpiAwarenessContext(IntPtr window);
  [DllImport("user32.dll")] static extern bool AreDpiAwarenessContextsEqual(IntPtr left,IntPtr right);
  [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
  static void Check(bool ok,string text){if(!ok)throw new Exception(text);}
  [STAThread] static int Main(string[] args){
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length==2 && args[0]=="--self-test"){
    Lex.Select("tr");
    try{
     using(var source=new Bitmap(200,100)){
      using(var g=Graphics.FromImage(source))g.Clear(Color.Magenta);
      using(var png=new MemoryStream()){
       source.Save(png,ImageFormat.Png);png.Position=0;using(var img=Image.FromStream(png))using(var own=Engine.Own(img))Check(own.GetPixel(15,15).ToArgb()==Color.Magenta.ToArgb(),"copy");
      }
      var result=Engine.Selection(new Point(130,90),new Point(70,50),new Rectangle(30,30,200,100),source.Size);
      Check(result==new Rectangle(40,20,60,40),"reverse selection");
      Check(Engine.Selection(new Point(10,10),new Point(500,250),new Rectangle(30,30,200,100),source.Size)==new Rectangle(0,0,200,100),"clip");
      var marks=new List<Rectangle>{result};
      foreach(Size size in Engine.Sizes) using(var b=Engine.Render(source,marks,size)) using(var data=new MemoryStream()){
       var target=size.IsEmpty?source.Size:size;
       var area=Engine.Fit(source.Size,new Rectangle(Point.Empty,target));
       Check(b.Size==target,"preset");Check(b.GetPixel(area.X+area.Width*7/20,area.Y+area.Height*2/5).ToArgb()==Color.Black.ToArgb(),"opaque mask");
       Check(b.GetPixel(area.X+area.Width*4/5,area.Y+area.Height*1/2).ToArgb()==Color.Magenta.ToArgb(),"uncovered pixel");
       Engine.WritePng(b,data);
       byte[] raw=data.GetBuffer();string tags="";
       for(int i=8;i<data.Length;){
        int length=(raw[i]<<24)|(raw[i+1]<<16)|(raw[i+2]<<8)|raw[i+3];
        string tag=System.Text.Encoding.ASCII.GetString(raw,i+4,4);
        Check(tag=="IHDR"||tag=="IDAT"||tag=="IEND","PNG metadata chunk");tags+=tag;
        i+=length+12;
       }
       Check(tags.StartsWith("IHDRIDAT")&&tags.EndsWith("IEND"),"PNG structure");
       data.Position=0;using(var decoded=Image.FromStream(data)){Check(decoded.Size==target,"PNG dimensions");}
      }
      Check(source.GetPixel(70,40).ToArgb()==Color.Magenta.ToArgb(),"original unchanged");
     }
     Size user;
     Check(Engine.TrySize("1377","855",out user)&&user==new Size(1377,855),"custom size");
     Check(!Engine.TrySize("0","1",out user)&&!Engine.TrySize("8192","8192",out user)&&!Engine.TrySize("a","100",out user),"invalid size");
     Check(Engine.FitPreview(new Size(626,278),new Rectangle(0,0,950,600)).Size==new Size(626,278),"preview never upscales");
     uint dpi;
     using(var ui=new Studio()){
      IntPtr handle=ui.Handle;ui.CreateControl();ui.PerformLayout();
      Check(ui.Controls.Count==1&&ui.VerifySizing(),"layout and inputs");
      Check(ui.VerifyPolish(),"opaque button corners or separate header text rows");
      Check(ui.VerifyLayers(),"live canvas, drag, color, scale, opacity or export alignment");
      Check(ui.VerifyOverflowOutput(),"oversized text/logo scaling and export clipping");
      Check(ui.VerifyDrawing(),"freehand, line, arrow, rectangle, ellipse, preview, export or chronological undo");
      Check(ui.VerifyOrdering(),"new layers, front/back reordering, preview/export and mask opacity");
      Check(ui.VerifyLanguages(),"11 languages, direction, live language change, state preservation or export");
      Check(AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(handle),new IntPtr(-4)),"PerMonitorV2 not active");
      dpi=GetDpiForWindow(handle);Check(dpi>=96,"window DPI");
     }

     File.WriteAllText(args[1],"PASS: Six presets, custom 1377 x 855 and invalid boundaries, text and logo watermark, permanent mask, untouched source, stripped metadata, eleven embedded interface languages and live switching, WinForms controls, clean button corner pixels and unclipped Turkish g/y glyphs at 96/120/144/192 DPI, native-size preview, live canvas and shared export geometry, hover-only handles, live text and logo scaling beyond canvas, shrinking oversized layers, large text rendering, PNG frame clipping, cancellation, 15 percent defaults, live pen/line/arrow/rectangle/ellipse and PNG export, chronological mask/drawing undo, layer insertion and front/back ordering, independent text/logo drag, text color, size, opacity, and PerMonitorV2. Window DPI: "+dpi+" ("+Math.Round(dpi*100.0/96)+"%).");
     return 0;
    }catch(Exception e){File.WriteAllText(args[1],e.ToString());return 1;}
   }
   using(var window=new Studio()){if(args.Length==1&&File.Exists(args[0]))window.LoadImage(args[0]);Application.Run(window);}
   return 0;
  }
 }
}
