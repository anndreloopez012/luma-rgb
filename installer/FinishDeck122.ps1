#requires -Version 5.1
# Reusable per-user shortcut. A cancelled first run does not discard selected add-ons.
[CmdletBinding()]
param([switch]$Social,[switch]$ConsoleExtras,[switch]$Interactive)
$ErrorActionPreference='Stop'

function Invoke-DeckSetup122 {
    $folder=$PSScriptRoot
    if(![IO.File]::Exists("$folder\deploy.ps1")){return 1}
    & "$folder\deploy.ps1" -Apply | Out-Null
    if($LASTEXITCODE -ne 0){return $LASTEXITCODE}
    if(!$Social -and !$ConsoleExtras){return 0}
    if(![IO.File]::Exists("$folder\PlayniteAddons.ps1")){return 5}
    & "$folder\PlayniteAddons.ps1" -Apply -ConsoleExtras:$ConsoleExtras -SkipSocial:(!$Social) | Out-Null
    if($LASTEXITCODE -eq 2){return 2}
    if($LASTEXITCODE -ne 0){return 5}
    return 0
}

if($MyInvocation.InvocationName -eq '.'){return}
if($Interactive){Add-Type -AssemblyName System.Windows.Forms}
do{
    try{$code=Invoke-DeckSetup122}catch{$code=1}
    if(!$Interactive){exit $code}
    $message=switch($code){
        0 {'Luma Deck está listo. Abre Jugar con Luma Deck en Inicio. Vincula las cuentas de tus tiendas en Playnite.'}
        2 {'Termina el asistente o las actualizaciones de Playnite. Sal de Playnite también desde su bandeja y pulsa Reintentar.'}
        3 {'Abre Playnite en pantalla completa, ciérralo y pulsa Reintentar.'}
        4 {'Necesitas Playnite 10.67 instalado para tu usuario. Puedes añadirlo con el instalador de Luma.'}
        5 {'El tema está listo. Quedaron complementos pendientes. Comprueba Internet, cierra Playnite y pulsa Reintentar. Se conservarán tus extensiones actuales.'}
        default {'No se pudo aplicar el tema. Comprueba los permisos de tu perfil y vuelve a ejecutar el instalador de Luma para reparar los archivos.'}
    }
    if($code -eq 0){[void][Windows.Forms.MessageBox]::Show($message,'Luma Deck','OK','Information');exit 0}
    $answer=[Windows.Forms.MessageBox]::Show($message,'Luma Deck','RetryCancel','Warning')
}while($answer -eq 'Retry')
exit $code
