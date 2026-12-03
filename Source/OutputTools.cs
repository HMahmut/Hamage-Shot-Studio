using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;

namespace HamageShot {
 enum MaskKind { Solid, Blur, Pixelate }
 enum OutputKind { PNG, JPG, WebP }

 static class ExportCodec {
  public static string Extension(OutputKind kind){return kind.ToString().ToLowerInvariant();}
  public static void Write(Bitmap bitmap,Stream output,OutputKind kind,int quality){
   if(kind==OutputKind.PNG){Engine.WritePng(bitmap,output);return;}
   quality=Math.Max(1,Math.Min(100,quality));
   if(kind==OutputKind.JPG){
    var codec=Array.Find(ImageCodecInfo.GetImageEncoders(),c=>c.FormatID==ImageFormat.Jpeg.Guid);
    using(var options=new EncoderParameters(1)){
     options.Param[0]=new EncoderParameter(Encoder.Quality,(long)quality);
     bitmap.Save(output,codec,options);
    }
    return;
   }
   var info=new ProcessStartInfo{
    FileName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WebP","cwebp.exe"),
    Arguments="-quiet -metadata none -q "+quality.ToString(System.Globalization.CultureInfo.InvariantCulture)+" -o - -- -",
    UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
   };
   using(var png=new MemoryStream()){
    Engine.WritePng(bitmap,png);png.Position=0;
    using(var process=Process.Start(info))using(var bytes=new MemoryStream()){
     var stderr=process.StandardError.ReadToEndAsync();
     var read=process.StandardOutput.BaseStream.CopyToAsync(bytes);
     var send=Task.Run(()=>{
      using(var pipe=process.StandardInput.BaseStream)png.CopyTo(pipe);
     });
     try{
      if(!process.WaitForExit(90000))throw new IOException(Lex.T("WebP kodlayıcısı yanıt vermedi."));
      if(process.ExitCode!=0)throw new IOException(Lex.T("WebP kodlama başarısız."));
      Task.WaitAll(send,read,stderr);
      byte[] data=bytes.GetBuffer();
      if(bytes.Length<16||System.Text.Encoding.ASCII.GetString(data,0,4)!="RIFF"||
         System.Text.Encoding.ASCII.GetString(data,8,4)!="WEBP")throw new IOException(Lex.T("WebP kodlama başarısız."));
      bytes.WriteTo(output);
     }finally{
      if(!process.HasExited){process.Kill();process.WaitForExit();}
      try{Task.WaitAll(send,read,stderr);}catch(AggregateException){}
     }
    }
   }
  }
 }

 sealed class Presentation {
  public int Style,Chrome,Padding=8,Radius=3,Shadow=34;
  public Color Primary=Color.FromArgb(226,234,251),Secondary=Color.FromArgb(164,151,235);
  int Bar(Rectangle box){return Chrome==0?0:Math.Min(box.Height/5,Math.Max(10,Math.Min(72,box.Height/22))); }
  public Rectangle Fit(Size source,Rectangle box){
   int bar=Bar(box);
   if(Style>0||Chrome>0){
    int inset=Math.Min((Math.Min(box.Width,box.Height)-1)/2,(int)Math.Round(Math.Min(box.Width,box.Height)*Padding/100.0));
    if(inset>0)box.Inflate(-inset,-inset);
   }
   if(bar>0){bar=Math.Min(bar,box.Height/3);box.Y+=bar;box.Height-=bar;}
   return Engine.Fit(source,box);
  }
  public void Paint(Graphics g,Rectangle box,Rectangle frame,Bitmap content){
   if(Style==0&&Chrome==0){g.Clear(Engine.Matte);g.DrawImageUnscaled(content,frame.Location);return;}
   if(Style==2)using(var fill=new LinearGradientBrush(box,Primary,Secondary,38f))g.FillRectangle(fill,box);
   else g.Clear(Style==0?Engine.Matte:Primary);
   float unit=Math.Min(box.Width,box.Height)/100f;
   float radius=Math.Min(Math.Min(frame.Width,frame.Height)*.5f,unit*Radius);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   int cap=Math.Min(Bar(box),Math.Max(0,frame.Top-box.Top));
   var shell=new Rectangle(frame.X,frame.Y-cap,frame.Width,frame.Height+cap);
   if(Shadow>0){
    float spread=unit*(1+Shadow*.065f),dy=unit*(.4f+Shadow*.024f);
    for(int i=14;i>=1;i--){
     float edge=spread*i/14f;
     var cast=new RectangleF(shell.X-edge,shell.Y+dy-edge,shell.Width+2*edge,shell.Height+2*edge);
     int alpha=(int)Math.Round(Shadow*(.04+.12*(1-i/14.0)));
     using(var path=Skin.Rounded(cast,radius+edge))
     using(var ink=new SolidBrush(Color.FromArgb(alpha,15,20,40)))g.FillPath(ink,path);
    }
   }
   if(cap>0){
    var titleBar=new Rectangle(shell.X,shell.Y,shell.Width,cap+Math.Min(cap,(int)radius));
    using(var backing=Skin.Rounded(titleBar,Math.Min(radius,cap*.55f)))
    using(var ink=new SolidBrush(Chrome==2?Color.FromArgb(38,43,56):Color.FromArgb(244,246,250)))
     g.FillPath(ink,backing);
    g.FillRectangle(Chrome==2?Brushes.DimGray:Brushes.Gainsboro,shell.X,shell.Y+cap-1,shell.Width,1);
    float d=cap*.19f,y=shell.Y+(cap-d)*.5f;
    if(Chrome==3){
     using(var red=new SolidBrush(Color.FromArgb(255,96,91)))
     using(var yellow=new SolidBrush(Color.FromArgb(255,189,46)))
     using(var green=new SolidBrush(Color.FromArgb(40,200,64))){
      g.FillEllipse(red,shell.X+cap*.36f,y,d,d);g.FillEllipse(yellow,shell.X+cap*.66f,y,d,d);g.FillEllipse(green,shell.X+cap*.96f,y,d,d);
     }
    }else if(Chrome==2){
     using(var p=new Pen(Color.White,Math.Max(1,cap*.04f))){
      float x=shell.Right-cap*.48f,mid=shell.Top+cap*.5f;
      g.DrawLine(p,x-d/2,mid-d/2,x+d/2,mid+d/2);g.DrawLine(p,x+d/2,mid-d/2,x-d/2,mid+d/2);
      g.DrawRectangle(p,x-cap*.66f-d/2,mid-d/2,d,d);g.DrawLine(p,x-cap*1.3f-d/2,mid+d/2,x-cap*1.3f+d/2,mid+d/2);
     }
    }else if(shell.Width>cap*2){
     var field=new RectangleF(shell.X+cap*.55f,shell.Y+cap*.24f,shell.Width-cap*1.1f,cap*.52f);
     using(var path=Skin.Rounded(field,cap*.26f))g.FillPath(Brushes.White,path);
     using(var fill=new SolidBrush(Color.FromArgb(159,171,194)))g.FillEllipse(fill,field.X+cap*.22f,field.Y+cap*.18f,cap*.16f,cap*.16f);
    }
   }
   if(radius<1){g.DrawImageUnscaled(content,frame.Location);return;}
   using(var path=Skin.Rounded(frame,radius))
   using(var texture=new TextureBrush(content,WrapMode.Clamp)){
    texture.TranslateTransform(frame.X,frame.Y);
    g.FillPath(texture,path);
   }
  }
 }

 static class MaskEffects {
  public static void Apply(Bitmap target,Rectangle area,MaskKind kind,double scale){
   if(area.Width<1||area.Height<1)return;
   if(kind==MaskKind.Solid){
    using(var g=Graphics.FromImage(target))g.FillRectangle(Brushes.Black,area);
    return;
   }
   int step=Math.Max(4,(int)Math.Round((kind==MaskKind.Pixelate?16:24)*scale));
   int w=Math.Max(1,(area.Width+step-1)/step),h=Math.Max(1,(area.Height+step-1)/step);
   using(var crop=target.Clone(area,PixelFormat.Format24bppRgb))
   using(var small=new Bitmap(w,h,PixelFormat.Format24bppRgb))
   using(var wrap=new ImageAttributes()){
    wrap.SetWrapMode(WrapMode.TileFlipXY);
    using(var g=Graphics.FromImage(small)){
     g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(crop,new Rectangle(0,0,w,h),0,0,area.Width,area.Height,GraphicsUnit.Pixel,wrap);
    }
    using(var g=Graphics.FromImage(target)){
     g.SetClip(area);
     g.InterpolationMode=kind==MaskKind.Pixelate?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
     g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(small,area,0,0,w,h,GraphicsUnit.Pixel,wrap);
    }
   }
  }
 }
}
