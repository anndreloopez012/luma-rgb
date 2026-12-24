using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Luz {
    // Read-only, only on request. No cookies, scripts, external redirects,
    // imports, downloads to disk or control over the command router.
    internal sealed class Community156 {
        internal string id,title,author,summary;
        const int Limit=2097152;
        static Regex Pattern(string regex){return new Regex(regex,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(180));}
        static readonly Regex heading=Pattern(@"<div\s+class=""workshopItemTitle""[^>]*>([\s\S]*?)</div>");
        static readonly Regex authorLine=Pattern(@"<span\s+class=""workshopItemAuthorName""[^>]*>([\s\S]*?)</span>");
        static readonly Regex blurb=Pattern(@"<div\s+class=""workshopItemShortDesc""[^>]*>([\s\S]*?)</div>");
        static readonly Regex item=Pattern(@"<a\s+class=""workshopItemCollection[^""]*""\s+href=""https://steamcommunity\.com/sharedfiles/filedetails/\?id=([1-9]\d{0,11})""\s+data-appid=""([0-9]{1,10})""");
        static readonly Regex section=Pattern(@"<div\s+class=""subSectionTitle""[^>]*>([\s\S]*?)</div>\s*<div\s+class=""subSectionDesc""[^>]*>");
        static readonly Regex tag=Pattern(@"<[^>]{1,4096}>");
        static readonly Regex gap=Pattern(@"<(?:br\b|/p\b|/li\b|/div\b|hr\b)[^>]*>");
        static readonly Regex space=Pattern(@"[ \t\r\f]+");
        static readonly Regex emptyLine=Pattern(@"(?: *\n *){2,}");
        static string Text(string html,int limit){
            var text=WebUtility.HtmlDecode(tag.Replace(gap.Replace(html,"\n"),""));
            text=emptyLine.Replace(space.Replace(text," "),"\n\n").Trim();
            return text.Length<=limit?text:text.Substring(0,limit)+"…";
        }
        internal static string Game(string guide){
            return Regex.Match(guide??"",@"\Ahttps://steamcommunity\.com/app/([1-9][0-9]{0,9})/guides/\z").Groups[1].Value;
        }
        internal static List<Community156> List(string app,string html){
            var results=new List<Community156>();
            var rows=item.Matches(html);
            for(int i=0;i<rows.Count&&results.Count<60;i++){
                var hit=rows[i];string id=hit.Groups[1].Value;
                if(app!=hit.Groups[2].Value||results.Any(x=>x.id==id))continue;
                string block=html.Substring(hit.Index,Math.Min(14000,(i+1<rows.Count?rows[i+1].Index:html.Length)-hit.Index));
                string name=Text(heading.Match(block).Groups[1].Value,180);
                if(name=="")continue;
                results.Add(new Community156{id=id,title=name,author=Text(authorLine.Match(block).Groups[1].Value,80),
                    summary=Text(blurb.Match(block).Groups[1].Value,240)});
            }
            return results;
        }
        internal static string Read(string app,string html){
            if(app==""||!html.Contains("data-appid=\""+app+"\""))return "";
            var body=new StringBuilder();
            var parts=section.Matches(html);
            foreach(Match part in parts){
                int start=part.Index+part.Length,stop=start,depth=1;
                var divs=Pattern(@"</?div\b[^>]*>");
                for(var marker=divs.Match(html,start);marker.Success;marker=marker.NextMatch()){
                    depth+=marker.Value[1]=='/'?-1:1;
                    if(depth==0){stop=marker.Index;break;}
                }
                if(stop<=start)continue;
                string text=Text(html.Substring(start,stop-start),32000);
                if(text.Length==0)continue;
                body.AppendLine(Text(part.Groups[1].Value,240)).AppendLine(text).AppendLine();
                if(body.Length>96000){body.AppendLine("El resto está disponible en la guía original.");break;}
            }
            return body.ToString().Trim();
        }
        internal static string Fetch(string app,string guide,bool spanish,CancellationToken token){
            if(!Regex.IsMatch(app,@"\A[1-9][0-9]{0,9}\z")||guide!=""&&!Regex.IsMatch(guide,@"\A[1-9][0-9]{0,11}\z"))throw new InvalidDataException();
            token.ThrowIfCancellationRequested();
            string path=guide!=""?"sharedfiles/filedetails/?id="+guide+"&l=spanish":
                "app/"+app+"/guides/?browsefilter=toprated&l=spanish"+(spanish?"&requiredtags%5B%5D=Spanish":"");
            if((int)ServicePointManager.SecurityProtocol!=0&&(ServicePointManager.SecurityProtocol&SecurityProtocolType.Tls12)==0)ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            var r=(HttpWebRequest)WebRequest.Create("https://steamcommunity.com/"+path);
            r.AllowAutoRedirect=false;r.Timeout=r.ReadWriteTimeout=8500;r.UserAgent="Luma/16.0";
            r.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
            using(token.Register(r.Abort))
            using(var response=(HttpWebResponse)r.GetResponse()){
                if(response.StatusCode!=HttpStatusCode.OK||!response.ContentType.StartsWith("text/html",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                using(var s=response.GetResponseStream())
                using(var data=new MemoryStream()){
                    var bytes=new byte[16384];int n;
                    while((n=s.Read(bytes,0,bytes.Length))>0){
                        token.ThrowIfCancellationRequested();
                        if(data.Length+n>Limit)throw new InvalidDataException();
                        data.Write(bytes,0,n);
                    }
                    return Encoding.UTF8.GetString(data.ToArray());
                }
            }
        }
    }
    sealed partial class Sheet154 {
        List<Community156> guides156;
        int cursor156;
        CancellationTokenSource pending156;
        string progress156="";
        bool global156;
        List<string> pages156;
        Bitmap link156;
        bool showLink156;
        bool CommunityOpen156{get{return article156=="libraryGuide";}}
        void CancelGuide156(){
            if(pending156!=null){pending156.Cancel();pending156.Dispose();pending156=null;}
            if(link156!=null){link156.Dispose();link156=null;}
            pages156=null;progress156="";showLink156=false;readAt156=0;
        }
        void BackGuide156(){
            bool list=pages156!=null||pending156!=null&&guides156!=null;
            CancelGuide156();
            if(!list)Read156("guide");
            Animate();
        }
        async void Load156(Community156 selectedGuide){
            if(data156==null||preview)return;
            string appId=Community156.Game(data156.guide);
            if(appId=="")return;
            CancelGuide156();
            Read156("libraryGuide");
            if(selectedGuide==null){guides156=null;cursor156=0;}
            progress156=selectedGuide==null?"Buscando guías en Steam…":"Leyendo la guía…";
            var source=pending156=new CancellationTokenSource();var token=source.Token;
            try{
                bool spanish=!global156;
                if(selectedGuide==null){
                    var rows=await Task.Run(()=>Community156.List(appId,Community156.Fetch(appId,"",spanish,token)),token);
                    if(source!=pending156||ending||IsDisposed)return;
                    guides156=rows;progress156=rows.Count>0?"":"Sin guías en este idioma. Pulsa Y para cambiar.";
                }else{
                    var text=await Task.Run(()=>Community156.Read(appId,Community156.Fetch(appId,selectedGuide.id,spanish,token)),token);
                    if(source!=pending156||ending||IsDisposed)return;
                    pages156=new List<string>{String.IsNullOrEmpty(text)?"Esta guía requiere imágenes o vídeo. Pulsa Y para consultar el original con el teléfono.":text};
                    progress156="";
                }
            }catch(Exception){
                if(source!=pending156||ending||IsDisposed)return;
                progress156="Steam no respondió. A para reintentar.";
            }finally{
                if(source==pending156){pending156=null;source.Dispose();if(!IsDisposed)Invalidate();}
            }
        }
        void Pages156(Graphics g,Font f,StringFormat fmt){
            if(pages156.Count!=1)return;
            var text=pages156[0];pages156.Clear();
            int pos=0;
            while(pos<text.Length&&pages156.Count<360){
                string sub=text.Substring(pos,Math.Min(1100,text.Length-pos));int count,lines;
                g.MeasureString(sub,f,new SizeF(466,356),fmt,out count,out lines);
                if(count<1)break;
                pages156.Add(sub.Substring(0,count).Trim());pos+=count;
            }
            if(pages156.Count==0)pages156.Add("Consulta la guía original con Y.");
        }
        bool CommunityKey156(Keys key){
            if(key==Keys.Escape||key==Keys.Back||key==Keys.Left){
                if(showLink156){showLink156=false;Invalidate();}else BackGuide156();
                return true;
            }
            if(pending156!=null)return true;
            if(key==Keys.Y){
                if(pages156!=null)showLink156=!showLink156;
                else{global156=!global156;Load156(null);}
            }
            if(!showLink156){
                int move=key==Keys.Up?-1:key==Keys.Down||key==Keys.Right?1:0;
                bool ok=key==Keys.Enter||key==Keys.Space;
                if(pages156!=null)readAt156=Math.Max(0,Math.Min(pages156.Count-1,readAt156+(ok?1:move)));
                else if(guides156!=null&&guides156.Count>0){
                    cursor156=(cursor156+move+guides156.Count)%guides156.Count;
                    if(ok)Load156(guides156[cursor156]);
                }else if(ok)Load156(null);
            }
            Invalidate();return true;
        }
        void DrawCommunity156(Graphics g){
            if(progress156!=""){Label(g,progress156,5,191,490,17,White,true,1);readPages156=1;return;}
            if(guides156==null||guides156.Count==0)return;
            if(pages156!=null){
                var entry=guides156[cursor156];
                Label(g,entry.title,0,23,497,21,White,true);
                Label(g,"Steam Community   ·   "+entry.author,0,61,488,16,Blue);
                if(showLink156){
                    if(link156==null){
                        using(var gen=new QRCoder.QRCodeGenerator())
                        using(var code=gen.CreateQrCode("https://steamcommunity.com/sharedfiles/filedetails/?id="+entry.id,QRCoder.QRCodeGenerator.ECCLevel.M))
                        using(var qr=new QRCoder.QRCode(code))link156=qr.GetGraphic(6);
                    }
                    g.DrawImage(link156,new Rectangle(84,109,332,332));
                }else using(var font=new Font("Segoe UI",large129?22:19,GraphicsUnit.Pixel))
                using(var fmt=new StringFormat(StringFormatFlags.LineLimit))
                using(var brush=new SolidBrush(Ink(White))){
                    Pages156(g,font,fmt);
                    g.DrawString(pages156[readAt156],font,brush,new RectangleF(0,89,470,360),fmt);
                }
                readPages156=pages156.Count;
                Label(g,"Y    "+(showLink156?"Volver al texto":"Ver original con QR"),0,480,494,17,Aqua,true);
                return;
            }
            Label(g,"Y   Idioma  ·  "+(global156?"Todos":"Español"),0,20,260,17,Blue,true);
            Label(g,"A   Leer",300,20,198,17,Aqua,true,-1);
            int first=cursor156/4*4;
            for(int i=first;i<Math.Min(first+4,guides156.Count);i++){
                var entry=guides156[i];bool active=i==cursor156;int y=53+(i-first)*111;
                Block(g,0,y,499,102,14,active?0x173d4d:0x132235,255,active?Aqua:0x243a52);
                Label(g,entry.title,15,y+24,464,18,White,true);
                Label(g,entry.author,15,y+50,465,15,active?Aqua:Blue,true);
                Label(g,entry.summary,15,y+78,454,15,Gray);
            }
            readAt156=cursor156;readPages156=guides156.Count;
        }
    }
}
