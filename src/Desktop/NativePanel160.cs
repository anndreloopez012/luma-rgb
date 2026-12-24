using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    sealed partial class NativeView159 {
        void DrawPage160(Graphics g,bool still){
            hits.Clear();
            var saved=g.Save();
            using(var layer=new SolidBrush(Tone(0x030813,225)))g.FillRectangle(layer,0,0,1600,900);
            double slide=still||quiet129?1:Math.Min(1,(watch.ElapsedMilliseconds-start160)/210.0);
            g.TranslateTransform(0,(int)(28*Math.Pow(1-slide,3)));
            var frameBox=new Rectangle(88,58,1424,784);
            Box(g,frameBox,0x0e1b2b,255,0x31475e,38);
            var inner=g.Save();
            using(var clip=Shape(frameBox,38))g.SetClip(clip,CombineMode.Intersect);
            bool withGame=page160!="friends"&&page160!="options"&&page160!="players"&&page160!="shops"&&Selected!=null&&!More;
            bool article=page160=="article";
            var hero=new Rectangle(88,58,article?1424:444,784);
            using(var bg=new LinearGradientBrush(hero,Tone(0x0c393f),Tone(0x1e2848),66))g.FillRectangle(bg,hero);
            if(withGame){
                var wall=Art(Selected.background,true)??Art(Selected.cover);
                if(wall!=null)Cover(g,wall,hero);
                Shade(g,hero,0x061220,130,253,90);
            }else{
                var s=g.Save();g.SetClip(hero,CombineMode.Intersect);
                using(var brush=new LinearGradientBrush(new Rectangle(0,0,630,800),Tone(0x15475d),Tone(0x081324),65))
                    g.FillRectangle(brush,hero);
                for(int i=0;i<26;i++)using(var pen=new Pen(Tone(i%2==0?mint:0x9299ff,75-i*2),1.5f)){
                    float d=i*9f;
                    g.DrawBezier(pen,10,270+d,220,226-d,334,622-d,620,163+d*.6f);
                }
                g.Restore(s);
            }
            if(article){
                using(var b=new SolidBrush(Tone(night,216)))g.FillRectangle(b,hero);
                TextAt(g,"L U M A     /     STEAM COMMUNITY",184,104,850,36,17,mint,true);
                TextAt(g,hint160,184,146,1194,66,32,paper,true);
                LayoutArticle160(g);
                if(chunks160.Count>0)TextAt(g,chunks160[readerLine160],new Rectangle(187,226,1204,502),24,paper,false,false,true);
                else TextAt(g,fetching160?"Abriendo guía…":"Contenido no disponible",186,270,1100,70,28,soft);
                TextAt(g,"↑  ↓   Leer     ·     B   Volver",187,749,700,49,21,mint,true);
                TextAt(g,(chunks160.Count==0?0:readerLine160+1)+"   /   "+chunks160.Count,1152,744,252,57,23,soft,true,true);
                hits[new Rectangle(140,214,1276,260)]=()=>ScrollArticle160(-1);
                hits[new Rectangle(140,475,1276,260)]=()=>ScrollArticle160(1);
            }else{
                for(int i=0;i<3;i++){
                    int x=135+14*i;
                    using(var b=new SolidBrush(Tone(new[]{mint,0x61d4ed,0x979cff}[i])))
                        g.FillPolygon(b,new[]{new Point(x,152),new Point(x+14,118),new Point(x+24,118),new Point(x+10,152)});
                }
                TextAt(g,"L U M A",201,106,191,53,26,paper,true);
                if(withGame){
                    var image=Art(Selected.cover);var poster=new Rectangle(172,208,274,363);
                    Box(g,new Rectangle(165,202,288,378),night,213,0x466476,23);
                    if(image!=null){
                        var state=g.Save();
                        using(var clip=Shape(poster,17))g.SetClip(clip);
                        Cover(g,image,poster);g.Restore(state);
                    }else Graphic(g,0xe7fc,poster,mint,88);
                    TextAt(g,Selected.source.ToUpperInvariant(),134,618,354,38,18,mint,true);
                    TextAt(g,Selected.name,new Rectangle(133,661,360,123),Selected.name.Length>44?23:29,paper,true,false,true);
                }else{
                    int icon=page160=="friends"?0xe716:page160=="shops"?0xe7bf:page160=="players"?0xe77b:0xe7fc;
                    using(var b=new SolidBrush(Tone(0x0b1a32,221)))g.FillEllipse(b,214,257,190,190);
                    using(var p=new Pen(Tone(mint,162),2))g.DrawEllipse(p,214,257,190,190);
                    Graphic(g,icon,new Rectangle(214,257,190,190),mint,80);
                    TextAt(g,PlayerName160.ToUpperInvariant(),135,593,358,38,19,mint,true);
                    TextAt(g,(all.Length-pending160.Count)+" instalados",131,637,382,70,36,paper,true);
                    TextAt(g,order.favorites.Count+" favoritos    ·    "+order.recent.Count+" recientes",134,713,365,48,20,soft);
                }
                TextAt(g,caption160,586,95,784,64,38,paper,true);
                string header=working160?"Procesando la solicitud…":fetching160&&menu160.Count==0?"Consultando datos…":hint160;
                TextAt(g,header,new Rectangle(589,161,858,67),21,soft,false,false,true);
                if(progress160>=0){
                    Box(g,new Rectangle(589,234,858,6),0x293e50,255,0,3);
                    if(progress160>0)Box(g,new Rectangle(589,234,Math.Max(6,858*progress160/100),6),mint,255,0,3);
                }
                int first=FirstRow160;
                for(int i=first;i<Math.Min(first+5,menu160.Count);i++){
                    int n=i,y=256+(i-first)*96;
                    MenuChoice160 choice=menu160[i];bool active=i==row160;
                    var bounds=new Rectangle(585,y,856,86);
                    Box(g,bounds,active?0x163e49:0x14263a,250,active?mint:0x20374d,17,active?2:1);
                    Bitmap img=null;
                    if(choice.social!=null)icons160.TryGetValue(choice.social,out img);
                    var r=new Rectangle(601,y+12,62,62);
                    if(img!=null){
                        var state=g.Save();
                        using(var clip=Shape(r,13))g.SetClip(clip,CombineMode.Intersect);
                        Cover(g,img,r);if(choice.locked)using(var dim=new SolidBrush(Tone(night,100)))g.FillRectangle(dim,r);
                        g.Restore(state);
                    }else{
                        Box(g,r,active?0x225b63:0x21364b,255,0,14);
                        Graphic(g,choice.icon,r,choice.locked?soft:active?mint:0xa1d3ff,26);
                    }
                    bool sub=!String.IsNullOrWhiteSpace(choice.note);
                    TextAt(g,choice.title,685,y+(sub?6:19),685,sub?35:46,22,paper,true);
                    if(sub)TextAt(g,choice.note,685,y+41,698,35,18,active?0xceefef:soft);
                    if(choice.run!=null)Graphic(g,0xe76c,new Rectangle(1385,y,44,86),active?mint:soft,19);
                    else if(choice.social!=null)Graphic(g,choice.locked?0xe72e:0xe73e,new Rectangle(1385,y,44,86),choice.locked?soft:mint,17);
                    hits[bounds]=()=>Invoke160(n);
                }
                if(menu160.Count>5){
                    Box(g,new Rectangle(1456,265,5,441),0x1f3348,255,0,2);
                    int h=Math.Max(22,441*5/menu160.Count);
                    Box(g,new Rectangle(1456,265+first*(441-h)/(menu160.Count-5),5,h),mint,255,0,2);
                }
                bool refresh=page160=="friends"||page160=="awards"||page160=="guides";
                string buttons=working160?"Espera a que termine":(menu160.Count>0?"A   Elegir       ":"")+(refresh?"Y   Actualizar       ":"")+"B   Volver";
                TextAt(g,buttons,590,750,634,50,21,mint,true);
                if(menu160.Count>0)TextAt(g,(row160+1)+"   /   "+menu160.Count,1241,747,210,55,20,soft,true,true);
            }
            g.Restore(inner);
            var close=new Rectangle(1400,99,59,52);
            Box(g,close,0x203348,255,0x3b556a,17);Graphic(g,0xe72b,close,paper,20);
            hits[close]=PageBack160;
            g.Restore(saved);
        }
    }
}
