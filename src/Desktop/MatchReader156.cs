using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using QRCoder;

partial class Luz {
    sealed partial class Sheet154 {
        // This reader is part of the existing in-game sheet. It never opens
        // a browser, activates Playnite or receives links from the phone.
        sealed class Medal156 {
            internal string title,description,status,date;
            internal bool earned,secret;
            internal int height,titleHeight,number;
        }
        readonly List<List<Medal156>> awardPages156=new List<List<Medal156>>();
        readonly Dictionary<int,Bitmap> icons156=new Dictionary<int,Bitmap>();
        readonly List<string> leaves156=new List<string>();
        GameData156 book156;
        string chapter156;
        Bitmap guideCode156,manualCode156;
        int artPage156=-1,codePage156=-1;
        long retryIcon156;
        bool largeBook156,zoomGuide156,manualPage156;
        void ClearArt156(){
            foreach(var image in icons156.Values)if(image!=null)image.Dispose();
            icons156.Clear();artPage156=-1;retryIcon156=0;
#if LUMA_PARITY
            Array.Clear(wants156,0,wants156.Length);
#endif
        }
        void DropReader156(){
            if(guideCode156!=null)guideCode156.Dispose();
            if(manualCode156!=null)manualCode156.Dispose();
            guideCode156=manualCode156=null;
            manualPage156=zoomGuide156=false;codePage156=-1;
            ClearArt156();awardPages156.Clear();
            leaves156.Clear();book156=null;chapter156=null;
        }
        bool ZoomGuide156(){
            if(chapter156!="guide"||(manualPage156?manualCode156:guideCode156)==null)return false;
            zoomGuide156=!zoomGuide156;
            return true;
        }
        static string PlayTime156(long seconds){
            if(seconds<0)return "Sin datos";
            if(seconds<60)return seconds+" s";
            if(seconds<3600)return (seconds/60)+" min";
            return (seconds/3600)+" h "+((seconds/60)%60).ToString("00")+" m";
        }
        static string Or156(string text,string otherwise){
            return String.IsNullOrWhiteSpace(text)?otherwise:text.Trim();
        }
        static Bitmap MakeCode156(string link){
            // The receiving boundary already tied the Steam app ID to this session.
            if(String.IsNullOrWhiteSpace(link)||link.Length>300)return null;
            try{
                using(var generator=new QRCodeGenerator())
                using(var code=generator.CreateQrCode(link,QRCodeGenerator.ECCLevel.M))
                using(var qr=new QRCode(code))return qr.GetGraphic(6,Color.Black,Color.White,true);
            }catch(ArgumentException){}catch(System.Runtime.InteropServices.ExternalException){}
            return null;
        }
        void ReadCodes156(GameData156 data){
            if(!String.Equals(data.store,"Steam",StringComparison.OrdinalIgnoreCase))return;
            var match=System.Text.RegularExpressions.Regex.Match(data.guide??"",
                @"\Ahttps://steamcommunity\.com/app/([1-9][0-9]{0,9})/guides/\z");
            if(!match.Success)return;
            guideCode156=MakeCode156(data.guide);
            var id=match.Groups[1].Value;
            string manual=data.manual??"";
            if(manual=="https://store.steampowered.com/manual/"+id+"/"||
               !manual.Contains("..")&&System.Text.RegularExpressions.Regex.IsMatch(manual,
                @"\Ahttps://cdn\.akamai\.steamstatic\.com/steam/apps/"+id+@"/manuals/[a-zA-Z0-9_-][a-zA-Z0-9_.-]{0,148}\.pdf\z"))
                manualCode156=MakeCode156(manual);
        }
        static RectangleF Body156(string section,bool hasCode){
            if(section=="guide")return new RectangleF(21,78,458,hasCode?163:398);
            return new RectangleF(18,149,464,330);
        }
        // Reuse the exact drawing font, width and line limit for pagination.
        static string FitText156(Graphics g,Font font,StringFormat format,ref string source,SizeF bounds,out int height){
            height=0;
            if(source.Length==0)return "";
            int chars,lines;
            var size=g.MeasureString(source,font,bounds,format,out chars,out lines);
            height=(int)Math.Ceiling(size.Height);
            if(chars>0&&chars<source.Length&&Char.IsHighSurrogate(source[chars-1]))chars--;
            if(chars<=0)chars=Char.IsSurrogatePair(source,0)?2:1;
            var piece=source.Substring(0,chars);
            source=source.Substring(chars).TrimStart();
            return piece;
        }
        const int MedalText156=369;
        void Awards156(Graphics g,GameData156 data,Font font,Font titleFont,StringFormat format){
            int room=0;
            List<Medal156> list=null;
            if(data.awards==null)return;
            for(int i=0;i<data.awards.Length;i++){
                var item=data.awards[i];
                if(item==null)continue;
                bool secret=item.hidden&&!item.unlocked;
                string title=secret?"Logro oculto":Or156(item.name,"Logro");
                string body=secret?"El juego revelará la pista cuando lo consigas.":Or156(item.description,"");
                bool more=false;
                do{
                    var tile=new Medal156{number=i,secret=secret,earned=item.unlocked,
#if LUMA_PARITY
                        status=more?"Continuación":secret?"Secreto":item.unlocked?"Desbloqueado":data.unlocked<0?"Sin verificar":"Por conseguir",
#else
                        status=more?"Continuación":secret?"Secreto":item.unlocked?"Desbloqueado":"Por conseguir",
#endif
                        date=item.unlocked&&!more?Or156(item.date,""):""};
                    // Long descriptions use another page rather than being truncated
                    // or reducing text to the point it is unreadable from the sofa.
                    int h;
                    tile.title=FitText156(g,titleFont,format,ref title,new SizeF(MedalText156,220),out tile.titleHeight);
                    tile.description=FitText156(g,font,format,ref body,new SizeF(MedalText156,330-tile.titleHeight),out h);
                    tile.height=Math.Max(118,49+tile.titleHeight+h);
                    if(list==null||room<tile.height){
                        list=new List<Medal156>();awardPages156.Add(list);room=392;
                    }
                    list.Add(tile);room-=tile.height+10;
                    more=true;
                }while(title.Length>0||body.Length>0);
            }
        }
        void BuildBook156(Graphics g,string section,GameData156 data,Font font,Font titleFont,StringFormat format){
            bool resume=zoomGuide156&&data!=null&&book156!=null&&data.id==book156.id&&data.guide==book156.guide&&
                data.manual==book156.manual&&section==chapter156;
            int oldPage=codePage156;
            DropReader156();book156=data;chapter156=section;largeBook156=large129;
            if(data==null)return;
            if(section=="awards"){Awards156(g,data,font,titleFont,format);return;}
            string text;
            if(section=="guide"){
                ReadCodes156(data);
                if(resume){zoomGuide156=true;codePage156=oldPage;}
#if LUMA_PARITY
                text=Or156(data.notes,guideCode156!=null?"Consulta las guías de la comunidad sin salir de la partida. También puedes leerlas desde el teléfono.":"Este título no tiene notas ni guías vinculadas en Luma.");
            }else text=Or156(data.description,
                "La biblioteca local aún no tiene una descripción de este título.\n\nPulsa Casa para abrir los ajustes rápidos y usa LB o RB para cambiar de menú.");
#else
                text=Or156(data.notes,"Abre la ficha del juego en Playnite y edita tus notas. Guarda una pista, una ruta o una combinación de botones para consultarla en la próxima partida.");
            }else text=Or156(data.description,
                "Falta la descripción de este título. Puedes completarla en la ficha de Playnite.\n\nMientras juegas, pulsa Home para abrir los ajustes rápidos y usa LB o RB para cambiar de lado.");
#endif
            var rect=Body156(section,guideCode156!=null);
            while(text.Length>0){
                int ignored;
                leaves156.Add(FitText156(g,font,format,ref text,rect.Size,out ignored));
            }
            if(manualCode156!=null)leaves156.Add("El editor ofrece un manual para este juego. Escanea el código para leerlo en el teléfono mientras mantienes la partida en pantalla.");
        }
        static void Stat156(Graphics g,int left,int width,string key,string value,int ink){
            Block(g,left,3,width,75,14,0x16283b,255,0x253f55);
            Label(g,key,left+12,23,width-22,14,Gray,true);
            Label(g,value,left+11,52,width-21,20,ink,true);
        }
        static void NoBook156(Graphics g,string section,bool counts){
            bool awards=section=="awards";
            int accent=awards?0xffd18c:Aqua;
            Block(g,2,120,496,259,20,0x14263a,255,0x2a445e);
            Block(g,219,148,62,62,31,accent,23);
            Symbol(g,awards?0xe7c1:0xe8f1,250,178,27,accent);
            Label(g,counts?"Sin detalle de los logros":"Sin ficha de la partida",15,241,470,23,White,true,1);
#if LUMA_PARITY
            Label(g,awards?"Luma no encontró detalles de logros locales.":"Abre el juego desde la biblioteca de Luma.",12,282,476,18,Gray,false,1);
#else
            Label(g,awards?"Consulta los logros en la ficha de Playnite.":"Abre el juego desde la biblioteca de Luma.",12,282,476,18,Gray,false,1);
#endif
            Label(g,awards?"Revisa la sincronización de la tienda.":"Así se vinculan las notas y los logros.",12,309,476,18,Gray,false,1);
            Label(g,"LB / RB   ·   Cambiar de menú",12,351,476,16,accent,true,1);
        }
        // Ornamental lines stay inside the card. No off-screen control or image cache.
        static void Band156(Graphics g,int y,int height,int fill,int end,int tone){
            var box=new Rectangle(2,y,496,height);
            using(var path=Capsule(box.X,box.Y,box.Width,box.Height,18))
            using(var gradient=new LinearGradientBrush(box,Ink(fill),Ink(end),14f))
            using(var edge=new Pen(Ink(tone,60)))
            using(var fine=new Pen(Ink(tone,21))){
                var state=g.Save();
                g.FillPath(gradient,path);g.SetClip(path,CombineMode.Intersect);
                for(int i=0;i<10;i++)g.DrawBezier(fine,236,y+height+13+i*6,389,y+height-72+i*10,422,y-19+i*2,530,y-14+i*3);
                g.Restore(state);g.DrawPath(edge,path);
            }
        }
        static void MedalIcon156(Graphics g,float x,float y,float radius,int tone){
            using(var line=new Pen(Ink(tone),Math.Max(1.5f,radius*.089f)))
            using(var brush=new SolidBrush(Ink(tone))){
                float r=radius;
                line.LineJoin=LineJoin.Round;
                g.FillPolygon(brush,new[]{new PointF(x-r*.39f,y-r*.42f),new PointF(x-r*.88f,y-r*1.16f),
                    new PointF(x-r*.27f,y-r*1.16f),new PointF(x+r*.12f,y-r*.42f)});
                g.FillPolygon(brush,new[]{new PointF(x+r*.36f,y-r*.41f),new PointF(x+r*.86f,y-r*1.16f),
                    new PointF(x+r*.34f,y-r*1.16f),new PointF(x+.04f*r,y-r*.63f)});
                y+=.31f*r;
                g.DrawEllipse(line,x-.76f*r,y-.76f*r,1.52f*r,1.52f*r);
                var star=new PointF[10];
                for(int j=0;j<10;j++){
                    double a=(j*2-5)*Math.PI/10;
                    float size=j%2==0?.54f*r:.255f*r;
                    star[j]=new PointF(x+(float)Math.Cos(a)*size,y+(float)Math.Sin(a)*size);
                }
                g.FillPolygon(brush,star);
            }
        }
        static void Score156(Graphics g,GameData156 data){
            bool known=data!=null&&data.total>0&&data.unlocked>=0&&data.unlocked<=data.total;
            const int gold=0xffd391;
            Band156(g,2,88,0x293245,0x1b2838,gold);
            Block(g,15,16,59,59,20,gold,20);
            MedalIcon156(g,44,45,16,gold);
            Label(g,known?data.unlocked+" de "+data.total+" logros":"Progreso sin sincronizar",86,33,315,22,White,true);
            if(known){
                double ratio=(double)data.unlocked/data.total;
                Block(g,397,17,84,31,15,gold,21);
                Label(g,Math.Floor(ratio*100)+" %",397,32,84,18,gold,true,1);
                Block(g,89,60,391,8,4,0x445467);
                if(ratio>0){
                    float width=Math.Max(4f,391*(float)ratio);
                    using(var path=Capsule(89,60,width,8,4))
                    using(var b=new LinearGradientBrush(new Point(89,60),new Point(89+(int)width,60),Ink(0xff975e),Ink(0xffe8ae)))g.FillPath(b,path);
                }
#if LUMA_PARITY
            }else Label(g,data!=null&&data.total>0?data.total+" logros   ·   Avance sin confirmar":"No hay un total confirmado por la tienda.",86,62,393,16,Gray);
#else
            }else Label(g,"No hay un total confirmado por la tienda.",86,62,393,16,Gray);
#endif
        }
        void PageArt156(int index,List<Medal156> list){
            if(artPage156!=index){ClearArt156();artPage156=index;}
            var now=DateTime.UtcNow.Ticks;
            if(now<retryIcon156)return;
            retryIcon156=now+2*TimeSpan.TicksPerSecond;
            foreach(var tile in list){
                if(tile.secret||icons156.ContainsKey(tile.number))continue;
#if LUMA_PARITY
                WantArt156(tile.number);
#else
                var image=book156.Icon(book156.awards[tile.number]);
                if(image==null)WantArt156(tile.number);
                else icons156.Add(tile.number,image);
#endif
            }
        }
        void Emblem156(Graphics g,Medal156 tile,int mid,int tone){
            Bitmap image=null;
            if(!tile.secret)icons156.TryGetValue(tile.number,out image);
            Block(g,15,mid-42,84,84,16,0x0b1521,255,tone);
            if(image!=null){
                var state=g.Save();
                using(var path=Capsule(17,mid-40,80,80,14)){
                    g.SetClip(path,CombineMode.Intersect);
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    float scale=80f/Math.Max(image.Width,image.Height);
                    float w=image.Width*scale,h=image.Height*scale;
                    g.DrawImage(image,57-w/2,mid-h/2,w,h);
                }
                g.Restore(state);
            }else{
                Block(g,18,mid-39,78,78,14,tone,20);
                Block(g,28,mid-29,58,58,29,tone,16);
                if(tile.secret)Symbol(g,0xe72e,57,mid,25,tone);
                else MedalIcon156(g,57,mid,18,tone);
            }
            if(tile.earned){
                Block(g,75,mid+19,28,28,14,0x142937);
                Block(g,77,mid+21,24,24,12,Aqua);
                Symbol(g,0xe73e,89,mid+33,13,0x052622);
            }
        }
        void Cards156(Graphics g,int index,Font font,Font titleFont,StringFormat format){
            var list=awardPages156[index];
            PageArt156(index,list);
            int remain=392-(list.Count-1)*10,y=104;
            foreach(var card in list)remain-=card.height;
            foreach(var card in list){
                int extra=Math.Min(32,remain/list.Count);
                int height=card.height+extra,top=y+extra/2;
                int tone=card.earned?Aqua:card.secret?Gray:Blue;
                Block(g,2,y,496,height,16,card.earned?0x123039:0x142437,255,card.earned?0x24504c:0x283e55);
                Emblem156(g,card,y+height/2,tone);
                Label(g,card.status,112,top+20,179,15,tone,true);
                Label(g,card.date,291,top+20,189,14,Gray,false,-1);
                if(card.title.Length>0)Print156(g,titleFont,format,card.title,new RectangleF(111,top+33,MedalText156,card.titleHeight+2),White);
                if(card.description.Length>0)Print156(g,font,format,card.description,
                    new RectangleF(111,top+36+card.titleHeight,MedalText156,card.height-41-card.titleHeight),card.secret?Gray:0xcad6e7);
                y+=height+10;
            }
        }
        static void DrawCode156(Graphics g,Bitmap code,int x,int y,int size){
            Block(g,x-4,y-4,size+8,size+8,11,0xffffff);
            var saved=g.Save();
            g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(code,new Rectangle(x,y,size,size));
            g.Restore(saved);
        }
        void Guide156(Graphics g,int index,Font font,StringFormat format){
            if(index!=codePage156){zoomGuide156=false;codePage156=index;}
            bool manual=manualPage156=manualCode156!=null&&index==leaves156.Count-1;
            var code=manual?manualCode156:guideCode156;
            string title=manual?"Manual del editor":"Guías de Steam";
            int hue=manual?0xd5b3ff:Aqua;
            if(zoomGuide156&&code!=null){
                Band156(g,2,494,0x173447,0x142538,hue);
                Label(g,title,15,32,470,23,White,true,1);
                DrawCode156(g,code,62,65,376);
                Badge(g,"Y",154,469,hue);
                Label(g,"Reducir código",189,469,219,17,White,true);
                return;
            }
            bool notes=!String.IsNullOrWhiteSpace(book156.notes);
            int bottom=code!=null?277:495;
            Block(g,2,2,496,bottom,17,0x152638,255,0x2d4459);
            Block(g,20,17,41,41,13,hue,26);
            Symbol(g,manual?0xe8f1:0xe70b,40,37,20,hue);
            Label(g,manual?"Documentación":notes?"Mis notas":"Notas de partida",73,37,250,22,White,true);
#if LUMA_PARITY
            Label(g,manual?"STEAM":"LUMA",330,38,146,14,Gray,true,-1);
#else
            Label(g,manual?"STEAM":"PLAYNITE",330,38,146,14,Gray,true,-1);
#endif
            Print156(g,font,format,leaves156[index],Body156("guide",code!=null),0xd9e6f7);
            if(!manual&&manualCode156!=null)Label(g,"Manual del editor en la página "+leaves156.Count,21,255,451,15,hue,true);
            if(code==null)return;
            Band156(g,290,206,0x153643,0x142538,hue);
            Label(g,manual?"DOCUMENTO OFICIAL":"COMUNIDAD",20,318,267,14,hue,true);
            Label(g,title,19,351,268,24,White,true);
            Label(g,"Escanea el código y consulta",19,391,278,17,0xd2e1f4);
            Label(g,"el contenido en tu teléfono.",19,415,278,17,0xd2e1f4);
            Badge(g,"Y",22,461,hue);
            Label(g,"Ampliar QR",56,461,193,17,White,true);
            DrawCode156(g,code,306,305,176);
        }
        static void Print156(Graphics g,Font f,StringFormat format,string text,RectangleF area,int color){
            using(var brush=new SolidBrush(Ink(color)))g.DrawString(text,f,brush,area,format);
        }
        void ReadMatch156(Graphics g,string section,GameData156 data,int index,out int pages){
            bool awards=section=="awards",guide=section=="guide";
            pages=1;
            using(var font=new Font("Segoe UI",awards?(large129?18:17):(large129?22:20),FontStyle.Regular,GraphicsUnit.Pixel))
            using(var titleFont=new Font("Segoe UI Semibold",large129?21:19,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var format=new StringFormat(StringFormatFlags.LineLimit)){
                if(chapter156!=section||book156!=data||largeBook156!=large129)BuildBook156(g,section,data,font,titleFont,format);
                if(awards)Score156(g,data);
                var count=awards?awardPages156.Count:leaves156.Count;
                if(data==null||count==0){NoBook156(g,section,data!=null);return;}
                pages=count;
                index=Math.Max(0,Math.Min(index,pages-1));
                if(awards){Cards156(g,index,font,titleFont,format);return;}
                if(guide){Guide156(g,index,font,format);return;}
                long now=DateTime.UtcNow.Ticks;
                string elapsed=data.started>0&&data.started<=now?PlayTime156((now-data.started)/TimeSpan.TicksPerSecond):"—";
#if LUMA_PARITY
                Stat156(g,2,180,"Origen",Or156(data.store,"Luma"),White);
#else
                Stat156(g,2,180,"Origen",Or156(data.store,"Playnite"),White);
#endif
                Stat156(g,191,147,"Tiempo jugado",PlayTime156(data.seconds),Blue);
                Stat156(g,347,151,"Esta partida",elapsed,Aqua);
                Symbol(g,0xe7fc,29,113,20,Blue);
                Label(g,Or156(data.platform,"Ficha del juego"),50,113,430,19,Blue,true);
                Print156(g,font,format,leaves156[index],Body156(section,false),White);
            }
        }
    }
}
