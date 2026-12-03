using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Windows.Foundation;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace HamageShot {
 sealed class OcrFinding {
  public readonly Rectangle Box;
  public readonly string Kind;
  public OcrFinding(Rectangle box,string kind){Box=box;Kind=kind;}
 }
 static class LocalOcr {
  [ComImport,Guid("905a0fef-bc53-11df-8c49-001e4fc686da"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IBufferByteAccess{IntPtr Buffer();}
  static readonly Regex Email=new Regex(@"\b[A-Z0-9._%+\-]+@[A-Z0-9.\-]+\.[A-Z]{2,}\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  static readonly Regex Token=new Regex(@"\b(?:sk-(?:proj-)?[A-Za-z0-9_-]{16,}|gh[pousr]_[A-Za-z0-9_]{24,}|github_pat_[A-Za-z0-9_]{24,}|AIza[A-Za-z0-9_-]{35}|(?:AKIA|ASIA)[A-Z0-9]{16})\b");
  static readonly Regex Assigned=new Regex(@"\b(?:api[_ -]?key|access[_ -]?token|client[_ -]?secret)\s*[:=]\s*[""']?([A-Z0-9_./+\-]{16,})",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  static readonly Regex Iban=new Regex(@"\b[A-Za-z]{2}[0-9]{2}(?:[ ]?[A-Za-z0-9]){11,30}");
  static int IbanLength(string country){
   switch(country){case "TR":return 26;case "DE":case "GB":case "IE":return 22;case "FR":case "IT":return 27;
    case "ES":return 24;case "NL":return 18;case "BE":return 16;case "CH":return 21;case "PT":return 25;
    case "AE":return 23;case "SA":return 24;case "PK":return 24;default:return 0;}
  }
  static bool ValidIban(string text){
   text=text.Replace(" ","").ToUpperInvariant();
   if(text.Length<15||text.Length>34)return false;
   int expected=IbanLength(text.Substring(0,2));if(expected>0&&expected!=text.Length)return false;
   int rem=0;
   foreach(char c in text.Substring(4)+text.Substring(0,4)){
    int n=(c>='0'&&c<='9')?c-'0':c-'A'+10;
    if(n<0||n>35)return false;
    rem=(rem*(n>=10?100:10)+n)%97;
   }
   return rem==1;
  }
  struct Span{
   public int Start,Length;public string Name;
   public Span(int start,int len,string name){Start=start;Length=len;Name=name;}
  }
  static List<Span> Detect(string line){
   var found=new List<Span>();
   foreach(Match m in Email.Matches(line))found.Add(new Span(m.Index,m.Length,"E-posta"));
   foreach(Match m in Token.Matches(line))found.Add(new Span(m.Index,m.Length,"API anahtarı"));
   foreach(Match m in Assigned.Matches(line)){
    var s=m.Groups[1];if(!found.Exists(n=>n.Name=="API anahtarı"&&s.Index<=n.Start+n.Length&&s.Index+s.Length>=n.Start))
     found.Add(new Span(s.Index,s.Length,"API anahtarı"));
   }
   foreach(Match m in Iban.Matches(line)){
    int expected=IbanLength(m.Value.Substring(0,2).ToUpperInvariant()),count=0;
    for(int i=0;i<m.Length;i++){
     if(m.Value[i]!=' ')count++;
     bool complete=m.Index+i+1==line.Length||!Char.IsLetterOrDigit(line[m.Index+i+1]);
     if(complete&&count>=15&&(expected==0||count==expected)&&ValidIban(m.Value.Substring(0,i+1))){
      found.Add(new Span(m.Index,i+1,"IBAN"));break;
     }
    }
   }
   return found;
  }
  public static bool VerifyPatterns(){
   var items=Detect("demo@example.invalid  IBAN: GB82 WEST 1234 5698 7654 32  api_key: synthetic_alpha_1234567890");
   return items.Count==3&&items.Exists(s=>s.Name=="IBAN")&&Detect("account 1234567890, a valid note.").Count==0;
  }
  public static string Extract(Bitmap source,string code){
   return Recognize(source,code,(result,scale)=>{
    var text=new List<string>();
    foreach(var line in result.Lines)if(!String.IsNullOrWhiteSpace(line.Text))text.Add(line.Text.Trim());
    return String.Join(Environment.NewLine,text);
   });
  }
  static T Recognize<T>(Bitmap source,string code,Func<OcrResult,double,T> use){

   var engine=OcrEngine.TryCreateFromLanguage(new Language(code))??OcrEngine.TryCreateFromUserProfileLanguages();
   if(engine==null)throw new InvalidOperationException(Lex.T("Windows OCR için tanıma dili bulunamadı."));
   double scale=Math.Min(1,(int)OcrEngine.MaxImageDimension/(double)Math.Max(source.Width,source.Height));
   int w=Math.Max(1,(int)Math.Floor(source.Width*scale)),h=Math.Max(1,(int)Math.Floor(source.Height*scale));
   using(var raster=new Bitmap(w,h,PixelFormat.Format32bppArgb))
   using(var wi=new SoftwareBitmap(BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)){
    using(var g=Graphics.FromImage(raster)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(source,new Rectangle(0,0,w,h));}
    var rect=new Rectangle(0,0,w,h);
    var data=raster.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
    try{
     int stride=w*4,total=stride*h;
     var buffer=new Windows.Storage.Streams.Buffer((uint)total);buffer.Length=(uint)total;
     IntPtr native=((IBufferByteAccess)(object)buffer).Buffer();
     var row=new byte[stride];
     for(int y=0;y<h;y++){
      Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,stride);
      Marshal.Copy(row,0,IntPtr.Add(native,y*stride),stride);
     }
     wi.CopyFromBuffer(buffer);
    }finally{raster.UnlockBits(data);}
    var operation=engine.RecognizeAsync(wi);
    try{
     var start=System.Diagnostics.Stopwatch.StartNew();
     while(operation.Status==AsyncStatus.Started){
      if(start.ElapsedMilliseconds>30000){operation.Cancel();throw new TimeoutException();}
      Thread.Sleep(20);
     }
     return use(operation.GetResults(),scale);
    }finally{operation.Close();}
   }
  }
  public static List<OcrFinding> Find(Bitmap source,string code){
   return Recognize(source,code,(result,scale)=>{
    var found=new List<OcrFinding>();
    foreach(var line in result.Lines){
      var lineText=new StringBuilder();
      var words=new List<Tuple<int,int,Rectangle>>();
      foreach(var word in line.Words){
       if(lineText.Length>0)lineText.Append(' ');
       int from=lineText.Length;lineText.Append(word.Text);Rect b=word.BoundingRect;
       var pos=Rectangle.FromLTRB((int)Math.Floor(b.Left/scale),(int)Math.Floor(b.Top/scale),(int)Math.Ceiling(b.Right/scale),(int)Math.Ceiling(b.Bottom/scale));
       words.Add(Tuple.Create(from,lineText.Length,pos));
      }
      foreach(var token in Detect(lineText.ToString())){
       Rectangle r=Rectangle.Empty;
       foreach(var word in words)if(word.Item1<token.Start+token.Length&&word.Item2>token.Start)
        r=r.IsEmpty?word.Item3:Rectangle.Union(r,word.Item3);
       if(r.IsEmpty)continue;
       r.Inflate(3,3);r.Intersect(new Rectangle(System.Drawing.Point.Empty,source.Size));
       if(!r.IsEmpty&&!found.Exists(f=>f.Box==r))found.Add(new OcrFinding(r,token.Name));
       if(found.Count>=150)return found;
      }
     }
     return found;
   });
  }
 }
}
