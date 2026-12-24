using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

partial class Luz {
    sealed partial class Sheet154 {
        const float W=426,H=840,X=22,First=235;
        const int White=0xf3f7ff,Gray=0xabbcd3,Aqua=0x65f5dd,Blue=0x87caff;
        long animateAt,movedAt;
        int oldRow=-1;
        Point prior;
        bool pointerReady;
        float Pitch{get{return entries.Count>7?64:72;}}
        bool Motion{get{return !quiet129&&SystemInformation.IsMenuAnimationEnabled;}}
        bool Animating{get{return Motion&&(clock.ElapsedMilliseconds-animateAt<260||clock.ElapsedMilliseconds-movedAt<156);}}
        void Animate(){
            animateAt=clock.ElapsedMilliseconds;oldRow=-1;prior=Cursor.Position;
            pointerReady=false;Invalidate();
        }
        void Choose(int index){
            if(index==selected||index<0||index>=entries.Count)return;
            movedAt=clock.ElapsedMilliseconds;oldRow=selected;selected=index;note="";Invalidate();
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
                    case "more":return "Más en Playnite";
                    case "audio":return "Perfiles de audio";
                    case "pad":return "Mandos";
                    case "lights":return "Iluminación";
                    default:return RightSide?"Ajustes rápidos":"Menú de juego";
                }
            }
        }
        string Caption{
            get{
                switch(page){
                    case "more":return "Biblioteca y cuenta";
                    case "audio":return "Elige cómo escuchar";
                    case "pad":return pads.xboxForced?"Xbox activo":"Modo de los mandos";
                    case "lights":return "Elige un ambiente";
                    default:return RightSide?"Ajusta sin salir":"Tu espacio para jugar";
                }
            }
        }
        void Hero(Graphics g,float time){
            const int top=83,h=127;
            var state=g.Save();
            using(var p=Capsule(X,top,W-X*2,h,20)){
                using(var b=new LinearGradientBrush(new PointF(10,221),new PointF(416,59),Ink(0x14293d),Ink(RightSide?0x204d5c:0x263264)))g.FillPath(b,p);
                g.SetClip(p,CombineMode.Intersect);
                for(int i=0;i<65;i++){
                    float size=i%11==0?2:1;
                    using(var star=new SolidBrush(Ink(White,45+i%4*33)))g.FillEllipse(star,30+(i*217)%385,top+(i*43+i*i*11)%129,size,size);
                }
                g.TranslateTransform((1-time)*21,0);
                if(!RightSide){
                    using(var halo=new GraphicsPath()){
                        halo.AddEllipse(208,37,242,242);
                        using(var brush=new PathGradientBrush(halo){
                            CenterColor=Ink(0x4effe0,215),SurroundColors=new[]{Ink(0x61b3eb,0)}
                        })g.FillPath(brush,halo);
                    }
                    var t=g.Save();g.TranslateTransform(331,145);g.RotateTransform(-22);
                    using(var ring=new Pen(Ink(Aqua,125),1.1f)){
                        g.DrawEllipse(ring,-92,-22,184,44);g.DrawEllipse(ring,-81,-17,162,34);
                    }
                    using(var planet=new LinearGradientBrush(new PointF(17,-46),new PointF(-15,48),Ink(0x9af8f7),Ink(0x132446)))
                        g.FillEllipse(planet,-44,-44,88,88);
                    using(var shade=new SolidBrush(Ink(0x091530,145)))g.FillEllipse(shade,-44,-36,84,81);
                    using(var line=new Pen(Ink(0xb7fff5,248),2.3f))g.DrawArc(line,-92,-22,184,44,0,180);
                    using(var line=new Pen(Ink(0x80ebff,123),1))g.DrawArc(line,-87,-19,174,38,0,180);
                    using(var moon=new SolidBrush(Ink(White)))g.FillEllipse(moon,55,-29,6,6);
                    g.Restore(t);
                    for(int j=0;j<3;j++)using(var shape=new GraphicsPath()){
                        shape.AddLine(0,220,0,200);
                        for(int i=1;i<=42;i++)shape.AddLine((i-1)*10,205-j*(-5)-(float)Math.Abs(Math.Sin((i-1)*.18+j*4))*19,
                            i*10,205+j*5-(float)Math.Abs(Math.Sin(i*.18+j*4))*19);
                        shape.AddLine(420,205,420,220);shape.CloseFigure();
                        using(var b=new SolidBrush(Ink(new[]{0x207284,0x183d60,0x10253b}[j],190)))g.FillPath(b,shape);
                    }
                }else{
                    for(int i=0;i<29;i++){
                        float n=i/28f;
                        using(var pen=new Pen(Ink(i%6==0?Aqua:i<14?0x65d3ed:0xb2a1ff,i%6==0?195:103),i%6==0?1.65f:.8f))
                            g.DrawBeziers(pen,new[]{new PointF(140,205),new PointF(215,169-n*68),new PointF(260,237-124*n),
                                new PointF(307,162-43*n),new PointF(337,105-38*n),new PointF(370,117+149*n),new PointF(429,80+63*n)});
                    }
                }
                using(var shade=new LinearGradientBrush(new PointF(19,0),new PointF(352,0),Ink(0x12263b,246),Ink(0x12263b,0))){
                    shade.Blend=new Blend{Positions=new[]{0f,.47f,.84f,1f},Factors=new[]{0f,.1f,.92f,1f}};
                    g.FillRectangle(shade,22,top,328,h);
                }
                g.Restore(state);
                using(var edge=new Pen(Ink(0x75cdec,67)))g.DrawPath(edge,p);
            }
            Label(g,Caption,40,123,239,15,Aqua,true);
            Label(g,Title,38,161,272,29,White,true);
        }
        void Row(Graphics g,Entry item,int index,float y,bool current){
            float mid=y+(Pitch-7)/2;
            int fg=current?White:0xdce6f6,muted=current?0xc1e7ee:Gray;
            bool slide=item.id=="level"&&level>=0||item.id=="brightness";
            bool colors=item.id=="color";
            bool sub=item.sub!=""&&(!RightSide||page!="");
            if(!current&&index>0&&index!=selected+1)
                using(var line=new Pen(Ink(0x213043)))g.DrawLine(line,X+14,y-4,W-X-14,y-4);
            Symbol(g,item.icon,54,mid,22,current?Aqua:0xafc7e2);
            Label(g,item.title,79,mid-(sub||colors?12:slide?9:0),item.sub!=""&&!sub?172:225,large129?21:19,fg,true);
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
            for(int i=0;i<3;i++){
                float x=24+i*12;
                using(var b=new SolidBrush(Ink(new[]{Aqua,0x76d5e9,0xafa9ff}[i])))
                    g.FillPolygon(b,new[]{new PointF(x,53),new PointF(x+10,31),new PointF(x+18,31),new PointF(x+8,53)});
            }
            Label(g,"L U M A",76,41,140,19,White,true);
            Label(g,DateTime.Now.ToString("HH:mm"),251,41,98,17,Gray,true,-1);
            Block(g,361,22,42,40,13,0x213249);
            Symbol(g,page==""?0xe711:0xe72b,382,42,17,White);
            Hero(g,time);
            g.TranslateTransform((RightSide?1:-1)*24*(1-time),0);
            float pos=selected;
            if(!still&&oldRow>=0&&Math.Abs(oldRow-selected)==1)pos=oldRow+(selected-oldRow)*Ease((now-movedAt)/136f);
            float y=First+pos*Pitch;
            Block(g,X,y,W-2*X,Pitch-7,14,0x163946,255,0x358d93);
            Block(g,X+1,y+(Pitch-7)/2-12,4,24,2,Aqua);
            for(int i=0;i<entries.Count;i++)Row(g,entries[i],i,First+i*Pitch,i==selected);
            using(var line=new Pen(Ink(0x27394b)))g.DrawLine(line,X,763,W-X,763);
            var here=entries[selected];
            if(note!=""){
                Block(g,X,764,W-2*X,60,14,0x223951);
                Label(g,note,32,794,362,16,White,true,1);
            }else{
                Badge(g,RightSide?"LB":"RB",X,799,Blue);
                Label(g,RightSide?"Menú":"Ajustes",64,799,94,16,White,true);
                Badge(g,"A",155,799,Aqua);
                Label(g,here.id=="level"?silent?"Activar":"Silenciar":here.id=="brightness"?app.enabled?"Apagar":"Encender":here.id=="mic"?"Cambiar":"Elegir",186,799,102,16,White,true);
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
            if(!pointerReady&&Cursor.Position==prior)return;
            pointerReady=true;var p=HitPoint(e.Location);int at=RowAt(p);
            Cursor=at>=0||p.Y>763||p.X>350&&p.Y<70?Cursors.Hand:Cursors.Default;
            if(at>=0)Choose(at);
        }
        protected override void OnMouseWheel(MouseEventArgs e){Navigate(e.Delta<0?Keys.Down:Keys.Up);}
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button==MouseButtons.Right){Navigate(Keys.Escape);return;}
            if(e.Button!=MouseButtons.Left)return;
            var p=HitPoint(e.Location);int at=RowAt(p);
            if(at>=0){
                Choose(at);var item=entries[at];
                if((item.id=="level"||item.id=="brightness")&&p.X>=73&&p.X<=311&&p.Y>First+at*Pitch+(Pitch-7)/2){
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
