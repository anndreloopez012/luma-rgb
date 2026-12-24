# The managed WPF SDK is a build dependency. Never run an Edge installer.
param([string]$Output)
$ErrorActionPreference='Stop'
$version='1.0.4443.33'
$digest='A570CB0767DB31C525040C4F889AA32CEDBD71FF92D5FC2E0E98B85F9530D44B'
$archive=Join-Path $Output "microsoft.web.webview2.$version.nupkg"
if(!(Test-Path -LiteralPath $archive)){
    $url="https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg"
    $tmp="$archive.$([Guid]::NewGuid().ToString('N')).tmp"
    try {
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $tmp -TimeoutSec 60
        if((Get-FileHash -LiteralPath $tmp).Hash -ne $digest){throw 'WebView2 SDK hash mismatch'}
        [IO.File]::Move($tmp,$archive)
    } finally {
        if(Test-Path -LiteralPath $tmp){Remove-Item -LiteralPath $tmp}
    }
}
if((Get-FileHash -LiteralPath $archive).Hash -ne $digest){throw 'Unrecognized SDK archive'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead($archive)
try{
    foreach($name in 'lib/net462/Microsoft.Web.WebView2.Wpf.dll','lib/net462/Microsoft.Web.WebView2.Core.dll','build/native/x64/WebView2Loader.dll','LICENSE.txt','NOTICE.txt'){
        $entry=$zip.GetEntry($name)
        if(!$entry){throw "Missing $name"}
        $dest=Join-Path $Output $(if($name.EndsWith('.txt')){"WebView2.$name"}else{$entry.Name})
        if((Test-Path -LiteralPath $dest) -and ((Get-Item -LiteralPath $dest).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Invalid output path'}
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$dest,$true)
        if($dest.EndsWith('.dll')){
            $sig=Get-AuthenticodeSignature -LiteralPath $dest
            if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notlike 'CN=Microsoft Corporation,*'){throw "Publisher verification failed for $name"}
        }
    }
}finally{$zip.Dispose()}
