using System;
using System.IO;

// Fake binaries. No real signature, child process, registry write or user
// installation is involved. The production call supplies Journal130.Trusted.
static class Interrupted130 {
    sealed class Scenario {
        internal readonly string root,id,app,worker,dir,backup,next,marker,hash;
        internal Scenario(string parent){
            root=Directory.CreateDirectory(Path.Combine(parent,Guid.NewGuid().ToString("N"))).FullName;
            id=Guid.NewGuid().ToString("N");
            app=Path.Combine(root,"Luma.exe");
            worker=Path.Combine(root,"LumaUpdate.exe");
            dir=Directory.CreateDirectory(Path.Combine(root,"Updates","Core",id)).FullName;
            backup=Path.Combine(dir,"anterior.exe");
            next=Path.Combine(dir,"Luma.exe");
            marker=Core100.Journal130.Marker(root);
            File.WriteAllText(app,"known good");File.WriteAllText(worker,"update worker");
            File.WriteAllText(next,"trial");hash=Core100.Digest(next);
        }
        internal Core100.Journal130 Prepare(){
            return Core100.Journal130.Begin(root,id,hash.ToLowerInvariant(),"13.0",Core100.Digest(app),Core100.Digest(worker));
        }
        internal Core100.Journal130 Interrupted(){
            Prepare();
            File.Replace(next,app,backup);
            return Core100.Journal130.Read(root);
        }
        internal bool Old {get{return File.ReadAllText(app)=="known good"&&File.ReadAllText(next)=="trial";}}
    }
    internal static void Run(Action<bool,string> check){
        var temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumaPending-"+Guid.NewGuid().ToString("N"))).FullName;
        Action<Action,string> reject=(operation,scenario)=>{
            bool refused=false;
            try{operation();}catch(InvalidDataException){refused=true;}catch(IOException){refused=true;}
            check(refused,scenario);
        };
        try{
            var before=new Scenario(temp);
            reject(()=>Core100.Journal130.Begin(before.root,before.id,before.hash,"13.0",new string('0',64),Core100.Digest(before.worker)),"Preflight digest changed");
            reject(()=>Core100.Journal130.Begin(before.root,before.id,before.hash,"13.0",Core100.Digest(before.app),new string('0',64)),"Preflight worker changed");
            check(!File.Exists(before.marker)&&before.Old,"No marker on preflight failure");
            before.Prepare();
            check(File.Exists(before.marker)&&before.Old,"Pending record precedes replacement");
            reject(()=>before.Prepare(),"Pending transaction excludes a second attempt");
            var loaded=Core100.Journal130.Read(before.root);
            check(!loaded.Trial(),"Interrupted before replacement leaves original in place");
            loaded.Finish(false);
            check(before.Old&&!File.Exists(before.marker),"Mark interrupted preparation handled");
            var healthy=new Scenario(temp);
            var ready=healthy.Prepare();
            check(Core100.Swap(healthy.app,healthy.next,healthy.backup,healthy.hash,()=>true,ready.original),"Healthy probe");
            ready.Finish(true);
            check(File.ReadAllText(healthy.app)=="trial"&&File.ReadAllText(healthy.backup)=="known good"&&
                !File.Exists(healthy.marker),"Confirmed startup retains backup but retires journal");
            var trial=new Scenario(temp);
            var pending=trial.Interrupted();
            check(pending.Trial()&&pending.id==trial.id,"Interruption after replacement is recognized");
            reject(()=>pending.Restore(pending.Trusted),"Untrusted location never restores a binary");
            reject(()=>pending.Restore(()=>false),"Rejected signer stops recovery");
            check(File.Exists(trial.marker)&&pending.Trial(),"Failed trust check keeps evidence");
            pending.Restore(()=>true);
            check(trial.Old&&!File.Exists(trial.marker),"Trusted rollback preserves trial and known good");
            reject(()=>pending.Restore(()=>true),"Cannot replay completed recovery");
            var repeated=new Scenario(temp);
            repeated.Interrupted();
            File.Replace(repeated.backup,repeated.app,repeated.next);
            var after=Core100.Journal130.Read(repeated.root);
            check(!after.Trial(),"Second interruption after rollback is idempotent");
            after.Finish(false);
            check(repeated.Old&&!File.Exists(repeated.marker),"Restart after rollback leaves known good alone");
            foreach(string which in new[]{"app","worker","backup","journal","id","version","path","missing","collision"}){
                var changed=new Scenario(temp);changed.Interrupted();
                switch(which){
                    case "app":File.WriteAllText(changed.app,"replacement");break;
                    case "worker":File.WriteAllText(changed.worker,"different updater");break;
                    case "backup":File.WriteAllText(changed.backup,"changed after swap");break;
                    case "journal":File.AppendAllText(changed.marker,new String('a',257));break;
                    case "id":File.WriteAllText(changed.marker,File.ReadAllText(changed.marker).Replace(changed.id,new String('0',32)));break;
                    case "version":File.WriteAllText(changed.marker,File.ReadAllText(changed.marker).Replace("13.0","13.0 -payload"));break;
                    case "path":File.WriteAllText(changed.marker,File.ReadAllText(changed.marker).Replace(changed.id,@"..\..\unexpected"));break;
                    case "missing":File.Delete(changed.backup);break;
                    case "collision":File.WriteAllText(changed.next,"unrelated file");break;
                }
                var digest=Core100.Digest(changed.app);
                reject(()=>Core100.Journal130.Read(changed.root).Restore(()=>true),"Modified "+which+" blocks rollback");
                check(digest==Core100.Digest(changed.app)&&File.Exists(changed.marker),"Keep existing files on "+which);
            }
            var race=new Scenario(temp);
            var checkAgain=race.Interrupted();
            reject(()=>checkAgain.Restore(()=>{File.WriteAllText(race.backup,"different copy");return true;}),"Recheck after signature validation");
            check(File.ReadAllText(race.app)=="trial"&&File.Exists(race.marker),"Do not promote changed backup");
            var mismatch=new Scenario(temp);
            var m=mismatch.Prepare();
            File.WriteAllText(mismatch.app,"another install");
            reject(()=>Core100.Swap(mismatch.app,mismatch.next,mismatch.backup,mismatch.hash,()=>true,m.original),"Recheck installed digest before swap");
            check(!File.Exists(mismatch.backup)&&File.ReadAllText(mismatch.app)=="another install","Preserve intervening installation");
        }finally{
            if(String.Equals(Path.GetDirectoryName(temp),Path.GetTempPath().TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)&&
               System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(temp),@"\ALumaPending-[a-f0-9]{32}\z"))
                Directory.Delete(temp,true);
        }
    }
}
