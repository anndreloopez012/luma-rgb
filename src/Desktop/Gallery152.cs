using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    async void OpenGallery152(){
        if(!Start57(152))return;
        using(var page=new Gallery152(this)){
            if(standalone57)page.ShowDialog(this);
            else await Page57(page,152);
        }
    }
    sealed class Gallery152:Board62 {
        const string filter="Escena de Luma (*.lumascene)|*.lumascene";
        readonly Luz owner;
        readonly Shelf152 shelf;
        readonly Button[] cards=new Button[6],scope=new Button[3];
        readonly Button previous,next,library,undo,store,remove;
        readonly Timer timer=new Timer{Interval=82};
        RoomInput152 inputs=new RoomInput152();
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
        readonly bool canLight,mock;
        readonly Dictionary<Design152,Bitmap> art=new Dictionary<Design152,Bitmap>();
        readonly TextBox title;
        readonly Font titleFont=new Font("Segoe UI Semibold",16,GraphicsUnit.Pixel);
        readonly Rectangle strip=new Rectangle(578,187,286,17);
        readonly Action<string> setUI;
        readonly Action<Design152> setRGB;
        readonly Func<Design152> current;
        Design152 chosen;
        Revision152 revision;
        int tab,page,target;
        bool warning,dialog,opening;
        long confirmUntil;
        IList<Design152> VisibleGroup{get{return tab==1?(IList<Design152>)shelf.scenes:Design152.Collection;}}
        int Pages{get{return Math.Max(1,(VisibleGroup.Count+5)/6);}}
        internal Gallery152(Luz app,string testRoot=null,Func<Design152> read=null,Action<string> theme=null,Action<Design152> light=null){
            owner=app;mock=testRoot!=null;canLight=owner.edition110.Has("lighting");
            current=read??(()=>Design152.Current(app));setUI=theme??app.GalleryTheme152;setRGB=light??app.GalleryLights152;
            Text="Luma · Galería de escenas";
            try{shelf=new Shelf152(testRoot??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC","Galeria152"));}
            catch(Exception){shelf=null;}
            Chip("‹  Volver",3,10,98,43,Close);
            Chip("Capturar actual",437,10,164,43,()=>{
                Choose(current(),"Vista previa de tu paleta y luz principal. Puedes cambiar el nombre y guardarla.");
                scope[target].Focus();
            });
            Chip("Importar",610,10,127,43,Import);
            Chip("Exportar",746,10,133,43,Export);
            Chip("Colección",3,72,166,40,()=>Go(0,0),()=>tab==0);
            library=Key("Guardadas",177,72,181,40,()=>Go(1,0),(g,hot,on)=>{
                Box62(g,0,0,181,40,11,tab==1?Accent62:hot?Edge:Surface,hot?Accent62:Edge);
                Label62(g,"Guardadas  ·  "+(shelf==null?"—":shelf.scenes.Count.ToString()),2,0,177,40,14,!on?Muted:tab==1?C(0x101322):White,true);
            });
            previous=Chip("‹",382,72,49,40,()=>Go(tab,page-1));previous.AccessibleName="Página anterior";
            next=Chip("›",493,72,49,40,()=>Go(tab,page+1));next.AccessibleName="Página siguiente";
            for(int i=0;i<6;i++){
                int slot=i;
                var button=Key("Escena "+i,3+i%3*182,124+i/3*177,175,168,()=>SelectSlot(slot),(g,hot,on)=>DrawCard(g,slot,hot));
                cards[i]=button;
                button.GotFocus+=delegate{if(!opening)SelectSlot(slot);};
            }
            title=new TextBox{Bounds=new Rectangle(589,220,266,24),Name="Nombre de la escena",AccessibleName="Nombre de la escena",MaxLength=24,
                BorderStyle=BorderStyle.None,Font=titleFont,BackColor=C(Surface),ForeColor=White,TextAlign=HorizontalAlignment.Left};
            Controls.Add(title);
            title.TextChanged+=delegate{if(chosen!=null)UpdateButtons();};
            title.Enter+=delegate{title.SelectAll();Invalidate();};title.Leave+=delegate{Invalidate();};
            title.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;if(store.Enabled)Store();}};
            int[] widths={89,110,73},left={578,674,791};
            for(int i=0;i<3;i++){
                int k=i;
                scope[k]=Chip(new[]{"Todo","Interfaz","Luces"}[k],left[k],321,widths[k],38,()=>SelectScope(k),()=>target==k);
                scope[k].Enabled=canLight||k==1;
            }
            target=canLight?0:1;
            store=Chip("Guardar copia",578,368,135,38,Store);
            remove=Key("Quitar de guardadas",720,368,144,38,Remove,(g,hot,on)=>{
                Box62(g,0,0,144,38,11,confirmUntil>0?0x703646:hot?Edge:Surface,confirmUntil>0?0xffaca8:hot?Accent62:Edge);
                Label62(g,confirmUntil>0?"Confirmar":"Quitar",1,0,142,38,14,on?White:C(0x888b9a),true);
            });
            Key("Aplicar",578,415,155,44,Apply,(g,hot,on)=>{
                int a=hot?Second62:Accent62;
                using(var path=Round(1,1,153,42,12))
                using(var tint=new LinearGradientBrush(new Rectangle(0,0,155,44),C(a),Sea,22f))g.FillPath(tint,path);
                Label62(g,"Aplicar",0,0,155,44,16,C(0x0b1321),true);
            });
            undo=Chip("Deshacer",740,415,124,44,Undo);
            timer.Tick+=delegate{TickGallery();};
            VisibleChanged+=delegate{inputs=new RoomInput152();if(Visible&&!mock)timer.Start();else timer.Stop();};
            Shown+=delegate{cards[0].Focus();};
            Go(0,0);
            if(shelf==null)Say("La carpeta local no está disponible. Aún puedes aplicar y exportar escenas.",true);
            else if(shelf.skipped>0)Say("Se omitieron "+shelf.skipped+" archivos con formato incorrecto. Tus escenas válidas siguen disponibles.",true);
        }
        void Say(string message,bool failed=false){
            warning=failed;feedback=message;Invalidate();
        }
        protected override void Dispose(bool disposing){
            if(disposing){timer.Dispose();titleFont.Dispose();foreach(var bmp in art.Values)bmp.Dispose();}
            base.Dispose(disposing);
        }
        void UpdateButtons(){
            bool saved=shelf!=null&&shelf.Contains(chosen);
            library.Enabled=shelf!=null&&shelf.scenes.Count>0;undo.Enabled=revision!=null;
            store.Enabled=shelf!=null&&(!saved||title.Text!=chosen.name);
            remove.Enabled=saved;
            previous.Enabled=page>0;next.Enabled=page+1<Pages;
        }
        Design152 At(int slot){
            int index=page*6+slot;
            return slot>=0&&index<VisibleGroup.Count?VisibleGroup[index]:null;
        }
        internal void Go(int group,int number){
            if(group==1&&(shelf==null||shelf.scenes.Count==0))return;
            tab=group;page=Math.Max(0,Math.Min(Pages-1,number));opening=true;
            for(int i=0;i<6;i++){
                var row=At(i);
                cards[i].Visible=row!=null;
                if(row!=null)cards[i].AccessibleName=row.name+" · "+row.Description;
            }
            opening=false;Choose(At(0));
        }
        void SelectSlot(int slot){if(At(slot)!=null)Choose(At(slot));}
        internal void Choose(Design152 value,string hint=""){
            chosen=value;confirmUntil=0;title.Text=value.name;
            foreach(var k in art.Keys.Where(k=>k!=chosen&&!Enumerable.Range(0,6).Any(i=>At(i)==k)).ToArray()){
                art[k].Dispose();art.Remove(k);
            }
            UpdateButtons();
            if(hint!="")Say(hint);
            else if(!canLight)Say("Iluminación no está instalada. Puedes guardar escenas y aplicar la paleta de la interfaz.");
            else if(chosen.mode==1)Say("Pantalla sincroniza la luz con la imagen de tu monitor al aplicar. La vista previa usa colores de ejemplo.");
            else if(chosen.mode==2)Say("En juegos se usa la pantalla. En el escritorio se usa "+(chosen.effect==0?"color fijo":effectNames[chosen.effect].ToLowerInvariant())+".");
            else if(chosen.effect==5)Say("El efecto sigue el volumen de la salida de audio. La vista previa usa un pulso simulado.");
            else Say("Selecciona una escena y elige qué aplicar. Se conservan las zonas personalizadas y los perfiles de juego.");
            Invalidate(true);
        }
        internal void SelectScope(int value){
            if(value<0||value>2||!scope[value].Enabled)return;
            confirmUntil=0;target=value;
            if(value==1)Say("La paleta se comparte con el móvil, Game Bar y Playnite. La luz del equipo queda igual.");
            else if(chosen.mode==1||chosen.mode==2)Say("Se sincronizará la pantalla "+(chosen.mode==1?"mientras la luz esté activa.":"al jugar.")+" Se respetan las zonas personalizadas.");
            else Say(value==2?"Solo cambia la iluminación base. Se conserva la interfaz.":"Se aplican la paleta de Luma y la iluminación base.");
            Invalidate(true);
        }
        Design152 Named(){
            if(!Design152.GoodName(title.Text)){
                Say("Usa de 1 a 24 letras o números. También se admiten espacios interiores y guiones.",true);
                title.Focus();return null;
            }
            return chosen.Named(title.Text);
        }
        internal void Store(){
            var p=Named();
            if(p==null||shelf==null)return;
            try{
                var stored=shelf.Add(p);
                Go(1,shelf.scenes.IndexOf(stored)/6);
                Choose(stored,"Escena guardada en este equipo. Usa Exportar para compartirla.");
            }catch(InvalidOperationException){Say("La galería admite 36 escenas personales. Exporta y quita una para guardar otra.",true);}
             catch(Exception){Say("No se pudo guardar en la carpeta local. Puedes usar Exportar.",true);}
        }
        void Remove(){
            if(shelf==null||!shelf.Contains(chosen))return;
            if(confirmUntil<=clock.ElapsedMilliseconds){
                confirmUntil=clock.ElapsedMilliseconds+4500;
                Say("Pulsa Confirmar para quitar esta copia local. El archivo original se conserva.",true);
                return;
            }
            try{
                shelf.Remove(chosen);Go(shelf.scenes.Count>0?1:0,page);
                Say("Copia local eliminada.");
            }catch(Exception){Say("El archivo cambió o ya no está disponible. Vuelve a abrir la galería.",true);}
            confirmUntil=0;
        }
        void Import(){
            if(mock)return;
            dialog=true;
            try{
                using(var picker=new OpenFileDialog{Title="Vista previa de una escena",Filter=filter,CheckFileExists=true,Multiselect=false,RestoreDirectory=true,DereferenceLinks=false}){
                    if(picker.ShowDialog(this)==DialogResult.OK){
                        var p=Design152.Read(picker.FileName);
                        Choose(p,p.mode==0&&p.effect!=5?"Escena importada en vista previa. Pulsa Guardar copia para conservarla o Aplicar para usarla.":"");
                        scope[target].Focus();
                    }
                }
            }catch(Exception){Say("No se pudo leer la escena. Usa un archivo local .lumascene válido de hasta 512 bytes.",true);}
            finally{inputs=new RoomInput152();dialog=false;}
        }
        void Export(){
            if(mock)return;
            var p=Named();if(p==null)return;
            dialog=true;
            try{
                using(var picker=new SaveFileDialog{FileName="Luma - "+p.name+Design152.Extension,Filter=filter,DefaultExt="lumascene",RestoreDirectory=true,
                    Title="Exportar una copia nueva",AddExtension=true,OverwritePrompt=false,DereferenceLinks=false}){
                    if(picker.ShowDialog(this)==DialogResult.OK){
                        p.Export(picker.FileName);
                        Say("Escena exportada. Solo incluye el nombre, la paleta y la luz principal.");
                    }
                }
            }catch(Exception){Say("Elige un nombre nuevo y una carpeta local con permiso de escritura. Se respetan los archivos existentes.",true);}
            finally{inputs=new RoomInput152();dialog=false;}
        }
        bool Change(Revision152 change,Design152 destination,Design152 restore){
            try{change.Apply(destination,setUI,setRGB);return true;}
            catch(Exception){
                bool recovered=true;
                try{if(change.ui)setUI(restore.look);}catch(Exception){recovered=false;}
                try{if(change.lights)setRGB(restore);}catch(Exception){recovered=false;}
                Say(recovered?"No se pudo guardar. Se recuperaron los ajustes anteriores.":"Error de guardado. Revisa Apariencia e Iluminación.",true);
                return false;
            }
        }
        internal void Apply(){
            confirmUntil=0;
            var change=new Revision152(current(),chosen,target!=2,target!=1&&canLight);
            if(!change.lights&&!change.ui){Say("Estos ajustes ya están activos.");return;}
            if(!Change(change,chosen,change.before))return;
            revision=change;title.BackColor=C(Surface);UpdateButtons();
            if(change.lights&&!owner.enabled)Say("Guardado. Las luces siguen apagadas. Enciéndelas desde Iluminación.");
            else if(change.lights&&(owner.night145||owner.smart!="off"||owner.active!=null))
                Say("Guardado. El modo noche o la automatización activa tiene prioridad sobre esta luz.");
            else Say("Cambios aplicados. Puedes deshacerlos mientras esta pantalla siga abierta.");
            Invalidate(true);
        }
        internal void Undo(){
            if(revision==null)return;
            if(!revision.CanUndo(current())){revision=null;UpdateButtons();Say("Los ajustes cambiaron desde otra pantalla. Se conservan esos cambios.",true);return;}
            if(!Change(revision,revision.before,revision.after))return;
            revision=null;title.BackColor=C(Surface);UpdateButtons();Say("Ajustes anteriores restaurados.");Invalidate(true);
        }
        void TickGallery(){
            if(!Visible||dialog)return;
            if(confirmUntil!=0&&clock.ElapsedMilliseconds>=confirmUntil){confirmUntil=0;remove.Invalidate();Say("Se conserva la escena.");}
            bool front=TopLevelControl!=null&&GetForegroundWindow()==TopLevelControl.Handle;
            if(front&&!quiet129&&!SystemInformation.HighContrast&&SystemInformation.IsMenuAnimationEnabled&&(chosen.effect!=0||chosen.mode==1))
                Invalidate(strip);
            if(!owner.edition110.Has("controllers"))return;
            if(!front){inputs=null;return;}
            if(inputs==null)inputs=new RoomInput152();
            var cmd=inputs.Step(owner.GetPads62().pads,owner.padFeed62==null);
            if(cmd==null)return;
            HandleButton(cmd.button);
        }
        internal void HandleButton(int key){
            switch(key){
                case 1:
                    var b=ActiveControl as Button;
                    if(b!=null&&b.Enabled)b.PerformClick();
                    if(!IsDisposed&&(Array.IndexOf(cards,b)>=0||title.Focused))scope[target].Focus();
                    break;
                case 2:Close();break;
                case 16:case 32:case 64:case 128:Navigate(key);break;
                case 256:if(previous.Enabled){Go(tab,page-1);cards[0].Focus();}break;
                case 512:if(next.Enabled){Go(tab,page+1);cards[0].Focus();}break;
            }
        }
        internal void Navigate(int key){
            var basis=ActiveControl as Button;
            if(basis==null){scope[target].Focus();return;}
            bool h=key==64||key==128;
            int d=key==64||key==16?-1:1;
            var winner=Controls.OfType<Button>().Where(b=>b!=basis&&b.CanFocus&&b.Visible&&b.Enabled).Select(b=>{
                int x=b.Left+b.Width/2-basis.Left-basis.Width/2,y=b.Top+b.Height/2-basis.Top-basis.Height/2;
                int distance=(h?x:y)*d,offset=Math.Abs(h?y:x),gap=distance-(h?basis.Width+b.Width:basis.Height+b.Height)/2;
                return new{button=b,valid=gap>=-1,score=distance+offset*2};
            }).Where(x=>x.valid).OrderBy(x=>x.score).FirstOrDefault();
            if(winner!=null)winner.button.Focus();
        }

        // Render the artwork once per visible design. Only the 12 light
        // samples beneath the preview repaint during animation.
        Bitmap Artwork(Design152 p){
            Bitmap image;if(art.TryGetValue(p,out image))return image;
            image=new Bitmap(420,216);
            int sky=Rgb62(p.palette.background),a=Rgb62(p.palette.accent),b=Rgb62(p.palette.secondary);
            int seed=(p.rgb&0xffff)^p.effect,variant=seed%3;
            var rand=new Random(seed);
            using(var g=Graphics.FromImage(image)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var wash=new LinearGradientBrush(new Rectangle(0,0,420,216),C(Mix62(sky,a,17)),C(Mix62(sky,b,70)),78f))
                    g.FillRectangle(wash,0,0,420,216);
                int cx=115+rand.Next(195),cy=90+rand.Next(15),r=26+rand.Next(20);
                using(var path=new GraphicsPath()){
                    path.AddEllipse(cx-185,cy-149,370,298);
                    using(var glow=new PathGradientBrush(path){CenterColor=A(220,C(a)),SurroundColors=new[]{A(0,C(a))}})g.FillPath(glow,path);
                }
                for(int j=0;j<88;j++)Dot62(g,rand.Next(420),rand.Next(139),j%9==0?1.5f:.75f,A(rand.Next(75,215),White));
                for(int j=0;j<3;j++)using(var line=new Pen(A(105-j*24,White),1.4f))g.DrawEllipse(line,cx-r-10-j*14,cy-r-10-j*14,(r+10+j*14)*2,(r+10+j*14)*2);
                using(var orb=new LinearGradientBrush(new Rectangle(cx-r,cy-r,2*r,2*r),White,C(Mix62(a,b,68)),67f))g.FillEllipse(orb,cx-r,cy-r,2*r,2*r);
                if(variant==1)Dot62(g,cx+7,cy-4,r-5,C(Mix62(sky,a,12)));
                if(variant==2){
                    var state=g.Save();g.TranslateTransform(cx,cy);g.RotateTransform(-14);
                    using(var ring=new Pen(A(164,White),4))g.DrawArc(ring,-r*2,-r/3,4*r,r*2/3,-18,218);
                    g.Restore(state);
                }
                for(int j=0;j<4;j++){
                    var ridge=new List<PointF>{new PointF(-1,217)};
                    for(int x=-1;x<=430;x+=8){
                        double wave=16*Math.Sin(x*.018+j*2)+8*Math.Cos(x*.044+j)+4*Math.Sin(x*.07);
                        ridge.Add(new PointF(x,(float)(134+17*j+wave+rand.Next(variant==2?2:9))));
                    }
                    ridge.Add(new PointF(425,217));
                    using(var fill=new SolidBrush(C(Mix62(sky,j%2==0?b:a,33-10*j))))g.FillPolygon(fill,ridge.ToArray());
                    using(var edge=new Pen(A(87,C(b)),1.35f))g.DrawLines(edge,ridge.ToArray());
                }
            }
            art[p]=image;return image;
        }
        void Landscape(Graphics g,Design152 p,int x,int y,int w,int h){
            var saved=g.Save();
            using(var path=Round(x,y,w,h,10))g.SetClip(path,CombineMode.Intersect);
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            var bitmap=Artwork(p);
            // Cover each aspect ratio with an undistorted crop around the horizon.
            int sw=Math.Min(bitmap.Width,bitmap.Height*w/h),sh=Math.Min(bitmap.Height,bitmap.Width*h/w);
            g.DrawImage(bitmap,new Rectangle(x,y,w,h),new Rectangle((bitmap.Width-sw)/2,(bitmap.Height-sh)/2,sw,sh),GraphicsUnit.Pixel);
            g.Restore(saved);
        }
        void DrawCard(Graphics g,int slot,bool hot){
            var p=At(slot);if(p==null)return;
            bool active=p==chosen;
            int a=Rgb62(p.palette.accent),b=Rgb62(p.palette.secondary);
            Box62(g,0,0,175,168,15,active?Mix62(Background62,a,19):hot?Edge:Surface,hot?0xf8fbff:active?b:Edge);
            Landscape(g,p,7,7,161,89);
            if(active){
                Dot62(g,147,26,12,C(b));
                using(var line=new Pen(C(0x101320),2.6f))g.DrawLines(line,new[]{new PointF(141,26),new PointF(146,31),new PointF(153,21)});
            }
            Label62(g,p.name,10,100,157,28,15,White);
            Label62(g,p.Description,10,130,115,25,12,Muted);
            Dot62(g,138,143,8,C(a));Dot62(g,156,143,8,C(b));
        }
        void DrawSamples(Graphics g){
            var p=chosen;
            double t=quiet129||SystemInformation.HighContrast||!SystemInformation.IsMenuAnimationEnabled?1:clock.Elapsed.TotalSeconds*p.speed/100;
            for(int i=0;i<12;i++){
                var color=p.mode==1?C(Mix62(Rgb62(p.palette.accent),Rgb62(p.palette.secondary),(int)(49+48*Math.Sin(t+i*.39)))):
                    Motion(p.effect,C(p.rgb),t,i/12d,.47+.27*Math.Sin(t*3+i*.22));
                color=Luz.Scale(color,p.brightness);
                using(var path=Round(579+i*24,191,20,8,4))
                using(var fill=new SolidBrush(color))g.FillPath(fill,path);
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            if(strip.Contains(e.ClipRectangle)){
                using(var fill=new SolidBrush(C(Surface)))g.FillRectangle(fill,strip);
                DrawSamples(g);return;
            }
            Label62(g,"Galería de escenas",114,0,319,36,24,White);
            Label62(g,"Paletas de Luma e iluminación RGB",115,33,310,23,14,Muted);
            Label62(g,(page+1)+" / "+Pages,430,72,64,40,14,Muted,true);
            Box62(g,560,72,319,397,19,Surface,Edge);
            Landscape(g,chosen,577,87,286,96);
            DrawSamples(g);
            Box62(g,578,211,286,39,9,Surface,title.Focused?Accent62:Edge);
            Label62(g,chosen.Description+"   ·   "+chosen.brightness+" %"+(chosen.mode!=1&&chosen.effect>=1&&chosen.effect<=4?"   ·   ×"+(chosen.speed/100d).ToString("0.##"):""),580,251,284,27,15,White);
            Dot62(g,588,294,8,C(chosen.rgb));
            Label62(g,"#"+chosen.rgb.ToString("X6"),601,280,80,27,13,Muted);
            Dot62(g,690,294,8,C(Rgb62(chosen.palette.accent)));Dot62(g,709,294,8,C(Rgb62(chosen.palette.secondary)));
            Label62(g,chosen.palette.name,722,280,143,27,14,Muted);
            Box62(g,3,483,876,55,12,Surface,warning?0xea9e6f:Edge);
            Label62(g,feedback,15,485,849,26,14,warning?C(0xffc490):Sea);
            Label62(g,"LB / RB   Página       A   Elegir       B   Volver       ·       Edita el nombre en la vista previa antes de guardar o exportar.",15,509,848,23,13,Muted);
        }
    }
}
