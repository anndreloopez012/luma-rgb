# A real HTTPS read via the same .NET Framework target as the shipped executable.
# Never launches a downloaded file. The optional directory checks the staged release.
[CmdletBinding()]
param([string]$PackageDirectory)
$ErrorActionPreference='Stop'
$here=Split-Path $PSScriptRoot -Parent
$code=Get-Content -LiteralPath (Join-Path $here 'src\Desktop\Updates80.cs') -Raw
$code=$code.Substring(0,$code.IndexOf('partial class Luz'))
$stage=Join-Path $env:TEMP ('luma-channel-'+[Guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $stage)
$test=@'
public static class ChannelTest80 {
    public static int Main(string[] args){
        try{
            var channel=Releases80.Query();
            if(channel.current.version!=Releases80.Current||channel.previous==null)return 2;
            if(args.Length==1){
                foreach(var part in channel.current.files){
                    using(var f=File.OpenRead(Path.Combine(args[0],part.name))){
                        if(!Releases80.Verify(part,f))return 3;
                    }
                }
            }
            Console.WriteLine("PASS HTTPS Luma "+channel.current.version+" / "+channel.previous.version);
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
    }
}
'@
try{
    [IO.File]::WriteAllText("$stage\Channel.cs",$code+$test)
    & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /r:System.Web.Extensions.dll "/out:$stage\Channel.exe" "$stage\Channel.cs" "$here\src\Desktop\UpdateWorker100.cs"
    if($LASTEXITCODE){throw 'Channel test compilation'}
    $options=@()
    if($PackageDirectory){$options=@((Resolve-Path -LiteralPath $PackageDirectory).Path)}
    & "$stage\Channel.exe" @options
    if($LASTEXITCODE){throw "Channel validation $LASTEXITCODE"}
}finally{
    foreach($name in "Channel.exe","Channel.cs"){
        $item=Join-Path $stage $name
        if(Test-Path -LiteralPath $item){Remove-Item -LiteralPath $item}
    }
    Remove-Item -LiteralPath $stage
}
