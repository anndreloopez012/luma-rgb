#requires -Version 5.1
# Luma uses one preference per platform. These are the values consumed by
# the locked builds, not UI indices. See docs/IDIOMAS-113.md for sources.
$script:EmuLanguages113=[ordered]@{
    es=[pscustomobject]@{label='Español';retro=3;ds='es';gc=4;azahar='Spanish';eden=5;qt='es';ps2='es-ES';rpcs='Spanish';ps4=3}
    'es-419'=[pscustomobject]@{label='Español latino';eden=14;qt='es';ps2='es-419';ps4=20}
    en=[pscustomobject]@{label='Inglés';retro=0;ds='en';gc=1;azahar='English';eden=1;qt='en';ps2='en-US';rpcs='English (US)';ps4=1}
    fr=[pscustomobject]@{label='Francés';retro=2;ds='fr';gc=3;azahar='French';eden=2;qt='fr';ps2='fr-FR';rpcs='French';ps4=2}
    de=[pscustomobject]@{label='Alemán';retro=4;ds='de';gc=2;azahar='German';eden=3;qt='de';ps2='de-DE';rpcs='German';ps4=4}
}

function Test-EmuLanguage113([string]$SystemId,[string]$Language){
    return $Language -cin $script:EmuLanguages113.Keys -and
        ($Language -cne 'es-419' -or $SystemId -in 'switch','ps2','ps4')
}
function Read-EmuLanguages113 {
    $file=Join-Path $script:EmuData 'languages.json'
    $prefs=@{}
    if([IO.File]::Exists($file)){
        if(([IO.File]::GetAttributes($file) -band [IO.FileAttributes]::ReparsePoint)){throw 'La lista de idiomas es un enlace.'}
        $data=[IO.File]::ReadAllText($file)|ConvertFrom-Json
        foreach($system in $script:EmuLock.catalog){
            $id=$system.id
            if(Test-EmuLanguage113 $id $data.$id){$prefs[$id]=$data.$id}
        }
    }
    return $prefs
}
function Get-EmuLanguage113([string]$SystemId){
    [void](Get-EmuProfile $SystemId)
    $prefs=Read-EmuLanguages113
    if($prefs.ContainsKey($SystemId)){return $prefs[$SystemId]}
    return 'es'
}

function Set-EmuRetroOption113([string]$File,[string]$Key,[string]$Value){
    $line=$Key+' = "'+$Value+'"'
    $text=if([IO.File]::Exists($File)){[IO.File]::ReadAllText($File)}else{''}
    $pattern='(?m)^[ \t]*'+[regex]::Escape($Key)+'[ \t]*=[^\r\n]*'
    if($text -match $pattern){
        $updated=$text -replace $pattern,$line
    }else{
        $separator=if($text.Length -and !$text.EndsWith([char]10)){[Environment]::NewLine}else{''}
        $updated=$text+$separator+$line+[Environment]::NewLine
    }
    if($text -cne $updated){Write-EmuText $File $updated}
}

# Edit System / Language only in RPCS3's block-style YAML. Preserve comments,
# other groups (including keys also named Language), document markers and data.
function Set-EmuRpcLanguage113([string]$File,[string]$Language){
    $lines=[Collections.Generic.List[string]]::new()
    if([IO.File]::Exists($File)){$lines.AddRange([IO.File]::ReadAllLines($File))}
    $start=-1;$end=$lines.Count;$key=-1;$indent=''
    for($i=0;$i -lt $lines.Count;$i++){
        $line=$lines[$i]
        if($line -match '^\s*(#.*)?$'){continue}
        if($line -match '^\.\.\.\s*$'){if($end -eq $lines.Count){$end=$i};break}
        if($line -cmatch '^System\s*:'){
            if($start -ge 0 -or $line -cnotmatch '^System\s*:\s*(#.*)?$'){return $false}
            $start=$i;continue
        }
        if($start -ge 0 -and $end -eq $lines.Count){
            if($line -match '^\S'){$end=$i;continue}
            if(!$indent -and $line -match '^( +)\S'){$indent=$Matches[1]}
            if($indent -and $line -cmatch ('^'+$indent+'Language\s*:')){
                if($key -ge 0){return $false}
                $key=$i
            }
        }
    }
    if($start -lt 0){$lines.Insert($end,'System:');$end++}
    if(!$indent){$indent='  '}
    $new=$indent+'Language: '+$Language
    if($key -ge 0){
        if($lines[$key] -match '(\s+#.*)$'){$new+=$Matches[1]}
        if($lines[$key] -ceq $new){return $true}
        $lines[$key]=$new
    }else{$lines.Insert($end,$new)}
    Write-EmuText $File (($lines -join [Environment]::NewLine)+[Environment]::NewLine)
    return $true
}
function Sync-EmuLanguage113($E,[string]$Language){
    if(!(Test-EmuLanguage113 $E.id $Language)){throw 'Idioma no disponible para esta consola.'}
    $value=$script:EmuLanguages113[$Language]
    $dir=[IO.Path]::GetDirectoryName((Get-EmuExe $E))
    Assert-LumaFolder110 $dir
    if($E.core){
        $folder=New-EmuFolder (Join-Path $script:EmuData 'Profiles')
        $cfg=Join-Path $folder ($E.id+'.cfg')
        $options=Join-Path $folder ($E.id+'.opt')
        Set-EmuRetroOption113 $cfg 'user_language' $value.retro
        switch($E.id){
            'nds'{Set-EmuRetroOption113 $options 'melonds_firmware_language' $value.ds}
            '3ds'{Set-EmuRetroOption113 $options 'citra_language_value' $value.azahar}
            'gamecube'{Set-EmuRetroOption113 $options 'dolphin_language' $value.gc}
        }
        return
    }
    switch($E.id){
        'switch'{
            $cfg=Join-Path $dir 'user\config\qt-config.ini'
            Set-EmuIni $cfg 'System' @{'language_index\default'='false';language_index=$value.eden}
            Set-EmuIni $cfg 'UI' @{'Paths\language\default'='false';'Paths\language'=$value.qt}
        }
        'ps2'{
            # Leave the native first-run wizard and BIOS/NVM untouched.
            $cfg=Join-Path $dir 'inis\PCSX2.ini'
            if([IO.File]::Exists($cfg) -and [IO.File]::ReadAllText($cfg) -match '(?im)^\s*SettingsVersion\s*=\s*1\s*$'){
                Set-EmuIni $cfg 'UI' @{Language=$value.ps2}
            }
        }
        'ps3'{
            $portable=Join-Path $dir 'portable'
            if([IO.Directory]::Exists($portable)){$dir=$portable}
            elseif($env:RPCS3_CONFIG_DIR){return}
            $cfg=Join-Path $dir 'config\config.yml'
            $legacy=Join-Path $dir 'config.yml'
            if(![IO.File]::Exists($cfg) -and [IO.File]::Exists($legacy)){$cfg=$legacy}
            if(!(Set-EmuRpcLanguage113 $cfg $value.rpcs)){return}
            $ui=Join-Path $dir 'GuiConfigs\CurrentSettings.ini'
            $qm=Join-Path ([IO.Path]::GetDirectoryName((Get-EmuExe $E))) ('qt6\translations\rpcs3_'+$value.qt+'.qm')
            if($Language -eq 'en' -or [IO.File]::Exists($qm)){Set-EmuIni $ui 'Localization' @{language=$value.qt}}
        }
        'ps4'{
            $cfg=Join-Path $dir 'user\config.json'
            $json=if([IO.File]::Exists($cfg)){[IO.File]::ReadAllText($cfg)|ConvertFrom-Json}else{[pscustomobject]@{}}
            if(!$json.General){$json|Add-Member NoteProperty General ([pscustomobject]@{}) -Force}
            if($null -ne $json.General.console_language -and $json.General.console_language -eq $value.ps4){return}
            $json.General|Add-Member NoteProperty console_language $value.ps4 -Force
            Write-EmuText $cfg ($json|ConvertTo-Json -Depth 50)
        }
    }
}
function Set-EmuLanguage113([string]$SystemId,[string]$Language){
    $e=Get-EmuProfile $SystemId
    if(!(Test-EmuLanguage113 $SystemId $Language)){throw 'Idioma no disponible para esta consola.'}
    [void](New-EmuFolder $script:EmuData)
    $prefs=Read-EmuLanguages113
    $prefs[$SystemId]=$Language
    # RetroArch is shared. Do not pre-create a partial .opt for a new core
    # before Set-EmuOptions has chosen its resolution and built its profile.
    $ready=!$e.core -or [IO.File]::Exists((Join-Path $script:EmuData ('Profiles\'+$e.id+'.cfg')))
    if($ready -and [IO.File]::Exists((Get-EmuExe $e)) -and !(Test-EmuRunning112 $e)){
        Sync-EmuLanguage113 $e $Language
    }
    Save-LumaJson110 (Join-Path $script:EmuData 'languages.json') $prefs
}
