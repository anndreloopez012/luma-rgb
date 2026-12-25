using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;

partial class Luz {
    sealed class SmartPage115:Form {
        sealed class Choice {
            public string id,label,title;
            public override string ToString(){return label;}
        }
        readonly Luz app;
        readonly Panel bar,hero,list,selector,studio;
        readonly Label headline,sub,status,summary,heading;
        string posterId="";
        Bitmap poster;
#if LUMA_PARITY
        const string libraryName="Biblioteca de Luma";
        NativeProfiles179 profiles179;
#else
        const string libraryName="Playnite";
#endif
        readonly Button byGame,byPlug,toggle,apply,remove,enable,audioSettings,session;
        string sessionId="";
        int template128;
        readonly Timer timer=new Timer{Interval=850};
        static Color Ink {get{return MixView117.Ink;}}
        static Color Mint {get{return MixView117.Sea;}}
        static Color Pink {get{return MixView117.Accent;}}
        static Color Dim {get{return MixView117.Muted;}}
        static Color Card {get{return MixView117.Chip;}}
        static Color Slate {get{return MixView117.Bg;}}
        static Color Violet {get{return MixView117.Selected;}}
        readonly List<Choice> choices=new List<Choice>();
        readonly int powerAC=Power110.Read(false),powerDC=(SystemInformation.PowerStatus.BatteryChargeStatus&BatteryChargeStatus.NoSystemBattery)!=0?-1:Power110.Read(true);
        Smart115.Rule draft=new Smart115.Rule();
        bool device,dirty,ignore,confirm;
        string flash="",stamp="",listStamp="";
        ComboBox source;
        static Panel Block(Control parent,int x,int y,int w,int h,Color back){
            if(h<220&&h>30){
                Color tint=back==Slate?Pink:back==Card?C(hues55[2]):Mint;
                return MixView117.Tile(parent,x,y,w,h,tint);
            }
            var p=new Panel{Bounds=new Rectangle(x,y,w,h),BackColor=back};parent.Controls.Add(p);return p;
        }
        static Label Text115(Control p,string title,int x,int y,int width,int h,int size,bool bold,Color ink){
            return MixView117.Caption(p,title,x,y,width,h,size,bold,ink);
        }
        static Button Btn(Control p,string name,int x,int y,int w,int h,Action press,int glyph=0){
            return MixView117.Key(p,name,x,y,w,h,press,glyph);
        }
        static void Clear(Panel area){while(area.Controls.Count>0)area.Controls[0].Dispose();}
        static void Mark(Control p,int glyph,int x,int y,Color ink){
            MixView117.Badge(p,glyph,x+4,y+5,ink,28);
        }
        internal SmartPage115(Luz owner){
            app=owner;Text="Luma · Perfiles inteligentes";BackColor=MixView117.Bg;ForeColor=Ink;
            AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(884,540);DoubleBuffered=true;
            Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);
            bar=Block(this,0,0,220,540,Slate);
            MixView117.Rail(bar,2,431);
            Text115(bar,"Perfiles",54,8,145,42,23,true,Ink);
            toggle=Btn(bar,"",8,60,196,36,Pause);
            Btn(bar,"Nuevo perfil",8,106,196,38,()=>New(false),0xe710);
            list=Block(bar,6,155,206,268,Slate);list.AutoScroll=true;
            Btn(bar,"Perfiles de luz",8,444,196,37,app.ProfilesMenu,0xe793);
            audioSettings=Btn(bar,"Configurar audio",8,490,196,37,app.OpenAudio113,0xe767);
            Info57(audioSettings,()=>"Crea o elige una mezcla sin perder este borrador.");
            hero=Block(this,236,4,644,98,Slate);hero.Paint+=Banner;
            heading=Text115(hero,"LUMA    /    PERFILES INTELIGENTES",16,8,358,20,11,true,Mint);
            headline=Text115(hero,"",15,28,429,38,23,true,Ink);
            sub=Text115(hero,"",17,65,448,25,13,false,C(0xe2e3fa));
            byGame=Btn(this,"Al jugar",236,113,132,34,()=>{if(device)New(false);},0xe7fc);
            byPlug=Btn(this,"Al conectar audio",376,113,186,34,()=>{if(!device)New(true);},0xe7f6);
            enable=Btn(this,"",708,113,172,34,()=>{draft.enabled=!draft.enabled;Dirty();PaintState();});
            selector=Block(this,236,156,644,44,Card);
            studio=Block(this,236,211,644,229,BackColor);
            summary=Text115(this,"",237,443,641,24,13,false,Dim);
            status=Text115(this,"",237,467,641,23,13,true,Mint);
            remove=Btn(this,"Eliminar",236,499,113,37,Delete);
            Btn(this,"Descartar",358,499,139,37,()=>LoadRule(app.book115.rules.FirstOrDefault(r=>r.key==draft.key),device),0xe7a7);
            session=Btn(this,"Solo esta vez",506,499,142,37,()=>TestDraft128());
            Info57(session,()=>"Prueba el borrador durante la partida activa. Se descarta al salir del juego.");
            apply=Btn(this,"Guardar perfil",657,499,223,37,Commit,0xe74e);
            apply.BackColor=MixView117.Main;
            timer.Tick+=delegate{if(Visible&&Enabled&&!Controls.ContainsKey(alert115))RefreshState();};
            Shown+=delegate{timer.Start();};
            FormClosed+=delegate{timer.Dispose();if(poster!=null)poster.Dispose();};
            LoadRule(app.book115.rules.FirstOrDefault(r=>r.key==app.currentRule115)??app.book115.rules.FirstOrDefault(),false);
        }
        void Banner(object sender,PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Ribbon56(g,468,49,160,24,Pink,Mint,.7);
            if(poster!=null){
                var state=g.Save();
                using(var crop=Round(11,7,58,84,8)){
                    g.SetClip(crop,CombineMode.Intersect);g.DrawImage(poster,new Rectangle(11,7,58,84));
                    g.Restore(state);using(var edge=new Pen(A(120,Pink)))g.DrawPath(edge,crop);
                }
            }
            var spots=new[]{new Point(486,25),new Point(486,73),new Point(608,25),new Point(608,73)};
            var colors=new[]{Pink,Mint,C(0xffbf87),C(0x86bdff)};
            var glyphs=new[]{0xe793,0xe767,0xe7fc,0xe945};
            var enabled=new[]{draft.light!="",draft.audio!="",draft.face!="",draft.HasPower159};
            using(var f=new Font("Segoe MDL2 Assets",16,GraphicsUnit.Pixel))
            using(var centered=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
                for(int i=0;i<4;i++){
                    var pt=spots[i];var color=colors[i];
                    using(var line=new Pen(A(enabled[i]?200:52,color),1.5f)){
                        g.DrawLine(line,pt,new Point(547,49));g.DrawEllipse(line,pt.X-16,pt.Y-16,32,32);
                    }
                    using(var bg=new SolidBrush(enabled[i]?color:Card))g.FillEllipse(bg,pt.X-15,pt.Y-15,30,30);
                    using(var ink=new SolidBrush(enabled[i]?Slate:Dim))g.DrawString(((char)glyphs[i]).ToString(),f,ink,pt,centered);
                }
                using(var rim=new Pen(A(144,Mint),2))g.DrawEllipse(rim,520,22,54,54);
                using(var bg=new SolidBrush(Card))g.FillEllipse(bg,522,24,50,50);
                g.DrawString(((char)(device?0xe7f6:0xe7fc)).ToString(),f,Brushes.White,new Point(547,49),centered);
            }
        }
        internal string AudioId115 {get{return draft.audio;}}
        internal void ResumeAudio115(string id){
            if(Disposing||IsDisposed)return;
            if(!String.IsNullOrEmpty(id)){
                var picked=app.audioHub113.Snapshot.profiles.FirstOrDefault(p=>p.id==id);
                if(picked==null)flash="Esa mezcla ya no está disponible. Elige otra salida.";
                else if(draft.audio!=id){
                    draft.audio=id;Dirty();
                    flash=draft.key==""?"Audio vinculado. Elige el origen y guarda el perfil.":"Audio vinculado al borrador. Guarda el perfil para aplicarlo.";
                }
            }
            // Rebuild only the fields. Reloading the rule here would erase the rest of the draft.
            stamp=null;RefreshState();
            if(audioSettings.CanFocus)audioSettings.Focus();
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(e.CloseReason==CloseReason.UserClosing&&!TopLevel&&!app.stop){
                if(DismissDraft115(this))e.Cancel=true;
                else if(dirty){
                    e.Cancel=true;
                    ConfirmDraft115(this,"este perfil",()=>{dirty=false;Close();});
                }
            }
            base.OnFormClosing(e);
        }
        void ChangeRule(Smart115.Rule next,bool asDevice){
            if(dirty)ConfirmDraft115(this,"este perfil",()=>LoadRule(next,asDevice));
            else LoadRule(next,asDevice);
        }
        void New(bool asDevice){ChangeRule(null,asDevice);}
        void Dirty(){dirty=true;confirm=false;flash="";PaintState();}
        void LoadRule(Smart115.Rule rule,bool asDevice){
            draft=rule==null?new Smart115.Rule():rule.Copy();
            device=rule==null?asDevice:rule.Device;
            dirty=false;flash="";confirm=false;listStamp="";
            Populate();Rebuild();RefreshState();
        }
        void Pause(){
            var data=new Smart115.Book{enabled=!app.book115.enabled,rules=app.book115.rules};
            if(!app.SaveRules115(data))flash="No se pudo cambiar el estado.";
            else flash="";
            RefreshState();
        }
        void TestDraft128(){
            if(app.temporary128.rule!=null){
                app.Undo128();flash="Vuelven tus perfiles habituales. Se conserva el borrador.";
            }else flash=app.Test128(draft,"Borrador",sessionId)?"Solo esta partida. Puedes deshacer la prueba sin guardar.":"Abre el juego elegido y vuelve a probar.";
            PaintState();
        }
        void Commit(){
            if(!draft.Valid()||device&&draft.audio==""){flash="Elige el origen y el perfil de audio.";PaintState();return;}
            if(!app.SaveRules115(app.book115.With(draft,false))){
                flash="No se pudo guardar. Revisa los permisos y el límite de 512 perfiles.";PaintState();return;
            }
            if(app.temporary128.rule!=null&&app.temporary128.rule.key==draft.key)app.Undo128();
            LoadRule(draft,device);flash="Guardado · "+app.RulesStatus115();PaintState();
        }
        void Delete(){
            if(!confirm){confirm=true;flash="Pulsa Confirmar para eliminar esta automatización.";PaintState();return;}
            if(!app.SaveRules115(app.book115.With(draft,true))){flash="No se pudo eliminar el perfil.";PaintState();return;}
            LoadRule(app.book115.rules.FirstOrDefault(),false);
        }
        void RefreshState(){
#if LUMA_PARITY
            // The tray may finish its scan while this page is already open.
            // Keep the draft and its input bindings intact when choices change.
            if(!device&&!ignore&&Enabled&&!source.DroppedDown&&
               (profiles179==null||!profiles179.Current(nativeShelf160,app.book115.rules)))Populate();
#endif
            var view=app.audioHub113.Snapshot;
            var fresh=String.Join("|",view.profiles.Select(p=>p.id+p.name))+
                (device?String.Join("|",view.outputs.Select(o=>o.Id+o.Name)):"");
            if(fresh!=stamp){
                stamp=fresh;
                if(device)Populate();
                Rebuild();
            }
            string next=app.currentRule115+"|"+app.deviceRule115+"|"+draft.key+"|"+app.book115.enabled+"|"+app.book115.rules.Length;
            if(listStamp!=next){LoadShelf();listStamp=next;}
            PaintState();
        }
        void LoadShelf(){
            var offset=list.AutoScrollPosition;
            list.SuspendLayout();list.AutoScrollPosition=Point.Empty;Clear(list);int y=0;
            foreach(var rule in app.book115.rules){
                var chosen=rule;
                bool on=rule.key==app.currentRule115||rule.key==app.deviceRule115;
                var btn=Btn(list,rule.title,1,y,app.book115.rules.Length*50-6>list.Height?185:198,44,()=>ChangeRule(chosen,chosen.Device));
                btn.Padding=new Padding(31,0,15,0);btn.TextAlign=ContentAlignment.MiddleLeft;
                btn.BackColor=rule.key==draft.key?Violet:Card;
                Info57(btn,()=>chosen.title+(on?" · En uso":!chosen.enabled?" · En pausa":""));
                btn.Paint+=(s,e)=>{
                    using(var font=new Font("Segoe MDL2 Assets",14,GraphicsUnit.Pixel))
                    using(var ink=new SolidBrush(on?Mint:chosen.enabled?Pink:Dim))
                        e.Graphics.DrawString(((char)(!chosen.enabled?0xe769:chosen.Device?0xe767:0xe7fc)).ToString(),font,ink,7,13);
                    if(on)e.Graphics.FillEllipse(Brushes.Aquamarine,btn.Width-13,19,6,6);
                };
                y+=50;
            }
            if(y==0){
                Mark(list,0xe7fc,4,20,Pink);
                Text115(list,"Tu primer perfil",8,65,188,32,16,true,Ink);
                Text115(list,"Elige un juego o una salida y guarda lo que quieres que cambie.",8,100,183,97,14,false,Dim);
            }
            list.ResumeLayout();list.AutoScrollPosition=new Point(0,-offset.Y);
        }
        void Populate(){
            ignore=true;
            selector.SuspendLayout();Clear(selector);choices.Clear();
            Mark(selector,device?0xe767:0xe721,3,3,Pink);
            source=new ComboBox{Bounds=new Rectangle(42,7,device?588:439,30),DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=device?"Detectar esta salida":"Elegir juego"};
            selector.Controls.Add(source);
            var ids=new HashSet<string>();
            Action<string,string,string> add=(id,name,label)=>{
                if(id!=null&&ids.Add(id))choices.Add(new Choice{id=id,title=Name115(name),label=label});
            };
            add("","",device?"Elige los auriculares o la salida que conectarás":"Busca tu juego o una aplicación abierta");
            if(device){
                foreach(var o in app.audioHub113.Snapshot.outputs.OrderBy(o=>o.Name))add(OutputKey115(o.Id),o.Name,o.Name);
            }else{
                add("all-games","Todos mis juegos","Todos mis juegos   ·   Perfil general");
                foreach(var p in Process.GetProcesses()){
                    using(p)try{
                        if(p.MainWindowHandle==IntPtr.Zero||p.ProcessName=="Luma")continue;
                        string id=ExeKey115(p.MainModule.FileName);
                        if(id!="")add(id,p.ProcessName,"Abierto  ·  "+p.ProcessName+".exe");
                    }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}catch(NotSupportedException){}
                }
#if LUMA_PARITY
                profiles179=new NativeProfiles179(nativeShelf160,app.book115.rules,ClassicArchive.ProfileId);
                profiles179.AddChoices(add);
                posterId=null;
#else
                foreach(var e in ConsoleLibrary80.Read().items.Values.OrderByDescending(g=>g.installed).ThenBy(g=>g.name)){
                    string origin=e.platform!=""&&e.platform!="PC"?e.platform:e.source;
                    add(ConsoleLibrary80.Key(e.id),e.name,e.name+"   ·   "+origin+(e.installed?"":"   ·   Biblioteca"));
                }
#endif
            }
            if(draft.key!="")add(draft.key,draft.title,draft.title+(device?"  ·  Desconectada":"  ·  Guardado"));
            source.Items.AddRange(choices.Cast<object>().ToArray());
            source.SelectedIndex=Math.Max(0,choices.FindIndex(c=>c.id==draft.key));
            MixView117.Picker(selector,source);
            source.SelectedIndexChanged+=delegate{
                if(ignore||source.IsDisposed||source.SelectedIndex<0)return;
                var chosen=(Choice)source.SelectedItem;
                if(chosen.id==draft.key)return;
                var prior=app.book115.rules.FirstOrDefault(r=>r.key==chosen.id);
                if(prior!=null&&dirty){
                    ignore=true;source.SelectedIndex=Math.Max(0,choices.FindIndex(c=>c.id==draft.key));ignore=false;
                    ChangeRule(prior,prior.Device);return;
                }
                if(prior!=null){draft=prior.Copy();dirty=false;flash="";confirm=false;Rebuild();}
                else{draft.key=chosen.id;draft.title=chosen.title;Dirty();}
                RefreshState();
            };
            if(!device)Btn(selector,"Buscar .exe",491,6,142,32,()=>{
                using(var dialog=new OpenFileDialog{Filter="Aplicación de Windows (*.exe)|*.exe",Title="Elegir un juego",CheckFileExists=true,Multiselect=false,RestoreDirectory=true}){
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                    var key=ExeKey115(dialog.FileName);if(key=="")return;
                    var existing=app.book115.rules.FirstOrDefault(r=>r.key==key);
                    if(existing!=null){ChangeRule(existing,false);return;}
                    draft.title=Name115(Path.GetFileNameWithoutExtension(dialog.FileName));draft.key=key;
                    Populate();Dirty();
                }
            });
            selector.ResumeLayout();ignore=false;
        }
        ComboBox Field(int x,int y,int icon,string title,string[] labels,int index,Action<int> set,bool enabled=true){
            var card=MixView117.Tile(studio,x,y,317,78,!enabled?Dim:icon==0xe767?Mint:icon==0xe793?Pink:C(hues55[2]));
            Mark(card,icon,5,0,enabled?Mint:Dim);
            Text115(card,title,43,3,268,30,14,true,enabled?Ink:Dim);
            var combo=new ComboBox{Bounds=new Rectangle(10,38,297,30),DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=title};
            combo.Items.AddRange(labels);combo.SelectedIndex=Math.Max(0,Math.Min(index,labels.Length-1));
            combo.Enabled=enabled;card.Controls.Add(combo);MixView117.Picker(card,combo);
            combo.SelectedIndexChanged+=delegate{if(ignore||combo.IsDisposed||combo.SelectedIndex<0)return;set(combo.SelectedIndex);Dirty();};
            return combo;
        }
        void Template(int style){
            ModeSettings128(draft,style,app.edition110.Has("lighting")?app.MakeLights115(2):"",powerAC>=0,powerDC>=0);
            Dirty();Rebuild();
        }
        void Rebuild(){
            ignore=true;studio.SuspendLayout();Clear(studio);
            var snap=app.audioHub113.Snapshot;
            var audioIds=new List<string>{""};
            var sounds=new List<string>{device?"Selecciona un perfil":"Mantener mi audio"};
            foreach(var p in snap.profiles){
                audioIds.Add(p.id);sounds.Add(p.name);
            }
            if(!audioIds.Contains(draft.audio)){audioIds.Add(draft.audio);sounds.Add("Perfil no disponible");}
            Field(0,0,0xe767,"Perfil de audio",sounds.ToArray(),audioIds.IndexOf(draft.audio),i=>draft.audio=audioIds[i]);
            if(device){
                var help=Block(studio,327,0,317,78,C(0x20333f));
                Text115(help,"Al desconectar",12,7,292,27,15,true,Mint);
                Text115(help,"Vuelve el perfil del juego o tu selección.",12,34,295,36,13,false,Ink);
                var explainer=Block(studio,0,89,644,135,Slate);
                Mark(explainer,0xe7f6,12,13,Pink);
                Text115(explainer,"Tu sonido cambia contigo",56,11,552,38,19,true,Ink);
                Text115(explainer,"Conecta el dispositivo para elegirlo arriba. Asigna una salida individual o crea una mezcla en Configurar audio. Esta regla tiene prioridad sobre el audio del juego.",18,50,597,73,15,false,Dim);
            }else{
                var faces=new[]{"","xbox","ps","switch"};
                bool controls=app.edition110.Has("controllers"),lights=app.edition110.Has("lighting");
                Field(327,0,0xe7fc,controls?"Distribución del mando":"Módulo de mandos inactivo",
                    new[]{"Seguir mis ajustes","Xbox  ·  A B X Y","PlayStation  ·  × ○ □ △","Nintendo  ·  B A Y X"},Array.IndexOf(faces,draft.face),i=>draft.face=faces[i],controls);
                var labels=new List<string>{"Seguir mis luces","Sincronizar pantalla","Fijo · mis colores","Respiración · mis colores","Al ritmo del audio","Capturar escena actual"};
                string then=draft.light;
                if(then!="")labels.Add("Escena · "+EffectName(then));
                Field(0,87,0xe793,lights?"Iluminación":"Módulo de luces inactivo",labels.ToArray(),draft.light==""?0:6,i=>draft.light=i<6?app.MakeLights115(i):then,lights);
                var energy=MixView117.Tile(studio,327,87,317,78,C(0xffbe87));
                Mark(energy,0xe945,5,0,C(0xffbe87));
                Text115(energy,"Energía de Windows",43,3,264,30,14,true,Ink);
                PowerChooser(energy,false,10);PowerChooser(energy,true,162);
                Text115(studio,"Plantilla",1,176,86,43,14,true,Pink);
                var options=new ComboBox{Bounds=new Rectangle(90,181,394,30),DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Plantilla del perfil"};
                options.Items.AddRange(modes128.Select(m=>m.name+"   ·   "+m.detail).ToArray());options.SelectedIndex=template128;
                studio.Controls.Add(options);MixView117.Picker(studio,options);
                options.SelectedIndexChanged+=delegate{if(!ignore&&options.SelectedIndex>=0)template128=options.SelectedIndex;};
                Btn(studio,"Usar plantilla",494,179,150,38,()=>Template(template128),0xe790).Enabled=lights||powerAC>=0||powerDC>=0;
            }
            studio.ResumeLayout();ignore=false;PaintState();
        }
        string EffectName(string encoded){
            var fx=Scene.Decode(encoded).Effect;
            return fx<0?"Pantalla":fx==0?"Fijo":effectNames[fx];
        }
        void PowerChooser(Panel card,bool dc,int x){
            bool supported=(dc?powerDC:powerAC)>=0;
            string prefix=dc?"BAT":"CA";
            var combo=new ComboBox{Bounds=new Rectangle(x,38,145,30),DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=dc?"Batería":"Enchufado"};
            card.Controls.Add(combo);
            combo.Items.AddRange(new[]{prefix+(supported?" · Igual":" · N/D"),prefix+" · Ahorro",prefix+" · Equilibrio",prefix+" · Máximo"});
            combo.SelectedIndex=(dc?draft.dc:draft.ac)+1;combo.Enabled=supported;
            MixView117.Picker(card,combo);
            combo.SelectedIndexChanged+=delegate{
                if(ignore||combo.IsDisposed||combo.SelectedIndex<0)return;
                if(dc)draft.dc=combo.SelectedIndex-1;else draft.ac=combo.SelectedIndex-1;
                Dirty();
            };
        }
        void Cover115(){
            if(posterId==draft.key)return;
            posterId=draft.key;
            if(poster!=null){poster.Dispose();poster=null;}
            if(posterId.StartsWith("pn")){
                try{
                    ConsoleLibrary80.Entry entry;
#if LUMA_PARITY
                    if(profiles179!=null&&profiles179.Resolve(nativeShelf160,posterId,out entry)){
#else
                    if(ConsoleLibrary80.Read().items.TryGetValue(posterId,out entry)){
#endif
                        var bytes=ConsoleLibrary80.Cover(entry);
                        if(bytes!=null)using(var ms=new MemoryStream(bytes))
                        using(var image=Image.FromStream(ms))poster=new Bitmap(image);
                    }
                }catch(ArgumentException){}catch(IOException){}
            }
            int offset=poster==null?0:66;
            heading.Left=16+offset;headline.Left=15+offset;headline.Width=429-offset;
            sub.Left=17+offset;sub.Width=448-offset;
        }
        void PaintState(){
            if(IsDisposed)return;
            Cover115();
            bool paused=!app.book115.enabled,has=draft.key!=""&&app.book115.rules.Any(r=>r.key==draft.key);
            headline.Text=draft.key==""?(device?"Conecta y escucha":"Cada juego, a tu manera"):draft.title;
            int n=(draft.light!=""?1:0)+(draft.audio!=""?1:0)+(draft.face!=""?1:0)+(draft.HasPower159?1:0);
            sub.Text=draft.key==""?"Elige qué debe cambiar. Luma recupera tus ajustes al salir.":
                (draft.Device?"Dispositivo":draft.key=="all-games"?"Perfil general":draft.key.StartsWith("pn")?libraryName:"Aplicación de Windows")+"    /    "+(n==1?"1 cambio":n+" cambios")+(has&&!dirty?"    /    Guardado":"");
            byGame.BackColor=device?Card:Violet;byPlug.BackColor=device?Violet:Card;
            toggle.Text=paused?"Reanudar perfiles":"Pausar perfiles";toggle.BackColor=paused?Violet:MixView117.Active;
            enable.Text=draft.enabled?"✓  Perfil activado":"Perfil desactivado";enable.BackColor=draft.enabled?MixView117.Active:Card;
            remove.Visible=has;remove.Text=confirm?"Confirmar":"Eliminar";
            apply.Enabled=draft.Valid()&&n>0&&app.loadError115=="";
            apply.Text=has?"Guardar cambios":"Crear perfil";
            sessionId=app.scope128;
            session.Visible=!device;
            session.Text=app.temporary128.rule!=null?"Quitar prueba":"Solo esta vez";
            session.Enabled=app.temporary128.rule!=null||n>0&&app.CanTest128(draft);
            summary.Text=device?"Si hay varias salidas conectadas, se aplica la última regla guardada.":
                "CA = enchufado   ·   BAT = batería   ·   Las plantillas solo cambian luz y energía.";
            status.Text=flash!=""?flash:dirty?draft.key==""?"Selecciona el origen del perfil.":n==0?"Selecciona al menos un ajuste.":"Cambios sin guardar.":app.RulesStatus115();
            status.ForeColor=dirty||confirm?C(0xffc792):Mint;
            hero.Invalidate();
        }
    }
}
