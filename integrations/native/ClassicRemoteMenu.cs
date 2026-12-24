using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

internal static partial class ClassicRemote {
    // Each remote card's opaque ID includes both desktop and title. These
    // choices live with the preview only, independently of Moonlight's global
    // settings. Missing or invalid preferences inherit the client's profile.
    sealed class PadOption {
        public string card{get;set;}
        public bool? independent{get;set;}
    }
    static string PadFile(Game game){
        if(!Streamed(game)||!Regex.IsMatch(game.id??"",@"\Astream_[a-f0-9]{32}\z"))throw new InvalidDataException();
        return Path.Combine(Preview,"moon-pads-"+game.id+".json");
    }
    static bool? PadMode(PadOption pref,Game game){
        return pref!=null&&Streamed(game)&&pref.card==game.id?pref.independent:null;
    }
    internal static bool? IndependentControllers(Game game){
        try{return PadMode(Load<PadOption>(PadFile(game),512),game);}
        catch{return null;}
    }
    internal static void SetControllers(Game game,bool? independent){
        WriteStaged(PadFile(game),new PadOption{card=game.id,independent=independent});
    }
    sealed class Saves {
        public string root{get;set;}
        public string volume{get;set;}
    }
    static bool SaveReady(Saves prefs,IEnumerable<string> roots,Func<string,string> marker){
        if(prefs==null||String.IsNullOrEmpty(prefs.root))return true;
        if(!Regex.IsMatch(prefs.volume??"",@"\A[a-fA-F0-9]{32}\z")||
           !Regex.IsMatch(prefs.root,@"\A[a-zA-Z]:\\[^\\:]")||prefs.root.IndexOf(':',2)>=0||
           !String.Equals(Path.GetFullPath(prefs.root),prefs.root,StringComparison.OrdinalIgnoreCase))return false;
        string relative=prefs.root.Substring(3);
        return roots.Count(d=>String.Equals(marker(Path.Combine(d,relative,".luma-volume")),prefs.volume,StringComparison.OrdinalIgnoreCase))==1;
    }
    internal static bool Emulator(Game game){return game!=null&&game.id!=null&&game.id.StartsWith("emu_",StringComparison.Ordinal)&&Library.Emu.Token(game.id.Substring(4));}
    static string Missing(Edition110 edition,bool script,bool index,bool volume){
        if(!edition.Has("emulators"))return "Activa Emuladores en los módulos de Luma.";
        if(!script)return "Falta el módulo de emulación. Revisa la instalación de Luma.";
        if(!index)return "No hay catálogo. Configura las carpetas de tus consolas.";
        if(!volume)return "Conecta únicamente la unidad de partidas elegida y vuelve a intentarlo.";
        return "";
    }
    internal static string EmulatorState(){
        var edition=Edition110.Read();
        try{
            bool script=Library.LocalFile(Path.Combine(Root,"Emulators110.ps1"),1<<20);
            bool index=Library.LocalFile(Path.Combine(Root,"emulators.json"),12<<20);
            var file=Path.Combine(Root,"saves.json");
            var saved=File.Exists(file)?Load<Saves>(file,MaxCatalog):null;
            var drives=DriveInfo.GetDrives().Where(d=>(d.DriveType==DriveType.Fixed||d.DriveType==DriveType.Removable)&&d.IsReady).Select(d=>d.RootDirectory.FullName);
            return Missing(edition,script,index,SaveReady(saved,drives,f=>Library.LocalFile(f,64)?File.ReadAllText(f).Trim():null));
        }catch{return "No se pudo confirmar la carpeta de partidas. Revisa el volumen elegido en Luma.";}
    }
    static string StartEmulator(Game game){
        if(!Emulator(game))return "Esta consola no está disponible.";
        string error=EmulatorState();
        if(error!="")return error;
        try{
            // Reload the four emulator indexes once. Looking up one console
            // title must not rescan all PC stores twice or reuse a stale delegate.
            var items=new List<Game>();
            Library.Emu.Append(items,game.id.Substring(4));
            var found=Library.Resolve(items,game);
            if(found==null||found.start==null)return "Falta el motor o archivo del juego. Revisa el volumen y las carpetas de la consola.";
            return found.start();
        }catch{return "No se pudo validar la consola. Actualiza su catálogo.";}
    }
    // Compact fixed-slot navigation protocol from Workspace116. Never create
    // or change settings in a missing companion or launch a second instance.
    internal static bool OpenModule(int slot){
        if(slot<0||slot>2)return false;
        try{
            using(var map=MemoryMappedFile.OpenExisting(@"Local\LumaPC.Nav116",MemoryMappedFileRights.Write))
            using(var signal=EventWaitHandle.OpenExisting(@"Local\LumaPC.NavSignal116",System.Security.AccessControl.EventWaitHandleRights.Modify))
            using(var data=map.CreateViewAccessor(0,17,MemoryMappedFileAccess.Write)){
                data.WriteArray(1,Guid.Empty.ToByteArray(),0,16);data.Write(0,(byte)(slot+1));
                return signal.Set();
            }
        }catch{return false;}
    }
    internal static bool ConsoleGame(Game g){return Emulator(g);}
}

internal sealed partial class ClassicHost {
    bool fetchingRemote;
    readonly Dictionary<string,bool?> labControllers=new Dictionary<string,bool?>();
    void RemoteControllersRow(Game game){
        int pos=tools.Count;
        bool? mode;
        if(test)labControllers.TryGetValue(game.id,out mode);
        else mode=ClassicRemote.IndependentControllers(game);
        string caption=mode==null?"Según Moonlight":mode.Value?"Independientes":"Un mando";
        string title=menu=="modules"?"   ·   "+game.name:"";
        Row("Mandos   ·   "+caption+title,()=>{
            if(disposed||pending||!all.Contains(game))return;
            bool? next=mode==null?true:mode.Value?false:(bool?)null;
            try{
                if(test)labControllers[game.id]=next;
                else ClassicRemote.SetControllers(game,next);
            }catch{Announce("No se pudo guardar la opción de mandos.");return;}
            Tools(menu);MoveTool(pos);
        });
    }
    void ModuleRows(){
        var edition=test?new Edition110("handheld","stream,emulators,saves"):Edition110.Read();
        var emulated=all.Where(ClassicRemote.ConsoleGame).ToArray();
        var streaming=all.Where(ClassicRemote.Streamed).ToArray();
        if(edition.handheld&&edition.Has("stream")){
            if(streaming.Length>0)Row("Juegos en streaming   ·   "+streaming.Length,()=>OpenGrid(Collection(ClassicRemote.Platform),0,ClassicRemote.Platform,false));
            Row(fetchingRemote?"Sincronizando…":"Sincronizar con el escritorio",SyncRemote);
            Row("Moonlight   ·   Equipo y calidad",()=>RemotePage(0));
            var selected=details.Active?target:grid.Active?grid.Current:chosen;
            if(ClassicRemote.Streamed(selected))RemoteControllersRow(selected);
        }else if(edition.Has("stream")){
            var game=details.Active?target:grid.Active?grid.Current:chosen;
            if(ClassicRemote.Publishable(game)){
                bool picked=!test&&ClassicRemote.Selected(game);
                Row(picked?"Quitar de mi selección":"Elegir para transmitir",()=>StageRemote(game,picked));
            }
            Row("Preparar catálogo del servidor",ExportRemote);
            Row("Vista previa   ·   Playnite a Luma",PreviewLibrary);
        }else Row("Streaming   ·   Ver configuración",()=>RemotePage(0));
        if(edition.Has("emulators")){
            foreach(var ids in emulated.GroupBy(x=>x.source).OrderBy(x=>x.Key)){
                string name=ids.Key;
                Row(name+"   ·   "+ids.Count(),()=>OpenGrid(Collection(name),0,name,false));
            }
            Row("Revisar consolas y partidas",CheckEmulated);
            Row("Actualizar biblioteca",()=>{ClosePanel();Refresh();});
        }
        Row("Emuladores   ·   Gestionar",()=>RemotePage(1));
        if(edition.Has("saves"))Row("Partidas portátiles",()=>RemotePage(2));
    }
    void RemotePage(int slot){
        ClosePanel();
        if(!test&&!ClassicRemote.OpenModule(slot))Announce("Abre Luma Hub para gestionar los módulos.");
    }
    async void CheckEmulated(){
        ClosePanel();
        if(test||disposed)return;
        string error=await Task.Run((Func<string>)ClassicRemote.EmulatorState);
        if(disposed)return;
        int count=all.Count(ClassicRemote.ConsoleGame);
        Announce(error!=""?error:count==0?"Sin juegos disponibles. Comprueba las carpetas y los motores.":count+" juegos detectados. Unidad de partidas disponible.");
    }
    async void SyncRemote(){
        if(test||fetchingRemote||disposed||pending)return;
        ClosePanel();fetchingRemote=true;Announce("Actualizando juegos de Moonlight…");
        try{
            string result=await Task.Run((Func<string>)ClassicRemote.Sync);
            if(disposed)return;
            Refresh();Notice(result);
        }catch{if(!disposed)Announce("Se conserva la lista anterior.");}
        finally{fetchingRemote=false;}
    }
    void StageRemote(Game game,bool selected){
        ClosePanel();
        if(test||disposed)return;
        try{
            ClassicRemote.Stage(game,!selected);
            Announce(selected?"Se quitó de la selección local.":"En la selección local. El servidor sigue igual.");
        }catch{Announce("No se pudo guardar la selección.");}
    }
    async void PreviewLibrary(){
        ClosePanel();
        if(test||disposed)return;
        bool prepared=false;
        try{prepared=await Task.Run((Func<bool>)ClassicRemote.ExportLibraryProposal);}catch{}
        if(!disposed)Announce(prepared?"Propuesta de biblioteca guardada en Preview. El servidor sigue igual.":
            "Sin entrada estándar única de Playnite. El servidor sigue igual.");
    }
    void ExportRemote(){
        ClosePanel();
        if(test||disposed)return;
        try{int count=ClassicRemote.Export(all);Announce(count+" títulos preparados en Preview. El servidor sigue sin cambios.");}
        catch{Announce("Comprueba que la selección sigue disponible y que usas Luma integrado.");}
    }
}
