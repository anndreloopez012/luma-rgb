using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Title160=NativeLibrary159.Entry;

partial class Luz {
    sealed partial class NativeView159 {
        readonly HashSet<string> pending160=new HashSet<string>(StringComparer.Ordinal);
        bool Remote160(Title160 e){return e!=null&&pending160.Contains(e.id);}
        int ActionCount160{get{return Remote160(Selected)?3:4;}}
        void Combine160(Title160[] local,Title160[] cloud){
            bool keepMore=More;
            string old=Selected==null||More?null:Selected.id;
            var ids=new HashSet<string>(local.Select(x=>x.id));
            pending160.Clear();
            var extra=cloud.Where(x=>x!=null&&!String.IsNullOrEmpty(x.name)&&ids.Add(x.id)&&pending160.Add(x.id)).ToArray();
            SetItems(local.Concat(extra).ToArray());
            if(keepMore&&Slots>10)PointAt(10);
            if(old!=null){
                int i=Array.FindIndex(visible,x=>x.id==old);
                if(i>=0&&(i<10||grid))PointAt(i);
            }
        }
        bool expanding160;
        int storeRevision160;
        Title160[] deferred160;
        async void ReadStores160(Title160[] local){
            int ticket=++storeRevision160;deferred160=null;expanding160=true;
            try{
                var remote=await Task.Run(()=>NativeStores160.Read(local,false));
                if(!IsDisposed&&ticket==storeRevision160)deferred160=remote;
            }catch{if(!IsDisposed)Say("No se pudo leer el catálogo de tiendas.");}
            finally{if(!IsDisposed&&ticket==storeRevision160){expanding160=false;Invalidate();}}
        }
        long afterInstall160=-1,installDeadline160;
        string waitingRoute160="";
        void AfterScan160(){
            if(waitingRoute160!=""){var request=waitingRoute160;waitingRoute160="";Go160(request);}
        }
        internal void Go160(string key){
            if(working160||migration159!=null)return;
            if(busy){waitingRoute160=key;return;}
            keyboard=false;detail=false;hoverTop=-1;Dismiss160();
            waitingRoute160="";
            if((key=="Store"||key=="Library")&&(expanding160||deferred160!=null)){waitingRoute160=key;return;}
            if(key=="Search"){Find();return;}
            if(key=="Friends"){OpenPage160("friends");return;}
            if(key=="Profile"){OpenPage160("players");return;}
            if(key=="Music"||key=="Orbit"){OpenPage160("media");return;}
            if(key=="Console"||key=="Native"){OpenPage160("options");return;}
            if(key=="Store"&&pending160.Count==0){OpenPage160("shops");return;}
            term="";grid=key=="Store"||key=="Library";
            Tab(grid?Math.Max(0,Array.IndexOf(groups,key=="Store"?"Por instalar":"Todos")):0);
        }

        sealed class MenuChoice160 {
            internal string title,note;
            internal int icon;
            internal Action run;
            internal NativeCommunity160.Item social;
            internal bool locked;
        }
        readonly List<MenuChoice160> menu160=new List<MenuChoice160>();
        readonly Dictionary<string,string> stats160=new Dictionary<string,string>();
        string page160="",caption160="",hint160="",reader160="";
        int row160,epoch160,readerLine160,progress160=-1,guideRow160;
        long start160,refresh160;
        bool fetching160,working160;
        string Summary160(Title160 item,string basic){
            string value;
            if(stats160.TryGetValue(item.id,out value))basic=value;
            var time=Elapsed160(item.id);
            if(time>0)basic="En Luma  "+Duration160(time)+"      ·      "+basic;
            return basic;
        }
        void ReleasePage160(){epoch160++;DisposeIcons160();}
        bool TickPage160(){
            long now=watch.ElapsedMilliseconds;
            if(deferred160!=null&&!busy&&page160==""&&migration159==null&&!keyboard&&!detail&&hoverTop<0){
                var remote=deferred160;deferred160=null;
                Combine160(app.nativeList159,remote);AnnounceShelf160();
            }
            if(!expanding160&&deferred160==null&&!busy&&page160==""&&migration159==null&&!keyboard&&!detail){
                AfterScan160();
                if(reviewKey160!=""){var key=reviewKey160;reviewKey160="";ReviewFromHub160(key);}
            }
            if(!expanding160&&afterInstall160>0&&now>=afterInstall160&&page160==""&&!busy&&!detail&&!keyboard&&migration159==null){
                afterInstall160=now>=installDeadline160?-1:now+30000;
                if(!preview)Scan();
            }
            if(page160=="")return false;
            if((page160=="friends"||page160=="awards")&&!fetching160&&!working160&&now>=refresh160&&!preview){
                refresh160=now+30000;LoadCommunity160(true);
            }
            return fetching160||working160||!quiet129&&now-start160<240;
        }
        void Row160(int icon,string title,string note,Action run){
            menu160.Add(new MenuChoice160{icon=icon,title=title??"",note=note??"",run=run});
        }
        readonly Stack<KeyValuePair<string,int>> trail160=new Stack<KeyValuePair<string,int>>();
        void Dismiss160(bool clear=true){
            if(clear)trail160.Clear();
            epoch160++;page160="";fetching160=false;menu160.Clear();reader160="";
            row160=0;progress160=-1;gesture.Reset();Invalidate();
        }
        void PageBack160(){
            if(working160)return;
            if(trail160.Count>0){
                var back=trail160.Pop();OpenPage160(back.Key,true);Choose160(back.Value);return;
            }
            if(page160=="article"){OpenPage160("guides",true);return;}

            Dismiss160();
        }
        void PageInput160(Keys k){
            if(k==Keys.Escape||k==Keys.Back){PageBack160();return;}
            if(fetching160||working160)return;
            if(page160=="article"){
                if(k==Keys.Down||k==Keys.PageDown)ScrollArticle160(1);
                if(k==Keys.Up||k==Keys.PageUp)ScrollArticle160(-1);
                return;
            }
            if((k==Keys.Y||k==Keys.F5)&&(page160=="friends"||page160=="awards"||page160=="guides")){
                OpenPage160(page160);return;
            }
            if(menu160.Count==0)return;
            if(k==Keys.Up||k==Keys.Down||k==Keys.Left||k==Keys.Right||k==Keys.PageUp||k==Keys.PageDown){
                var delta=k==Keys.Up?-1:k==Keys.Down?1:k==Keys.PageUp||k==Keys.Left?-5:5;
                Choose160(row160+delta);return;
            }
            if(k==Keys.Enter||k==Keys.Space)Invoke160(row160);
        }
        void Choose160(int i){
            row160=Math.Max(0,Math.Min(i,menu160.Count-1));
            WarmIcons160();Invalidate();
        }
        void Invoke160(int i){
            if(i<0||i>=menu160.Count||working160||fetching160)return;
            Choose160(i);var option=menu160[i];
            if(option.run!=null)option.run();
            else if(option.note!=""){hint160=option.note;Invalidate();}
        }
        void OpenPage160(string name,bool back=false){
            if(working160)return;
            var game=More?null:Selected;
            if(game==null&&(name=="game"||name=="awards"||name=="install"||name=="guides"||name=="media"))name="options";
            if(!back&&page160!=""&&page160!=name)trail160.Push(new KeyValuePair<string,int>(page160,row160));
            Dismiss160(false);page160=name;start160=watch.ElapsedMilliseconds;
            hint160="";caption160="";readerLine160=0;
            if(name=="game"){
                caption160="Tu partida";
                hint160=Summary160(game,Remote160(game)?"En tu biblioteca":"Instalado en este equipo");
                History159 historic;
                if(order.history.TryGetValue(game.id,out historic)&&!stats160.ContainsKey(game.id))hint160="Al importar   ·   "+historic.Caption();
                Row160(Remote160(game)?0xe896:0xe768,Remote160(game)?"Instalar":"Jugar",game.source,()=>{Dismiss160();Launch();});
                Row160(0xe7c1,"Logros","Progreso e insignias disponibles",()=>OpenPage160("awards"));
                if(game.source=="Steam"&&SteamId160(game.token))
                    Row160(0xe736,"Guías","Buscar en Steam Community en español",()=>OpenPage160("guides"));
                Row160(0xe714,"Tráilers y ambiente",MediaLabel160,()=>OpenPage160("media"));
                if(!Remote160(game))Row160(0xe945,"Energía por juego","Configurar un perfil para este título",()=>{Dismiss160();OpenEnergyForSelected159();});
                Row160(0xe716,"Amigos y Discord","Ver contactos y actividad",()=>OpenPage160("friends"));
                if(game.source=="Local")Row160(0xe74d,"Quitar de mi biblioteca","Se conserva el ejecutable original",()=>OpenPage160("remove"));
            }else if(name=="remove"){
                caption160="Quitar acceso";hint160="Solo se elimina el acceso de Luma.";
                Row160(0xe72b,"Cancelar","Conservar el juego",PageBack160);
                Row160(0xe74d,"Quitar de la lista",game.name,()=>{if(preview)return;string why=NativeLibrary159.RemoveLocal(game);Dismiss160();if(why=="")Scan();else Say(why);});
            }else if(name=="media"){
                caption160="Tráilers y ambiente";hint160="La reproducción se detiene al cambiar de ventana o entrar a jugar.";
                Row160(0xe714,MediaLabel160,"Cambiar modo. Steam recibe IP, país e ID del juego al consultar.",()=>{if(!preview){CycleMedia160();OpenPage160("media");}});
                Row160(0xe8b7,"Elegir MP4 local","Asociar un vídeo propio con este juego",()=>{if(!preview){PickTrailer160();OpenPage160("media");}});
                Row160(0xe74d,"Olvidar vídeo","El archivo de tu disco se conserva",()=>{if(!preview){ClearTrailer160();OpenPage160("media");}});
            }else if(name=="install"||name=="confirm"||name=="xbox"){
                bool xbox=name=="xbox";
                caption160=name=="install"?"Instalación":xbox?"Descargar en Xbox":"Confirmar instalación";
                hint160=NativeStores160.Describe(game);
                if(name=="install"){
                    if(NativeStores160.CanInstall(game))Row160(0xe896,"Continuar con "+game.source,NativeStores160.Status(game),()=>OpenPage160("confirm"));
                    if(game.source=="Xbox")Row160(0xe896,"Instalar mediante Windows","Si el paquete está disponible para tu cuenta",()=>OpenPage160("xbox"));
                    Row160(0xe72c,"Actualizar biblioteca","Comprobar si el juego ya está instalado",()=>{Dismiss160();Scan();});
                    Row160(0xe72b,"Volver","Cerrar esta ficha",()=>Dismiss160());
                }else{
                    Row160(0xe72b,"Cancelar","Volver sin iniciar la instalación",PageBack160);
                    Row160(0xe896,xbox?"Solicitar descarga":"Abrir solicitud en "+game.source,
                        xbox?"Usa la unidad configurada por Windows":"El cliente puede solicitar cuenta, ubicación o licencia.",()=>RequestInstall160(game,xbox));
                }
            }else if(name=="options"){
                caption160="Tu consola";hint160="Biblioteca y ajustes de Luma";
                Row160(0xe8f1,"Biblioteca completa",all.Length+" títulos   ·   "+pending160.Count+" por instalar",()=>Go160("Library"));
                Row160(0xe7bf,"Tiendas y descargas","Seleccionar un juego para instalar",()=>OpenPage160("shops"));
                Row160(0xe77b,"Jugadores",PlayerName160,()=>OpenPage160("players"));
                Row160(0xe716,"Amigos y Discord","Conexiones y actividad",()=>OpenPage160("friends"));
                Row160(0xe713,"Ajustes rápidos","Luces, sonido, mando y rendimiento",()=>{Dismiss160();if(!preview)app.Panel154(true);});
                if(offerImport159)Row160(0xe896,"Importar","Traer compras e historial local",()=>{Dismiss160();ReadImport159();});
                Row160(0xe7f4,"Volver al escritorio","Luma seguirá activa en segundo plano",()=>{if(!preview)Close();});
            }else if(name=="shops"){
                caption160="Tiendas";hint160="Tus colecciones locales. Las tiendas comprueban la licencia al instalar.";
                if(pending160.Count>0)Row160(0xe896,"Por instalar",pending160.Count+" títulos",()=>Go160("Store"));
                if(offerImport159)Row160(0xe896,"Importar biblioteca","Ver coincidencias antes de copiar",()=>{Dismiss160();ReadImport159();});
                foreach(var store in new[]{"Steam","Epic","GOG","Xbox"}){
                    var shop=store;int bucket=Array.IndexOf(groups,shop);
                    if(bucket<0)continue;
                    var total=all.Count(e=>e.source==shop);
                    Row160(0xe7bf,shop,total+" títulos   ·   "+all.Count(e=>e.source==shop&&Remote160(e))+" por instalar",
                        ()=>{Dismiss160();term="";grid=true;Tab(bucket);});
                }
                Row160(0xe72c,"Actualizar","Volver a leer las instalaciones en esta PC",()=>{Dismiss160();Scan();});
            }else if(name=="players")Players160();
            else if(name=="guides"){caption160="Guías";if(!preview)Guides160(game,null);}
            else if(name=="awards"||name=="friends"){
                caption160=name=="friends"?"Amigos y Discord":"Logros";
                if(!preview)LoadCommunity160(false);
            }
            Invalidate();
        }
        static bool SteamId160(string value){
            uint number;return UInt32.TryParse(value,out number)&&number>0&&number.ToString()==value;
        }
        async void RequestInstall160(Title160 item,bool xbox){
            if(preview||working160||!Remote160(item))return;
            if(xbox){Dismiss160();Say("Windows procesará la descarga en segundo plano.");}
            else{working160=true;hint160="Comprobando la instalación y el cliente…";}
            string result;
            try{result=await Task.Run(()=>xbox?NativeStores160.DownloadXbox(item):NativeStores160.Install(item));}
            catch{result="No se pudo completar la solicitud.";}
            if(IsDisposed)return;
            if(xbox){
                if(!String.IsNullOrWhiteSpace(result)){Say(result);return;}
                Say("Paquete instalado. Actualizando…");
                afterInstall160=installDeadline160=watch.ElapsedMilliseconds+200;return;
            }
            working160=false;
            if(!String.IsNullOrWhiteSpace(result)){hint160=result;Choose160(0);return;}
            Dismiss160();Say("Solicitud enviada a "+item.source+". Verificaremos la instalación.");
            afterInstall160=watch.ElapsedMilliseconds+12000;installDeadline160=afterInstall160+30*60000;
        }
    }
}
