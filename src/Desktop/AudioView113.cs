using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Luz {
    // Audio and automation share the same palette, text metrics and interactive surfaces.
    static class MixView117 {
        internal static Color Bg {get{return Studio117.Base;}}
        internal static Color Ink {get{return Studio117.Paper;}}
        internal static Color Muted {get{return Studio117.Dim;}}
        internal static Color Chip {get{return C(KeyColor62(0x1c1e29));}}
        internal static Color Accent {get{return Studio117.Violet;}}
        internal static Color Sea {get{return Studio117.Sea;}}
        internal static Color Selected {get{return C(KeyColor62(0x433969));}}
        internal static Color Active {get{return C(Mix62(Background62,Second62,23));}}
        internal static Color Main {get{return C(KeyColor62(0x7454ea));}}
        static Color Blend(Color a,Color b,int amount){return Studio117.Tint(a,b,amount);}

        sealed class Surface:Panel {
            internal Color tint;
            internal Surface(){DoubleBuffered=true;BackColor=Bg;}
            internal void Coat(Graphics g){
                var bounds=ClientRectangle;
                if(bounds.Width<10||bounds.Height<10)return;
                Studio117.Plate(g,bounds,Blend(Chip,tint,4),Blend(Chip,tint,10),A(68,tint),Math.Min(16,bounds.Height/3));
            }
            protected override void OnPaintBackground(PaintEventArgs e){base.OnPaintBackground(e);Coat(e.Graphics);}
        }
        internal static Panel Tile(Control owner,int x,int y,int w,int h,Color tint){
            var tile=new Surface{Bounds=new Rectangle(x,y,w,h),tint=tint};
            owner.Controls.Add(tile);return tile;
        }
        internal static void Badge(Control owner,int glyph,int x,int y,Color ink,int size=32){
            // A child is disposed by Clear() on lookup refresh, unlike a handler on the reused parent.
            var badge=new Panel{Bounds=new Rectangle(x,y,size+1,size+1),BackColor=Color.Transparent};
            badge.Paint+=(s,e)=>Studio117.Badge(e.Graphics,glyph,0,0,size,ink,Math.Min(20,size/2+1));
            owner.Controls.Add(badge);
        }
        internal static void Rail(Panel side,int emblem,int divider){
            side.Paint+=(s,e)=>{
                var g=e.Graphics;
                Emblem55(g,emblem,5,9,41);
                using(var pen=new Pen(C(KeyColor62(0x2e3041)))){
                    g.DrawLine(pen,side.Width-1,6,side.Width-1,side.Height-8);
                    g.DrawLine(pen,9,divider,side.Width-16,divider);
                }
            };
        }
        const TextFormatFlags Fit=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine;
        static int WidthOf(string text,Font font){return TextRenderer.MeasureText(text,font,Size.Empty,Fit).Width;}
        static string TwoLines(string text,Font font,int width){
            if(text.Length<2||WidthOf(text,font)>width*2)return null;
            int middle=text.Length/2,cut=0;
            for(int i=1;i<text.Length;i++){
                if(!Char.IsWhiteSpace(text[i])&&text[i]!='-'&&text[i]!='/')continue;
                if(Math.Abs(i-middle)<Math.Abs(cut-middle)&&WidthOf(text.Substring(0,i),font)<=width&&WidthOf(text.Substring(i).Trim(),font)<=width)cut=i;
            }
            if(cut==0){
                var points=System.Globalization.StringInfo.ParseCombiningCharacters(text);
                cut=points[points.Length/2];
                if(cut==0||WidthOf(text.Substring(0,cut),font)>width||WidthOf(text.Substring(cut),font)>width)return null;
            }
            return text.Substring(0,cut).TrimEnd()+"\n"+text.Substring(cut).TrimStart();
        }
        internal static Label Caption(Control owner,string title,int x,int y,int w,int h,int size,bool strong,Color color,string full=null){
            var label=new Label{Text=title,Bounds=new Rectangle(x,y,w,h),AutoEllipsis=true,UseMnemonic=false,
                TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.Transparent,ForeColor=color};
            Font installed=null;
            Action fit=()=>{
                int px=size;
                string family=strong?"Segoe UI Semibold":"Segoe UI";
                if(h<=45&&label.Text.Length>0){
                    using(var normal=new Font(family,size,GraphicsUnit.Pixel)){
                        int width=WidthOf(label.Text,normal);
                        if(width>label.Width-8)px=Math.Max(Math.Min(size,12),size*(label.Width-8)/Math.Max(1,width));
                    }
                }
                if(installed!=null&&installed.Size==px)return;
                var old=installed;
                installed=new Font(family,px,GraphicsUnit.Pixel);label.Font=installed;
                if(old!=null)old.Dispose();
            };
            label.TextChanged+=delegate{fit();};label.SizeChanged+=delegate{fit();};
            label.Disposed+=delegate{if(installed!=null)installed.Dispose();};
            fit();owner.Controls.Add(label);Info57(label,()=>full??label.Text);return label;
        }
        internal static Button Key(Control owner,string name,int x,int y,int w,int h,Action press,int glyph=0){
            var b=Btn51(owner,name,x,y,w,h,press);
            b.UseMnemonic=false;b.BackColor=Chip;
            Style(b,glyph,false);
            return b;
        }
        internal static void Picker(Control owner,ComboBox combo){
            Picker52(owner,combo);
            var key=owner.Controls.OfType<Button>().Last();
            key.BackColor=Bg;key.Enabled=combo.Enabled;key.AccessibleName=combo.AccessibleName;
            Style(key,0,true);
        }
        static void Style(Button b,int glyph,bool picker){
            // Paint over the native button while retaining keyboard, focus and automation semantics.
            var old=b.Region;b.Region=null;if(old!=null)old.Dispose();
            bool over=false,down=false;
            b.MouseEnter+=delegate{over=true;b.Invalidate();};
            b.MouseLeave+=delegate{over=false;down=false;b.Invalidate();};
            b.MouseDown+=delegate{down=true;b.Invalidate();};
            b.MouseUp+=delegate{down=false;b.Invalidate();};
            b.Paint+=(s,e)=>{
                var g=e.Graphics;var parent=b.Parent;
                g.Clear(parent==null?Bg:parent.BackColor);
                var surface=parent as Surface;
                if(surface!=null){
                    var state=g.Save();g.TranslateTransform(-b.Left,-b.Top);surface.Coat(g);g.Restore(state);
                }
                g.SmoothingMode=SmoothingMode.AntiAlias;
                bool hot=b.Enabled&&(b.Focused||over);
                bool primary=b.BackColor==Main,selected=b.BackColor==Selected,active=b.BackColor==Active;
                Color fill=b.Enabled?b.BackColor:Chip;
                Color tone=active?Sea:Accent;
                Color rim=hot?tone:!b.Enabled?C(KeyColor62(0x2e3041)):primary||selected||active?A(145,tone):C(KeyColor62(0x393d57));
                if(hot)fill=Blend(fill,tone,down?25:12);
                Studio117.Plate(g,b.ClientRectangle,Blend(fill,Ink,primary&&b.Enabled?10:1),Blend(fill,Bg,primary?10:3),rim,Math.Min(10,b.Height/3));
                Color ink=!b.Enabled?C(0xa3a9bf):primary||selected||active||hot?Ink:C(0xd8d9eb);
                bool left=picker||b.TextAlign==ContentAlignment.MiddleLeft;
                int l=picker?10:glyph!=0?33:left?b.Padding.Left:5;
                int r=picker?27:left?b.Padding.Right:5;
                if(glyph!=0)Studio117.Glyph(g,glyph,new Rectangle(8,0,22,b.Height),16,primary?Ink:tone);
                if(picker)Studio117.Glyph(g,0xe70d,new Rectangle(b.Width-25,0,20,b.Height),12,b.Enabled?Accent:Muted);
                var text=new Rectangle(l,0,b.Width-l-r,b.Height);
                int max=b.Height<30?12:14;
                var flags=Fit|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(left?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter);
                for(int px=max;px>=11;px--){
                    using(var font=new Font("Segoe UI Semibold",px,GraphicsUnit.Pixel)){
                        if(WidthOf(b.Text,font)>text.Width){
                            if(px>12)continue;
                            if(font.Height*2<=text.Height){
                                string pair=TwoLines(b.Text,font,text.Width);
                                if(pair!=null){
                                    text.Y=(text.Height-font.Height*2)/2;text.Height=font.Height*2;
                                    TextRenderer.DrawText(g,pair,font,text,ink,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
                                    break;
                                }
                            }
                            if(px>11)continue;
                        }
                        TextRenderer.DrawText(g,b.Text,font,text,ink,flags);break;
                    }
                }
            };
        }
    }

    // Opening an existing editor from the menu should resume it, not create another draft.
    bool ResumeEditor115<T>() where T:Form {
        if(standalone57)return false;
        var page=layers57.LastOrDefault(p=>p.View is T);
        if(page==null)return false;
        while(Front57!=null&&Front57!=page)if(!Back57())return true;
        if(Front57==page&&page.View.CanFocus)page.View.Focus();
        return true;
    }

    // Keep the decision inside the editor. Back cancels the pending operation.
    const string alert115="discard-draft-115";
    static bool DismissDraft115(Form owner){
        var p=owner.Controls[alert115];
        if(p==null)return false;
        var cancel=p.Tag as Action;
        if(cancel!=null)cancel();
        return true;
    }
    static void ConfirmDraft115(Form owner,string subject,Action discard){
        if(owner.IsDisposed||owner.Controls.ContainsKey(alert115))return;
        // Picker52 changes the selection before closing its nested page.
        if(!owner.Visible&&owner.IsHandleCreated){
            owner.BeginInvoke(new Action(()=>{if(!owner.IsDisposed&&owner.Visible)ConfirmDraft115(owner,subject,discard);}));return;
        }
        var previous=owner.ActiveControl;
        var visible=owner.Controls.Cast<Control>().Where(c=>c.Visible).ToArray();
        // Freeze just this form, not the desktop. A dimmed copy preserves context and
        // avoids the illegible Windows disabled-label style on a dark background.
        var panel=new Panel{Name=alert115,Bounds=owner.ClientRectangle,BackColor=C(0x101420)};
        try{
            var image=new Bitmap(owner.ClientSize.Width,owner.ClientSize.Height);
            panel.Disposed+=delegate{image.Dispose();};
            owner.DrawToBitmap(image,owner.ClientRectangle);
            using(var g=Graphics.FromImage(image))
            using(var dark=new SolidBrush(A(170,C(0x0d0f1e))))g.FillRectangle(dark,owner.ClientRectangle);
            panel.BackgroundImage=image;
        }catch(ArgumentException){}catch(InvalidOperationException){}
        var card=MixView117.Tile(panel,154,166,576,208,MixView117.Accent);
        MixView117.Caption(card,"LUMA    /    CAMBIOS SIN GUARDAR",27,17,510,28,12,true,C(0xffdaaf));
        MixView117.Caption(card,"¿Descartar los cambios de "+subject+"?",25,50,529,42,21,true,Studio117.Paper);
        MixView117.Caption(card,"La última versión guardada se conservará.",27,91,521,34,15,false,Studio117.Dim);
        Action end=()=>{
            if(panel.IsDisposed)return;
            owner.SuspendLayout();panel.Dispose();
            foreach(var c in visible)if(!c.IsDisposed)c.Show();
            owner.ResumeLayout();
            if(previous!=null&&previous.CanFocus)previous.Focus();
        };
        panel.Tag=end;
        var stay=MixView117.Key(card,"Seguir editando",26,145,227,42,end);stay.BackColor=MixView117.Main;
        MixView117.Key(card,"Descartar cambios",322,145,227,42,()=>{end();discard();});
        owner.SuspendLayout();
        foreach(var c in visible)c.Hide();
        owner.Controls.Add(panel);panel.BringToFront();owner.ResumeLayout();stay.Focus();
    }
    async void OpenAudio113(){
        Reveal();
        if(ResumeEditor115<AudioPage113>())return;
        BeginAudio113();
        var editor=Front57==null?null:Front57.View as SmartPage115;
        if(editor!=null&&DismissDraft115(editor))return;
        using(var form=new AudioPage113(audioHub113,editor==null?null:editor.AudioId115)){
            form.Icon=Icon;
            audioHub113.Visible=true;
            try{if(standalone57)form.ShowDialog(this);else await Page57(form,113);}
            finally{
                audioHub113.Visible=false;
                if(!stop&&editor!=null&&!editor.IsDisposed)editor.ResumeAudio115(form.Linked115);
            }
        }
    }

    internal sealed partial class AudioPage113:Form {
        static Color Back {get{return MixView117.Bg;}}
        static Color Side {get{return MixView117.Bg;}}
        static Color Card {get{return MixView117.Chip;}}
        static Color Dim {get{return MixView117.Muted;}}
        static Color Sea {get{return MixView117.Sea;}}
        static Color Lilac {get{return MixView117.Accent;}}
        static Color SelectTone {get{return MixView117.Selected;}}
        readonly AudioProfiles113 hub;
        readonly Panel shelf=new Panel(),rows=new Panel(),hero;
        readonly Label hint,status,headline,summary;
        readonly Button outputs,programs,save,remove,create,all,link;
        readonly Label linkHint;
        string startId115;
        internal string Linked115 {get;private set;}
        readonly TextBox name;
        readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer{Interval=450};
        AudioProfiles113.View snapshot=new AudioProfiles113.View();
        AudioProfiles113.Scene draft;
        bool showApps,editing,loading,dirty,submitted;
        string signature="",removeId="",switching="";
        static Panel Region113(Control host,int x,int y,int w,int h,Color paint,bool scroll=false){
            if(h>=30&&h<540){
                Color hue=paint==Card?MixView117.Accent:paint==Side?C(hues55[2]):MixView117.Sea;
                return MixView117.Tile(host,x,y,w,h,hue);
            }
            var p=new Panel{BackColor=paint,Bounds=new Rectangle(x,y,w,h),AutoScroll=scroll};
            host.Controls.Add(p);return p;
        }
        static Label Caption(Control p,string title,int x,int y,int w,int h,int size,bool bold,Color ink,string full=null){
            return MixView117.Caption(p,title,x,y,w,h,size,bold,ink,full);
        }
        static void Icon113(Control owner,int code,int x,int y,Color color){MixView117.Badge(owner,code,x,y+1,color);}
        static Button Key(Control parent,string text,int x,int y,int w,int h,Action press,int glyph=0){
            return MixView117.Key(parent,text,x,y,w,h,press,glyph);
        }
        static void Clear(Control panel){while(panel.Controls.Count!=0)panel.Controls[0].Dispose();}
        internal AudioPage113(AudioProfiles113 controller):this(controller,null){}
        internal AudioPage113(AudioProfiles113 controller,string linked){
            startId115=linked;
            hub=controller;
            Text="Luma · Audio";ClientSize=new Size(884,540);AutoScaleMode=AutoScaleMode.None;
            BackColor=Back;ForeColor=Color.White;DoubleBuffered=true;Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);
            var left=Region113(this,0,0,218,540,Side);
            MixView117.Rail(left,0,linked!=null?444:477);
            Caption(left,"Audio",54,8,145,42,23,true,MixView117.Ink);
            Caption(left,"Perfiles",9,60,94,32,15,true,Dim);
            create=Key(left,"Nuevo",109,60,96,32,NewProfile,0xe710);
            shelf.Bounds=new Rectangle(6,105,206,362);shelf.AutoScroll=true;left.Controls.Add(shelf);
            if(linked!=null){
                shelf.Height=333;
                link=Key(left,"Vincular y volver",8,477,196,40,LinkProfile115,0xe71b);
                link.BackColor=MixView117.Active;link.Enabled=false;
                link.AccessibleDescription="Vincular la mezcla guardada al borrador sin cambiar el sonido de Windows";
                linkHint=Caption(left,"",13,449,198,25,12,true,Lilac);
                Info57(link,()=>link.AccessibleDescription);
            }else{
                Caption(left,"También en Game Bar",20,487,184,25,13,true,Lilac);
                Caption(left,"Abre Luma y elige Audio.",20,510,187,20,12,false,Dim);
            }
            hero=MixView117.Tile(this,234,4,646,104,Lilac);
            hero.Paint+=(sender,args)=>{
                var g=args.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                Ribbon56(g,414,52,139,43,Lilac,Sea,1.12);
                using(var p=new Pen(A(49,Sea),1)){
                    for(int j=0;j<3;j++)g.DrawEllipse(p,559-j*8,27-j*8,50+j*16,50+j*16);
                }
                using(var core=new SolidBrush(A(30,Sea)))g.FillEllipse(core,559,27,50,50);
                using(var font=new Font("Segoe MDL2 Assets",24,GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g,((char)(draft!=null&&draft.targets.Length>0?0xe9d9:0xe7f5)).ToString(),font,new Rectangle(558,27,52,50),Sea,TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine);
            };
            Caption(hero,linked==null?"SONIDO   /   PERFIL":"PERFILES INTELIGENTES    /    AUDIO",18,9,365,21,11,true,Sea);
            headline=Caption(hero,"Buscando salidas…",17,28,395,38,23,true,Color.White);
            name=new TextBox{Bounds=new Rectangle(18,33,381,30),BorderStyle=BorderStyle.None,BackColor=C(Mix62(Background62,Accent62,14)),ForeColor=Color.White,
                Font=new Font("Segoe UI Semibold",21,GraphicsUnit.Pixel),Visible=false,MaxLength=24,AccessibleName="Nombre del perfil"};
            var editFont=name.Font;
            var compactFont=new Font("Segoe UI Semibold",15,GraphicsUnit.Pixel);
            name.Disposed+=delegate{editFont.Dispose();compactFont.Dispose();};
            name.TextChanged+=delegate{
                name.Font=TextRenderer.MeasureText(name.Text,editFont).Width>name.Width-7?compactFont:editFont;
                name.Top=33+(editFont.Height-name.Font.Height)/2;
                if(!loading&&draft!=null){draft.name=name.Text;dirty=true;RefreshLink115();}
            };
            hero.Controls.Add(name);
            hero.Paint+=(sender,args)=>{if(editing)using(var p=new Pen(A(name.Focused?220:100,Lilac)))args.Graphics.DrawLine(p,18,63,399,63);};
            summary=Caption(hero,"",18,67,400,25,14,false,C(0xdddff5));
            outputs=Key(this,"Salidas",234,120,101,35,()=>Tab115(0));
            programs=Key(this,"Por programa",342,120,130,35,()=>Tab115(1));
            equalizer=Key(this,"Ecualizador",479,120,127,35,()=>Tab115(2));
            timing=Key(this,"Sincronía",613,120,108,35,()=>Tab115(3));
            all=Key(this,"Todas las físicas",729,120,151,35,AllOutputs);
            action115=Key(this,"Ayuda",729,120,151,35,Action115);action115.Visible=false;
            hint=Caption(this,"",235,160,641,30,13,false,Dim);
            rows.Bounds=new Rectangle(234,197,648,268);rows.AutoScroll=true;Controls.Add(rows);
            status=Caption(this,"",235,469,645,26,13,true,Sea);
            remove=Key(this,"Eliminar",234,498,102,38,Remove);
            Key(this,"Descartar",346,498,138,38,()=>Choose(snapshot.active,true),0xe7a7);
            save=Key(this,"Usar perfil",656,498,224,38,Submit,0xe768);save.BackColor=MixView117.Main;
            var refresh=Key(this,"Actualizar",497,498,148,38,()=>hub.Refresh(),0xe72c);
            refresh.AccessibleDescription="Volver a detectar programas y dispositivos";
            tick.Tick+=delegate{if(Visible&&Enabled&&!Controls.ContainsKey(alert115))Sync();};
            Shown+=delegate{Sync();tick.Start();};
            FormClosed+=delegate{tick.Stop();tick.Dispose();};
            if(hub!=null)Sync();
        }
        void LinkProfile115(){
            if(!CanLink115())return;
            Linked115=draft.id;
            Close();
        }
        void RefreshLink115(){
            if(link==null)return;
            link.Enabled=CanLink115();
            linkHint.Text=dirty?"Guarda antes de vincular":"Para tu perfil inteligente";
        }
        bool CanLink115(){
            return draft!=null&&!dirty&&!submitted&&!hub.Busy&&snapshot.profiles.Any(p=>p.id==draft.id);
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(e.CloseReason==CloseReason.UserClosing&&!TopLevel){
                if(DismissDraft115(this))e.Cancel=true;
                else if(submitted&&hub.Busy){status.Text="Aplicando cambios…";e.Cancel=true;}
                else{
                    if(submitted)Sync();
                    if(dirty){
                        e.Cancel=true;
                        ConfirmDraft115(this,"audio",()=>{dirty=false;Close();});
                    }
                }
            }
            base.OnFormClosing(e);
        }
        void Sync(){
            if(hub==null||IsDisposed)return;
            var state=hub.Snapshot;
            bool changed=state.active!=snapshot.active;
            snapshot=state;
            if(hub.Busy){if(link!=null)link.Enabled=false;status.Text="Aplicando cambios…";save.Enabled=false;return;}
            if(submitted){
                submitted=false;
                if(state.active==switching&&(!state.warning||state.profiles.Any(p=>p.id==switching&&p.name==draft.name&&p.main==draft.main&&p.targets.SequenceEqual(draft.targets)&&p.dsp.Signature(p.targets)==draft.dsp.Signature(draft.targets)&&p.rules.Select(r=>r.key+r.target).SequenceEqual(draft.rules.Select(r=>r.key+r.target))))){dirty=false;draft=null;}
                switching="";
            }
            if(snapshot.profiles.Length==0){status.Text=state.message;return;}
            if(draft==null||changed&&!dirty||!dirty&&!snapshot.profiles.Any(p=>p.id==draft.id)){
                var initial=state.profiles.FirstOrDefault(p=>p.id==startId115);
                startId115=null;Choose(initial==null?state.active:initial.id,true);return;
            }
            string next=state.active+String.Join("|",state.outputs.Select(d=>d.Id+d.Name+d.Default))+
                String.Join("|",state.profiles.Select(p=>p.id+p.name))+
                (showApps?String.Join("|",state.apps.Select(a=>a.key+a.endpoint+a.supported+a.active)):view115==3?String.Join("|",state.links.Select(l=>l.id+"/"+l.driver+"/"+l.delay+"/"+l.limited)):"");
            if(next!=signature){
                signature=next;
                if(!dirty&&!editing){var saved=state.profiles.FirstOrDefault(p=>p.id==draft.id);if(saved!=null)draft=saved.Copy();}
                Rebuild();
            }
            save.Enabled=!editing||!String.IsNullOrWhiteSpace(name.Text);
            string live=state.message;
            if(String.IsNullOrEmpty(live))live="Activo · "+(state.profiles.FirstOrDefault(p=>p.id==state.active)??state.profiles[0]).name;
            status.Text=removeId!=""?"Pulsa Confirmar para eliminar el perfil.":dirty&&!state.warning?"Cambios sin aplicar. Guarda para escucharlos.":live;
            status.ForeColor=state.warning?C(0xffc28e):Sea;
            RefreshLink115();
            if(view115==2&&previewError115!=""){
                status.Text=previewError115;status.ForeColor=C(0xffc28e);
            }
        }
        void Choose(string id,bool discard=false){
            if(submitted)return;
            if(dirty&&!discard){ConfirmDraft115(this,"audio",()=>Choose(id,true));return;}
            var selected=snapshot.profiles.FirstOrDefault(p=>p.id==id)??snapshot.profiles.FirstOrDefault();
            if(selected==null)return;
            draft=selected.Copy();editing=AudioProfiles113.Custom(draft.id);
            loading=true;name.Text=draft.name;loading=false;dirty=false;removeId="";
            rows.AutoScrollPosition=Point.Empty;Rebuild();
        }
        void Edit(bool fresh=false){
            if(draft==null)return;
            if(!editing||fresh){
                draft=draft.Copy();draft.id=Guid.NewGuid().ToString("N");
                if(draft.main=="")draft.main=AudioProfiles113.Default(snapshot.outputs);
                int i=1;string suggested;
                do{suggested="Mi perfil "+i++;}while(snapshot.profiles.Any(p=>p.name==suggested));
                draft.name=suggested;editing=true;loading=true;name.Text=suggested;loading=false;
            }
            removeId="";dirty=true;RefreshLink115();
        }
        void NewProfile(){
            if(draft==null||submitted)return;
            if(dirty){ConfirmDraft115(this,"audio",()=>{Choose(snapshot.active,true);if(!dirty)NewProfile();});return;}
            Edit(true);Rebuild();name.SelectAll();name.Focus();
        }
        void Submit(){
            if(draft==null||hub.Busy)return;
            removeId="";draft.name=draft.name.Trim();
            if(editing&&draft.name==""){name.Focus();return;}
            submitted=true;switching=draft.id;
            if(editing){
                foreach(var key in draft.dsp.trim.Keys.Where(t=>!draft.targets.Contains(t)).ToArray())draft.dsp.trim.Remove(key);
                hub.Commit(draft);
            }else hub.Select(draft.id);
            save.Enabled=false;if(link!=null)link.Enabled=false;
        }
        void Remove(){
            if(draft==null||hub.Busy)return;
            if(removeId==draft.id){
                hub.Delete(removeId);removeId="";Choose(snapshot.active,true);
            }else{removeId=draft.id;remove.Text="Confirmar";}
        }
        void AllOutputs(){
            if(draft==null)return;
            var ids=snapshot.outputs.Where(o=>AudioProfiles113.Physical(o.Name)).Select(o=>o.Id).ToArray();
            if(ids.Length<2)return;
            Edit();if(!ids.Contains(draft.main))draft.main=ids[0];
            draft.targets=ids.Where(t=>t!=draft.main).ToArray();Rebuild();
        }
        void Rebuild(){
            if(draft==null)return;
            titleRefresh();
            RefreshLink115();
            var offset=shelf.AutoScrollPosition;
            shelf.SuspendLayout();shelf.AutoScrollPosition=Point.Empty;Clear(shelf);
            int y=0;
            foreach(var p in snapshot.profiles){
                var pick=p;
                bool active=p.id==snapshot.active,selected=p.id==draft.id;
                var b=Key(shelf,p.name,1,y,snapshot.profiles.Length*52-6>shelf.Height?185:198,46,()=>Choose(pick.id));

                b.AccessibleName=p.name+(active?" · activo":"");
                b.TextAlign=ContentAlignment.MiddleLeft;b.Padding=new Padding(32,0,14,0);
                b.BackColor=selected?SelectTone:Card;
                Info57(b,()=>pick.name);
                int icon=p.id=="system"?0xe72c:p.id=="all"?0xe9e9:AudioProfiles113.Custom(p.id)?0xe734:0xe7f5;
                b.Paint+=(sender,e)=>{
                    using(var f=new Font("Segoe MDL2 Assets",15,GraphicsUnit.Pixel))
                    using(var ink=new SolidBrush(active?Sea:Lilac)){
                        e.Graphics.DrawString(((char)icon).ToString(),f,ink,9,14);
                        if(active)e.Graphics.FillEllipse(ink,b.Width-13,20,6,6);
                    }
                };
                y+=52;
            }
            shelf.ResumeLayout();shelf.AutoScrollPosition=new Point(0,-offset.Y);
            outputs.BackColor=view115==0?SelectTone:Card;programs.BackColor=showApps?SelectTone:Card;
            equalizer.BackColor=view115==2?SelectTone:Card;timing.BackColor=view115==3?SelectTone:Card;
            all.Visible=view115==0&&snapshot.outputs.Count(o=>AudioProfiles113.Physical(o.Name))>1;
            hint.Text=showApps?"Inicia el audio de una aplicación para verla aquí. Elige su salida o sigue la principal.":
                "Elige una principal y marca Duplicar en las demás. Los dispositivos pueden tener distinto retardo.";
            action115.Visible=view115>=2;
            if(view115==2){
                action115.Text="Cómo funciona";action115.BackColor=Card;
                hint.Text=draft.targets.Length==0?"Marca Duplicar en Salidas para aplicar el EQ. Puedes oír una muestra aquí.":
                    "El EQ se aplica a las copias. La principal conserva el sonido de Windows.";
            }else if(view115==3){
                action115.Text=draft.dsp.automatic?"✓  Automática":"Manual";action115.BackColor=draft.dsp.automatic?SelectTone:Card;
                hint.Text=draft.dsp.automatic?"Luma compensa las copias más rápidas según Windows. Afina el retardo en ms.":
                    "Si una copia se oye primero, añade retardo. La principal conserva su tiempo.";
            }
            remove.Visible=editing&&snapshot.profiles.Any(p=>p.id==draft.id)&&draft.id!=snapshot.active;
            remove.Text=removeId==draft.id?"Confirmar":"Eliminar";
            save.Text=editing?"Guardar y usar":draft.id=="system"?"Volver a Normal":"Usar este perfil";
            offset=rows.AutoScrollPosition;
            rows.SuspendLayout();rows.AutoScrollPosition=Point.Empty;Clear(rows);
            if(showApps)ApplicationRows();else if(view115==2)Bands115();else if(view115==3)AlignRows115();else OutputRows();
            rows.ResumeLayout();rows.AutoScrollPosition=new Point(0,-offset.Y);
        }
        void titleRefresh(){
            headline.Text=draft.name;headline.Visible=!editing;name.Visible=editing;
            int count=(draft.main!=""||snapshot.outputs.Length>0?1:0)+draft.targets.Length;
            summary.Text=(count==1?"1 salida":count+" salidas")+"   ·   "+
                (draft.rules.Length==0?"Sin reglas por programa":draft.rules.Length==1?"1 regla por programa":draft.rules.Length+" reglas por programa");
            if(draft.dsp.Selected!=0)summary.Text+=draft.targets.Length>0?"   ·   EQ "+draft.dsp.Title:"   ·   EQ en espera";
            hero.Invalidate();
        }
        void OutputRows(){
            int y=0;
            string main=draft.main==""?AudioProfiles113.Default(snapshot.outputs):draft.main;
            int count=snapshot.outputs.Length+draft.targets.Count(t=>!snapshot.outputs.Any(o=>o.Id==t));
            if(main!=""&&!snapshot.outputs.Any(o=>o.Id==main))count++;
            int extra=count<=4?22:0;
            foreach(var o in snapshot.outputs.OrderByDescending(d=>d.Id==main).ThenBy(d=>!AudioProfiles113.Physical(d.Name)).ThenBy(d=>d.Name)){
                string id=o.Id;
                bool primary=id==main,copy=draft.targets.Contains(id),physical=AudioProfiles113.Physical(o.Name);
                var card=Region113(rows,0,y,624+extra,60,primary?C(0x24364a):Card);y+=65;
                Icon113(card,physical?0xe7f5:0xe968,7,13,primary||copy?Sea:Lilac);
                Caption(card,o.Name,48,1,299+extra,35,14,true,Color.White);
                Caption(card,(physical?"Conectada":"Virtual")+"   ·   "+(o.Default?"En uso por Windows":primary?"Principal del perfil":copy?"Recibe la mezcla":"Disponible"),48,35,302,20,12,false,Dim);
                var mainKey=Key(card,primary?"Principal":"Hacer principal",353+extra,12,137,36,()=>{
                    if(primary)return;Edit();draft.main=id;draft.targets=draft.targets.Where(t=>t!=id).ToArray();Rebuild();
                });
                mainKey.AccessibleName="Principal · "+o.Name;
                if(primary){mainKey.BackColor=MixView117.Active;mainKey.TabStop=false;}
                else{
                    var copyKey=Key(card,copy?"✓  Duplicar":"Duplicar",498+extra,12,115,36,()=>{
                        Edit();draft.targets=copy?draft.targets.Where(t=>t!=id).ToArray():draft.targets.Concat(new[]{id}).ToArray();Rebuild();
                    });
                    copyKey.AccessibleName=(copy?"Dejar de duplicar en ":"Duplicar en ")+o.Name;
                    if(copy)copyKey.BackColor=SelectTone;
                }
            }
            foreach(string id in draft.targets.Where(t=>!snapshot.outputs.Any(o=>o.Id==t))){
                string missing=id;
                var card=Region113(rows,0,y,624+extra,60,Card);y+=65;
                Caption(card,"Salida desconectada · se recuperará al volver",15,10,450,40,14,false,Dim);
                Key(card,"Quitar",498+extra,12,115,36,()=>{Edit();draft.targets=draft.targets.Where(t=>t!=missing).ToArray();Rebuild();});
            }
            if(y==0)Caption(rows,"Conecta una salida de audio. Luma la detectará automáticamente.",12,32,600,48,15,false,Dim);
            else if(main!=""&&!snapshot.outputs.Any(o=>o.Id==main))
                Caption(rows,"La principal del perfil está desconectada. Puedes elegir otra.",12,y,600,48,15,false,Dim);
        }
        void ApplicationRows(){
            int y=0;
            var apps=snapshot.apps.Where(a=>a.supported).OrderByDescending(a=>a.active).ThenBy(a=>a.name).ToList();
            foreach(var rule in draft.rules.Where(r=>!apps.Any(a=>a.key==r.key)))
                apps.Add(new AppAudio113.App{key=rule.key,name=rule.name});
            int extra=apps.Count<=4?22:0;
            foreach(var a in apps){
                string key=a.key,title=a.name;
                var selected=draft.rules.FirstOrDefault(r=>r.key==key);
                var card=Region113(rows,0,y,624+extra,60,Card);y+=65;
                Icon113(card,0xe71d,7,13,a.active?Sea:Lilac);
                Caption(card,title,48,1,231+extra,35,14,true,Color.White);
                Caption(card,!a.supported?"Se aplicará cuando vuelva":a.active?"Reproduciendo":"En espera",48,35,231,20,12,false,Dim);
                var combo=new ComboBox{Bounds=new Rectangle(282+extra,15,330,30),DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Salida de "+title};
                card.Controls.Add(combo);
                var ids=new List<string>{null,""};
                combo.Items.Add("Sin regla · Conservar Windows");combo.Items.Add("Seguir la principal");
                foreach(var d in snapshot.outputs){ids.Add(d.Id);combo.Items.Add(d.Name);}
                if(selected!=null&&!ids.Contains(selected.target)){ids.Add(selected.target);combo.Items.Add("Salida desconectada");}
                combo.SelectedIndex=selected==null?0:ids.IndexOf(selected.target);
                MixView117.Picker(card,combo);
                combo.SelectedIndexChanged+=delegate{
                    if(combo.IsDisposed||combo.SelectedIndex<0)return;
                    string target=ids[combo.SelectedIndex];
                    Edit();
                    var rules=draft.rules.Where(r=>r.key!=key).ToList();
                    if(target!=null)rules.Add(new AudioProfiles113.Rule{key=key,name=title,target=target});
                    draft.rules=rules.ToArray();
                    if(IsHandleCreated)BeginInvoke(new Action(()=>{if(!IsDisposed)Rebuild();}));
                };
            }
            if(y==0)Caption(rows,"Reproduce algo en un juego o una aplicación para elegir su salida.",12,32,596,48,15,false,Dim);
        }
    }
}
