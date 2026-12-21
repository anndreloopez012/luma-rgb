# Run the real shortcut manager in isolated folders, never toggle the host's gaming mode.
$ErrorActionPreference='Stop'
$root=Join-Path ([IO.Path]::GetTempPath()) ('Luma-Inicio-'+[Guid]::NewGuid().ToString('N'))
$source=@'
using System;
using System.IO;
using System.Linq;
internal static class InicioFixture {
    static void Check(bool pass,string label){if(!pass)throw new Exception(label);}
    [STAThread]
    public static void Main(string[] args){
        var home=args[0];
        var current=Directory.CreateDirectory(Path.Combine(home,"Inicio")).FullName;
        var all=Directory.CreateDirectory(Path.Combine(home,"Everyone")).FullName;
        var state=Directory.CreateDirectory(Path.Combine(home,"Config")).FullName;
        var exe=Path.Combine(state,"LumaInicio.exe");
        var deck=Path.Combine(state,"Playnite.FullscreenApp.exe");
        var old=Path.Combine(state,"Sesion.exe");
        var path=Path.Combine(current,"Luma Consola.lnk");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        Action<string,string> write=(link,target)=>{
            dynamic item=shell.CreateShortcut(link);
            item.TargetPath=target;item.Arguments="--inicio";item.Save();
        };
        Func<bool,bool,bool,int> change=(remove,other,support)=>LumaInicio.ManageLink(current,all,state,exe,deck,remove,other,support);
        File.WriteAllText(exe,"");
        Check(change(false,false,true)==4&&!File.Exists(path),"missing library");
        File.WriteAllText(deck,"");
        Check(change(false,true,true)==11&&!File.Exists(path),"other Run entry");
        var common=Path.Combine(all,"Consola.lnk");
        write(common,deck);
        Check(change(false,false,true)==11&&!File.Exists(path),"shared shortcut");
        File.Delete(common);
        Check(change(false,false,false)==10&&File.Exists(path),"fullscreen fallback");
        var bytes=File.ReadAllBytes(path);
        Check(change(false,false,true)==0&&bytes.SequenceEqual(File.ReadAllBytes(path)),"idempotent");
        Check(change(true,false,true)==0&&!File.Exists(path),"remove owned shortcut");
        write(path,deck);
        Check(change(false,false,true)==11&&change(true,false,true)==11&&File.Exists(path),"respect unrelated shortcut");
        File.Delete(path);
        File.WriteAllText(old,"");
        write(path,old);
        bytes=File.ReadAllBytes(path);
        Check(change(false,false,true)==0&&File.Exists(path),"migrate known launcher");
        Check(((string)shell.CreateShortcut(path).TargetPath)==exe,"actual destination");
        Check(change(true,false,true)==0&&bytes.SequenceEqual(File.ReadAllBytes(path)),"restore previous target");
        int crash=unchecked((int)0xe0434352);
        Check(LumaInicio.Crash140(crash,true,false,false),"managed failure");
        Check(!LumaInicio.Crash140(crash,false,false,false)&&!LumaInicio.Crash140(crash,true,true,false)&&
            !LumaInicio.Crash140(crash,true,false,true),"no retries, no session interruptions");
        foreach(int code in new[]{0,1,2,-1,unchecked((int)0xc000013a)})
            Check(!LumaInicio.Crash140(code,true,false,false),"closing is not a crash");
        int cases=0;
        foreach(string id in new[]{"Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App","Luma.Inicio_y2wv709yx9gvp!Inicio","","other"}){
            foreach(bool? active in new bool?[]{null,true,false}){
                for(int k=0;k<8;k++){
                    bool send=LumaInicio.CanEnter(id,active,(k&1)>0,(k&2)>0,(k&4)>0);
                    Check(send==(k==2&&active==false&&id.Length>5),"unexpected mode switch");cases++;
                }
            }
        }
        Console.WriteLine("PASS Inicio - {0} state combinations, isolated startup, conflict, migration and rollback",cases);
    }
}
'@
[void][IO.Directory]::CreateDirectory($root)
try{
    [IO.File]::WriteAllText("$root\Test.cs",$source)
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /main:InicioFixture "/out:$root\Check.exe" "$PSScriptRoot\..\installer\LumaInicio.cs" "$root\Test.cs"
    if($LASTEXITCODE){throw 'compile Inicio'}
    & "$root\Check.exe" $root
    if($LASTEXITCODE){throw 'Inicio tests'}
}finally{
    if((Get-Item -LiteralPath $root).FullName -ne $root -or (Split-Path $root -Leaf) -notmatch '^Luma-Inicio-[0-9a-f]{32}$'){throw 'Unexpected fixture'}
    Remove-Item -LiteralPath $root -Recurse -Force
}
