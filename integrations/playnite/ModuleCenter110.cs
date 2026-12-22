using System;
using System.Collections.Generic;
using System.Linq;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // Only the auto-created filter IDs are managed. User presets are not
    // renamed, disabled or deleted when a catalog temporarily goes offline.
    void UpdateModuleTabs110(){
        var db=api.Database;
        var remote=Module110.PlatformKey(Module110.Remote);
        var known=new HashSet<Guid>(Module110.Systems.Select(Module110.PlatformKey));
        known.Add(remote);
        var used=new HashSet<Guid>(db.Games.Where(g=>!g.Hidden&&g.PlatformIds!=null).SelectMany(g=>g.PlatformIds));
        var changed=new List<FilterPreset>();
        foreach(var tab in db.FilterPresets){
            var filter=tab.Settings==null?null:tab.Settings.Platform;
            if(filter==null||filter.Ids==null||filter.Ids.Count!=1)continue;
            Guid system=filter.Ids[0];
            if(!known.Contains(system)||tab.Id!=Key("sys."+system))continue;
            bool visible=used.Contains(system)&&(system!=remote||modules110.Imports(Module110.Stream));
            if(tab.ShowInFullscreeQuickSelection==visible)continue;
            tab.ShowInFullscreeQuickSelection=visible;changed.Add(tab);
        }
        if(changed.Count>0)db.FilterPresets.Update(changed);
    }
    internal sealed partial class GameCenter {
        bool Client110 {get{return owner.modules110!=null&&owner.modules110.Imports(Module110.Stream);}}
        bool Has110(string module){return owner.modules110!=null&&owner.Available110(module);}
        void Configure110(string module,string id=null){
            if(Has110(module)&&Module110.Invoke(module,owner.modules110.handheld,"Configure",id))Close();
            else Hint62="Revisa la instalación del módulo en Luma.";
        }
        void Sync110(string module){
            if(!Has110(module)){Hint62="Añade este módulo desde el instalador de Luma.";return;}
            if(module==Module110.Stream&&!owner.Configured160()){Hint62="Vincula primero el escritorio en Configurar Moonlight.";return;}
            if(owner.refreshing110){Hint62="Ya hay una consulta en curso.";return;}
            owner.Refresh110(module,true);
            Hint62=module==Module110.Stream?"Actualizando el catálogo en segundo plano…":"Actualizando en segundo plano. Usa Y para ver los cambios.";
        }
        int streamObserved160;
        void ClientPage110(bool entering=true){
            if(entering)owner.AutoCatalog127(true);
            streamObserved160=owner.streamRevision160;
            displayed70=owner.shelf70;
            timer.Start();
            var games=displayed70==null?new List<Game70>():Filter90(owner.Rows120(displayed70.games),6);
            bool ready=Has110(Module110.Stream);
            Info("MOONLIGHT",Number70(games.Count,"juego","juegos"),
                "Juega en la portátil con la potencia del escritorio. El juego se ejecuta y se guarda en la PC anfitriona.","\uEC15");
            Note(!owner.Configured160()?"Vincula el escritorio en Configurar Moonlight.":owner.SyncText160());
            ClearList(Module110.Remote,"PC → Portátil");
            var recent=games.Where(x=>x.installed&&!x.downloading&&!String.IsNullOrEmpty(x.last)).OrderByDescending(x=>x.last,StringComparer.Ordinal).FirstOrDefault();
            if(recent!=null)Item("\uE768","Continuar jugando",recent.name,"Moonlight",()=>OpenShelf90(recent),Mint);
            if(games.Count>0){
                Item("\uE768","Explorar juegos",games.Count==1?games[0].name:"Abre una ficha y pulsa Jugar con Moonlight.",
                    "Colección",()=>{selected90=null;libraryFilter90=6;libraryPage90=0;Load(14);},Mint);
            }
            if(ready){
                Item("\uE72C","Actualizar juegos","Consulta la PC vinculada. Tu colección se conserva si está desconectada.","Actualizar",()=>Sync110(Module110.Stream),Blue);
                Item("\uE7F4","Configurar Moonlight","Vincula la PC y ajusta la calidad de la transmisión.","Configurar",()=>Configure110(Module110.Stream),Gold);
            }else Item("\uE713","Revisar instalación","Instala el cliente de transmisión para PC de mano desde Luma.","Volver",Close,Soft);
            Item("\uE72B","Volver a la biblioteca","","Volver",Close,Soft);
            Hint62="Y    Revisar catálogo     ·     El PIN se confirma en el anfitrión.";
            Select(0);
        }
    }
}
