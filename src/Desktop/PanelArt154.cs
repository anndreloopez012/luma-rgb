using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

partial class Luz {
    sealed partial class Sheet154 {
        const float W=426,H=840,X=22;
        float First{get{return Confirming?412:TrayApps?280:SystemPage159?250:AudioPage183?164:132;}}
        const int White=0xf3f7ff,Gray=0xabbcd3,Aqua=0x65f5dd,Blue=0x87caff;
        long animateAt,movedAt;
        long appearAt155;
        bool entering155;
        int oldRow=-1;
        Point prior;
        float Pitch{get{return Math.Min(77,(float)Math.Floor((753-First)/Math.Max(1,entries.Count)));}}
        bool Motion{get{return !quiet129&&SystemInformation.IsMenuAnimationEnabled;}}
        bool Animating{get{return Motion&&(clock.ElapsedMilliseconds-animateAt<260||clock.ElapsedMilliseconds-movedAt<156);}}
        void Entrance155(){
            if(preview||!Motion)return;
            appearAt155=clock.ElapsedMilliseconds;entering155=true;
            RevealEdge155();
        }
        void RevealEdge155(){
            if(!entering155)return;
            float p=Ease((clock.ElapsedMilliseconds-appearAt155)/210f);
            int w=Math.Max(1,(int)(ClientSize.Width*(.78f+.22f*p)));
            var old=Region;
            int x=RightSide?ClientSize.Width-w:0;
            entering155=p<1;
            Region=entering155?new Region(new Rectangle(x,0,w,ClientSize.Height)):null;
            if(old!=null)old.Dispose();
            Opacity=.68+.32*p;
        }
        void Animate(){
            animateAt=clock.ElapsedMilliseconds;oldRow=-1;prior=Cursor.Position;
            Invalidate();
        }
        void Choose(int index){
            if(systemFocus159){systemFocus159=false;Invalidate();}
            if(appFocus){appFocus=false;Invalidate();}
            if(index==selected||index<0||index>=entries.Count)return;
            movedAt=clock.ElapsedMilliseconds;oldRow=selected;selected=index;note="";Describe179();Invalidate();
        }
        static float Ease(float t){t=1-Math.Min(1,Math.Max(0,t));return 1-t*t*t;}
        static Color Ink(int color,int opacity=255){return Color.FromArgb(opacity,(color>>16)&255,(color>>8)&255,color&255);}
        static GraphicsPath Capsule(float x,float y,float w,float h,float r){
            var p=new GraphicsPath();float d=Math.Min(2*r,Math.Min(w,h));
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
        }
        static void Block(Graphics g,float x,float y,float w,float h,float r,int fill,int alpha=255,int stroke=0){
            using(var p=Capsule(x,y,w,h,r)){
                using(var b=new SolidBrush(Ink(fill,alpha)))g.FillPath(b,p);
                if(stroke!=0)using(var pen=new Pen(Ink(stroke),1))g.DrawPath(pen,p);
            }
        }
        static void Label(Graphics g,string s,float x,float y,float w,float size,int color,bool strong=false,int align=0,bool glyph=false){
            if(String.IsNullOrEmpty(s)||w<=0)return;
            using(var font=new Font(glyph?"Segoe MDL2 Assets":strong?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(Ink(color)))
            using(var fmt=new StringFormat(StringFormatFlags.NoWrap)){
                fmt.LineAlignment=StringAlignment.Center;
                fmt.Alignment=align==0?StringAlignment.Near:align<0?StringAlignment.Far:StringAlignment.Center;
                fmt.Trimming=StringTrimming.EllipsisCharacter;
                g.DrawString(s,font,brush,new RectangleF(x,y-20,w,40),fmt);
            }
        }
        static void Symbol(Graphics g,int code,float x,float y,float size,int color){
            Label(g,((char)code).ToString(),x-19,y,38,size,color,false,1,true);
        }
        static void Badge(Graphics g,string title,float x,float y,int ink){
            float w=title.Length==1?25:35;
            Block(g,x,y-12,w,24,title.Length==1?12:7,ink,14,ink);
            Label(g,title,x,y-.5f,w,13,ink,true,1);
        }
        string Title{
            get{
                switch(page){
                    case "wifi":return "Wi-Fi";
                    case "bluetooth":return "Bluetooth";
                    case "cast":return "Proyectar";
                    case "energy":return "Energía";
                    case "powerGames":return "Energía por juego";
                    case "more":return "Más en Luma";
                    case "hud":return "FPS y métricas";
                    case "system":return "Sistema";
                    case "sleep":return "Suspender";
                    case "restart":return "Reiniciar";
                    case "shutdown":return "Apagar equipo";
                    case "quit":return ClosingSession179?"Cerrar juego":"Finalizar juego";
                    case "audio":return "Salidas de audio";
                    case "audioProfiles":return "Perfiles de audio";
                    case "pad":return "Mandos";
                    case "lights":return "Iluminación";
                    default:return RightSide?"Ajustes rápidos":"Menú de juego";
                }
            }
        }
        int AppHit(PointF p){
            if(!TrayApps||p.X<X||p.X>W-X||p.Y<112||p.Y>196)return -1;
            return (int)((p.X-X)/98);
        }
        void Top155(Graphics g,float time){
            var snap=g.Save();
            // An unframed sliver of the sky keeps the list clear at television distance.
            if(!RightSide||data156==null)for(int i=0;i<16;i++){
                using(var pen=new Pen(Ink(i%3==0?Blue:Aqua,18+i),.8f))
                    g.DrawBezier(pen,53,-24+i,175,54+i*4,292,-45+i*4,446,3+i*3+(time-1)*30);
            }
            if(TrayApps){
                DrawTiles159(g,time);
                Label(g,"Aplicaciones",21,88,190,17,White,true);
                Badge(g,"X",316,88,Blue);
                Label(g,"Editar",347,88,57,15,Blue,true,1);
                for(int i=0;i<4;i++){
                    float x=22+i*98, y=113+(1-time)*(6+i*4);
                    var item=app.catalog155.Find(app.slots155[i]);
                    bool hover=appFocus&&appSlot==i;
                    int tone=new[]{0xa6a1ff,0x7cbeff,0x68edc3,0x90e590}[i];
                    Block(g,x,y,88,81,15,hover?0x16404a:0x142234,255,hover?Aqua:0x2b4056);
                    Block(g,x+1,y+1,86,79,14,tone,hover?27:9);
                    var icon=preview||item==null?null:app.CachedArt102(item,0);
                    if(icon!=null)AppImage102(g,icon,new Rectangle((int)x+26,(int)y+10,36,36));
                    else Symbol(g,item==null?0xe710:new[]{0xe8bd,0xe7fc,0xe8d6,0xe7bf}[i],x+44,y+29,26,tone);
                    Label(g,item==null?"Elegir":item.name,x+2,y+61,84,14,hover?Aqua:White,true,1);
                }
            }else{
                Label(g,Title,19,96,370,27,White,true);
                if(SystemPage159)DrawSummary159(g);
                if(AudioPage183)AudioSummary183(g);
                if(Confirming){
                    int ink=page=="quit"||page=="shutdown"?0xffad9d:Blue;
                    Symbol(g,0xe7ba,210,230,31,ink);
                    Label(g,page=="quit"&&origin.game!=null?origin.game.Name:Title,23,285,380,24,White,true,1);
                    Label(g,page=="quit"?"Perderás los avances sin guardar.":page=="sleep"?"La sesión se quedará en pausa.":"Guarda el trabajo antes de continuar.",
                        21,329,384,18,ink,false,1);
                }
                if(page=="hud"){
                    Badge(g,"Y",317,96,0xffce73);
                    Label(g,"FPS",347,96,56,15,0xffce73,true,1);
                }
            }
            g.Restore(snap);
        }
        void HudCell(Graphics g,Entry item,float mid,int fg){
            bool hovered=item.id=="master"||item.id.StartsWith("metric.");
            Label(g,item.title,79,mid,185,large129?19:17,fg,true);
            if(hovered){
                Label(g,item.sub,259,mid,75,15,Gray,false,-1);
                Block(g,348,mid-11,38,22,11,item.active?Aqua:0x38495f);
                Block(g,item.active?366:352,mid-7.5f,15,15,8,item.active?0x102533:White);
            }else{
                Symbol(g,0xe76b,250,mid,11,Blue);
                Label(g,item.sub,263,mid,98,15,item.id=="ink"?app.fps151.color:Aqua,true,1);
                Symbol(g,0xe76c,377,mid,11,Blue);
            }
        }
        void Row(Graphics g,Entry item,int index,float y,bool current){
            float mid=y+(Pitch-7)/2;
            int fg=current?White:0xdce6f6,muted=current?0xc1e7ee:Gray;
            bool slide=item.id=="level"&&level>=0||item.id=="brightness";
            bool colors=item.id=="color";
            bool sub=item.sub!=""&&(!RightSide||page!="");
            if(!current&&index>0&&index!=selected+1)
                using(var line=new Pen(Ink(0x213043)))g.DrawLine(line,X+14,y-4,W-X-14,y-4);
            bool warn=item.id=="quit"||item.id=="confirm"||item.id=="matchexit";
            Symbol(g,item.icon,54,mid,page=="hud"?19:22,item.output!=null&&item.output.Muted?0xffc88b:warn?0xffab99:current?Aqua:0xafc7e2);
            if(item.output!=null){AudioCell183(g,item,mid,fg,current);return;}
            if(page=="hud"){HudCell(g,item,mid,fg);return;}
            if(SystemPage159){SystemCell159(g,item,mid,fg,muted);return;}
            if(warn)fg=0xffc0b0;
            Label(g,item.title,79,mid-(sub||colors?12:slide?9:0),item.sub!=""&&!sub?157:278,large129?21:19,fg,true);
            if(sub)Label(g,item.sub,79,mid+13,279,14,muted);
            if(slide){
                int value=item.id=="level"?level:app.brightness;
                bool off=item.id=="level"?silent:!app.enabled;
                Block(g,81,mid+11,223,5,2.5f,0x446178);
                if(value>0)Block(g,81,mid+11,223*value/100f,5,2.5f,off?Gray:Aqua);
                Block(g,76+223*value/100f,mid+8.5f,10,10,5,White);
                if(current){
                    Symbol(g,0xe76b,253,mid-9,11,Aqua);Symbol(g,0xe76c,289,mid-9,11,Aqua);
                }
                Label(g,off?item.id=="level"?"Mudo":"Apagado":value+" %",299,mid,86,16,current?Aqua:White,true,-1);
            }else if(colors){
                for(int i=0;i<palette.Length;i++){
                    float cx=88+i*29;
                    if(app.normal==palette[i])Block(g,cx-11,mid+4,22,22,11,White);
                    Block(g,cx-8,mid+7,16,16,8,palette[i]);
                }
            }else if(item.active)Symbol(g,0xe73e,375,mid,18,Aqua);
            else if(item.id=="hud"){Badge(g,"Y",363,mid,0xffce73);Label(g,item.sub,256,mid,91,15,app.fps151.on?Aqua:Gray,false,-1);}
            else if(item.id=="Search")Badge(g,"Y",361,mid,0xf2ce7d);
            else{
                if(item.sub!=""&&!sub)Label(g,item.sub,237,mid,120,15,muted,false,-1);
                if(item.id=="mic"){
                    Block(g,368,mid-5,10,10,5,!micKnown?Gray:micMuted?0xffb17c:Aqua);
                }else if(item.id=="lights"){
                    Block(g,366,mid-8,16,16,8,app.enabled?app.normal:0x647486);
                }else Symbol(g,0xe76c,375,mid,14,current?Aqua:0x8498b5);
            }
        }
        void DrawPanel(Graphics g,int width,int height,bool final){
            if(Match156){DrawMatch156(g,width,height,final);return;}
            var saved=g.Save();g.Clear(BackColor);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            float scale=Math.Min(width/W,height/H);
            g.TranslateTransform((width-W*scale)/2,(height-H*scale)/2);
            g.ScaleTransform(scale,scale);
            long now=clock.ElapsedMilliseconds;
            bool still=final||!Motion;
            float time=still?1:Ease((now-animateAt)/230f);
            using(var bg=new LinearGradientBrush(new PointF(0,-3),new PointF(0,H+3),Ink(0x101d30),Ink(0x080f1b)))
                g.FillRectangle(bg,0,0,W,H);
            using(var line=new Pen(Ink(0x33526a)))g.DrawLine(line,RightSide?1:425,0,RightSide?1:425,H);
            if(RightSide&&data156!=null)QuickBanner158(g);
            else{
            for(int i=0;i<3;i++){
                float x=24+i*12;
                using(var b=new SolidBrush(Ink(new[]{Aqua,0x76d5e9,0xafa9ff}[i])))
                    g.FillPolygon(b,new[]{new PointF(x,53),new PointF(x+10,31),new PointF(x+18,31),new PointF(x+8,53)});
            }
            Label(g,"L U M A",76,41,140,19,White,true);
            Label(g,DateTime.Now.ToString("HH:mm"),251,41,98,17,Gray,true,-1);
            }
            Block(g,361,22,42,40,13,0x213249);
            Symbol(g,page==""?0xe711:0xe72b,382,42,17,White);
            Top155(g,time);
            g.TranslateTransform((RightSide?1:-1)*24*(1-time),0);
            float pos=selected;
            if(!still&&oldRow>=0&&Math.Abs(oldRow-selected)==1)pos=oldRow+(selected-oldRow)*Ease((now-movedAt)/136f);
            float y=First+pos*Pitch;
            if(!appFocus&&!systemFocus159){
                bool danger=entries[selected].id=="confirm"||entries[selected].id=="quit";
                Block(g,X,y,W-2*X,Pitch-7,14,danger?0x482630:0x163946,255,danger?0xd78575:0x358d93);
                Block(g,X+1,y+(Pitch-7)/2-12,4,24,2,danger?0xffab99:Aqua);
            }
            for(int i=0;i<entries.Count;i++)Row(g,entries[i],i,First+i*Pitch,!appFocus&&!systemFocus159&&i==selected);
            using(var line=new Pen(Ink(0x27394b)))g.DrawLine(line,X,763,W-X,763);
            var here=entries[selected];
            if(note!=""){
                Block(g,X,764,W-2*X,60,14,0x223951);
                Label(g,note,32,794,362,16,White,true,1);
            }else{
                Badge(g,RightSide?"LB":"RB",X,799,Blue);
                Label(g,RightSide?"Menú":"Ajustes",64,799,94,16,White,true);
                Badge(g,"A",155,799,Aqua);
                Label(g,appFocus||systemFocus159?"Abrir":here.output!=null?"Solo esta":here.id=="level"?silent?"Activar":"Silenciar":here.id=="brightness"?app.enabled?"Apagar":"Encender":here.id=="mic"?"Cambiar":"Elegir",186,799,102,16,White,true);
                Badge(g,"B",301,799,0xe5bdc8);
                Label(g,page==""?"Cerrar":"Volver",332,799,77,16,White,true);
            }
            g.Restore(saved);
        }
        protected override void OnPaint(PaintEventArgs e){DrawPanel(e.Graphics,ClientSize.Width,ClientSize.Height,false);}
        PointF HitPoint(Point p){
            float scale=Math.Max(.001f,Math.Min(ClientSize.Width/W,ClientSize.Height/H));
            return new PointF((p.X-ClientSize.Width*.5f)/scale+W*.5f,(p.Y-ClientSize.Height*.5f)/scale+H*.5f);
        }
        int RowAt(PointF p){
            if(p.X<X||p.X>W-X||p.Y<First||p.Y>=First+Pitch*entries.Count)return -1;
            return (int)((p.Y-First)/Pitch);
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(Cursor.Position==prior)return;
            prior=Cursor.Position;
            if(Match156){PointMatch156(e.Location,false);return;}
            var p=HitPoint(e.Location);int at=RowAt(p);
            int tile=AppHit(p);
            if(tile>=0&&(!appFocus||appSlot!=tile))PickApp(tile);
            int control=SystemHit159(p);
            if(control>=0&&(!systemFocus159||control!=systemSlot159))PickSystem159(control);
            Cursor=control>=0||at>=0||tile>=0||TrayApps&&p.Y>71&&p.Y<108&&p.X>301||p.Y>763||p.X>350&&p.Y<70?Cursors.Hand:Cursors.Default;
            if(at>=0)Choose(at);
        }
        protected override void OnMouseWheel(MouseEventArgs e){Navigate(e.Delta<0?Keys.Down:Keys.Up);}
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button==MouseButtons.Right){Navigate(Keys.Escape);return;}
            if(e.Button!=MouseButtons.Left)return;
            if(Match156){PointMatch156(e.Location,true);return;}
            var p=HitPoint(e.Location);int at=RowAt(p);
            int tile=AppHit(p);
            if(tile>=0){PickApp(tile);StartTile();return;}
            int control=SystemHit159(p);
            if(control>=0){PickSystem159(control);OpenSystem159(tileIds159[control]);return;}
            if(TrayApps&&p.Y>71&&p.Y<108&&p.X>301){EditApps();return;}
            if(page=="hud"&&p.Y>78&&p.Y<118&&p.X>301){ToggleHud();return;}
            if(AudioPage183&&AudioHit183(p,at))return;
            if(at>=0){
                Choose(at);var item=entries[at];
                if(SystemPage159&&item.adjust!=null&&p.X>=305)Run(()=>item.adjust(p.X<352?-1:1));
                else if(page=="hud"&&item.adjust!=null)Run(()=>item.adjust(p.X<298?-1:1));
                else if((item.id=="level"||item.id=="brightness")&&p.X>=73&&p.X<=311&&p.Y>First+at*Pitch+(Pitch-7)/2){
                    int value=Math.Max(0,Math.Min(100,(int)Math.Round((p.X-81)/2.23)));
                    Run(()=>{if(item.id=="level")Volume(false,value);else Light(value);});
                }else if(item.id=="color"&&p.Y>First+at*Pitch+(Pitch-7)/2&&p.X>=74&&p.X<74+29*palette.Length){
                    Run(()=>ColorAt((int)((p.X-74)/29)));
                }else Run(item.run);
            }else if(p.Y>763&&note==""){
                if(p.X<147)Switch(!RightSide);else Navigate(p.X>=288?Keys.Escape:Keys.Enter);
            }else if(p.X>350&&p.Y<70)Navigate(Keys.Escape);
        }
    }
}
