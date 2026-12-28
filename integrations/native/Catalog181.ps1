#requires -Version 7.0
# Use only a verified upgrade payload. The staging entry point exits before
# opening a window, registering the tray process or starting any client.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$StageRoot,
    [string]$SourceRoot,
    [string]$PosterCache,
    [switch]$LibraryDetails,
    [switch]$ClientAwards,
    [switch]$VerifyOnly
)
$ErrorActionPreference='Stop'
if(!$VerifyOnly -and [string]::IsNullOrWhiteSpace($SourceRoot)){throw 'Missing source directory'}
function Resolve-Catalog181([string]$InputPath){
    $folder=Get-Item -LiteralPath $InputPath -Force
    if(!$folder.PSIsContainer -or $folder.FullName -notmatch '^[A-Za-z]:\\' -or
        ([IO.DriveInfo]::new($folder.Root.FullName)).DriveType -notin 'Fixed','Removable'){throw 'Expected local directory'}
    for($item=$folder;$null -ne $item;$item=$item.Parent){
        if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected linked directory'}
    }
    return $folder.FullName
}
$stage=Resolve-Catalog181 $StageRoot
if(!$VerifyOnly){
    $source=Resolve-Catalog181 $SourceRoot
    if($source -ieq $stage -or (Test-Path -LiteralPath "$stage\Preview")){throw 'A separate fresh staging directory is required'}
}
$binary=Get-Item -LiteralPath "$stage\Luma.exe" -Force
if($binary.PSIsContainer -or $binary.Attributes -band [IO.FileAttributes]::ReparsePoint -or $binary.LinkType){throw 'Unexpected linked assembly'}
$entry=[Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($binary.FullName))
if(!$entry.Contains('CatalogTransfer181')){throw 'Verified payload lacks the catalog conversion module'}
$child=[Diagnostics.ProcessStartInfo]::new()
$child.UseShellExecute=$false
$child.CreateNoWindow=$true
$child.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$child.FileName=$binary.FullName
$child.WorkingDirectory=$stage
$child.ArgumentList.Add('--stage-catalog181')
if($VerifyOnly){$child.ArgumentList.Add('--verify')}else{$child.ArgumentList.Add($source)}
$child.Environment['LUMA_STAGE_CATALOG181']=$stage
[void]$child.Environment.Remove('LUMA_STAGE_POSTERS182')
[void]$child.Environment.Remove('LUMA_CLIENT_AWARDS184')
if($ClientAwards -and !$VerifyOnly){$child.Environment['LUMA_CLIENT_AWARDS184']='1'}
if(!$VerifyOnly -and $PosterCache){
    if(![IO.Path]::IsPathFullyQualified($PosterCache)){throw 'Absolute poster cache path required'}
    $child.Environment['LUMA_STAGE_POSTERS182']=Resolve-Catalog181 $PosterCache
}
$child.RedirectStandardError=$true
$child.RedirectStandardOutput=$true
[void]$child.Environment.Remove('LUMA_STAGE_DETAILS187')
$ephemeral=$null
$proc=$null
try{
    if($LibraryDetails -and !$VerifyOnly){
        & "$PSScriptRoot\ReadDetails187.ps1" -StageRoot $stage
        $ephemeral=Join-Path $stage 'details187.bin'
        $child.Environment['LUMA_STAGE_DETAILS187']='1'
    }
    $proc=[Diagnostics.Process]::Start($child)
    $summary=$proc.StandardOutput.ReadToEndAsync()
    $message=$proc.StandardError.ReadToEndAsync()
    if(!$proc.WaitForExit(180000)){throw 'Catalogue transfer timeout. Leave the staging folder untouched.'}
    if($proc.ExitCode -ne 0 -or !$summary.Result.StartsWith('PASS catalog-only |')){
        throw ('Catalogue staging verification failed. '+$message.Result.Trim())
    }
    $summary.Result.Trim()
}finally{
    if($proc){$proc.Dispose()}
    if($ephemeral -and (Test-Path -LiteralPath $ephemeral)){Remove-Item -LiteralPath $ephemeral}
}
