#requires -Version 5.1
# Reusable per-user shortcut. A cancelled first run does not discard selected add-ons.
[CmdletBinding()]
param([switch]$Social,[switch]$ConsoleExtras,[switch]$Interactive,[switch]$ConsoleStartup)
$ErrorActionPreference='Stop'

function Invoke-DeckStartup122 {
    $exe=Join-Path $PSScriptRoot 'LumaInicio.exe'
    try{
        if(![IO.File]::Exists($exe) -or ([IO.File]::GetAttributes($exe) -band [IO.FileAttributes]::ReparsePoint)){return 6}
        $process=Start-Process -FilePath $exe -ArgumentList '--configure' -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -Wait -PassThru
        try{
            if($process.ExitCode -in 0,10,11){return $process.ExitCode}
        }finally{$process.Dispose()}
    }catch{}
    return 6
}

function Invoke-DeckSetup122 {
    $folder=$PSScriptRoot
    if(![IO.File]::Exists("$folder\deploy.ps1")){return 1}
    & "$folder\deploy.ps1" -Apply | Out-Null
    if($LASTEXITCODE -ne 0){return $LASTEXITCODE}
    # Always finish the local profile first. Optional downloads are independent of startup.
    $status=0
    if($ConsoleStartup){$status=Invoke-DeckStartup122}
    if(!$Social -and !$ConsoleExtras){return $status}
    if([IO.File]::Exists("$folder\PlayniteAddons.ps1")){
        try{
            & "$folder\PlayniteAddons.ps1" -Apply -ConsoleExtras:$ConsoleExtras -SkipSocial:(!$Social) | Out-Null
            if($LASTEXITCODE -eq 0){return $status}
            if($LASTEXITCODE -eq 2 -and !$ConsoleStartup){return 2}
        }catch{}
    }
    # Preserve both results for the wizard and the reusable shortcut.
    if($ConsoleStartup){return (20+$status)}
    return 5
}

if($MyInvocation.InvocationName -eq '.'){return}
if($Interactive){Add-Type -AssemblyName System.Windows.Forms}
do{
    try{$code=Invoke-DeckSetup122}catch{$code=1}
    if(!$Interactive){exit $code}
    $pending=$code -in 20,26,30,31
    $status=if($pending){$code-20}else{$code}
    $message=switch($status){
        0 {
            if($ConsoleStartup){'Luma Deck está listo para el modo Xbox al iniciar sesión.'}
            else{'Luma Deck está listo. Abre Jugar con Luma Deck en Inicio.'}
        }
        2 {'Termina el asistente o las actualizaciones de Playnite. Sal de Playnite también desde su bandeja y pulsa Reintentar.'}
        3 {'Abre Playnite en pantalla completa, ciérralo y pulsa Reintentar.'}
        4 {'Necesitas Playnite 10.67 instalado para tu usuario. Puedes añadirlo con el instalador de Luma.'}
        5 {'El tema está listo. Quedaron complementos pendientes. Comprueba Internet, cierra Playnite y pulsa Reintentar. Se conservarán tus extensiones actuales.'}
        6 {'El tema está listo. No se pudo configurar el inicio directo. Revisa los permisos de tu perfil o repara Luma Deck con el instalador.'}
        10 {'Luma Deck se abrirá en pantalla completa al iniciar sesión. El modo Xbox de Windows no está disponible.'}
        11 {'Se conservó tu configuración de inicio. Revisa si otro acceso ya abre Playnite o si Luma Consola está deshabilitado en Aplicaciones de inicio.'}
        default {'No se pudo aplicar el tema. Comprueba los permisos de tu perfil y vuelve a ejecutar el instalador de Luma para reparar los archivos.'}
    }
    if($pending){$message+=' Hay complementos pendientes. Comprueba Internet, cierra Playnite y pulsa Reintentar.'}
    if($code -in 0,10){
        if($Social -or $ConsoleExtras){$message+=' Vincula las cuentas de tus tiendas en Playnite.'}
        [void][Windows.Forms.MessageBox]::Show($message,'Luma Deck','OK','Information')
        exit 0
    }
    $answer=[Windows.Forms.MessageBox]::Show($message,'Luma Deck','RetryCancel','Warning')
}while($answer -eq 'Retry')
exit $code
