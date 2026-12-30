using System;
using System.IO;
using System.Security.Cryptography;
using System.Linq;
using System.Windows;
using Keys=System.Windows.Forms.Keys;
using Library=NativeLibrary159;

// Read a local COPY of the migrated data, never the source launcher's files.
// Processes one and two must agree without trusting list position or a name.
internal sealed partial class ClassicHost {
    // Only the inventory process reads the emulator module. The private
    // desktop receives labelled cards, no commands, ROM paths or profiles.
    sealed class LocalIndex {
        public string digest;
        public Library.Emu.Row[] consoles;
    }
    static readonly byte[] IndexSalt=System.Text.Encoding.UTF8.GetBytes("Luma.Lab.Recovery.1");
    static string Fingerprint(Library.Entry[] items){
        return Library.NativeHash(String.Join("\n",items.Select(g=>g.id+"\t"+g.name+"\t"+g.source).OrderBy(v=>v,StringComparer.Ordinal)));
    }
    static int Inventory(){
        DirectoryInfo root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        Guid key;
        Require(root.Parent!=null&&root.Parent.Name=="laboratorio"&&root.Parent.Parent!=null&&root.Parent.Parent.Name=="build"&&
            root.Name.StartsWith("luma-test-",StringComparison.Ordinal)&&Guid.TryParseExact(root.Name.Substring(10),"N",out key)&&
            Library.LocalFolder(Home)&&!File.Exists(Path.Combine(Home,"inventory.dat")),"new recovery folder required");
        ClassicArchive.Load();
        var all=Read();
        var labels=all.Where(g=>ClassicRemote.Emulator(g)).Select(g=>{
            Require(g.id.StartsWith("emu_",StringComparison.Ordinal)&&Library.Emu.Token(g.id.Substring(4)),"console id");
            if(!String.IsNullOrEmpty(g.cover)&&Library.LocalFile(g.cover,24<<20))
                File.Copy(g.cover,Path.Combine(Home,g.id+".image"),false);
            return new Library.Emu.Row{id=g.id,name=g.name,platform=g.source};
        }).ToArray();
        var json=new System.Web.Script.Serialization.JavaScriptSerializer();
        var bytes=System.Text.Encoding.UTF8.GetBytes(json.Serialize(new LocalIndex{digest=Fingerprint(all),consoles=labels}));
        File.WriteAllBytes(Path.Combine(Home,"inventory.dat"),ProtectedData.Protect(bytes,IndexSalt,DataProtectionScope.CurrentUser));
        Console.WriteLine("Local catalog baseline: "+all.Length+" including "+labels.Length+" emulator entries.");
        return 0;
    }
    static Library.Entry[] Recover(){
        string path=Path.Combine(Home,"inventory.dat");
        Require(Library.LocalFile(path,2<<20),"catalog baseline required");
        var bytes=ProtectedData.Unprotect(File.ReadAllBytes(path),IndexSalt,DataProtectionScope.CurrentUser);
        var index=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<LocalIndex>(System.Text.Encoding.UTF8.GetString(bytes));
        var items=Read().ToList();
        // Archived console cards must already be present in the ordinary
        // library; the lab's labels are only for non-migrated emulator entries.
        foreach(var row in ClassicArchive.MissingConsoles189()){
            var found=items.SingleOrDefault(g=>g.id==row.id);
            if(found==null||found.source!=row.source189||
                (found.start==null&&(!OfflineConsole189(found)||!ClassicArchive.Info(found)||found.file!=""||found.root!=""||
                NativeStores160.CanInstall(found))))throw new InvalidDataException("Missing or unsafe offline console entry.");
        }
        foreach(var row in index.consoles){
            Require(row.id.StartsWith("emu_",StringComparison.Ordinal)&&Library.Emu.Token(row.id.Substring(4)),"console identity");
            if(items.Any(g=>g.id==row.id))continue;
            items.Add(new Library.Entry(row.id,row.name,row.platform,Path.Combine(Home,row.id+".image"),"",null){
                guid=Library.EmulatorGuid159(row.id).ToString("D")});
        }
        var entries=items.ToArray();
        Require(Fingerprint(entries)==index.digest,"catalog missing or changed after transfer");
        return entries;
    }
    // Temporarily deny reads of the test copy. A normal rescan must use
    // Luma's redundant protected index and recover its primary on the next read.
    // Never lock, rename or modify a catalogue in the user's installation.
    static void RepeatScan189(Library.Entry[] expected){
        if(!CatalogTransfer181.SecondaryAvailable189(Home))return;
        var root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        Guid key;
        Require(root.Parent!=null&&root.Parent.Name=="laboratorio"&&root.Parent.Parent!=null&&root.Parent.Parent.Name=="build"&&
            root.Name.StartsWith("luma-test-",StringComparison.Ordinal)&&Guid.TryParseExact(root.Name.Substring(10),"N",out key)&&
            Path.GetFullPath(Home).TrimEnd('\\')==Path.Combine(root.FullName,"Preview")&&
            !NativeStores160.Recovered189,"unexpected catalog probe scope");
        var file=Path.Combine(Home,"Stores","library.dat");
        string previous=Fingerprint(expected);
        using(new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.None)){
            var rescued=Recover();
            Require(NativeStores160.Recovered189&&Fingerprint(rescued)==previous,"store fallback rescan");
        }
        var restored=Recover();
        Require(!NativeStores160.Recovered189&&Fingerprint(restored)==previous,"primary store rescan");
        var tray=Luz.SharedShelf(Scan189(Library.Read()),TrayOrder());
        var slots=tray.items.Values.Select(x=>x.native160.id).ToArray();
        foreach(var row in ClassicArchive.MissingConsoles189())
            Require(slots.Count(k=>k==row.id)==1,"tray missing offline console");
        Console.WriteLine("PASS native tray retains disconnected consoles. Mobile cards: "+slots.Length);
        Console.WriteLine("PASS protected catalogue, exclusive lock fallback and unlock on rescan, {0} unchanged titles.",restored.Length);
    }
    static int LibraryRecovery(bool restart){
        Require(LabDesktop()&&Library.LocalFolder(Home),"private catalog lab");
        string mark=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"recovery.proof");
        Require(File.Exists(mark)==restart,"fresh recovery folder");
        Require(Library.LocalFile(Path.Combine(Home,"player-1.json"),1<<20)&&
            Library.LocalFile(Path.Combine(Home,"Stores","library.dat"),32<<20)&&
            Library.LocalFile(Path.Combine(Home,"Art","catalog.dat"),8<<20),"local seed");
        ClassicArchive.Load();
        var entries=Recover();
        CatalogTransfer181.TestRuntime187(entries);
        RepeatScan189(entries);
        Require(entries.Length>0&&entries.All(x=>!String.IsNullOrEmpty(x.id))&&
            entries.Select(x=>x.id).Distinct(StringComparer.Ordinal).Count()==entries.Length,"unique game IDs");
        using(var host=new ClassicHost(true)){
            Require(host.MemoryProfiles,"in-memory profiles");
            host.LoadPlayer();
            var view=host.Canvas();
            view.Measure(new Size(1920,1080));view.Arrange(new Rect(0,0,1920,1080));view.UpdateLayout();
            host.Bind(entries,"Instalados");
            var games=host.Collection("Todos");
            Require(games.Length==entries.Length,"all games");
            host.OpenGrid(games,0,"Todos",false);
            int pages=0,art=0,rendered=0;
            var covered=new System.Collections.Generic.List<string>();
            for(int start=0;start<games.Length;start+=24){
                var visible=host.grid.VisibleEntries.ToArray();
                Require(visible.SequenceEqual(games.Skip(start).Take(24)),"cold page "+pages);
                foreach(var game in visible){
                    var cover=ClassicArt.Thumbnail(game);
                    if(cover!=null){art++;covered.Add(game.id);}
                    host.covers[game.id]=cover;
                }
                host.grid.Refresh();view.UpdateLayout();pages++;
                var tiles=FindVisible<ClassicTile>(host.Part<System.Windows.Controls.Grid>("Collection")).ToArray();
                Require(tiles.Length==visible.Length&&tiles.Count(t=>t.IsSelected)==1,"rendered selection");
                for(int j=0;j<tiles.Length;j++){
                    // WPF paints the selected tile last. Use its logical slot, not Z order.
                    var tile=tiles.Single(t=>System.Windows.Automation.AutomationProperties.GetAutomationId(t)=="GridTile"+(start+j));
                    var card=((FrameworkElement)tile.Content).DataContext as ClassicRail.Card;
                    Require(card!=null&&card.item==visible[j]&&tile.IsSelected==(host.grid.Current==visible[j]),"rendered identity");
                    Require(System.Windows.Automation.AutomationProperties.GetName(tile)==visible[j].name,"rendered title");
                    Require(card.CoverImage==host.covers[visible[j].id],"rendered cover");
                    var paper=(System.Windows.Controls.ContentControl)tile.Content;
                    var missing=(FrameworkElement)paper.Template.FindName("missing",paper);
                    var poster=(System.Windows.Controls.Image)paper.Template.FindName("PART_ImageCover",paper);
                    if(card.CoverImage==null){
                        Require(missing.Visibility==Visibility.Visible&&poster.Visibility==Visibility.Collapsed&&
                            FindVisible<System.Windows.Controls.TextBlock>(missing).Any(t=>t.Text==card.DisplayName&&t.ActualHeight>0),"empty card title");
                    }else Require(missing.Visibility==Visibility.Collapsed&&poster.Visibility==Visibility.Visible&&
                        poster.Source==card.CoverImage&&poster.ActualHeight>0,"painted poster");
                    rendered++;
                }
                if(start+visible.Length<games.Length)host.Input(Keys.BrowserForward);
                foreach(var game in visible)host.covers.Remove(game.id);
            }
            var selected=host.grid.Current;
            host.Input(Keys.Enter);Require(host.details.Active&&host.target==selected,"last page details");
            host.Input(Keys.Escape);Require(host.grid.Active&&host.grid.Current==selected,"restore last page");
            host.Input(Keys.Escape);
            var state=host.order;
            var labels=new[]{"achievements","catalog","favorites","recent","history","covers","profile file"};
            var proof=new[]{
                ClassicCommunity.AuditClients184(games),
                Library.NativeHash(String.Join("\n",games.Select(x=>x.id).OrderBy(id=>id,StringComparer.Ordinal))),
                Library.NativeHash(String.Join("\n",state.favorites)),
                Library.NativeHash(String.Join("\n",state.recent)),
                Library.NativeHash(String.Join("\n",state.history.Keys.OrderBy(k=>k,StringComparer.Ordinal))),
                Library.NativeHash(String.Join("\n",covered.OrderBy(k=>k,StringComparer.Ordinal))),
                Library.NativeHash(File.ReadAllText(Path.Combine(Home,"player-1.json")))
            };
            // Never expose IDs, paths, hashes or player names in the report.
            // Compare every part, including play time in the profile itself.
            if(restart){
                var expected=Library.LocalFile(mark,512)?File.ReadAllLines(mark):new string[0];
                var changes=labels.Where((name,i)=>i>=expected.Length||expected[i]!=proof[i]).ToArray();
                if(changes.Length!=0||expected.Length!=proof.Length)
                    throw new InvalidDataException("Recovery changed: "+String.Join(", ",changes)+" (decoded "+art+"/"+entries.Length+")");
            }else File.WriteAllLines(mark,proof);
            if(Environment.GetEnvironmentVariable("LUMA_LAB_REQUIRE_ART186")=="1")
                Require(art==entries.Length,"incomplete cover rendering "+art+"/"+entries.Length);
            Console.WriteLine("Recovery {0}: IDs={1} rendered={2} covers={3} pages={4} favorites={5} recent={6} history={7}",
                restart?"restart":"cold",entries.Length,rendered,art,pages,state.favorites.Count,state.recent.Count,state.history.Count);
        }
        Require(!AppDomain.CurrentDomain.GetAssemblies().Any(x=>x.GetName().Name.StartsWith("Playnite",StringComparison.OrdinalIgnoreCase)),"external launcher dependency");
        Console.WriteLine("PASS isolated catalog "+checkedCases+" checks including fallback titles, no Playnite module.");
        return 0;
    }
}
