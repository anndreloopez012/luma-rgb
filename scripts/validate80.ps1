[CmdletBinding()]
param([switch]$WithPlaynite)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & ./tests/Channel152.ps1
    foreach($script in 'scripts/build.ps1','scripts/controller.ps1','tests/Engine62.ps1','tests/Filter65.ps1','tests/Inventory66.ps1','tests/Engine62/FuriFixtures.ps1','tests/Saves110.ps1','tests/Saves125.ps1','tests/Storage125.ps1','tests/Stream110.ps1','tests/Emulators110.ps1','tests/EmuBoxArt111.ps1','tests/EmuArtwork111.ps1','tests/EmuRetroPads112.ps1','tests/EmuEdenPads112.ps1','tests/EmuSonyPads112.ps1','tests/EmuSession112.ps1','tests/EmuLanguage113.ps1','tests/AppAudio113.ps1','tests/MirrorAudio113.ps1','tests/AudioProfiles113.ps1','tests/PrivateContent113.ps1','tests/Register115.ps1','tests/Verify115.ps1','tests/Dsp115.ps1','tests/Smart115.ps1','tests/Installer120.ps1','tests/PrepareSaves122.ps1','tests/FinishDeck122.ps1','tests/Inicio132.ps1','tests/Widget122.ps1','tests/Nintendo122.ps1'){
        $options=@()
        if($script -eq 'scripts/build.ps1'){$options=@('-Test')}
        & pwsh -NoProfile -File $script @options
        if($LASTEXITCODE){throw $script}
    }
    foreach($script in 'Deck58','mobile62','MouseButtons','mobile67','offline67','companion71','fixed100','Widgets102','DeckApps102','Context152','Navigation115','Rotation156','Gestures156','wake120','relay121','qr120'){
        & node "tests/$script.cjs"
        if($LASTEXITCODE){throw $script}
    }
    if($WithPlaynite){
        foreach($script in 'integrations/playnite/build.ps1','integrations/playnite/test.ps1','tests/PlayniteAddons.ps1','tests/playnite-package.ps1'){
            & pwsh -NoProfile -File $script
            if($LASTEXITCODE){throw $script}
        }
    }
} finally { Pop-Location }
