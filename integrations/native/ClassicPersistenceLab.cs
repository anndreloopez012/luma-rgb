using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

// A fresh process reopens the files made by the first instance. Only catalogue
// discovery is scoped to fixtures. Parsing, importing, switching and persistence
// use the production paths. Neither instance enumerates or launches a store.
internal sealed partial class ClassicHost {
    static Game[] ProfileGames(bool seed){
        var names=new[]{"Órbita","Bruma","Eclipse"};
        var games=new Game[names.Length];
        for(int i=0;i<games.Length;i++){
            string id=(4000000010L+i).ToString(System.Globalization.CultureInfo.InvariantCulture);
            string manifest=Path.Combine(PlayerHome,"appmanifest_"+id+".acf");
            if(seed){
                Directory.CreateDirectory(Path.Combine(PlayerHome,"common",id));
                Smart115.Atomic(manifest,"\"appid\" \""+id+"\"\n\"StateFlags\" \"4\"\n\"installdir\" \""+id+"\"\n\"name\" \""+names[i]+"\"");
            }
            games[i]=Library.SteamGame(manifest,PlayerHome);
            Require(games[i]!=null&&games[i].id=="steam_"+id&&games[i].name==names[i],"local manifest "+i);
        }
        return games;
    }
    void SeedProfiles(Game[] games){
        LoadProfileState();
        Require(player==0&&!readOnly&&order.recent.Count==0&&order.favorites.Count==0,"empty first boot");
        Bind(games,"Instalados");
        var rows=games.Take(2).Select((g,i)=>new ConsoleLibrary80.Entry{
            id=g.guid,name=g.name,source=g.source,storeId=g.token,installed=true,
            last=new DateTime(2023,1,5+i,12,0,0,DateTimeKind.Utc).ToString("o"),
            seconds=540+i,unlocked=11,total=18,favorite=i==0
        }).ToList();
        var data=new ConsoleLibrary80.Document{version=1,games=rows};
        var source=ConsoleLibrary80.Parse(new JavaScriptSerializer().Serialize(data));
        order=Luz.Import159.From(games,source.items.Values).CopyTo(order);
        Require(Save()&&order.history.Count==2,"import history");
        prefs.labels=true;prefs.avatars[0]=4;prefs.favoritesFirst[0]=true;
        Require(SaveProfiles(),"first preferences");
        Favorite(games[2]);
        Observed(games[2].id);EndContext();
        Require(MarkSmart(games[0],false,2)&&MarkSmart(games[2],true,3),"first collections");
        SwitchPlayer(1);
        Require(player==1&&order.favorites.Count==0&&order.history.Count==0&&
            Collection("Terminados").Length==0,"independent second player");
        prefs.avatars[1]=6;prefs.localOnly[1]=true;
        Require(SaveProfiles(),"second preferences");
        Favorite(games[1]);
        Observed(games[1].id);EndContext();
        Require(MarkSmart(games[1],false,2)&&order.favorites.SequenceEqual(new[]{games[1].id}),"second profile");
    }
    void ReopenProfiles(Game[] games){
        LoadProfileState();
        Require(!readOnly&&player==1&&prefs.seat==1&&prefs.labels&&prefs.avatars[1]==6&&prefs.localOnly[1]&&
            !prefs.favoritesFirst[1]&&Equals(surface.Resources["LumaCategoryMode"],"Nombres"),"active player restored");
        ConsoleLibrary80.Catalog shelf=null;
        onShelf=(items,state)=>shelf=Luz.SharedShelf(items,state);
        Bind(games,"Instalados");
        Require(Collection("Favoritos").SequenceEqual(new[]{games[1]})&&Collection("Recientes").SequenceEqual(new[]{games[1]})&&
            Collection("Terminados").SequenceEqual(new[]{games[1]})&&order.history.Count==0,"second player persisted");
        Require(TrayOrder().favorites.SequenceEqual(order.favorites)&&shelf.items.Count==3&&
            shelf.items[ConsoleLibrary80.Key(games[1].guid)].favorite,"second player on tray and hub");
        SwitchPlayer(0);
        Require(player==0&&prefs.avatars[0]==4&&prefs.favoritesFirst[0]&&!prefs.localOnly[0],"first preferences restored");
        Require(Collection("Favoritos").SequenceEqual(new[]{games[2],games[0]})&&
            Collection("Recientes").SequenceEqual(games.Reverse()),"favorite and recent order");
        Require(Candidates().SequenceEqual(new[]{games[2],games[0],games[1]}),"continue order, favorites first");
        Require(Collection("Terminados").SequenceEqual(new[]{games[0]})&&
            Collection("Cooperativo local").SequenceEqual(new[]{games[2]}),"per-player collections");
        var card=shelf.items[ConsoleLibrary80.Key(games[0].guid)];
        Require(TrayOrder().favorites.SequenceEqual(order.favorites)&&card.favorite&&card.seconds==540&&
            card.unlocked==11&&card.total==18&&!shelf.items[ConsoleLibrary80.Key(games[1].guid)].favorite,
            "first player, history and awards restored on hub");
        const string broken="{\"favorites\":[";
        var invalidSeat=Path.Combine(PlayerHome,"player-3.json");
        Smart115.Atomic(invalidSeat,broken);
        SwitchPlayer(2);
        Require(player==0&&prefs.seat==0&&File.ReadAllText(invalidSeat)==broken,"reject broken guest");
        var marks=Path.Combine(PlayerHome,SmartName(0));
        Smart115.Atomic(marks,broken);
        Require(!MarkSmart(games[0],false,1)&&ProgressFor(games[0])==SmartProgress.Finished&&
            File.ReadAllText(marks)==broken,"protect externally damaged marks");
        var favorites=order.favorites.ToArray();
        Smart115.Atomic(PlayerFile,broken);
        Favorite(games[0]);
        Require(order.favorites.SequenceEqual(favorites)&&File.ReadAllText(PlayerFile)==broken,"preserve order on failed write");
        Require(!Directory.EnumerateFiles(PlayerHome,"*.tmp").Any(),"atomic writes complete");
    }
    static void VerifyDamagedProfile(bool roster){
        using(var h=new ClassicHost(true)){
            if(roster)Smart115.Atomic(h.PrefsPath,"{\"avatars\":[");
            var path=roster?h.PrefsPath:h.PlayerFile;
            var bytes=File.ReadAllBytes(path);
            h.LoadProfileState();
            Require(h.readOnly&&!h.Save()&&!h.SaveProfiles()&&bytes.SequenceEqual(File.ReadAllBytes(path)),
                roster?"read-only damaged roster":"read-only damaged player");
        }
    }
    static int ProfileLab(){
        Require(LabDesktop(),"private desktop for profile test");
        var scratch=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"scratch");
        Require(Library.LocalFolder(scratch),"private lab root");
        const string variable="LUMA_LAB_PROFILE_ROUND";
        var ticket=Environment.GetEnvironmentVariable(variable);
        bool first=String.IsNullOrEmpty(ticket);
        Guid id;
        if(first)ticket=Guid.NewGuid().ToString("N");
        Require(Guid.TryParseExact(ticket,"N",out id),"fixture id");
        var root=Path.Combine(scratch,"players-"+ticket);
        string ready=@"Local\Luma.Profiles."+ticket;
        if(first){
            Require(!Directory.Exists(root),"new lab directory");
            Directory.CreateDirectory(root);
        }
        Require(Library.LocalFolder(root),"local test profile directory");
        labProfileHome=root;
        if(!first){
            using(var receipt=EventWaitHandle.OpenExisting(ready)){
                ClassicInstall.WatchLab183(root,false,Require);
                using(var host=new ClassicHost(true))host.ReopenProfiles(ProfileGames(false));
                VerifyDamagedProfile(false);VerifyDamagedProfile(true);
                Console.WriteLine("Profiles: cold reload, order, two players, hub, damage protection passed: "+checkedCases);
                receipt.Set();
            }
            return 0;
        }
        Luz.TestBackups181(Path.Combine(root,"backup-test"),Require);
        ClassicInstall.WatchLab183(root,true,Require);
        using(var host=new ClassicHost(true))host.SeedProfiles(ProfileGames(true));
        bool created;
        using(var receipt=new EventWaitHandle(false,EventResetMode.ManualReset,ready,out created)){
            Require(created,"unique reload marker");
            var start=new ProcessStartInfo(typeof(ClassicHost).Assembly.Location,"--lab-profiles"){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true
            };
            start.EnvironmentVariables[variable]=ticket;
            using(var child=Process.Start(start)){
                var stdout=child.StandardOutput.ReadToEndAsync();var stderr=child.StandardError.ReadToEndAsync();
                if(!child.WaitForExit(45000))throw new TimeoutException("Profile reload");
                Console.Write(stdout.Result);Console.Write(stderr.Result);
                Require(child.ExitCode==0&&receipt.WaitOne(0),"second process completed");
            }
        }
        Console.WriteLine("Profiles: first boot, catalogue transfer and restart passed: "+checkedCases);
        return 0;
    }
}
