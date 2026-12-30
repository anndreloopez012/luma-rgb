using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

// Opt-in local audit. Do not open the emulator, stream client or a server
// connection. Never print paths, network addresses, identifiers or titles.
internal static partial class ClassicRemote {
    internal static int CheckLocalRemote(){
        try{
            var edition=Edition110.Read();
            bool missing=false;
            if(edition.Has("emulators")&&Library.LocalFile(Path.Combine(Root,"emulators.json"),12<<20)){
                var labels=Load<Library.Emu.Index>(Path.Combine(Root,"emulators.json"),12<<20);
                var expected=Library.Emu.Unique(labels.games,10000);
                var available=new List<Game>();
                Library.Emu.Append(available);
                int covers=0,targets=0;
                foreach(var game in available){
                    if(!Emulator(game)||game.start==null||game.guid!=Library.EmulatorGuid159(game.id).ToString("D"))
                        throw new InvalidDataException();
                    string token=game.id.Substring(4);
                    var row=expected[token];
                    if(row.name.Trim()!=game.name||game.source!=row.platform)throw new InvalidDataException();
                    var launch=Library.Emu.Command(token);
                    if(launch.UseShellExecute||!launch.CreateNoWindow||launch.WorkingDirectory!=Root||
                       !launch.Arguments.EndsWith(" -Action Launch -Id "+token,StringComparison.Ordinal)||
                       !Library.LocalFile(launch.FileName,64<<20))throw new InvalidDataException();
                    if(!String.IsNullOrEmpty(game.cover))covers++;
                    targets++;
                }
                // Also check the optimized single-game revalidation path
                // against the full catalogue, once per available platform.
                foreach(var group in available.GroupBy(g=>g.source)){
                    var probe=group.First();
                    var single=new List<Game>();
                    Library.Emu.Append(single,probe.id.Substring(4));
                    if(single.Count!=1||Library.Resolve(single,probe)==null)throw new InvalidDataException();
                }
                bool scripts=Library.Emu.ModulesReady();
                Console.WriteLine("Console catalog: labels={0}, valid targets={1}, covers={2}, platforms={3}, modules={4}",
                    labels.games.Length,targets,covers,available.Select(g=>g.source).Distinct().Count(),scripts);
                missing=labels.games.Length!=targets||!scripts;
            }else Console.WriteLine("Console catalog: SKIP, not configured");
            if(Desktop(edition)){
                string config=Server();
                if(!Library.LocalFile(config,MaxCatalog)){
                    Console.WriteLine("Streaming host: SKIP, no unique running host with readable local catalog");
                }else{
                    var host=Load<HostList>(config,MaxCatalog);
                    if(host.apps==null||host.apps.Length>2000)throw new InvalidDataException();
                    int labels=0,routes=0,legacy=0;
                    var before=Json().Serialize(host);
                    var proposal=LibraryProposal(host,Integrated);
                    if(before!=Json().Serialize(host))throw new InvalidDataException();
                    if(proposal!=null){
                        var label=ParseLabel((string)proposal["name"]);
                        if(label.name!="Biblioteca"||host.apps.Count(r=>r.ContainsKey("uuid")&&
                            Object.Equals(r["uuid"],proposal["uuid"]))!=1)throw new InvalidDataException();
                        Console.WriteLine("PASS library host proposal: one slot, {0} other entries untouched; in memory only",host.apps.Length-1);
                    }else Console.WriteLine("Library host proposal: SKIP, stock legacy entry unavailable or ambiguous");
                    foreach(var item in host.apps){
                        object name,id;
                        if(item==null||!item.TryGetValue("name",out name)||!(name is string))continue;
                        string label=(string)name;
                        if(label.IndexOf("playnite",StringComparison.OrdinalIgnoreCase)>=0)legacy++;
                        if(!label.StartsWith("Luma - ",StringComparison.Ordinal))continue;
                        labels++;
                        Guid parsed;
                        if(item.TryGetValue("uuid",out id)&&Guid.TryParseExact(id as string,"D",out parsed)&&
                            Authorized(parsed,Integrated,host))routes++;
                    }
                    Console.WriteLine("Streaming host: entries={0}, Luma labels={1}, matching this binary={2}, legacy launcher labels={3}",
                        host.apps.Length,labels,routes,legacy);
                }
            }else if(Handheld(edition)){
                var p=Settings();
                var app=Resolve(p);
                var source=p==null?null:Last(p);
                int routes=0;
                if(app!=null&&source!=null){
                    var games=Cards(source,p);
                    for(int i=0;i<games.Length;i++){
                        var spec=Start(app,Arguments(p,source.games[i],games[i].token,app.major,false,100,0,IndependentControllers(games[i])));
                        if(spec.UseShellExecute||spec.FileName!=app.path)throw new InvalidDataException();
                        routes++;
                    }
                }
                Console.WriteLine("Moonlight: compatible client={0}, last coherent catalog={1}, launch plans={2}",app!=null,source!=null,routes);
            }else Console.WriteLine("Streaming: SKIP, not configured");
            if(Environment.GetEnvironmentVariable("LUMA_LAB_STREAM_PROBE185")=="1"&&Desktop(edition)){
                bool live;var status=Inspect185(out live);
                Console.WriteLine("Local host read-only: {0} {1}",live?"PASS":"PENDING",status);
                if(!live)missing=true;
                var mobile=Json().Serialize(Mobile188());
                bool ready=mobile.Contains("\"probe188\":\"ready\"")||mobile.Contains("\"probe188\":\"busy\"");
                Console.WriteLine("Mobile host probe: {0}",ready?"PASS":"PENDING");
                if(!ready)missing=true;
            }
            Console.WriteLine("No client, server change, game, save data or network playback.");
            return missing?4:0;
        }catch{
            Console.WriteLine("Local metadata could not be validated; no client was started.");
            return 1;
        }
    }
}
