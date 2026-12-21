using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

partial class Luz {
    // Only fixture paths, DPAPI for this user, simulated registry, offline downloads.
    internal static void TestRecovery119(Action<bool,string> check){
        string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumaRecovery-"+Guid.NewGuid().ToString("N"))).FullName;
        string audio=ProfilePath119(root,true),rules=ProfilePath119(root,false);
        string journal=Path.Combine(root,"journal.txt"),channel=Path.Combine(root,"updates");
        string desktop=Json4(LocalDeck60(Path.Combine(root,"Deck.json")));
        string id=Guid.NewGuid().ToString("N");
        string sound=Json4(new AudioProfiles113.Store{
            active=id,lastManual=id,saved=new[]{new AudioProfiles113.Scene{
                name="Sala",id=id,main="output1",targets=new[]{"output2"},
                rules=new[]{new AudioProfiles113.Rule{key="example",target="output2"}}
            }}
        });
        string games=Json4(new Smart115.Book{rules=new[]{new Smart115.Rule{key="all-games",title="Juego",audio=id,ac=1}}});
        try{
            Atomic60(audio,sound);
            Atomic60(rules,games);
            var target=new Backup80{desktop=desktop};
            CaptureProfiles119(root,target);
            var trip=Json4(Pack125(target,"palette:aurora","auto"));
            check(!trip.Contains("output1")&&!trip.Contains("output2")&&!trip.Contains("example"),"No audio endpoints or app bindings in portable file");
            var sealedTrip=TripBytes125(Encoding.UTF8.GetBytes(trip),"fixture para 125",true);
            check(!Encoding.UTF8.GetString(sealedTrip).Contains("palette:"),"Portable encryption");
            var plan=Read125(Encoding.UTF8.GetString(TripBytes125(sealedTrip,"fixture para 125",false)));
            var local=new Backup80{version=2,desktop=desktop};
            Merge125(plan,local,new ConsoleLibrary80.Catalog());
            check(local.audio.Contains("Sala")&&local.games.Contains("all-games")&&local.values.Single().name=="Look62","Import deck and profiles");
            sealedTrip[42]^=1;
            try{TripBytes125(sealedTrip,"fixture para 125",false);throw new Exception("MAC");}catch(InvalidDataException){check(true,"Reject altered portable file");}
            var protectedData=Protect80(target);
            check(!Encoding.UTF8.GetString(protectedData).Contains("output2"),"Audio data protected");
            target=Unseal80(protectedData);
            check(target.version==2&&target.audio==sound&&target.games==games,"v2 captures both profile files");
            foreach(var invalid in new[]{
                new Backup80{desktop=desktop,version=4},new Backup80{desktop=desktop,version=1,audio=sound},
                new Backup80{desktop=desktop,version=2,audio="{}"},new Backup80{desktop=desktop,version=2,games="{}"},
                new Backup80{desktop=desktop,version=2,audio=sound.Replace(id,"invalid")},
                new Backup80{desktop=desktop,version=2,games=games.Replace("all-games","wrong-key")},
                new Backup80{desktop=desktop,version=2,audio=new string(' ',1048577)},
                new Backup80{desktop=desktop,version=2,games=new string(' ',1500001)}
            }){
                bool blocked=false;
                try{Unseal80(Protect80(invalid));}catch(InvalidDataException){blocked=true;}
                check(blocked,"Reject invalid backup header or profiles");
            }
            string initial=Json4(new AudioProfiles113.Store());
            Atomic60(audio,initial);
            File.Delete(rules);
            var before=new Backup80{desktop=desktop};
            CaptureProfiles119(root,before);
            var copies=new Dictionary<string,Backup80>{{"a",before},{"b",target},{"old",new Backup80{desktop=desktop}}};
            Func<string,Backup80> read=k=>copies[k];
            var applied=new List<Backup80>();
            bool failed=false;
            try{
                Restore119(root,journal,"a","b",read,s=>{
                    applied.Add(s);
                    if(s==target)throw new IOException();
                });
            }catch(IOException){failed=true;}
            check(failed&&applied.SequenceEqual(new[]{target,before})&&!File.Exists(journal),"Rollback after partial restore");
            check(File.ReadAllText(audio)==initial&&!File.Exists(rules),"Rollback restores absent profiles without creating defaults");
            Atomic60(journal,"a\nb");
            Atomic60(audio,sound);
            Recover119(root,journal,read,applied.Add);
            check(!File.Exists(journal)&&File.ReadAllText(audio)==initial&&applied.Last()==before,"Recover after interruption between writes");
            Restore119(root,journal,"a","b",read,applied.Add);
            check(File.ReadAllText(audio)==sound&&File.ReadAllText(rules)==games&&!File.Exists(journal),"Commit verified profile pair");
            check(Smart115.Read(Path.GetDirectoryName(rules)).rules.Single().audio==
                AudioProfiles113.Decode119(File.ReadAllText(audio)).saved.Single().id,"Restored game references restored audio");
            Restore119(root,journal,"b","old",read,applied.Add);
            check(File.ReadAllText(audio)==sound&&File.ReadAllText(rules)==games,"v1 leaves newer profiles intact");
            var modern=new Backup80{desktop=desktop};
            var playerFile=ConsolePath140(root,true);var choices=ConsolePath140(root,false);
            var roster=Json4(new{version=1,active=0,players=new[]{new{avatar=2,favorites=new[]{id},sessions=new Dictionary<string,object>{{id,new{seconds=123,plays=1,last=""}}}}}});
            Atomic60(playerFile,roster);Atomic60(choices,"steam-allowed");
            CaptureConsole140(root,modern,6);
            var copy=Unseal80(Protect80(modern));
            check(copy.players==roster&&copy.panorama==6&&copy.previews=="steam-allowed","Sealed console choices");
            File.Delete(playerFile);Atomic60(choices,"off");
            var original=new Backup80{desktop=desktop};CaptureConsole140(root,original,0);
            copies["new"]=copy;copies["pre"]=original;
            try{Restore119(root,journal,"pre","new",read,s=>{if(s==copy)throw new IOException();});}catch(IOException){}
            check(!File.Exists(playerFile)&&File.ReadAllText(choices)=="off"&&!File.Exists(journal),"Roll back player creation and preview choice");
            Restore119(root,journal,"pre","new",read,applied.Add);
            check(File.ReadAllText(playerFile)==roster&&File.ReadAllText(choices)=="steam-allowed","Player data restored");
            Restore119(root,journal,"new","old",read,applied.Add);
            check(File.ReadAllText(playerFile)==roster&&File.ReadAllText(choices)=="steam-allowed","Legacy archive preserves console settings");
            var broken=new byte[]{0xc3,0xff,0x02};
            File.WriteAllBytes(playerFile,broken);Atomic60(choices,"unsupported");
            var skip=new Originals140(root);
            skip.Prepare(root,null,copies["old"]);skip.Archive();
            check(!skip.Saved&&File.ReadAllBytes(playerFile).SequenceEqual(broken),"Never move damaged files without replacement");
            foreach(bool cancel in new[]{true,false}){
                var recovery=new Originals140(root);
                recovery.Prepare(root,null,copy);
                recovery.Archive();
                check(!File.Exists(playerFile)&&!File.Exists(choices),"Damaged originals isolated before the undo snapshot");
                var archived=Path.Combine(recovery.Folder,Path.GetFileName(playerFile)+".dpapi");
                check(Originals140.ReadOriginal(archived).SequenceEqual(broken),"Verified private copy preserves raw bytes");
                if(cancel){
                    recovery.Undo();
                    check(File.ReadAllBytes(playerFile).SequenceEqual(broken)&&File.ReadAllText(choices)=="unsupported","Restore originals when cancelled");
                }else{
                    var clean=new Backup80{desktop=desktop};CaptureConsole140(root,clean,0);copies["clean"]=clean;
                    Restore119(root,journal,"clean","new",read,applied.Add);
                    check(File.ReadAllText(playerFile)==roster&&File.ReadAllText(choices)=="steam-allowed","Repair corrupt roster and trailers");
                }
                File.Delete(archived);File.Delete(Path.Combine(recovery.Folder,Path.GetFileName(choices)+".dpapi"));
                Directory.Delete(recovery.Folder);
            }
            foreach(var bad in new[]{new Backup80{version=3,players="{}"},new Backup80{version=3,players=roster.Replace(id,"file://invalid")},
                    new Backup80{version=3,panorama=3},new Backup80{version=3,previews="https://test"},new Backup80{version=2,players=roster}}){
                bool blocked=false;try{Validate119(bad);}catch(InvalidDataException){blocked=true;}
                check(blocked,"Reject bad console fields");
            }
            File.Delete(playerFile);File.Delete(choices);
            Directory.Delete(Path.GetDirectoryName(playerFile));
            for(string directory=Path.GetDirectoryName(choices);directory!=root;directory=Path.GetDirectoryName(directory))Directory.Delete(directory);
            string hash="BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD";
            var update=new Releases80.Release{
                version="99.0",branch="dist/luma-99.0-playnite-1.0.0",
                files=new[]{new Releases80.Part{name="Luma-Bundle-990.exe",size=3,sha256=hash},
                            new Releases80.Part{name="Luma-Bundle-990-1.bin",size=3,sha256=hash}},
                core=new Releases80.Part{name="Luma.exe",size=3,sha256=hash}
            };
            Action<string,Stream,long> good=(url,stream,limit)=>stream.Write(Encoding.ASCII.GetBytes("abc"),0,3);
            string complete=Releases80.Fetch119(update,channel,false,good);
            try{
                check(update.files.All(f=>File.ReadAllText(Path.Combine(complete,f.name))=="abc"),"Verified update media");
                foreach(bool core in new[]{false,true}){
                    bool interrupted=false;
                    try{
                        Releases80.Fetch119(update,channel,core,(url,stream,limit)=>{
                            if(url.EndsWith(".bin"))throw new IOException();
                            if(!core)good(url,stream,limit); // Core intentionally truncated.
                        });
                    }catch(IOException){interrupted=!core;}catch(InvalidDataException){interrupted=core;}
                    check(interrupted&&Directory.GetDirectories(channel).SequenceEqual(new[]{complete})&&
                        update.files.All(f=>File.Exists(Path.Combine(complete,f.name))),"Isolate failed transfer and preserve verified media");
                }
            }finally{
                foreach(var part in update.files)File.Delete(Path.Combine(complete,part.name));
                Directory.Delete(complete);
            }
        }finally{
            foreach(string file in new[]{audio,rules,journal})File.Delete(file);
            foreach(string folder in new[]{Path.GetDirectoryName(audio),Path.GetDirectoryName(rules),channel,root})
                if(Directory.Exists(folder))Directory.Delete(folder);
        }
    }
}
