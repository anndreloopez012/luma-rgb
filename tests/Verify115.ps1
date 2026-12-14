#requires -Version 5.1
# Resolve engine paths using the launcher's catalog, without querying devices.
[CmdletBinding()]param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
. (Join-Path $root 'installer\Emu110Core.ps1')
$stage=Join-Path ([IO.Path]::GetTempPath()) ('luma-verify-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
try{
    $expected=foreach($item in $script:EmuLock.catalog){
        $dll=if($item.core){Get-EmuCore $item}else{''}
        $item.id+'|'+$item.platform+'|'+(Get-EmuExe $item)+'|'+$dll
    }
    $table=Join-Path $stage 'catalog.txt'
    [IO.File]::WriteAllLines($table,[string[]]$expected,[Text.UTF8Encoding]::new($false))
    $code=@'
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Bench=BenchVerify115;
internal class VerifyChecks {
    static int count;
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);count++;}
    public static int Main(string[] args){
        var table=File.ReadAllLines(args[0]);
        var engines=args[1];var keys=Bench.Cases;
        Check(table.Length==14&&keys.Length==17&&keys.Select(t=>t.id).Distinct().Count()==17,"unique");
        var missing=Bench.Installed(engines,_=>false);
        Check(!missing.Any(v=>v),"empty");
        foreach(var row in table){
            var parts=row.Split('|');
            var t=keys.Single(item=>item.id==parts[0]);
            int i=Array.IndexOf(keys,t);
            Check(t.Emulator&&parts[1]==t.name,"catalog "+t.id);
            var installed=Bench.Installed(engines,path=>path==parts[2]||path==parts[3]);
            Check(installed[i]&&installed.Count(v=>v)==1,"installed "+t.id);
            Check(Bench.Matches(t,engines,parts[2],p=>p==parts[3]),"active "+t.id);
            Check(!Bench.Matches(t,engines,Path.GetFileName(parts[2]),p=>true),"same name");
            if(parts[3]!=""){
                Check(!Bench.Installed(engines,p=>p==parts[2])[i],"missing core");
                Check(!Bench.Matches(t,engines,parts[2],p=>p.EndsWith("wrong.dll")),"another console");
            }
        }
        long now=DateTime.UtcNow.Ticks;
        string req=(now-10)+" all",reply="1\tall\t+\t1\nall\tPrivateLabel\t+";
        Check(Bench.NewSelection(req,reply,now-20,now-2,now),"widget acknowledgement");
        Check(!Bench.NewSelection(req,reply,now-20,now-15,now),"state predates request");
        Check(!Bench.NewSelection(req,reply,now-8,now-2,now),"older visit");
        Check(!Bench.NewSelection(req,reply,now-20,now-2,now+TimeSpan.TicksPerMinute),"stale");
        Check(!Bench.NewSelection(req,reply.Replace("+","!"),now-20,now-2,now),"warning");
        Check(!Bench.NewSelection(req,reply.Replace("all","system"),now-20,now-2,now),"different profile");
        Check(!Bench.NewSelection(req.Replace("all","bad"),reply.Replace("all","bad"),now-20,now-2,now),"untrusted");
        Check(!Bench.NewSelection(null,null,0,0,0),"offline");
        foreach(var first in new[]{0,1}){
            var c=new Bench.Charge();
            Check(!c.Observe(false,first)&&!c.Observe(false,1-first),"no battery");
            Check(!c.Observe(true,first)&&!c.Observe(true,first),"handheld baseline");
            Check(c.Observe(true,1-first),"AC/DC flip");
            Check(!c.Observe(true,-1)&&!c.Observe(true,first),"unknown");
        }
        var file=Path.Combine(Path.GetDirectoryName(args[0]),"verify.json");
        var log=new Bench.Log(file,"qa",1);
        Check(!log.Save(keys[0],"pass",false),"no signal");
        Check(!log.Save(keys[0],"arbitrary",true),"no user text");
        Check(!log.Save(new Bench.Test("private","private"),"pass",true),"no extra case");
        foreach(var t in keys)Check(log.Save(t,"pass",true),"confirm "+t.id);
        Check(log.Save(keys[1],"problem",false),"issue before signal");
        var again=new Bench.Log(file,"qa",1);
        Check(again.Count==17&&again.Get(keys[1]).outcome=="problem","restored");
        Check(new Bench.Log(file,"qa",2).Count==0&&new Bench.Log(file,"qb",1).Count==0,"different OS or release");
        Check(again.Save(keys[1],"",false)&&again.Count==16,"clear result");
        foreach(bool portable in new[]{false,true}){
            string report=again.Report(portable,missing,missing);
            Check(!report.Contains("PrivateLabel")&&!report.Contains("\\")&&!report.Contains("day"),"private");
            Check(report.Contains(portable?"handheld":"desktop"),"edition");
            Check(report.Contains("pending")&&report.Contains("pass"),"status");
            var obj=(Dictionary<string,object>)new JavaScriptSerializer().DeserializeObject(report);
            Check(((object[])obj["tests"]).Length==17&&obj.Count==5,"report shape");
        }
        File.WriteAllText(file,"{");
        var invalid=new Bench.Log(file,"qa",1);
        Check(invalid.unreadable&&invalid.Count==0,"corrupt");
        Check(invalid.Save(keys[0],"problem",false)&&!invalid.unreadable,"recovery");
        Console.WriteLine("PASS Verify115 | {0} checks | 14 engines, manual gate, widget, AC/DC, report",count);
        return 0;
    }
}
'@
    $fixture=Join-Path $stage 'Fixture.cs'
    [IO.File]::WriteAllText($fixture,$code)
    $exe=Join-Path $stage 'Verify.exe'
    $src=Join-Path $root 'src\Desktop\BenchVerify115.cs'
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warnaserror /target:exe /r:System.Web.Extensions.dll "/out:$exe" $src $fixture
    if($LASTEXITCODE){throw 'No se pudo compilar la prueba.'}
    & $exe $table (Join-Path $script:EmuData 'Engines')
    if($LASTEXITCODE){throw 'Falló la verificación de compatibilidad.'}
}finally{
    foreach($name in 'catalog.txt','Verify.exe','Fixture.cs','verify.json'){
        $item=Join-Path $stage $name
        if(Test-Path -LiteralPath $item -PathType Leaf){Remove-Item -LiteralPath $item}
    }
    Remove-Item -LiteralPath $stage
}
