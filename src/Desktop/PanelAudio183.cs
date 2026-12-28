using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    sealed partial class Sheet154 {
        bool AudioPage183{get{return RightSide&&(page=="audio"||page=="audioProfiles");}}
        AudioProfiles113.View audio183;
        int outputOffset183,profileOffset183;
        long refreshAudio183;

        void OpenAudio183(){
            outputOffset183=profileOffset183=0;
            if(!preview&&app.audioHub113!=null){
                app.audioHub113.Refresh();
                refreshAudio183=clock.ElapsedMilliseconds+1900;
            }
            Sub("audio");
        }
        void AudioTick183(long now){
            if(preview||app.audioHub113==null)return;
            if(now>=refreshAudio183){
                // Refresh on this page only. Do not change the full editor's
                // visibility flag or request application routing data here.
                app.audioHub113.Refresh();
                refreshAudio183=now+1900;
            }
            if(!ReferenceEquals(audio183,app.audioHub113.Snapshot))Populate(entries[selected].id);
        }
        void ApplyAudio183(string id){
            if(preview)return;
            var hub=app.audioHub113;
            if(hub==null||!hub.Snapshot.profiles.Any(x=>x.id==id)){Notify("La salida ya no está disponible");return;}
            if(hub.Busy){Notify("Espera a que termine el cambio");return;}
            hub.Select(id);
            Notify("Cambiando salida…");
        }
        void Level183(MirrorAudio113.Endpoint output,int? value,int delta){
            if(output.Volume<0){Notify("Este dispositivo controla su volumen");return;}
            if(preview)return;
            var hub=app.audioHub113;
            if(hub==null||!hub.Snapshot.outputs.Any(o=>o.Id==output.Id)){Notify("Salida desconectada");return;}
            // Relative changes accumulate on the worker even with rapid D-pad repeats.
            bool accepted=value.HasValue?hub.SetVolume(output.Id,value.Value):
                delta!=0?hub.AdjustVolume(output.Id,delta):hub.ToggleMuted(output.Id);
            if(!accepted)Notify("No se pudo ajustar esta salida");
        }
        static int AudioOffset183(int count,int offset,int size,int index){
            return Math.Max(0,Math.Min(index>=0?index:offset,count-1)/size*size);
        }
        void AudioRows183(string focus){
            if(!preview)audio183=app.audioHub113==null?null:app.audioHub113.Snapshot;
            var state=audio183??new AudioProfiles113.View();
            if(page=="audioProfiles"){
                var saved=state.profiles.Where(x=>x.id=="system"||AudioProfiles113.Custom(x.id)).ToArray();
                profileOffset183=AudioOffset183(saved.Length,profileOffset183,6,Array.FindIndex(saved,x=>"audio."+x.id==focus));
                foreach(var profile in saved.Skip(profileOffset183).Take(6)){
                    string id=profile.id;
                    bool current=id==state.active;
                    Add("audio."+id,id=="system"?0xe7f4:0xe8f1,id=="system"?"Seguir Windows":profile.name,
                        current?"En uso":id=="system"?"Usar la salida del sistema":profile.targets.Length>0?
                        (profile.targets.Length+1)+" salidas":"Una salida",()=>ApplyAudio183(id),null,current);
                }
                if(saved.Length>6)Add("moreProfiles",0xe8ab,"Más perfiles",
                    (profileOffset183+1)+"–"+Math.Min(saved.Length,profileOffset183+6)+" de "+saved.Length,
                    ()=>{profileOffset183=profileOffset183+6<saved.Length?profileOffset183+6:0;Sub("audioProfiles");});
            }else{
                var single=state.profiles.Where(x=>x.id.StartsWith("o",StringComparison.Ordinal)&&
                    state.outputs.Any(o=>o.Id==x.main&&AudioProfiles113.Physical(o.Name))).ToArray();
                int size=single.Length>5?4:5;
                outputOffset183=AudioOffset183(single.Length,outputOffset183,size,Array.FindIndex(single,x=>"audio."+x.id==focus));
                foreach(var profile in single.Skip(outputOffset183).Take(size)){
                    string id=profile.id;
                    var output=state.outputs.First(o=>o.Id==profile.main);
                    bool secondary=state.links.Any(link=>link.id==output.Id);
                    Add("audio."+id,output.Muted?0xe74f:0xe767,profile.name,
                        output.Default?"Principal":secondary?"Copia":"",()=>ApplyAudio183(id),
                        direction=>Level183(output,null,direction*2),output.Default||secondary);
                    entries[entries.Count-1].output=output;
                }
                if(single.Length>size)Add("moreOutputs",0xe8ab,"Más salidas",
                    (outputOffset183+1)+"–"+Math.Min(single.Length,outputOffset183+size)+" de "+single.Length,
                    ()=>{outputOffset183=outputOffset183+size<single.Length?outputOffset183+size:0;Sub("audio");});
                if(state.profiles.Any(x=>x.id=="all"))
                    Add("audio.all",0xe9e9,"Todas las salidas",single.Length+" dispositivos físicos",
                        ()=>ApplyAudio183("all"),null,state.active=="all"&&!state.warning);
                var active=state.profiles.FirstOrDefault(x=>x.id==state.active);
                Add("audioProfiles",0xe8f1,"Perfiles",active==null?"Seguir Windows":active.id=="system"?"Windows":active.name,
                    ()=>{profileOffset183=0;Sub("audioProfiles");});
            }
            Add("audioFull",0xe713,"Audio completo","Combinar salidas y asignar aplicaciones",()=>Wide(app.OpenAudio113));
        }
        bool AudioKey183(Keys key,Entry entry){
            if(page=="audioProfiles"&&(key==Keys.Escape||key==Keys.Back||key==Keys.Right)){
                page="audio";note="";Populate("audioProfiles");Animate();return true;
            }
            if(key!=Keys.Y||entry.output==null)return false;
            Run(()=>Level183(entry.output,null,0));return true;
        }
        void AudioSummary183(Graphics g){
            var here=entries[selected];
            var output=here.output;
            if(output!=null&&output.Volume>=0){
                Badge(g,"Y",280,96,0xffd682);
                Label(g,output.Muted?"Activar":"Silenciar",313,96,91,16,0xffd682,true,1);
            }
            string tip=page=="audioProfiles"?"A  ·  Aplicar perfil":output!=null&&output.Volume<0?"Volumen controlado por el dispositivo":
                "← →  Volumen    ·    A  Solo esta salida";
            if(page=="audio"&&output==null)tip=here.id=="audio.all"?"Duplica la mezcla sin igualar los volúmenes":
                here.id=="audioFull"?"Personaliza la mezcla y guarda perfiles":"Elige una salida o ajusta tu mezcla";
            bool warning=audio183!=null&&audio183.warning;
            if(warning)tip=audio183.message;
            Label(g,tip,21,136,384,16,warning?0xffc88b:Gray);
        }
        const float audioX183=93,audioWidth183=206;
        void AudioCell183(Graphics g,Entry item,float mid,int fg,bool current){
            var output=item.output;
            int tone=output.Muted?0xffc88b:item.active?Aqua:Blue;
            string state=output.Muted?"Silencio":item.sub;
            float available=state==""?310:216;
            float size=large129?19:17;
            using(var font=new Font("Segoe UI Semibold",size,FontStyle.Regular,GraphicsUnit.Pixel)){
                float measured=g.MeasureString(item.title,font).Width;
                if(measured>available)size=Math.Max(14,size*available/measured);
            }
            Label(g,item.title,79,mid-12,available,size,fg,true);
            if(state!="")Label(g,state,297,mid-12,90,14,tone,true,-1);
            if(output.Volume<0){
                Label(g,"Volumen del dispositivo",80,mid+12,303,14,Gray);return;
            }
            float y=mid+12;
            float amount=audioWidth183*Math.Max(0,Math.Min(100,output.Volume))/100f;
            Block(g,audioX183,y-2.5f,audioWidth183,5,2.5f,0x3a5068);
            if(amount>0)Block(g,audioX183,y-2.5f,amount,5,2.5f,tone,output.Muted?95:235);
            Block(g,audioX183+amount-4,y-4,8,8,4,current?White:tone);
            if(current){
                Symbol(g,0xe76b,audioX183-12,y,10,tone);
                Symbol(g,0xe76c,audioX183+audioWidth183+12,y,10,tone);
            }
            Label(g,output.Volume+" %",322,y,65,16,tone,true,-1);
        }
        bool AudioHit183(PointF point,int at){
            if(point.Y>78&&point.Y<116&&point.X>=272&&point.X<=404&&entries[selected].output!=null){
                Navigate(Keys.Y);return true;
            }
            if(at<0||entries[at].output==null)return false;
            Choose(at);
            var entry=entries[at];
            if(point.X<76){Navigate(Keys.Y);return true;}
            if(point.Y<First+at*Pitch+(Pitch-7)/2)return false;
            if(point.X<audioX183||point.X>audioX183+audioWidth183){
                Run(()=>entry.adjust(point.X<audioX183?-1:1));return true;
            }
            int value=(int)Math.Round(100*(point.X-audioX183)/audioWidth183);
            Run(()=>Level183(entry.output,value,0));
            return true;
        }
    }
}
