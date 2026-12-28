using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Web.Script.Serialization;
using Library=NativeLibrary159;
using Order=Luz.NativeOrder159;

// Local seat numbers persist across changes of controller identity.
// A guest's edits never replace the first player's library.
internal sealed partial class ClassicHost {
    static readonly string[] Worlds={"Aurora","Marte","Saturno","Orión","Neptuno","Eclipse","Venus","Luna"};
    static readonly string[] Tints={"#6DF6D8","#FF9788","#FFCA70","#C8A4FF","#79C7FF","#FF92C8","#BDEA88","#D9DEFE"};
    static readonly string[] Symbols={"\uE753","\uE706","\uE909","\uE734","\uE774","\uE91F","\uE945","\uE708"};
    public sealed class Options {
        public int seat;
        public bool labels;
        public bool? ambient;
        public int? intro;
        public bool[] favoritesFirst=new bool[8],localOnly=new bool[8];
        public int[] avatars=Enumerable.Range(0,8).ToArray();
        public bool Valid(){return localOnly!=null&&localOnly.Length==8&&favoritesFirst!=null&&favoritesFirst.Length==8&&(!intro.HasValue||intro>=0&&intro<=2)&&seat>=0&&seat<8&&avatars!=null&&avatars.Length==8&&avatars.All(i=>i>=0&&i<8);}
    }
    Options prefs=new Options();
    readonly Dictionary<int,Order> sandbox=new Dictionary<int,Order>();
    static string labProfileHome;
    static string PlayerHome{get{return labProfileHome??Home;}}
    bool MemoryProfiles{get{return test&&labProfileHome==null;}}
    string PrefsPath{get{return Path.Combine(PlayerHome,"players.json");}}
    // A valid profile can be damaged, replaced or removed by another process
    // after startup. A later favorite or time credit must not overwrite it.
    readonly Dictionary<string,string> profileVersions=new Dictionary<string,string>();
    static string ProfileContents(string path,int limit){
        if(!File.Exists(path))return null;
        if(!Library.LocalFile(path,limit))throw new InvalidDataException();
        return File.ReadAllText(path);
    }
    string ReadProfileText(string path,int limit){
        string text=ProfileContents(path,limit);
        profileVersions[path]=text==null?null:Library.NativeHash(text);
        return text;
    }
    void WriteProfileText(string path,string json,int limit){
        if(readOnly||MemoryProfiles||!Library.LocalFolder(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')))throw new IOException();
        Directory.CreateDirectory(PlayerHome);
        if(!Library.LocalFolder(PlayerHome))throw new IOException();
        string before;
        profileVersions.TryGetValue(path,out before);
        var current=ProfileContents(path,limit);
        if(before!=(current==null?null:Library.NativeHash(current)))throw new IOException("Profile changed on disk");
        Smart115.Atomic(path,json);
        profileVersions[path]=Library.NativeHash(json);
    }
    void LoadProfileState(){
        try{ReadProfiles();LoadPlayer();}
        catch{readOnly=true;Announce("Perfil ilegible. Se conserva el archivo original.");}
    }
    void ReadProfiles(){
        if(MemoryProfiles)return;
        var text=ReadProfileText(PrefsPath,4096);
        if(text==null)return;
        var saved=new JavaScriptSerializer().Deserialize<Options>(text);
        if(saved==null||!saved.Valid())throw new InvalidDataException();
        prefs=saved;player=prefs.seat;
        surface.Resources["LumaCategoryMode"]=prefs.labels?"Nombres":"Iconos";
    }
    bool SaveProfiles(){
        if(MemoryProfiles)return true;
        if(readOnly||!prefs.Valid())return false;
        try{
            WriteProfileText(PrefsPath,new JavaScriptSerializer().Serialize(prefs),4096);
            return true;
        }catch{return false;}
    }
    void SwitchPlayer(int seat){
        if(seat<0||seat>7||player==seat){ClosePanel();return;}
        if(installs.Running||installs.Active){Announce("Termina la solicitud de instalación antes de cambiar de jugador.");return;}
        if(pending||timed!=""){ClosePanel();Announce("Termina la sesión de juego para cambiar de jugador.");return;}
        if(loading){Announce("Termina la actualización de la biblioteca para cambiar de jugador.");return;}
        if(MemoryProfiles)sandbox[player]=order;
        var prior=player;var before=order;
        try{
            player=seat;
            if(MemoryProfiles){if(!sandbox.TryGetValue(player,out order))order=new Order();}else LoadPlayer();
            prefs.seat=seat;
            if(!SaveProfiles())throw new IOException();
        }catch{
            player=prior;prefs.seat=prior;order=before;
            ClosePanel();Announce("No se pudo cambiar el perfil. Se conserva el jugador anterior.");return;
        }
        // Imported store cards are private to their player slot. Discard
        // the prior remote set before the new profile is shown.
        bool reload=!test&&(NativeStores160.HasPortable185(prior)||NativeStores160.HasPortable185(player)||
            NativeStores160.HasExports186(prior)||NativeStores160.HasExports186(player));
        if(reload)all=all.Where(g=>g.start!=null).ToArray();
        if(!test)installs.Observe183(player,PlayerHome,all);
        ++awardTicket;
        queried177.Clear();
        details.DisposeActivity();NativeCommunity160.ResetSocial186();
        positions.Clear();grid.Close();details.Close();target=null;
        ClosePanel();Category(0);Publish();
        if(reload)Refresh();
    }
    void PlayerList(bool picking){
        for(int i=0;i<8;i++){
            int index=i;
            int avatar=picking?index:prefs.avatars[i];
            string title=(picking?"":"J"+(index+1)+"   ·   ")+Worlds[avatar];
            bool current=picking?avatar==prefs.avatars[player]:index==player;
            Row(title+(current?"   ·   Activo":""),()=>{
                if(!picking){SwitchPlayer(index);return;}
                var prev=prefs.avatars[player];
                prefs.avatars[player]=index;
                if(!SaveProfiles()){
                    prefs.avatars[player]=prev;ClosePanel();Announce("No se pudo guardar el avatar.");return;
                }
                Tools("players");MoveTool(player);
            });
            var slot=tools.Last();
            var name=(TextBlock)slot.Content;slot.Content=null;
            var strip=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            var sky=new Grid{Width=74,Height=49,Margin=new Thickness(0,0,16,0)};
            var ring=new System.Windows.Shapes.Ellipse{Width=73,Height=17+avatar,Stroke=Ink(Tints[avatar]),StrokeThickness=1.7,
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-21+5*avatar)};
            sky.Children.Add(ring);
            sky.Children.Add(new Border{Width=43,Height=43,CornerRadius=new CornerRadius(22),
                Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(Tints[avatar]),Color.FromRgb(16,27,57),63+avatar*17),
                Child=new TextBlock{Text=Symbols[avatar],FontFamily=new FontFamily("Segoe MDL2 Assets"),Foreground=Brushes.White,
                    HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,FontSize=19}});
            name.FontSize=24;
            strip.Children.Add(sky);strip.Children.Add(name);slot.Content=strip;
        }
        if(!picking){
            Row("Cambiar mi avatar",()=>Tools("avatars"));
            Row("Priorizar favoritos   ·   "+(prefs.favoritesFirst[player]?"Sí":"No"),()=>ToggleContinue(true));
            Row("Solo en este equipo   ·   "+(prefs.localOnly[player]?"Sí":"No"),()=>ToggleContinue(false));
            Row("Continuar jugando",ContinuePage);
        }
    }
}
