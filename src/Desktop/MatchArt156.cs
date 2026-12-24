using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

partial class Luz {
    sealed partial class Sheet154 {
        static void MatchTitle156(Graphics g,string title,float x,float y,float width){
            float size=26;
            for(;;){
                using(var font=new Font("Segoe UI Semibold",size,GraphicsUnit.Pixel))
                using(var brush=new SolidBrush(Ink(White)))
                using(var format=new StringFormat(StringFormatFlags.LineLimit)){
                    if(size>18&&g.MeasureString(title,font,(int)width,format).Height>73){size-=2;continue;}
                    format.Trimming=StringTrimming.EllipsisWord;format.LineAlignment=StringAlignment.Center;
                    g.DrawString(title,font,brush,new RectangleF(x,y,width,78),format);
                    return;
                }
            }
        }
        void DrawRail156(Graphics g){
            using(var bg=new LinearGradientBrush(new Point(0,0),new Point(0,842),Ink(0x101f31),Ink(0x080f1b)))
                g.FillRectangle(bg,0,0,Divider156,H);
            using(var edge=new Pen(Ink(0x35516a)))g.DrawLine(edge,Divider156,0,Divider156,H);
            for(int i=0;i<3;i++){
                int x=26+i*11;
                using(var b=new SolidBrush(Ink(new[]{Aqua,0x76d5e9,0xafa9ff}[i])))
                    g.FillPolygon(b,new[]{new Point(x,53),new Point(x+9,31),new Point(x+16,31),new Point(x+7,53)});
            }
            Label(g,"L U M A",74,41,113,19,White,true);
            Label(g,DateTime.Now.ToString("HH:mm"),186,41,78,16,Gray,true,-1);
            for(int i=0;i<sections156.Length;i++){
                bool chosen=rail156&&i==destination156;
                float y=i==0?94:182+(i-1)*71;
                if(chosen||i==0){
                    Block(g,16,y,260,63,13,chosen?0x19414d:0x122d39,255,chosen?Aqua:0x274955);
                    if(chosen)Block(g,17,y+19,4,25,2,Aqua);
                }
                int tint=i==0||chosen?Aqua:0xa6bed7;
                Symbol(g,marks156[i],48,y+31,22,tint);
                Label(g,sections156[i],74,y+31,171,20,i==0?Aqua:White,true);
                if(i==0||chosen)Symbol(g,0xe76c,249,y+31,13,tint);
            }
        }
        void Banner156(Graphics g){
            using(var box=new LinearGradientBrush(new PointF(292,0),new PointF(845,233),Ink(0x174650),Ink(0x151d35)))
                g.FillRectangle(box,293,0,MatchWidth-293,232);
            for(int k=0;k<18;k++)
                using(var pen=new Pen(Ink(k%3==0?Aqua:Blue,29-k),1))
                    g.DrawBezier(pen,470,0-k*3,668,70+k,705,-120+k*3,868,143+k*6);
            Ribbon156(g,false);
            using(var p=Capsule(Actions156,28,126,174,13)){
                if(cover156!=null){
                    var save=g.Save();g.SetClip(p,CombineMode.Intersect);
                    var rect=new RectangleF(Actions156,28,126,174);
                    float f=Math.Max(126f/cover156.Width,174f/cover156.Height);
                    float w=cover156.Width*f,h=cover156.Height*f;
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(cover156,rect.X+(126-w)*.5f,rect.Y+(174-h)*.5f,w,h);
                    g.Restore(save);
                }else{
                    if(fallback156==null)fallback156=HomeLandscape153(new Size(580,178),Ink(Aqua));
                    var save=g.Save();g.SetClip(p,CombineMode.Intersect);
                    g.DrawImage(fallback156,new Rectangle(317,28,126,174),370,0,126,174,GraphicsUnit.Pixel);
                    g.Restore(save);
                    Block(g,331,160,97,27,8,0x040d19,196);
                    Label(g,"L U M A",331,173,97,13,White,true,1);
                }
                using(var pen=new Pen(Ink(0xecffff,87)))g.DrawPath(pen,p);
            }
            string source=data156==null?"":data156.store!=""?data156.store:data156.platform;
            Block(g,466,37,9,9,4.5f,Aqua);
            Label(g,"EN PARTIDA"+(source.Length>0?"   /   "+source.ToUpperInvariant():""),482,41,330,14,Aqua,true);
            if(logo156!=null){
                float scale=Math.Min(327f/logo156.Width,77f/logo156.Height);
                g.DrawImage(logo156,465,91-logo156.Height*scale/2f,logo156.Width*scale,logo156.Height*scale);
            }else MatchTitle156(g,CurrentTitle156,462,50,354);
            string time="Sesión activa";
            if(data156!=null&&data156.started>0&&data156.started<DateTime.UtcNow.Ticks)
                time=Duration156((DateTime.UtcNow.Ticks-data156.started)/TimeSpan.TicksPerSecond)+" en sesión";
            Symbol(g,0xe823,476,150,16,Blue);
            Label(g,time,492,150,315,16,White,true);
            bool count=data156!=null&&data156.total>0&&data156.unlocked>=0;
            if(count){
                Symbol(g,0xe735,476,183,16,0xffda90);
                Label(g,data156.unlocked+" / "+data156.total,492,183,118,16,White,true);
                Block(g,609,180,193,6,3,0x42566d);
                if(data156.unlocked>0)Block(g,609,180,Math.Max(5,Math.Min(193,193f*data156.unlocked/data156.total)),6,3,Aqua);
            }else{
                string line=data156!=null&&data156.seconds>0?Duration156(data156.seconds)+" en total":"Menú de partida";
                Label(g,line,462,182,344,16,Gray);
            }
        }
        void DrawMatch156(Graphics g,int width,int height,bool final){
            var saved=g.Save();g.Clear(Ink(0x0e1929));
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            float scale=Math.Min(width/(float)MatchWidth,height/H);
            g.TranslateTransform((width-MatchWidth*scale)/2,(height-H*scale)/2);g.ScaleTransform(scale,scale);
            bool still=final||!Motion;
            float fade=still?1:Ease((clock.ElapsedMilliseconds-animateAt)/225f);
            var right=g.Save();g.TranslateTransform(-18*(1-fade),0);
            if(article156!=""){
                Ribbon156(g,true);
                Symbol(g,0xe72b,335,41,17,Aqua);
                Label(g,CurrentTitle156,359,42,445,16,Gray,true);
                Label(g,CommunityOpen156?"Guías de Steam":article156=="info"?"Ficha del juego":article156=="awards"?"Logros":"Guías y notas",315,96,490,29,White,true);
                var state=g.Save();g.TranslateTransform(Actions156,150);
                g.SetClip(new Rectangle(0,0,500,500),CombineMode.Intersect);
                if(CommunityOpen156)DrawCommunity156(g);else ReadMatch156(g,article156,data156,readAt156,out readPages156);
                g.Restore(state);
                readAt156=Math.Max(0,Math.Min(readAt156,readPages156-1));
                bool guides=article156=="guide"&&data156!=null&&data156.guide!="";
                if(guides){
                    Block(g,317,673,362,56,14,0x193e4b,255,0x34746f);
                    Badge(g,"A",335,701,Aqua);
                    Label(g,"Leer guías de Steam",369,701,283,18,White,true);
                }
                Label(g,(readAt156+1)+"   /   "+Math.Max(1,readPages156),guides?682:322,704,guides?125:490,18,Gray,true,1);
            }else{
                Banner156(g);
                if(Confirming){
                    Symbol(g,0xe7ba,568,284,32,0xffb495);
                    Label(g,Title,309,340,516,27,White,true,1);
                    Label(g,page=="quit"?"Perderás los avances sin guardar.":"Guarda la partida antes de continuar.",305,389,528,18,0xffc4ab,false,1);
                }
                float top=Confirming?468:Start156;
                float at=selected;
                if(!still&&oldRow>=0&&Math.Abs(oldRow-selected)==1)at=oldRow+(selected-oldRow)*Ease((clock.ElapsedMilliseconds-movedAt)/140f);
                if(!rail156){
                    int tone=entries[selected].id=="quit"||entries[selected].id=="confirm"?0xffa497:Aqua;
                    Block(g,Actions156,top+at*Row156,500,68,14,tone,28,tone);
                    Block(g,Actions156+1,top+at*Row156+19,4,30,2,tone);
                }
                for(int i=0;i<entries.Count;i++){
                    var e=entries[i];float y=top+i*Row156+34;
                    bool focus=!rail156&&i==selected,danger=e.id=="quit"||e.id=="confirm";
                    int tint=danger?0xffb09d:focus?Aqua:0xb3c9e1;
                    Symbol(g,e.icon,352,y,22,tint);
                    Label(g,e.title,384,y,355,large129?23:21,danger?tint:White,true);
                    if(e.id=="quit"&&!verified156)Symbol(g,0xe72e,783,y,17,tint);
                    else if(e.id=="resume"&&focus)Badge(g,"A",759,y,Aqua);
                    else Symbol(g,0xe76c,783,y,15,tint);
                }
            }
            g.Restore(right);DrawRail156(g);
            using(var pen=new Pen(Ink(0x33526a)))g.DrawLine(pen,0,760,MatchWidth,760);
            if(!Confirming){Badge(g,"RB",26,798,Blue);Label(g,"Ajustes rápidos",71,798,213,16,White,true);}
            if(note!="")Label(g,note,310,798,520,16,0xffd2b5,true,1);
            else{
                if(article156!=""){
                    Symbol(g,0xe70e,334,799,16,Aqua);Label(g,"Anterior",353,798,131,16,White,true);
                    Symbol(g,0xe70d,525,799,16,Aqua);Label(g,"Siguiente",547,798,147,16,White,true);
                }else{
                    if(!Confirming){Badge(g,"X",320,798,0xffbbad);Label(g,"Cerrar juego",353,798,169,16,0xffc0b0,true);}
                    Badge(g,"A",546,798,Aqua);Label(g,"Elegir",582,798,101,16,White,true);
                }
                Badge(g,"B",706,798,0xf1bfcb);Label(g,"Volver",741,798,82,16,White,true);
            }
            g.Restore(saved);
        }
    }
}
