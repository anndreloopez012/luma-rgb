using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Luz {
    internal sealed partial class AudioPage113 {
        Button remember183;
        string testing184="",notice184="";
        DateTime noticeUntil184;
        // A probe only exercises the selected playback path. A duplicated
        // Windows mix still follows that route when its primary is tested.
        async void Listen184(string id){
            if(testing184!=""||listening115||submitted||hub==null||hub.Busy)return;
            var current=hub.Snapshot.outputs.FirstOrDefault(o=>o.Id==id);
            if(current==null||current.Volume<=0||current.Muted||!AudioProfiles113.Physical(current.Name))return;
            testing184=id;notice184="";RefreshLevels183();
            string result="";
            try{
                await System.Threading.Tasks.Task.Run(()=>AudioProbe184.Play(id,false,null));
                result="Prueba enviada a "+AudioProfiles113.ShortName(current.Name)+".";
            }catch{result="No se pudo enviar la prueba. Revisa la conexión y el volumen de esta salida.";}
            finally{
                testing184="";
                if(!IsDisposed&&!Disposing){
                    notice184=result;noticeUntil184=DateTime.UtcNow.AddSeconds(3);
                    if(view115==0){RefreshLevels183();status.Text=result;}
                }
            }
        }
        readonly Dictionary<string,Level183> levels183=new Dictionary<string,Level183>();
        // Endpoint controls live outside the profile editor's draft. Changing an
        // endpoint is immediate, changing the route never implies a volume write.
        sealed class Level183:Control {
            internal Func<int,bool> Send;
            internal int level=-1;
            internal bool muted;
            internal Label route;
            internal string label,deviceName;
            internal Button probe;
            bool dragging;
            DateTime hold;
            internal Level183(){
                DoubleBuffered=true;TabStop=true;
                SetStyle(ControlStyles.Selectable|ControlStyles.SupportsTransparentBackColor,true);
                BackColor=Color.Transparent;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;
            }
            internal void RefreshLevel(MirrorAudio113.Endpoint device){
                muted=device.Muted;
                if(!Capture&&(level==device.Volume||device.Volume<0||DateTime.UtcNow>=hold))
                    level=device.Volume;
                Enabled=level>=0;
                AccessibleDescription=!Enabled?"Volumen fijo":level+" %"+(muted?" · En silencio":"")+" · Flechas para ajustar";
                Invalidate();
            }
            internal void MoveTo(int input){
                if(level<0||Send==null)return;
                int desired=Math.Max(0,Math.Min(100,input));
                if(desired==level||!Send(desired))return;
                hold=DateTime.UtcNow.AddMilliseconds(850);
                level=desired;Invalidate();
            }
            void Pointer(int x){MoveTo((int)Math.Round(100.0*(x-9)/Math.Max(1,Width-75)));}
            protected override void OnMouseDown(MouseEventArgs e){
                base.OnMouseDown(e);dragging=e.Button==MouseButtons.Left&&e.X<=Width-57;
                if(!dragging){Capture=false;return;}
                Focus();Capture=true;Pointer(e.X);
            }
            protected override void OnMouseMove(MouseEventArgs e){
                base.OnMouseMove(e);if(dragging&&Capture&&e.Button==MouseButtons.Left)Pointer(e.X);
            }
            protected override void OnMouseUp(MouseEventArgs e){dragging=false;Capture=false;base.OnMouseUp(e);}
            protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
            protected override void OnLostFocus(EventArgs e){Capture=false;base.OnLostFocus(e);Invalidate();}
            protected override bool IsInputKey(Keys keyData){
                var k=keyData&Keys.KeyCode;
                return k==Keys.Left||k==Keys.Right||base.IsInputKey(keyData);
            }
            protected override void OnKeyDown(KeyEventArgs e){
                if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){
                    MoveTo(level+(e.KeyCode==Keys.Left?-1:1)*(e.Shift?5:1));
                    e.SuppressKeyPress=true;
                }else base.OnKeyDown(e);
            }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                var ink=muted||!Enabled?Dim:Sea;
                int y=Height/2,w=Width-75;
                if(w<=0)return;
                int x=9+(int)Math.Round(w*Math.Max(0,level)/100.0);
                using(var bar=new Pen(A(90,Dim),5)){
                    bar.StartCap=bar.EndCap=LineCap.Round;
                    g.DrawLine(bar,9,y,w+9,y);
                    using(var color=new LinearGradientBrush(new Rectangle(9,0,w,Height),ink,muted?Dim:Lilac,0f)){
                        bar.Brush=color;
                        if(Enabled&&x>9)g.DrawLine(bar,9,y,x,y);
                    }
                }
                if(Enabled){
                    using(var glow=new SolidBrush(A(Focused?110:42,ink)))g.FillEllipse(glow,x-9,y-9,18,18);
                    using(var pin=new SolidBrush(muted?Dim:Color.White))g.FillEllipse(pin,x-5,y-5,10,10);
                }
                using(var f=new Font("Segoe UI Semibold",14,GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g,!Enabled?"Fijo":level+" %",f,new Rectangle(Width-56,0,53,Height),ink,
                        TextFormatFlags.Right|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
                if(Focused)ControlPaint.DrawFocusRectangle(g,new Rectangle(0,0,Width-1,Height-1),Sea,Back);
            }
        }
        void ApplyRoute183(AudioProfiles113.Scene scene){
            if(submitted||scene==null||hub!=null&&hub.Busy)return;
            if(!dirty&&link==null&&hub!=null&&!hub.Busy){
                Choose(scene.id,true);
                Submit();
            }else{
                Edit();draft.main=scene.main;draft.targets=scene.targets.ToArray();Rebuild();
            }
        }
        void AllOutputs(){
            var scene=snapshot.profiles.FirstOrDefault(p=>p.id=="all");
            if(draft!=null&&scene!=null)ApplyRoute183(scene);
        }
        void Solo183(string id){
            var scene=snapshot.profiles.FirstOrDefault(p=>p.id!="system"&&!AudioProfiles113.Custom(p.id)&&p.main==id&&p.targets.Length==0);
            if(scene!=null){ApplyRoute183(scene);return;}
            if(submitted)return;
            Edit();draft.main=id;draft.targets=new string[0];Rebuild();
        }
        void Toggle183(string id){
            if(submitted||draft==null)return;
            string main=draft.main==""?AudioProfiles113.Default(snapshot.outputs):draft.main;
            if(id==main&&draft.targets.Length==0)return;
            Edit();
            if(id==main){
                // Promote a connected member instead of leaving a silent group.
                var next=draft.targets.FirstOrDefault(t=>snapshot.outputs.Any(o=>o.Id==t));
                if(next==null){Solo183(id);return;}
                draft.main=next;draft.targets=draft.targets.Where(t=>t!=next).ToArray();
            }else if(main==""||!snapshot.outputs.Any(o=>o.Id==main)){
                draft.main=id;draft.targets=draft.targets.Where(t=>t!=id).ToArray();
            }else draft.targets=draft.targets.Contains(id)?draft.targets.Where(t=>t!=id).ToArray():draft.targets.Concat(new[]{id}).ToArray();
            Rebuild();
        }
        void RefreshLevels183(){
            if(view115!=0)return;
            foreach(var o in snapshot.outputs){
                Level183 bar;
                if(!levels183.TryGetValue(o.Id,out bar)||bar.IsDisposed)continue;
                bar.RefreshLevel(o);
                var mute=(Button)bar.Tag;
                mute.Text=o.Muted?"Activar":"Silenciar";
                mute.BackColor=o.Muted?SelectTone:Card;
                mute.Enabled=o.Volume>=0;
                mute.AccessibleName=mute.Text+" · "+bar.deviceName;
                bar.route.Text=o.Muted?"En silencio":bar.label;
                if(bar.probe!=null){
                    bool group=o.Default&&snapshot.playing>0;
                    bar.probe.Text=testing184==o.Id?"Sonando…":group?"Probar grupo":"Probar";
                    bar.probe.AccessibleName=bar.probe.Text+" · "+bar.deviceName;
                    bar.probe.Enabled=!listening115&&!submitted&&testing184==""&&o.Volume>0&&!o.Muted;
                }
            }
        }
        void OutputRows(){
            int y=0;
            var main=draft.main==""?AudioProfiles113.Default(snapshot.outputs):draft.main;
            var absent=draft.targets.Where(t=>!snapshot.outputs.Any(o=>o.Id==t)).ToArray();
            bool offline=main!=""&&!snapshot.outputs.Any(o=>o.Id==main);
            int count=snapshot.outputs.Length+absent.Length+(offline?1:0);
            int width=count<=3?646:Math.Min(624,rows.Width-SystemInformation.VerticalScrollBarWidth-4);
            if(offline){
                Caption(rows,"La salida principal está desconectada. Elige una disponible.",12,y,594,40,14,false,Dim);y+=45;
            }
            foreach(var device in snapshot.outputs.OrderByDescending(d=>d.Id==main).ThenByDescending(d=>draft.targets.Contains(d.Id))
                .ThenBy(d=>!AudioProfiles113.Physical(d.Name)).ThenBy(d=>d.Name)){
                var o=device;
                string id=o.Id;
                bool primary=id==main,copy=draft.targets.Contains(id),physical=AudioProfiles113.Physical(o.Name);
                bool only=primary&&draft.targets.Length==0;
                var card=MixView117.Tile(rows,0,y,width,84,primary||copy?Sea:Lilac);y+=89;
                Icon113(card,physical?0xe7f5:0xe968,9,6,primary||copy?Sea:Lilac);
                var twins=snapshot.outputs.Where(d=>d.Name==o.Name).OrderBy(d=>d.Id,StringComparer.Ordinal).ToArray();
                var title=twins.Length>1?(Array.IndexOf(twins,o)+1)+" · "+o.Name:o.Name;
                var label=Caption(card,title,52,4,width-306,34,15,true,Color.White,o.Name);
                label.AccessibleName=title;
                var state=primary?"Principal":copy?"En la mezcla":physical?"Disponible":"Virtual";
                var route=Caption(card,state,width-248,5,106,31,13,true,primary||copy?Sea:Dim);
                var solo=Key(card,only?"✓  Solo aquí":"Solo aquí",width-133,7,122,32,()=>Solo183(id));
                solo.AccessibleName="Solo aquí · "+title;
                if(only)solo.BackColor=MixView117.Active;
                Info57(solo,()=>physical&&!dirty&&link==null?"Escuchar solo aquí y salir de la mezcla actual":"Usar solo esta salida en el perfil");
                int shift=physical?101:0;
                var level=new Level183{Bounds=new Rectangle(107+shift,42,width-250-shift,33),AccessibleName="Volumen · "+title,
                    route=route,label=state,deviceName=title};
                if(physical){
                    level.probe=Key(card,"Probar",105,42,94,32,()=>Listen184(id));
                    Info57(level.probe,()=>"Señal breve en esta salida. Si es la principal de una mezcla, también sonará en las copias.");
                }
                level.Send=v=>{
                    if(hub==null||submitted||!hub.SetVolume(id,v))return false;
                    if(draft.rememberLevels&&(primary||copy)){dirty=true;RefreshLink115();save.Text="Guardar y usar";}
                    return true;
                };
                card.Controls.Add(level);levels183[id]=level;
                var mute=Key(card,"Silenciar",11,42,88,32,()=>{
                    if(hub!=null&&!submitted)hub.ToggleMuted(id);
                });
                level.Tag=mute;
                if(!only){
                    bool included=primary||copy;
                    var add=Key(card,included?"Quitar":"Añadir",width-133,42,122,32,()=>Toggle183(id),included?0xe738:0xe710);
                    add.AccessibleName=(included?"Quitar de la mezcla · ":"Añadir a la mezcla · ")+title;
                    if(included)add.BackColor=SelectTone;
                }else Caption(card,physical?"Salida física":"Virtual",width-117,42,104,32,12,false,Dim);
            }
            foreach(string id in absent){
                string missing=id;
                var card=Region113(rows,0,y,width,60,Card);y+=65;
                Caption(card,"Salida desconectada · se recuperará al volver",15,10,450,40,14,false,Dim);
                Key(card,"Quitar",width-126,12,115,36,()=>{Edit();draft.targets=draft.targets.Where(t=>t!=missing).ToArray();Rebuild();});
            }
            if(y==0)Caption(rows,"Conecta unos altavoces o auriculares para empezar.",12,32,600,48,15,false,Dim);
            RefreshLevels183();
        }
    }
}
