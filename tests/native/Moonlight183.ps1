#requires -Version 7.2
# After build.ps1 -Integrated -LocalGames. Pass the original portable ZIP from
# the pinned installer recipe. Never pair, list a real host or open a stream.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Archive)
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
