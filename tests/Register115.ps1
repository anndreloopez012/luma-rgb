#requires -Version 5.1
# Compile the same code as the worker. The test uses a map in memory instead of HKCU.
[CmdletBinding()]
param([switch]$CheckBuild,[string]$Bundle)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$source=[IO.File]::ReadAllText((Join-Path $repo 'src\Desktop\UpdateWorker100.cs'))
$part=[regex]::Match($source,'(?s)#region Registration115\s+(.*?)#endregion')
if(!$part.Success){throw 'Registration helper missing'}
$test=@'
namespace LumaSetup115 {
    using System;
    using System.IO;
    using System.Collections.Generic;
    using System.Security.Cryptography;
    static class TestRegistration {
        const string Root=@"F:\LumaPC";
        const string Tool=Root+@"\unins019.exe";
        const string Uninstall="\""+Tool+"\"";
        const string Latest="11.5";
        const string Old="6.0";
        static Dictionary<string,object> values;
        static int checks,writes;
        static void Assert(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);checks++;}
        static void Reject(Action a,string name){
            try{a();}catch(InvalidDataException){checks++;return;}
            throw new Exception("Accepted "+name);
        }
        static void Init(){
            writes=0;
            values=new Dictionary<string,object>{
                {"InstallLocation",Root+@"\"},{"Inno Setup: App Path",Root},{"Publisher","Luma RGB"},
                {"DisplayIcon",Root+@"\Luma.exe"},{"DisplayName","Luma Hub versión "+Old},
                {"UninstallString",Uninstall},{"QuietUninstallString",Uninstall+" /SILENT"},
                {"DisplayVersion",Old},{"VersionMinor",0},{"MinorVersion",0},{"MajorVersion",6},{"VersionMajor",6},
                {"Inno Setup: Selected Tasks","widgets,mobile"},{"InstallDate","20260101"}};
        }
        static string Apply(bool save,int fail=0,string label=Latest){
            Action<string,object> write=null;
            if(save)write=(k,v)=>{
                if(++writes==fail)throw new InvalidDataException("Injected error");
                values[k]=v;
            };
            return Registration.Run(Root,label,k=>values[k],write,p=>Assert(p==Tool,"fixed uninstaller path"));
        }
        static void Invalid(string key,object value){
            Init();values[key]=value;
            Reject(()=>Apply(true),key);
            Assert(writes==0,"no write "+key);
        }
        public static void Main(string[] args){
            Init();Assert(Apply(false).Contains("6.0 → 11.5")&&writes==0,"dry run");
            Assert(Apply(true).Contains(Latest)&&writes==6,"update six fields");
            Assert((string)values["DisplayName"]=="Luma Hub versión "+Latest,"localized title");
            Assert((string)values["DisplayVersion"]==Latest,"version");
            Assert((int)values["VersionMinor"]==5&&(int)values["MinorVersion"]==5&&
                   (int)values["MajorVersion"]==11&&(int)values["VersionMajor"]==11,"numeric fields");
            Assert((string)values["UninstallString"]==Uninstall&&
                   (string)values["QuietUninstallString"]==Uninstall+" /SILENT"&&
                   (string)values["InstallDate"]=="20260101"&&
                   (string)values["Inno Setup: Selected Tasks"]=="widgets,mobile","base intact");
            Apply(true);Assert(writes==6,"idempotent");
            Reject(()=>Apply(true,0,"11.4"),"downgrade");
            Init();values["DisplayName"]="Luma Hub";Apply(true);Assert((string)values["DisplayName"]=="Luma Hub","fixed name");
            Init();values["DisplayName"]="Luma Hub version 6.0";Apply(true);Assert((string)values["DisplayName"]=="Luma Hub version "+Latest,"English name");
            Invalid("Publisher","Other");
            Invalid("DisplayIcon",Root+@"\Another.exe");
            Invalid("InstallLocation",Root+"2");
            Invalid("Inno Setup: App Path",Root+"2");
            Invalid("DisplayVersion","6.0.1");
            Invalid("DisplayVersion","5.9");
            Invalid("MajorVersion","6");
            Invalid("DisplayName","Another 6.0");
            Invalid("UninstallString",Uninstall+" /SILENT");
            Invalid("QuietUninstallString",Uninstall);
            Invalid("UninstallString","\""+Root+@"\..\unins001.exe"+"\"");
            for(int i=1;i<=6;i++){
                Init();var old=new Dictionary<string,object>(values);
                Reject(()=>Apply(true,i),"failed write");
                foreach(var field in old)Assert(Object.Equals(values[field.Key],field.Value),"rollback "+field.Key);
            }
            string digest;
            using(var sha=SHA256.Create())
            using(var f=File.OpenRead(args[0]))digest=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
            Registration.VerifyBinary(args[0],Latest,digest,true);checks++;
            Registration.VerifyBinary(args[0],"11.6",digest,false);checks++;
            Reject(()=>Registration.VerifyBinary(args[0],Latest,new string('0',64),true),"hash");
            Reject(()=>Registration.VerifyBinary(args[0],"11.6",digest,true),"version");
            Reject(()=>Registration.VerifyBinary(args[1],Latest,digest,true),"filename");
            Console.WriteLine("PASS Registration115 | {0} assertions | isolated",checks);
        }
    }
}
'@
$folder=Join-Path ([IO.Path]::GetTempPath()) ('luma-registration-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($folder)
try{
    $csc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $cs=Join-Path $folder 'test.cs'
    $exe=Join-Path $folder 'Luma.exe'
    $copy=Join-Path $folder 'Other.exe'
    [IO.File]::WriteAllText($cs,@'
[assembly: System.Reflection.AssemblyFileVersion("11.5.0.0")]
[assembly: System.Reflection.AssemblyProduct("Luma Hub")]
[assembly: System.Reflection.AssemblyCompany("Luma RGB")]
'@+[Environment]::NewLine+$part.Groups[1].Value+[Environment]::NewLine+$test,[Text.UTF8Encoding]::new($true))
    & $csc /nologo /warnaserror /optimize+ /target:exe "/out:$exe" $cs
    if($LASTEXITCODE){throw 'Register115 fixture build failed'}
    [IO.File]::Copy($exe,$copy)
    & $exe $exe $copy
    if($LASTEXITCODE){throw 'Register115 validation failed'}
}finally{
    foreach($name in 'Other.exe','Luma.exe','test.cs'){[IO.File]::Delete((Join-Path $folder $name))}
    [IO.Directory]::Delete($folder,$false)
}

if($CheckBuild){
    $sign=Join-Path $repo 'scripts\Sign-Luma80.ps1'
    $requests=@(@{Core='Luma.exe'},@{Core='LumaUpdate.exe'},@{WidgetDirectory=(Join-Path $repo 'build\Widget')})
    if($Bundle){$requests+=@{Bundle=$Bundle}}
    foreach($request in $requests){
        $review=& $sign @request -CheckInputs
        if($review.Signed -or $review.CertificateChecked -or $review.InputSha256 -notmatch '^[A-F0-9]{64}$'){
            throw 'Expected an unsigned input and SHA-256'
        }
        $wrongDigest='0'*64
        $refused=$false
        try{& $sign @request -CheckInputs -ExpectedSha256 $wrongDigest | Out-Null}
        catch{if($_.Exception.Message -match 'Input SHA-256 mismatch'){$refused=$true}else{throw}}
        if(!$refused){throw 'An incorrect hash was accepted.'}
        $repeat=& $sign @request -CheckInputs -ExpectedSha256 $review.InputSha256
        if($repeat.InputSha256 -ne $review.InputSha256){throw 'Unexpected digest change.'}
        "PASS $($review.Target) | SHA-256 and rejection | unsigned"
    }
}
