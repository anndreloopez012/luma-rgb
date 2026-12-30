#requires -Version 5.1
# Only the numeric native preview revision is shared with CI and the bundle.
# Never infer it from a filename or rewrite a hash to bump the release.
$definition=Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'installer\Luma.iss'
$lines=[IO.File]::ReadAllLines($definition)
$version=@($lines | Where-Object { $_ -cmatch '^#define NativeRevision ' })
if($version.Count -ne 1 -or $version[0] -cnotmatch '^#define NativeRevision "([1-9][0-9]{2,5})"$'){
    throw 'Invalid native preview revision.'
}
$Matches[1]
