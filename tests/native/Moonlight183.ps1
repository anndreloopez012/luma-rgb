#requires -Version 7.2
# After build.ps1 -Integrated -LocalGames. Pass the original portable ZIP from
# the pinned installer recipe. An optional test checks the pairing boundary
# on a local idle host. Never register a new client or open a stream.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Archive,[switch]$CheckWinpollo)
$ErrorActionPreference='Stop'
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$build=Get-Item -LiteralPath "$root\build"
$source=Get-Content -Raw -LiteralPath "$root\installer\Stream110.ps1"
if(!$IsWindows -or ($build.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
    $source -cnotmatch "handheld=@\('https://github\.com/moonlight-stream/moonlight-qt/releases/download/v6\.2\.0/MoonlightPortable-x64-6\.2\.0\.zip','([a-f0-9]{64})'\)"){
    throw 'Expected the pinned Windows client.'
}
$digest=$Matches[1]
$cli="$root\build\classic\Luma.Native.exe"
$flags=@(& $cli --lab-moon-options | Sort-Object -Unique)
if($LASTEXITCODE -or $flags.Count -lt 10 -or ($flags -notcontains '--multi-controller') -or
   ($flags -notcontains '--no-multi-controller') -or ($flags|Where-Object {$_ -cnotmatch '\A--[a-z-]+\z'})){
    throw 'Build the private lab with -Integrated -LocalGames first.'
}
$archivePath=(Resolve-Path -LiteralPath $Archive).Path
if($archivePath -notmatch '^[A-Za-z]:\\' -or [IO.DriveInfo]::new($archivePath.Substring(0,3)).DriveType -ne 'Fixed'){throw 'Use a local archive.'}
$tree=Join-Path $build.FullName ('moon-test-'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Path $tree -ItemType Directory)
try{
    $reader=[IO.File]::OpenRead($archivePath)
    try{
        if($reader.Length -gt 256MB -or (Get-FileHash -InputStream $reader).Hash -ine $digest){throw 'Unverified Moonlight archive.'}
        $reader.Position=0
        [IO.Compression.ZipFile]::ExtractToDirectory($reader,$tree)
    }finally{$reader.Dispose()}
    $exe="$tree\Moonlight.exe"
    $signature=Get-AuthenticodeSignature -LiteralPath $exe
    if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notlike 'CN=Cameron Gutman,*' -or
        !(Test-Path -LiteralPath "$tree\portable.dat" -PathType Leaf)){throw 'Missing portable mode or unverified publisher.'}
    foreach($part in 'list','stream'){
        $out="$tree\$part.txt"
        $proc=Start-Process -FilePath $exe -ArgumentList $part,'--help' -WindowStyle Hidden -WorkingDirectory $tree -PassThru -RedirectStandardOutput $out -RedirectStandardError "$out.err"
        try{
            if(!$proc.WaitForExit(12000) -or $proc.ExitCode -ne 0){throw 'Client help unavailable.'}
            $proc.WaitForExit()
        }finally{$proc.Dispose()}
        $help=Get-Content -LiteralPath $out -Raw
        $required=@(if($part -eq 'list'){'--csv'}else{$flags})
        foreach($flag in $required){
            if($help -cnotmatch ('(?m)^\s*'+[regex]::Escape($flag)+'(?:\s|$)')){throw "Missing $part option $flag"}
        }
        Write-Host "PASS signed Moonlight 6.2.0 · $part · $($required.Count) flags · offline help only"
    }
    if($CheckWinpollo){
        # A new portable profile must stop at pairing. No
        # PIN, client registration, stream, app command or display capture.
        $config=Join-Path $env:LOCALAPPDATA 'WinhancedStreamingCompanion\Winpollo\config'
        $conf=Join-Path $config 'sunshine.conf'
        $catalog=Join-Path $config 'apps.json'
        if((Get-Service -Name WinpolloService).Status -ne 'Running' -or !(Test-Path $conf -PathType Leaf)){throw 'Winpollo is not ready.'}
        $hash=(Get-FileHash -LiteralPath $catalog).Hash
        $matches186=[regex]::Matches([IO.File]::ReadAllText($conf),'(?im)^[ \t]*port[ \t]*=[ \t]*([^#\r\n]*)')
        $port=if($matches186.Count){[int]$matches186[0].Groups[1].Value.Trim()}else{50489}
        if($port -lt 1024 -or $port -gt 65510 -or $matches186.Count -gt 1){throw 'Check the configured port.'}
        $host186="127.0.0.1:$port"
        $status=Invoke-WebRequest -Uri "http://$host186/serverinfo" -NoProxy -MaximumRedirection 0 -TimeoutSec 3
        $body=if($status.Content -is [byte[]]){[Text.Encoding]::UTF8.GetString($status.Content)}else{[string]$status.Content}
        if($status.StatusCode -ne 200 -or $body -notmatch '<state>SUNSHINE_SERVER_FREE</state>' -or
            $body -notmatch '<currentgame>0</currentgame>'){throw 'Server is busy or not ready.'}
        $proc=Start-Process -FilePath $exe -ArgumentList 'list',$host186,'--csv' -WindowStyle Hidden -WorkingDirectory $tree -PassThru -RedirectStandardOutput "$tree\list-local.txt" -RedirectStandardError "$tree\list-local.err"
        try{
            if(!$proc.WaitForExit(42000)){throw 'Local handshake timeout.'}
            $proc.WaitForExit()
            $result=[IO.File]::ReadAllText("$tree\list-local.err")
            if($proc.ExitCode -eq 0 -or (Get-Item "$tree\list-local.txt").Length -gt 0){throw 'Unexpected application list for a new client.'}
            if($result -notmatch 'not been paired|not paired|no (?:está |se ha )?(?:vinculado|emparejado|enlazado)'){
                if($result -match 'failed to connect|no se pudo conectar'){throw 'Winpollo not reachable from the official client.'}
                throw 'Unexpected response to the pairing check.'
            }
        }finally{$proc.Dispose()}
        if((Get-FileHash -LiteralPath $catalog).Hash -ne $hash){throw 'Server catalog changed during the probe.'}
        Write-Host "PASS real Moonlight reached local Winpollo, fresh client refused before listing apps, host catalog unchanged. No pairing or video."
    }
}finally{
    $folder=Get-Item -LiteralPath $tree
    if($folder.FullName -ine $tree -or $folder.Parent.FullName -ine $build.FullName -or
       $folder.Name -cnotmatch '^moon-test-[0-9a-f]{32}$' -or ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
       (Get-ChildItem -LiteralPath $tree -Recurse -Force -Attributes ReparsePoint |Select-Object -First 1) -or
       (Get-Process -Name Moonlight -ErrorAction SilentlyContinue|Where-Object {$_.Path -ieq "$tree\Moonlight.exe"})){
        throw 'Unexpected test path or client still active.'
    }
    Remove-Item -LiteralPath $tree -Recurse -Force
}
