using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Title159=NativeLibrary159.Entry;

partial class Luz {
    static Bitmap LocalArt159(string path,bool hero){
        try{
            path=NativeStores160.ResolveImage(path);
            if(String.IsNullOrEmpty(path)||!NativeLibrary159.LocalFile(path,24<<20))return null;
            string folder=Path.GetDirectoryName(path);
            return GameData156.Picture(path,folder,hero?1500:390,hero?870:530,24000000);
        }catch{return null;}
    }
    sealed partial class NativeView159 {
        const int paper=0xf3f9ff,mint=0x62f3da,soft=0xadbed5,night=0x08101c;
        int timeMinute=-1,revision;
        readonly Dictionary<string,Bitmap> images=new Dictionary<string,Bitmap>();
        readonly Dictionary<Rectangle,Action> hits=new Dictionary<Rectangle,Action>();
        bool loading;
        static Color Tone(int hex,int a=255){return Color.FromArgb(a,(hex>>16)&255,(hex>>8)&255,hex&255);}
        static int Brand(string name){
            switch(name){
                case "Steam":return 0x225984;
                case "Epic":return 0x32394b;
                case "GOG":return 0x7339a7;
                case "Xbox":return 0x197043;
                case "Local":return 0x295870;
                default:return name.IndexOf("Nintendo",StringComparison.OrdinalIgnoreCase)>=0?0xb71f36:0x304e94;
            }
        }
        static GraphicsPath Shape(Rectangle rect,int r){
            int x=rect.X,y=rect.Y,w=rect.Width,h=rect.Height,d=Math.Min(Math.Min(w,h),2*r);
            var p=new GraphicsPath();
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
        }
        static void Box(Graphics g,Rectangle rect,int fill,int alpha=255,int line=0,int radius=15,int thickness=1){
            using(var p=Shape(rect,radius)){
                using(var b=new SolidBrush(Tone(fill,alpha)))g.FillPath(b,p);
                if(line!=0)using(var pen=new Pen(Tone(line),thickness))g.DrawPath(pen,p);
            }
        }
        static void TextAt(Graphics g,string text,Rectangle rect,float size,int color,bool bold=false,bool center=false,bool wrap=false){
            if(String.IsNullOrEmpty(text))return;
            using(var f=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(Tone(color)))
            using(var format=new StringFormat(wrap?StringFormatFlags.LineLimit:StringFormatFlags.NoWrap)){
                format.Alignment=center?StringAlignment.Center:StringAlignment.Near;
                format.LineAlignment=StringAlignment.Center;
                format.Trimming=StringTrimming.EllipsisWord;
                g.DrawString(text,f,brush,rect,format);
            }
        }
        static void Graphic(Graphics g,int code,Rectangle rect,int color,int size){
            using(var f=new Font("Segoe MDL2 Assets",size,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(Tone(color)))
            using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                g.DrawString(((char)code).ToString(),f,b,rect,fmt);
        }
        static void Cover(Graphics g,Image img,Rectangle target){
            if(img==null)return;
            float scale=Math.Max((float)target.Width/img.Width,(float)target.Height/img.Height);
            float w=target.Width/scale,h=target.Height/scale;
            g.DrawImage(img,target,(img.Width-w)*.5f,(img.Height-h)*.5f,w,h,GraphicsUnit.Pixel);
        }
        void FreeArt159(){FreeShelf160();revision++;foreach(var image in images.Values)if(image!=null)image.Dispose();images.Clear();}
        Bitmap Art(string path,bool hero=false){
            Bitmap hit;
            return path!=null&&images.TryGetValue((hero?"b":"c")+path,out hit)?hit:null;
        }
        IEnumerable<string> Needed(){
            if(Selected!=null&&!More){
                string bg=Selected.background!=""?Selected.background:Selected.cover;
                if(bg!="")yield return "b"+bg;
            }
            foreach(var title in visible.Skip(grid?at/capacity*capacity:0).Take(grid?capacity:10))
                if(title.cover!="")yield return "c"+title.cover;
        }
        async void WarmArt159(){
            revision++;
            if(loading||preview)return;
            loading=true;
            try{
                while(!IsDisposed&&!ending159){
                    int stamp=revision;
                    var list=Needed().Distinct().ToArray();
                    if(images.Count>42)foreach(var old in images.Keys.Except(list).ToArray()){
                        if(images[old]!=null)images[old].Dispose();images.Remove(old);
                    }
                    foreach(string key in list){
                        if(images.ContainsKey(key))continue;
                        var bitmap=await Task.Run(()=>LocalArt159(key.Substring(1),key[0]=='b'));
                        if(IsDisposed||ending159){if(bitmap!=null)bitmap.Dispose();return;}
                        images[key]=bitmap;
                        if(stamp!=revision)break;
                        if(key[0]=='b')changed=watch.ElapsedMilliseconds;
                        Invalidate();
                    }
                    if(stamp==revision)break;
                }
            }finally{loading=false;}
        }
        static void Shade(Graphics g,Rectangle rect,int hex,int from,int to,float angle){
            using(var b=new LinearGradientBrush(rect,Tone(hex,from),Tone(hex,to),angle)){b.WrapMode=WrapMode.TileFlipXY;g.FillRectangle(b,rect);}
        }
        void Sky(Graphics g,float t,bool gallery,bool still){
            var sky=new Rectangle(0,0,1600,900);
            using(var b=new LinearGradientBrush(sky,Tone(0x142c47),Tone(night),90f))g.FillRectangle(b,sky);
            var title=Selected;
            var bg=title==null||More?null:Art(title.background!=""?title.background:title.cover,true);
            bool backdrop=bg!=null&&title.background!=""&&bg.Width>bg.Height;
            DrawBackdrop160(g,new Rectangle(0,0,1600,655),title==null||More?null:title,backdrop?bg:null,gallery,still);
        }
        void Mask160(Graphics g,bool gallery){
            var sky=new Rectangle(0,0,1600,900);
            Shade(g,new Rectangle(0,0,1090,900),night,255,0,0);
            Shade(g,new Rectangle(0,0,900,900),night,214,0,0);
            Shade(g,new Rectangle(0,0,1600,190),night,219,0,90);
            Shade(g,new Rectangle(0,400,1600,255),night,0,255,90);
            using(var b=new SolidBrush(Tone(night)))g.FillRectangle(b,0,654,1600,246);
            if(gallery)using(var b=new SolidBrush(Tone(night,194)))g.FillRectangle(b,sky);
        }
        void Mark(Graphics g){
            for(int i=0;i<3;i++){
                int x=48+14*i;
                using(var b=new SolidBrush(Tone(new[]{mint,0x61d4ed,0x979cff}[i])))
                    g.FillPolygon(b,new[]{new Point(x,65),new Point(x+14,31),new Point(x+24,31),new Point(x+10,65)});
            }
            TextAt(g,"L U M A",114,21,128,52,29,paper,true);
            TextAt(g,expanding160?"/   Actualizando…":"/   Biblioteca",252,24,220,46,expanding160?20:24,0xd3e2f4);
            var icons=new[]{0xe721,grid?0xe8fd:0xe80a,0xe72c,0xe710,0xe716,0xe700};
            var labels=new[]{"Buscar","Vista","Actualizar","Añadir","Amigos","Menú"};
            if(offerImport159){
                var box=new Rectangle(482,23,157,50);
                bool active=hoverTop==6;
                Box(g,box,active?mint:0x123b44,246,active?mint:0x347074,24);
                Graphic(g,0xe896,new Rectangle(492,23,39,50),active?night:mint,19);
                TextAt(g,"Importar",533,22,103,50,19,active?night:mint,true);
                hits[box]=ReadImport159;
            }
            int x0=649;
            for(int n=0;n<6;n++){
                int local=n,w=new[]{129,112,158,128,135,127}[n];
                var rect=new Rectangle(x0,23,w,50);
                bool on=hoverTop==n;
                Box(g,rect,on?mint:0x112339,on?255:209,on?mint:0x345067,24);
                Graphic(g,icons[n],new Rectangle(x0+9,23,39,50),on?night:mint,19);
                TextAt(g,labels[n],x0+47,22,w-50,50,19,on?night:paper,true);
                hits[rect]=()=>TopAction159(local);
                x0+=10+w;
            }
            var now=DateTime.Now;timeMinute=now.Minute;
            TextAt(g,now.ToString("HH:mm"),1500,21,93,53,21,paper,true);
        }
        static void TextAt(Graphics g,string text,int x,int y,int w,int h,float size,int color,bool bold=false,bool center=false){
            TextAt(g,text,new Rectangle(x,y,w,h),size,color,bold,center);
        }
        void Groups(Graphics g,int y){
            int count=Math.Min(7,groups.Length),start=Math.Max(0,Math.Min(group-3,groups.Length-count));
            int item=Math.Min(191,1360/count),x=800-count*item/2;
            for(int j=0;j<count;j++){
                int n=j+start;
                var rect=new Rectangle(x+j*item+3,y,item-7,48);bool use=n==group;
                if(use)Box(g,rect,0x19414b,240,0x377c83,15);
                TextAt(g,groups[n],rect,groups[n].Length>13?16:20,use?mint:paper,true,true);
                if(use)Box(g,new Rectangle(rect.X+rect.Width/2-22,y+48,44,3),mint,255,0,2);
                hits[rect]=()=>Tab(n);
            }
            foreach(int d in new[]{-1,1}){
                var b=new Rectangle(d<0?48:1497,y+7,55,34);
                Box(g,b,0x162233,232,0x4f7590,9);
                TextAt(g,d<0?"LB":"RB",b,16,soft,true,true);hits[b]=()=>Tab(group+d);
            }
        }
        void Hero(Graphics g,float t){
            var item=Selected;
            int shift=(int)((1-t)*12);
            string tag=More?"BIBLIOTECA":item==null?groups[group].ToUpperInvariant():item.source.ToUpperInvariant();
            TextAt(g,"●   "+tag+"     /     "+(More?visible.Length+" JUEGOS":item==null?"0 JUEGOS":Remote160(item)?"EN LA BIBLIOTECA":"INSTALADO"),60,131+shift,795,38,18,mint,true);
            string headline=More?"Todos los juegos":item!=null?item.name:busy?"Preparando tu biblioteca…":
                term!=""?"Sin coincidencias":group==2?"Tus favoritos":group==1?"Tus últimos juegos":"Tu biblioteca empieza aquí";
            TextAt(g,headline,new Rectangle(54,177+shift,850,164),headline.Length>55?38:headline.Length>30?48:60,paper,true,false,true);
            bool star=!More&&item!=null&&order.favorites.Contains(item.id);
            string info=More?"Explora el catálogo completo en cuadrícula.":item==null?
                (group==2?"Marca un juego con X para encontrarlo aquí.":group==1?"Aquí verás los juegos que abras desde Luma.":"Añade un ejecutable o actualiza la biblioteca."):
                (star?"Favorito    /    ":"")+(Remote160(item)?"Pendiente de instalación":order.recent.Contains(item.id)?"Jugado recientemente":"Disponible en este equipo");
            History159 past;
            if(!More&&item!=null&&order.history.TryGetValue(item.id,out past))
                info=(star?"Favorito    /    ":"")+"Al importar    ·    "+past.Caption();
            if(item!=null&&!More)info=Summary160(item,info);
            TextAt(g,info,61,345+shift,940,38,22,soft);
            var play=new Rectangle(61,412,225,64);Box(g,play,mint,255,0,18);
            Graphic(g,Remote160(item)&&!More?0xe896:0xe768,new Rectangle(77,412,52,64),night,23);
            TextAt(g,More?"Ver todos":item==null?(group!=0||term!=""?"Instalados":"Añadir"):Remote160(item)?"Instalar":"Jugar",137,412,146,63,25,night,true);
            hits[play]=()=>{hoverTop=-1;detail=false;Input(Keys.Enter);};
            if(item==null||More)return;
            var favorite=new Rectangle(305,412,215,64);
            Box(g,favorite,0x132438,232,0x405970,18);
            Graphic(g,star?0xeb52:0xeb51,new Rectangle(319,412,46,64),star?0xff93ad:soft,23);
            TextAt(g,star?"Guardado":"Favorito",373,412,144,62,22,paper,true);
            hits[favorite]=Star;
            var profile=new Rectangle(538,412,243,64);
            Box(g,profile,0x132438,232,0x405970,18);
            Graphic(g,0xe7c1,new Rectangle(549,412,50,64),0xffd383,22);
            TextAt(g,"Ficha y logros",607,412,168,62,22,paper,true);
            hits[profile]=()=>OpenPage160("game");
            var energy=new Rectangle(798,412,177,64);
            if(!Remote160(item)){
                Box(g,energy,0x132438,232,0x405970,18);
                Graphic(g,0xe945,new Rectangle(808,412,44,64),mint,22);
                TextAt(g,"Energía",860,412,111,62,22,paper,true);
                hits[energy]=OpenEnergyForSelected159;
            }
            if(detail){
                var focus=new[]{play,favorite,profile,energy}[Math.Min(action159,ActionCount160-1)];focus.Inflate(6,6);
                Box(g,focus,night,0,mint,21,3);
            }
        }
        void Card(Graphics g,int index,Rectangle rect,float t){
            bool chosen=index==at&&hoverTop<0;
            bool more=!grid&&index==10;
            var entry=visible[index];
            var outer=rect;
            if(chosen)rect.Inflate((int)(3*t),(int)(5*t));
            if(chosen){
                var border=rect;border.Inflate(5,5);
                Box(g,border,0x0e3440,180,mint,15,3);
            }
            var saved=g.Save();
            using(var clip=Shape(rect,11))g.SetClip(clip);
            int color=Brand(entry.source);
            using(var brush=new LinearGradientBrush(rect,Tone(more?0x174651:color),Tone(0x152037),55))
                g.FillRectangle(brush,rect);
            if(more){
                Graphic(g,0xe80a,new Rectangle(rect.X,rect.Y+30,rect.Width,73),mint,42);
                TextAt(g,"Ver todos",rect.X,rect.Y+105,rect.Width,36,18,paper,true,true);
                TextAt(g,visible.Length.ToString(),rect.X,rect.Y+140,rect.Width,32,16,soft,false,true);
            }else{
                var art=Art(entry.cover);
                var img=new Rectangle(rect.X,rect.Y+20,rect.Width,rect.Height-20);
                if(art!=null)Cover(g,art,img);
                else{
                    for(int n=0;n<8;n++)using(var pen=new Pen(Tone(mint,43)))g.DrawEllipse(pen,rect.X-46,rect.Y+27+n*4,rect.Width+105,53+n*6);
                    TextAt(g,entry.name,new Rectangle(img.X+8,img.Y+23,img.Width-16,img.Height-34),grid?21:16,paper,true,true,true);
                }
                using(var brush=new SolidBrush(Tone(color)))g.FillRectangle(brush,rect.X,rect.Y,rect.Width,23);
                string mark=entry.source.ToUpperInvariant();
                TextAt(g,mark,rect.X+1,rect.Y,rect.Width-2,23,grid?14:mark.Length>11?11:13,paper,true,true);
                if(Remote160(entry)){
                    Box(g,new Rectangle(rect.X+7,rect.Y+30,30,30),night,229);
                    Graphic(g,0xe896,new Rectangle(rect.X+7,rect.Y+30,30,30),mint,16);
                }
                if(order.favorites.Contains(entry.id)){
                    var corner=new Rectangle(rect.Right-36,rect.Y+30,29,29);
                    Box(g,corner,night,221);
                    Graphic(g,0xeb52,corner,0xff9cb2,16);
                }
            }
            g.Restore(saved);
            hits[outer]=()=>{if(index==at&&!busy){hoverTop=-1;Input(Keys.Enter);}else PointAt(index);};
        }
        void Keyboard(Graphics g){
            hits.Clear();
            using(var b=new SolidBrush(Tone(night,226)))g.FillRectangle(b,0,0,1600,900);
            Box(g,new Rectangle(302,141,996,619),0x101e30,255,0x33536a,31);
            TextAt(g,"Buscar en tu biblioteca",370,179,866,47,31,paper,true);
            Box(g,new Rectangle(365,243,870,73),night,255,0x41677c);
            TextAt(g,typed+"│",388,249,825,57,25,mint,true);
            for(int n=0;n<letters.Length;n++){
                int key=n;var r=new Rectangle(365+(n%10)*88,352+(n/10)*74,78,63);
                bool use=n==keyboardAt;
                Box(g,r,use?mint:0x21354b);
                TextAt(g,letters[n]=='<'?"⌫":letters[n]==' '?"␣":letters[n].ToString(),r,23,use?night:paper,true,true);
                hits[r]=()=>{keyboardAt=key;Character(key);};
            }
            TextAt(g,"A   Escribir       X   Borrar       B   Cancelar",373,665,577,52,20,soft,true);
            var find=new Rectangle(967,657,259,59);
            Box(g,find,mint);TextAt(g,"Y    Buscar",find,23,night,true,true);hits[find]=NewSearch;
        }
        void DrawLibrary159(Graphics g,int width,int height,bool still){
            hits.Clear();
            var state=g.Save();g.Clear(Tone(night));
            float scale=Math.Min(width/1600f,height/900f);
            g.TranslateTransform((width-1600*scale)*.5f,(height-900*scale)*.5f);
            g.ScaleTransform(scale,scale);
            g.SetClip(new Rectangle(0,0,1600,900));
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float progress=still||quiet129?1:Math.Min(1,(watch.ElapsedMilliseconds-changed)/290f);
            float t=1-(1-progress)*(1-progress)*(1-progress);
            Sky(g,t,grid,still);
            if(!still&&progress==1&&!grid&&page160==""&&!keyboard&&migration159==null&&!busy&&width>0&&height>0)
                PaintShelf160(g,scale);
            else DrawShelf160(g,t);
            if(page160!="")DrawPage160(g,still);
            if(keyboard)Keyboard(g);
            if(migration159!=null)ImportBox159(g);
            g.Restore(state);
        }
        void DrawShelf160(Graphics g,float t){
            Mask160(g,grid);Mark(g);
            if(grid){
                Groups(g,99);
                string text=term!=""?"Resultados para «"+term+"»":Selected==null?"Sin juegos":Selected.name;
                TextAt(g,text,52,158,1240,56,28,paper,true);
                TextAt(g,visible.Length==0?"0":(at+1)+"  /  "+visible.Length,1334,158,220,56,21,soft,true,true);
                int first=at/capacity*capacity;
                for(int i=first;i<Math.Min(visible.Length,first+capacity);i++)
                    Card(g,i,new Rectangle(54+188*((i-first)%cols),235+283*((i-first)/cols),170,259),t);
                if(visible.Length==0)TextAt(g,"Prueba otra búsqueda o vuelve con B.",0,380,1600,128,31,soft,true,true);
            }else{
                Hero(g,t);Groups(g,522);
                for(int n=0;n<Slots;n++)Card(g,n,new Rectangle(48+138*n,604,123,183),t);
            }
            using(var pen=new Pen(Tone(0x293e58)))g.DrawLine(pen,48,823,1551,823);
            string controls=busy?"Preparando…":alert!=""?alert:detail?"←   →   Elegir acción           A   Confirmar           B   Volver":
                "A   "+(More?"Ver todos":Selected==null?(group==0&&term==""?"Añadir":"Instalados"):Remote160(Selected)?"Instalar":"Jugar")+"       X   Favorito       Y   Buscar       RT   "+(grid?"Fila":"Cuadrícula")+"       "+(grid?"Back   Ficha       ": "↓   Opciones       ")+"B   "+(grid?"Volver":"Salir");
            TextAt(g,controls,47,831,1466,56,22,alert==""?paper:mint,true);
        }
        protected override void OnPaint(PaintEventArgs e){DrawLibrary159(e.Graphics,ClientSize.Width,ClientSize.Height,false);}
        protected override void OnMouseDown(MouseEventArgs e){
            if(busy||(e.Button!=MouseButtons.Left&&e.Button!=MouseButtons.Right))return;
            float s=Math.Min(ClientSize.Width/1600f,ClientSize.Height/900f);
            if(s<=0)return;
            var p=new Point((int)((e.X-ClientSize.Width/2)/s+800),(int)((e.Y-ClientSize.Height/2)/s+450));
            if(e.Button==MouseButtons.Right){
                if(!keyboard&&!detail&&page160==""&&migration159==null){
                    int first=grid?at/capacity*capacity:0;
                    for(int i=0;i<Math.Min(grid?capacity:10,visible.Length-first);i++){
                        var cell=grid?new Rectangle(54+188*(i%cols),235+283*(i/cols),170,259):new Rectangle(48+138*i,604,123,183);
                        if(cell.Contains(p)){PointAt(first+i);Input(Keys.Home);return;}
                    }
                }
                Input(Keys.Escape);return;
            }
            var action=hits.FirstOrDefault(k=>k.Key.Contains(p)).Value;
            if(action!=null)action();
        }
        protected override void OnMouseWheel(MouseEventArgs e){
            if(page160!=""){PageInput160(e.Delta<0?Keys.Down:Keys.Up);return;}
            if(!busy&&!keyboard&&migration159==null)PointAt(at+(e.Delta<0?1:-1)*(grid?cols:1));
        }
    }
}
