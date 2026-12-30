#requires -Version 7.2
# Shared by export verification and offline upgrade. Extract only to a fresh
# staging directory. Catalog181 validates every record with the staged engine.
function Confirm-CatalogPath189([string]$Path,[switch]$Folder){
    if($Path -notmatch '^[A-Za-z]:\\' -or [IO.Path]::GetFullPath($Path) -ine $Path -or
        [IO.DriveInfo]::new($Path.Substring(0,3)).DriveType -ne 'Fixed'){throw 'Local absolute path required.'}
    $entry=Get-Item -LiteralPath $Path -Force
    if($entry.FullName -ine $Path -or $entry.PSIsContainer -ne $Folder.IsPresent -or
       (!$entry.PSIsContainer -and $entry.LinkType)){throw 'Unexpected recovery path.'}
    while($entry){
        if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Recovery refuses redirected paths.'}
        $entry=if($entry -is [IO.DirectoryInfo]){$entry.Parent}else{$entry.Directory}
    }
}

function Expand-VerifiedCatalog189([string]$Path,[string]$Base,[string]$Digest){
    $catalog=Join-Path $PSScriptRoot 'Catalog181.ps1'
    $entropy=[Text.Encoding]::UTF8.GetBytes('Luma.Catalog.Recovery.182')
    $scope=[Security.Cryptography.DataProtectionScope]::CurrentUser
    $pattern='\A(?:catalog-proof181\.dat|Art\\(?:catalog\.dat|facts187\.dat|[a-f0-9]{32}\.(?:image|wall))|Community\\awards-[a-f0-9]{32}\.dat|Stores\\library\.dat|players\.json|(?:player|collections)-[1-8]\.json)\z'
    if([IO.Path]::GetExtension($Path) -ine '.lumacatalog'){throw 'Use a private Luma catalogue.'}
    Confirm-CatalogPath189 $Base -Folder
    Confirm-CatalogPath189 $Path
    if((Get-Item -LiteralPath $Path).Length -gt 2GB){throw 'Archive too large.'}
    $dst="$Base\Preview"
    if(Test-Path -LiteralPath $dst){throw 'The destination must be empty.'}
    $reader=[IO.File]::Open($Path,'Open','Read','Read')
    try{
        if($Digest){
            if($Digest -notmatch '\A[0-9a-f]{64}\z' -or (Get-FileHash -InputStream $reader -Algorithm SHA256).Hash -ine $Digest){throw 'The selected backup has changed.'}
            $reader.Position=0
        }
        $container=[IO.Compression.ZipArchive]::new($reader,[IO.Compression.ZipArchiveMode]::Read,$true)
        [void](New-Item -ItemType Directory -Path $dst)
        try{
            $size=0L;$count=0
            if(!$container.Entries.Count -or $container.Entries.Count -gt 40032){throw 'Invalid catalogue length.'}
            foreach($entry in $container.Entries){
                if($entry.FullName -cne [string](++$count) -or $entry.Length -lt 1 -or $entry.Length -gt 17MB -or
                   ($size+=$entry.Length) -gt 2GB){throw 'Invalid catalogue entry.'}
                $inputStream=$entry.Open()
                try{
                    $buffer=[byte[]]::new($entry.Length)
                    for($offset=0;$offset -lt $buffer.Length;$offset+=$n){
                        $n=$inputStream.Read($buffer,$offset,$buffer.Length-$offset)
                        if(!$n){throw 'Truncated recovery record.'}
                    }
                    if($inputStream.ReadByte() -ne -1){throw 'Oversized recovery record.'}
                }finally{$inputStream.Dispose()}
                $plain=[Security.Cryptography.ProtectedData]::Unprotect($buffer,$entropy,$scope)
                $index=[Array]::IndexOf($plain,[byte]0)
                if($index -lt 1 -or $index -gt 100 -or $plain.Length-$index-1 -gt 16MB){throw 'Invalid record header.'}
                $name=[Text.UTF8Encoding]::new($false,$true).GetString($plain,0,$index)
                if($name -cnotmatch $pattern){throw 'Unexpected catalogue record.'}
                $parent=Split-Path -LiteralPath "$dst\$name"
                [void][IO.Directory]::CreateDirectory($parent)
                Confirm-CatalogPath189 $parent -Folder
                $out=[IO.File]::Open("$dst\$name",'CreateNew','Write','None')
                try{$out.Write($plain,$index+1,$plain.Length-$index-1)}finally{$out.Dispose()}
            }
        }finally{$container.Dispose()}
    }finally{$reader.Dispose()}
    $proofFile="$dst\catalog-proof181.dat"
    Confirm-CatalogPath189 $proofFile
    $proof=[Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($proofFile),[Text.Encoding]::UTF8.GetBytes('Luma.CatalogProof.181'),$scope)
    $indexDoc=[Text.Encoding]::UTF8.GetString($proof)|ConvertFrom-Json -AsHashtable
    if($count -ne 1+$indexDoc.hashes.Count){throw 'Extra records outside the verified inventory.'}
    & $catalog -StageRoot $Base -VerifyOnly
}
