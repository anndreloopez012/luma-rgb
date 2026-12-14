#requires -Version 5.1
# Isolated fixtures. No live application, controller, audio endpoint, power
# setting, desktop profile or Playnite process is opened.
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$source=Join-Path $repo 'src\Desktop\Smart115.cs'
$code=@'
using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Collections.Generic;
using Rule=Smart115.Rule;
using Book=Smart115.Book;

static class SmartChecks {
    static int checks;
    const string Game="pn0123456789abcdef0123456789abcdef";
    const string Exe="exe-0123456789abcdef";
    const string Plug="out-0123456789abcdef";
    const string Saved="0123456789abcdef0123456789abcdef";
    const string One="o0123456789abcdef01234567";
    static void Check(bool ok,string label){
        if(!ok)throw new Exception("FAIL "+label);
        checks++;
    }
    static void Refuse(Action run,string label){
        try{run();}catch(InvalidDataException){checks++;return;}
        throw new Exception("Accepted "+label);
    }
    static void Rules(string folder){
        var missing=Smart115.Read(folder);
        Check(missing.enabled&&missing.rules.Length==0,"fresh book");
        string path=Path.Combine(folder,"smart115.json");
        Check(!File.Exists(path),"fresh read stays read-only");
        var game=new Rule{key=Game,title="Carreras • noche",audio=Saved,face="switch",ac=2,dc=0};
        var exe=new Rule{key=Exe,title="Carreras",audio=One,face="ps",dc=1};
        var plug=new Rule{key=Plug,title="Auriculares",audio="all"};
        foreach(var r in new[]{game,exe,plug})Check(r.Valid(),"game, executable and endpoint keys");
        Check(!game.Device&&!exe.Device&&plug.Device,"device scope");
        Check(Smart115.ValidKey("all-games"),"general fallback");
        foreach(string key in new[]{null,"","carrera.exe","PN"+Game.Substring(2),Exe+"1",Plug+"\n",Game+" ","exe-../config","pn"+Guid.NewGuid().ToString()})
            Check(!Smart115.ValidKey(key),"reject foreign identifier");
        foreach(string target in new[]{null,"","all\n","none","audio.exe",Game,Exe,One+"a",Saved.Substring(1)})
            Check(!Smart115.ValidAudio(target),"reject foreign audio");
        foreach(string target in new[]{"system","all",One,Saved})Check(Smart115.ValidAudio(target),"known audio shape");
        foreach(string face in new[]{"","xbox","switch","ps"}){var r=game.Copy();r.face=face;Check(r.Valid(),"controller family");}
        foreach(Action<Rule> corrupt in new Action<Rule>[]{
            r=>r.face="dual",r=>r.face=null,r=>r.key=null,r=>r.audio=null,r=>r.title=" ",
            r=>r.title=new string('A',201),r=>r.title="x\ty",r=>r.title=null,r=>r.light=null,
            r=>r.light=new string('x',651),r=>r.dc=-2,r=>r.dc=3,r=>r.ac=-2,r=>r.ac=3
        }){var r=game.Copy();corrupt(r);Check(!r.Valid(),"invalid rule");}
        foreach(Action<Rule> corrupt in new Action<Rule>[]{
            r=>r.face="xbox",r=>r.light="x",r=>r.ac=1,r=>r.dc=0,r=>r.audio=""
        }){var r=plug.Copy();corrupt(r);Check(!r.Valid(),"device limited to sound");}
        Check(!Smart115.Valid(null)&&!Smart115.Valid(new Book{rules=null}),"missing book or list");
        Check(!Smart115.Valid(new Book{rules=new Rule[]{null}}),"null rule");
        Check(!Smart115.Valid(new Book{rules=new[]{game,game.Copy()}}),"duplicate key");
        var full=new Book{rules=Enumerable.Range(0,512).Select(i=>new Rule{key="exe-"+i.ToString("x16"),title="QA"}).ToArray()};
        Check(Smart115.Valid(full)&&!Smart115.Valid(full.With(game,false)),"512 rule limit");
        var book=missing.With(game,false).With(exe,false).With(plug,false);
        game.title="cambio sin guardar";
        Check(book.rules.Last().title=="Carreras • noche"&&missing.rules.Length==0,"copy on edit");
        Check(Smart115.Resolve(book,new[]{Game,Exe,Plug}).key==Game,"Playnite takes requested priority");
        Check(Smart115.Resolve(book,new[]{Exe,Plug}).key==Exe,"executable before fallback");
        Check(Smart115.Resolve(book,new[]{Plug}).key==Plug,"device fallback");
        Check(Smart115.Resolve(book,new[]{"absent"})==null,"no selection");
        game.enabled=false;var edited=book.With(game,false);
        Check(edited.rules.Length==3&&edited.rules[0].key==Game,"replacement, no duplicate");
        Check(Smart115.Resolve(edited,new[]{Game,Exe}).key==Exe,"disabled game");
        var reduced=edited.With(exe,true);
        Check(reduced.rules.Length==2&&Smart115.Resolve(reduced,new[]{Game,Exe,Plug}).key==Plug,"remove rule");
        reduced.enabled=false;
        Check(Smart115.Resolve(reduced,new[]{Plug})==null,"global pause");
        Smart115.Store(folder,book);
        var roundtrip=Smart115.Read(folder);
        Rule saved=roundtrip.rules.Last();
        Check(saved.title=="Carreras • noche"&&saved.audio==Saved&&saved.face=="switch"&&saved.ac==2&&saved.dc==0,"persist values");
        Check(roundtrip.rules.Select(r=>r.key).SequenceEqual(book.rules.Select(r=>r.key)),"persist order");
        Smart115.Store(folder,reduced);
        Refuse(()=>Smart115.Store(folder,new Book{rules=new[]{plug,plug}}),"invalid write");
        Check(!Smart115.Read(folder).enabled&&Smart115.Read(folder).rules.Length==2,"preserve last valid data");
        Check(Directory.GetFiles(folder,"*.tmp").Length==0,"atomic save cleanup");
        File.WriteAllText(path,"{\"rules\":[null]}");
        Refuse(()=>Smart115.Read(folder),"invalid file");
        File.WriteAllText(path,new string(' ',1500001));
        Refuse(()=>Smart115.Read(folder),"oversized file");
    }

    static void SharedLibrary(){
        string name=@"Local\Luma.QA115."+Guid.NewGuid().ToString("N");
        Func<string[]> read=()=>Smart115.ConsoleGames(name);
        Check(read().Length==0,"map absent");
        using(var map=MemoryMappedFile.CreateNew(name,272))
        using(var data=map.CreateViewAccessor()){
            var ids=Enumerable.Range(0,16).Select(i=>Guid.NewGuid()).ToArray();
            for(int i=0;i<ids.Length;i++)data.WriteArray(16+16*i,ids[i].ToByteArray(),0,16);
            data.Write(4,2);
            foreach(int revision in new[]{0,1,7}){
                data.Write(0,revision);Check(read().Length==0,"not published or in flight");
            }
            data.Write(0,8);
            foreach(int count in new[]{-1,0,17,Int32.MaxValue}){
                data.Write(4,count);Check(read().Length==0,"invalid count");
            }
            foreach(int count in new[]{1,2,16}){
                data.Write(4,count);
                Check(read().SequenceEqual(ids.Take(count).Select(id=>"pn"+id.ToString("N"))),"guid alignment and order");
            }
            data.Write(4,2);data.WriteArray(16,new byte[16],0,16);
            Check(read().Single()=="pn"+ids[1].ToString("N"),"ignore empty slot");
        }
        Check(read().Length==0,"no stale handles after map close");
    }

    static void Energy(string folder){
        string path=Path.Combine(folder,"ac.txt");
        int now=1,writes=0;
        bool reject=false;
        Func<int,int,bool> set=(old,next)=>{
            Check(old==now,"compare before setting");
            Check(File.Exists(path),"journal before write");
            writes++;
            if(reject)return false;
            now=next;return true;
        };
        Func<Smart115.Lease> load=()=>new Smart115.Lease(path,()=>now,set);
        var lease=load();
        lease.Step("",-1);lease.Step(Game,1);
        Check(now==1&&writes==0&&!File.Exists(path),"matching mode unchanged");
        lease.Step(Game,2);
        Check(now==2&&writes==1&&File.ReadAllText(path)=="1:2","acquire energy");
        lease.Step(Game,2);Check(writes==1,"no repeated change");
        lease.Step("",-1);
        Check(now==1&&writes==2&&!File.Exists(path),"restore after game");
        lease.Step(Game,0);lease.Step(Exe,2);
        Check(now==2&&File.ReadAllText(path)=="1:2","restore before switching games");
        now=0;int mark=writes;
        lease.Step(Exe,2);lease.Step(Exe,2);lease.Step("",-1);
        Check(writes==mark&&now==0&&!File.Exists(path),"manual change wins");
        lease.Step(Game,1);now=2;mark=writes;lease.Step("",-1);
        Check(now==2&&writes==mark&&!File.Exists(path),"late manual change wins");
        now=-1;lease.Step(Game,2);Check(writes==mark&&lease.status!="","unavailable device");
        now=1;lease.Step(Game,2);
        Check(now==2,"available again");
        reject=true;lease.Step("",-1);
        Check(now==2&&File.Exists(path)&&lease.status!="","restore pending");
        reject=false;lease.Step("",-1);Check(now==1&&!File.Exists(path),"retry restoration");
        reject=true;lease.Step(Game,0);mark=writes;lease.Step(Game,0);
        Check(now==1&&writes==mark&&!File.Exists(path),"write refused without endless retry");
        reject=false;lease.Step(Game,2);
        Check(File.Exists(path),"leave pending for restart");
        lease=load();lease.Step("",-1);
        Check(now==1&&!File.Exists(path),"recover interrupted session");
        lease.Step(Exe,0);now=2;mark=writes;lease=load();lease.Step("",-1);
        Check(now==2&&writes==mark&&!File.Exists(path),"external choice during restart");
        File.WriteAllText(path,"invalid");
        lease=load();Check(lease.status!=""&&lease.before<0&&lease.applied<0,"malformed journal");
        lease.Step("",-1);
        Check(writes==mark&&now==2,"never apply garbage energy modes");
        lease.Step(Game,1);
        Check(writes==mark&&now==2&&File.ReadAllText(path)=="invalid","leave malformed journal intact on game start");
    }

    static void Unplug(string folder){
        string acPath=Path.Combine(folder,"plugged.dat"),dcPath=Path.Combine(folder,"battery.dat");
        int ac=1,dc=0;
        var charger=new Smart115.Lease(acPath,()=>ac,(old,next)=>{
            if(ac!=old)return false;ac=next;return true;
        });
        var battery=new Smart115.Lease(dcPath,()=>dc,(old,next)=>{
            if(dc!=old)return false;dc=next;return true;
        });
        charger.Step(Game,2);battery.Step(Game,-1);
        Check(ac==2&&dc==0&&File.Exists(acPath)&&!File.Exists(dcPath),"mains only");
        charger.Step(Game,-1);battery.Step(Game,1);
        Check(ac==1&&dc==1&&!File.Exists(acPath)&&File.Exists(dcPath),"migrate to battery");
        charger.Step(Game,2);battery.Step(Game,-1);
        Check(ac==2&&dc==0&&File.Exists(acPath)&&!File.Exists(dcPath),"migrate back to mains");
        charger.Step("",-1);battery.Step("",-1);
        Check(ac==1&&dc==0&&!File.Exists(acPath)&&!File.Exists(dcPath),"release both sources");
    }

    static void Audio(){
        var state=new Smart115.AudioSwitch();
        string active="system";long edits=0;
        var available=new HashSet<string>{"system",Saved,One};
        var selected=new List<string>();bool busy=false;
        Func<string,bool> select=value=>{
            if(busy)return false;
            selected.Add(value);active=value;return true;
        };
        Action<string,string,string> step=(key,target,prior)=>state.Step(key,target,prior,active,edits,available.Contains,select);
        step(Game,Saved,"system");step(Game,Saved,"system");
        Check(selected.SequenceEqual(new[]{Saved}),"audio applied once");
        step("","","system");Check(active=="system","restore previous profile on exit");
        step(Game,Saved,"system");Check(active==Saved,"game profile");
        step(Plug,One,"system");Check(active==One,"connected device profile");
        step(Game,Saved,"system");Check(active==Saved,"return to game after unplug");
        edits++;active="system";
        int mark=selected.Count;step(Game,Saved,"system");step(Game,Saved,"system");
        Check(active=="system"&&selected.Count==mark&&state.status!="","manual audio change wins");
        step(Exe,Saved,One);Check(active==Saved,"new game clears override");
        available.Remove(Saved);step(Exe,Saved,One);
        Check(active==One&&state.status!="","missing profile restores prior output");
        available.Add(Saved);step(Exe,Saved,One);
        Check(active==Saved&&state.status=="","recover output on reconnect");
        available.Remove(One);step("","",One);Check(active=="system","missing previous uses system");
        busy=true;step(Game,Saved,"system");
        Check(active=="system"&&state.status!="","busy engine");
        busy=false;step(Game,Saved,"system");
        Check(active==Saved&&state.status=="","retry ready engine");
        step("","","");Check(active==Saved,"no baseline means no assignment");
    }
    public static void Main(string[] args){
        Rules(args[0]);SharedLibrary();Energy(args[0]);Unplug(args[0]);Audio();
        Console.WriteLine("PASS Smart115 | {0} checks | isolated files, Playnite map, rule priority, energy and audio",checks);
    }
}
'@
$folder=Join-Path ([IO.Path]::GetTempPath()) ('luma-smart-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($folder)
try{
    $cs=Join-Path $folder 'Checks.cs'
    $exe=Join-Path $folder 'Checks.exe'
    [IO.File]::WriteAllText($cs,$code,[Text.UTF8Encoding]::new($true))
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warnaserror /optimize+ /target:exe /r:System.Web.Extensions.dll "/out:$exe" $source $cs
    if($LASTEXITCODE){throw 'Smart115 test build failed'}
    & $exe $folder
    if($LASTEXITCODE){throw 'Smart115 validation failed'}
}finally{
    foreach($name in 'Checks.cs','Checks.exe','smart115.json','ac.txt','plugged.dat','battery.dat'){[IO.File]::Delete((Join-Path $folder $name))}
    [IO.Directory]::Delete($folder,$false)
}
