#ifdef NativeCandidate179
#define NativeRevision "188"
#if defined(PlaynitePath) || defined(SignedCore) || defined(SplitMedia) || defined(SignedWidget) || defined(DevelopmentWidget)
#error NativeCandidate179 is a separate, unsigned, native-only test package.
#endif
#endif
#ifdef OnlineWidget
#define IncludeWidget 1
#endif
#ifdef SignedWidget
#define IncludeWidget 1
#endif
#ifdef DevelopmentWidget
#ifndef IncludeWidget
#define IncludeWidget 1
#endif
#endif
#ifdef SignedCore
#define PadPath "..\build\signed"
#define EmuPath "..\build\signed"
#define WakePath "..\build\signed"
#else
#define PadPath "..\build\Controller"
#define EmuPath "..\build\EmuPads"
#define WakePath "..\build"
#endif
[Setup]
#ifdef SignedCore
SignTool=LumaPublisher120
SignedUninstaller=yes
#endif
#ifdef NativeCandidate179
AppId=LumaRGB.NativeCandidate179
AppName=Luma · Prueba nativa {#NativeRevision}
AppVersion=16.0-preview.{#NativeRevision}
UsePreviousAppDir=no
UsePreviousTasks=no
CloseApplications=no
#else
AppId=LumaRGB.Desktop
AppName=Luma Hub
AppVersion=16.0
#endif
AppPublisher=Luma RGB
AppPublisherURL=https://github.com/anndreloopez012/luma-rgb
DefaultDirName={localappdata}\LumaPC
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
MinVersion=10.0.17763
WizardStyle=modern
WizardSizePercent=115
SetupIconFile=..\src\Desktop\Luma.ico
UninstallDisplayIcon={app}\Luma.exe
#ifdef NativeCandidate179
OutputDir=..\build\candidate-179
OutputBaseFilename=Luma-Native-Candidate-{#NativeRevision}
OutputManifestFile=Luma-Native-Candidate-{#NativeRevision}.manifest.txt
#else
#ifdef SplitMedia
OutputDir={#SplitMedia}
DiskSpanning=yes
DiskSliceSize=11000000
SlicesPerDisk=1
#else
OutputDir=..\build
#endif
#ifdef PlaynitePath
OutputBaseFilename=Luma-Bundle-160
#else
OutputBaseFilename=Luma-Setup-160
#endif
#endif
Compression=lzma2
SolidCompression=yes
#ifndef NativeCandidate179
CloseApplications=yes
CloseApplicationsFilter=Luma.exe,ManbaConsola.exe,OpenRGB.exe,LumaPanel.exe
UsePreviousTasks=yes
#endif
RestartApplications=no
LicenseFile=..\build\Luma-Notices.txt
[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
[Tasks]
#ifdef IncludeWidget
Name: "widgets"; Description: "Widget opcional   ·   Xbox Game Bar"; Check: WidgetReady120; Flags: unchecked checkedonce
#endif
Name: "mobile"; Description: "Teléfono   ·   Luma Hub, Deck y control móvil por HTTPS"
Name: "stream"; Description: "Transmisión   ·   Vincular otro equipo en red local"; Flags: unchecked
Name: "saves"; Description: "Partidas portátiles   ·   Emuladores y juegos compatibles de Epic y GOG"; Flags: unchecked checkablealone
Name: "saves\local"; Description: "Preparar carpetas locales si aún no elegiste dónde guardar"; Flags: unchecked dontinheritcheck
Name: "emulators"; Description: "Emuladores   ·   Elegir consolas y configurar al terminar"; Flags: unchecked
Name: "rgb"; Description: "Iluminación del gabinete y periféricos   ·   OpenRGB"; Flags: unchecked
Name: "mando"; Description: "Mandos   ·   Perfiles, calibración y salidas virtuales"; Flags: unchecked checkablealone
Name: "mando\vigembus"; Description: "Descargar ViGEmBus 1.22 para mandos virtuales (6 MB, sin mantenimiento)"; Check: MissingBus; Flags: unchecked dontinheritcheck checkedonce
Name: "mando\nintendo"; Description: "Switch 2 Pro virtual   ·   VIIPER y USBip (experimental, reinicia puertos USB)"; Check: not WizardSilent; Flags: unchecked dontinheritcheck checkedonce
Name: "mando\hidhide"; Description: "Evitar entradas duplicadas con HidHide (instalar el controlador si falta, requiere administrador)"; Check: not WizardSilent; Flags: unchecked dontinheritcheck checkedonce
Name: "startup"; Description: "Iniciar Luma en la bandeja al entrar en Windows"
Name: "nativeconsole"; Description: "Abrir la biblioteca de Luma en pantalla completa al iniciar sesión"; Flags: unchecked
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; Flags: unchecked
#ifdef NativeCandidate179
Name: "epicnative"; GroupDescription: "Tienda Epic Games"; Description: "Elegir carpeta al instalar juegos de Epic con Legendary (18 MB, requiere conexión y tu cuenta)"; Check: not WizardSilent; Flags: unchecked checkedonce
#endif
#ifdef PlaynitePath
Name: "playnite"; GroupDescription: "Modo consola opcional"; Description: "Añadir Luma Deck a Playnite 10.67 en pantalla completa"; Flags: unchecked checkablealone
Name: "playnite\download"; GroupDescription: "Modo consola opcional"; Description: "Descargar Playnite 10.67 de GitHub y abrir su instalador oficial (159 MB)"; Check: PlayniteMissing; Flags: unchecked
Name: "playnite\frontend"; GroupDescription: "Modo consola opcional"; Description: "Preparar el acceso al lanzador clásico de Playnite"; Flags: unchecked
Name: "playnite\startup"; GroupDescription: "Modo consola opcional"; Description: "Iniciar Luma Deck con Windows · Modo Xbox si está disponible o pantalla completa"; Check: not WizardSilent; Flags: unchecked checkedonce
Name: "playnite\legendary"; GroupDescription: "Modo consola opcional"; Description: "Descargar Legendary para instalar juegos de Epic (18 MB)"; Check: not WizardSilent; Flags: unchecked dontinheritcheck checkedonce
Name: "playnite\extras"; GroupDescription: "Modo consola opcional"; Description: "Steam, Epic, GOG, Xbox, IGDB, metadatos y Controller Manager"; Check: not WizardSilent; Flags: unchecked dontinheritcheck checkedonce
Name: "playnite\addons"; GroupDescription: "Modo consola opcional"; Description: "Descargar Steam Friends Fullscreen y SuccessStory para amigos y logros"; Check: not WizardSilent; Flags: unchecked dontinheritcheck checkedonce
#endif
[Registry]
Root: HKCU; Subkey: "Software\LumaPC"; ValueType: string; ValueName: "Edition"; ValueData: "{code:EditionName110}"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\LumaPC"; ValueType: string; ValueName: "Modules"; ValueData: "{code:ModulesList110}"; Flags: uninsdeletevalue
#ifdef PlaynitePath
Root: HKCU; Subkey: "Software\LumaPC"; ValueType: string; ValueName: "ConsoleFrontEnd"; ValueData: "Playnite"; Tasks: playnite\frontend; Check: PlayniteAvailable
#endif
[Files]
Source: "..\src\Desktop\Luma.ico"; DestDir: "{app}"; DestName: "Luma-120.ico"; Flags: ignoreversion
Source: "Panel110.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion
; Shared visual controls for portable saves and console lighting.
Source: "Route116.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion
Source: "PrepareSaves122.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion; Tasks: saves
Source: "Saves110.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion
Source: "SaveVolume110.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion
Source: "{#EmuPath}\LumaEmuPads.exe"; DestDir: "{app}\Modules\EmuPads"; Flags: ignoreversion
Source: "..\build\EmuPads\SDL2.dll"; DestDir: "{app}\Modules\EmuPads"; Flags: ignoreversion
Source: "..\build\EmuPads\SDL3.dll"; DestDir: "{app}\Modules\EmuPads"; Flags: ignoreversion
Source: "..\build\EmuPads\README-SDL.txt"; DestDir: "{app}\Modules\EmuPads"; Flags: ignoreversion
Source: "..\build\EmuPads\SDL2-LICENSE.txt"; DestDir: "{app}\Modules\EmuPads"; Flags: ignoreversion
Source: "..\build\EmuPads\LICENSE.txt"; DestDir: "{app}\Modules\EmuPads"; Flags: ignoreversion
Source: "Emu110*.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion
Source: "Emu110Panel.xaml"; DestDir: "{app}\Modules"; Flags: ignoreversion
Source: "Emu110.lock.json"; DestDir: "{app}\Modules"; Flags: ignoreversion
Source: "Emulators110.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion
Source: "Stream110*.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion; Tasks: stream
Source: "Lamp110.ps1"; DestDir: "{app}\Modules"; Flags: ignoreversion; Tasks: rgb
Source: "..\LICENSE"; DestDir: "{app}\Licencias"; DestName: "Luma-MIT.txt"; Flags: ignoreversion
Source: "{#WakePath}\WakeScan.exe"; Flags: dontcopy
#ifdef NativeCandidate179
Source: "..\build\classic\ManbaConsola.exe"; DestDir: "{app}\Controller"; Flags: ignoreversion; Tasks: mando
#else
Source: "{#PadPath}\ManbaConsola.exe"; DestDir: "{app}\Controller"; Flags: ignoreversion; Tasks: mando
Source: "{#PadPath}\ManbaConsola.exe"; DestDir: "{localappdata}\ManbaConsola"; Flags: ignoreversion uninsneveruninstall onlyifdestfileexists; Tasks: mando; Check: ExistingManba
Source: "{#PadPath}\LumaFilter.exe"; DestDir: "{localappdata}\ManbaConsola"; Flags: ignoreversion uninsneveruninstall; Tasks: mando; Check: ExistingManba
Source: "..\build\Controller\SDL3.dll"; DestDir: "{localappdata}\ManbaConsola"; Flags: ignoreversion uninsneveruninstall; Tasks: mando; Check: ExistingManba
Source: "..\build\Controller\ViGEmClient.dll"; DestDir: "{localappdata}\ManbaConsola"; Flags: ignoreversion uninsneveruninstall; Tasks: mando; Check: ExistingManba
Source: "..\build\Controller\*LICENSE.txt"; DestDir: "{localappdata}\ManbaConsola"; Flags: ignoreversion uninsneveruninstall; Tasks: mando; Check: ExistingManba
#endif
Source: "{#PadPath}\LumaFilter.exe"; DestDir: "{app}\Controller"; Flags: ignoreversion; Tasks: mando
Source: "..\build\Controller\SDL3.dll"; DestDir: "{app}\Controller"; Flags: ignoreversion; Tasks: mando
Source: "..\build\Controller\ViGEmClient.dll"; DestDir: "{app}\Controller"; Flags: ignoreversion; Tasks: mando
Source: "..\build\Controller\*LICENSE.txt"; DestDir: "{app}\Controller"; Flags: ignoreversion; Tasks: mando
; {tmp} is removed at exit. Keep these files available through ssPostInstall.
Source: "..\.cache\HidHide_1.5.230_x64.exe"; DestDir: "{tmp}"; Tasks: mando\hidhide
Source: "Nintendo122.ps1"; DestDir: "{tmp}"; Tasks: mando\nintendo
Source: "Deps65.ps1"; DestDir: "{tmp}"
Source: "Rgb120.ps1"; DestDir: "{tmp}"
Source: "OpenRGB120.txt"; DestDir: "{tmp}"
Source: "..\docs\HUB-152.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\GALERIA-152.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\MANDO-64.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\PRIVACIDAD.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\licencias\*.txt"; DestDir: "{app}\Licencias\licencias"; Flags: ignoreversion recursesubdirs
Source: "..\docs\STREAM-110.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\MANDO-81.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\build\Luma-Notices.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\MANDOS-112.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\IDIOMAS-113.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\AUDIO-113.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\PERFILES-115.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\SONIDO-115.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\COMPATIBILIDAD-115.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\DISTRIBUCION-115.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\AUDIO-MIRROR-113.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\AUDIO-APPS-113.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\SONYPADS-112.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\RETROPADS-112.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\LIBRETRO-111.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\EMULADORES-110.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\CONTINUIDAD-127.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\RENDIMIENTO-128.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\ALMACENAMIENTO-125.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\WIDGET-129.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\docs\TERCEROS.md"; DestDir: "{app}\Licencias"; Flags: ignoreversion
#ifdef PlaynitePath
Source: "{#PlaynitePath}\bundle\*"; DestDir: "{app}\Integraciones\Playnite\bundle"; Tasks: playnite; Flags: ignoreversion recursesubdirs
Source: "{#PlaynitePath}\package.sha256"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "{#PlaynitePath}\deploy.ps1"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "PlayniteAddons.ps1"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "FinishDeck122.ps1"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "{#PlaynitePath}\LumaInicio.exe"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "{#PlaynitePath}\Guia-Playnite.md"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "{#PlaynitePath}\Playnite-license.txt"; DestDir: "{app}\Licencias"; Tasks: playnite; Flags: ignoreversion
#endif
#ifdef IncludeWidget
#ifdef OnlineWidget
#include "Widget122.iss"
#else
Source: "GameBar.ps1"; DestDir: "{app}\GameBar\6.7"; Flags: ignoreversion; Tasks: widgets
Source: "..\.cache\runtime\tools\Appx\Microsoft.NET.CoreRuntime.2.2.appx"; DestDir: "{app}\GameBar\6.7"; Flags: ignoreversion; Tasks: widgets
Source: "..\.cache\sdk\license.txt"; DestDir: "{app}\Licencias"; DestName: "GameBar-SDK.txt"; Flags: ignoreversion
Source: "..\.cache\libs\LICENSE.TXT"; DestDir: "{app}\Licencias"; DestName: "Widget-Libs.txt"; Flags: ignoreversion
Source: "..\.cache\libs\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}\Licencias"; DestName: "Widget-Libs-ThirdParty.txt"; Flags: ignoreversion
Source: "..\.cache\runtime\LICENSE.TXT"; DestDir: "{app}\Licencias"; DestName: "Widget-Runtime.txt"; Flags: ignoreversion
Source: "..\.cache\runtime\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}\Licencias"; DestName: "Widget-Runtime-ThirdParty.txt"; Flags: ignoreversion
#ifdef SignedWidget
Source: "{#SignedWidget}"; DestDir: "{app}\GameBar\6.7"; DestName: "LumaWidget.msix"; Flags: ignoreversion; Tasks: widgets
#else
Source: "..\build\Widget\*"; DestDir: "{app}\GameBar\6.7\Widget"; Flags: ignoreversion recursesubdirs createallsubdirs; Tasks: widgets
#endif
#endif
#endif
#ifdef NativeCandidate179
; Deliberately no recursive copy of the workbench (fixtures, covers, local profiles).
Source: "..\build\classic\Luma.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\classic\Microsoft.Web.WebView2.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\classic\Microsoft.Web.WebView2.Wpf.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\classic\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\classic\WebView2.LICENSE.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\build\classic\WebView2.NOTICE.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\build\classic\SharpDX.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\classic\SharpDX.DXGI.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\classic\SharpDX.Direct3D11.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\classic\NAudio.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\classic\QRCoder.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\LumaUpdate.exe"; DestDir: "{app}"; Flags: ignoreversion
#else
#ifdef SignedCore
Source: "..\build\signed\Luma.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\signed\LumaUpdate.exe"; DestDir: "{app}"; Flags: ignoreversion
#else
Source: "..\build\Luma.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\LumaUpdate.exe"; DestDir: "{app}"; Flags: ignoreversion
#endif
Source: "..\build\SharpDX.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\SharpDX.DXGI.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\SharpDX.Direct3D11.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\NAudio.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\QRCoder.dll"; DestDir: "{app}"; Flags: ignoreversion
#endif
Source: "..\docs\Guia-Luma.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "Avisos.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "*-license.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\src\Hub\fuse-license.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\build\package\LICENSE"; DestDir: "{app}\Licencias"; DestName: "jsQR-license.txt"; Flags: ignoreversion
[Icons]
Name: "{userstartup}\Luma Mando"; Filename: "{app}\Controller\ManbaConsola.exe"; WorkingDir: "{app}\Controller"; Tasks: mando; Check: not ExistingManba
#ifdef PlaynitePath
Name: "{userprograms}\Luma Deck\Jugar con Luma Deck"; Filename: "{app}\Integraciones\Playnite\LumaInicio.exe"; Parameters: "--biblioteca"; WorkingDir: "{app}\Integraciones\Playnite"; IconFilename: "{app}\Luma-120.ico"; Tasks: playnite; Check: PlayniteAvailable
Name: "{userprograms}\Luma Deck\Configurar Luma Deck"; Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File ""{app}\Integraciones\Playnite\FinishDeck122.ps1"" -Interactive{code:DeckOptions122}"; WorkingDir: "{app}\Integraciones\Playnite"; IconFilename: "{app}\Luma-120.ico"; Tasks: playnite
Name: "{userprograms}\Luma Deck\Guía de Luma Deck"; Filename: "{sys}\notepad.exe"; Parameters: """{app}\Integraciones\Playnite\Guia-Playnite.md"""; IconFilename: "{app}\Luma-120.ico"; Tasks: playnite
#endif
Name: "{userprograms}\Luma · Modo seguro"; Filename: "{app}\Luma.exe"; Parameters: "--seguro"; WorkingDir: "{app}"; IconFilename: "{app}\Luma-120.ico"
Name: "{userprograms}\Luma · Biblioteca nativa"; Filename: "{app}\Luma.exe"; Parameters: "--biblioteca-luma"; WorkingDir: "{app}"; IconFilename: "{app}\Luma-120.ico"
Name: "{userprograms}\Luma Hub"; Filename: "{app}\Luma.exe"; WorkingDir: "{app}"; IconFilename: "{app}\Luma-120.ico"
Name: "{userdesktop}\Luma Hub"; Filename: "{app}\Luma.exe"; IconFilename: "{app}\Luma-120.ico"; Tasks: desktopicon
Name: "{userstartup}\Luma Consola"; Filename: "{app}\Luma.exe"; IconFilename: "{app}\Luma-120.ico"; Parameters: "--biblioteca-luma"; WorkingDir: "{app}"; Tasks: nativeconsole
#ifdef NativeCandidate179
Name: "{userstartup}\Luma RGB"; Filename: "{app}\Luma.exe"; IconFilename: "{app}\Luma-120.ico"; Parameters: "--bandeja"; WorkingDir: "{app}"; Tasks: startup; Check: not WizardIsTaskSelected('nativeconsole')
#else
Name: "{userstartup}\Luma RGB"; Filename: "{app}\Luma.exe"; IconFilename: "{app}\Luma-120.ico"; Parameters: "--bandeja"; WorkingDir: "{app}"; Tasks: startup
#endif
[UninstallRun]
#ifdef PlaynitePath
Filename: "{app}\Integraciones\Playnite\LumaInicio.exe"; Parameters: "--uninstall"; WorkingDir: "{app}\Integraciones\Playnite"; Flags: runhidden waituntilterminated skipifdoesntexist; RunOnceId: "LumaInicio"; Tasks: playnite
#endif
Filename: "{app}\Controller\LumaFilter.exe"; Parameters: "--disable"; WorkingDir: "{app}\Controller"; Flags: runhidden waituntilterminated skipifdoesntexist; RunOnceId: "LumaFilter65"
#ifdef IncludeWidget
#ifdef OnlineWidget
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File ""{app}\GameBar\Web-6.7\Widget122.ps1"" -Uninstall"; Flags: runhidden waituntilterminated 64bit skipifdoesntexist; RunOnceId: "GameBar122"; Tasks: widgets
#else
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File ""{app}\GameBar\6.7\GameBar.ps1"" -Uninstall"; Flags: runhidden waituntilterminated 64bit; RunOnceId: "GameBar57"; Tasks: widgets
#endif
#endif
[Run]
#ifndef NativeCandidate179
Filename: "{localappdata}\ManbaConsola\ManbaConsola.exe"; WorkingDir: "{localappdata}\ManbaConsola"; Tasks: mando; Flags: nowait skipifsilent; Check: ExistingManba
#endif
Filename: "{app}\Controller\ManbaConsola.exe"; WorkingDir: "{app}\Controller"; Tasks: mando; Flags: nowait skipifsilent; Check: not ExistingManba
#ifdef NativeCandidate179
Filename: "{app}\Luma.exe"; Parameters: "--biblioteca-luma"; Description: "Abrir la biblioteca nativa de Luma"; Flags: nowait postinstall skipifsilent
#else
Filename: "{app}\Luma.exe"; Parameters: "--bienvenida"; Description: "Abrir Luma y configurar el equipo"; Flags: nowait postinstall skipifsilent
#endif
Filename: "{app}\Luma.exe"; Parameters: "--emuladores"; Description: "Configurar emuladores, idioma y carpetas"; Tasks: emulators; Flags: nowait postinstall skipifsilent unchecked
[Code]
#ifdef NativeCandidate179
{ A preview can only be tested on a clean Windows profile. Never close apps,
  replace a startup link, repair an existing installation or adopt its data. }
function LegacyName179(Value: String): Boolean;
begin
  Value := Lowercase(Value);
  Result := (Pos('luma', Value) <> 0) or (Pos('playnite', Value) <> 0) or
    (Pos('manba', Value) <> 0);
end;

function LegacyRun179(Root: Integer; Key: String): Boolean;
var Names: TArrayOfString; I: Integer; Value: String;
begin
  Result := False;
  if not RegKeyExists(Root, Key) then Exit;
  Result := True;
  if not RegGetValueNames(Root, Key, Names) then Exit;
  for I := 0 to GetArrayLength(Names)-1 do begin
    if LegacyName179(Names[I]) then Exit;
    if RegQueryStringValue(Root, Key, Names[I], Value) and LegacyName179(Value) then Exit;
  end;
  Result := False;
end;

function LegacyRegistry179(Root: Integer): Boolean;
var Key: String; Names: TArrayOfString; I: Integer;
begin
  Key := 'Software\Microsoft\Windows\CurrentVersion\';
  Result := True;
  if RegKeyExists(Root, 'Software\LumaPC') or RegKeyExists(Root, 'Software\Playnite') or
     RegKeyExists(Root, 'Software\Classes\playnite') or
     LegacyRun179(Root, Key + 'Run') or LegacyRun179(Root, Key + 'RunOnce') then Exit;
  if RegGetSubkeyNames(Root, Key + 'Uninstall', Names) then
    for I := 0 to GetArrayLength(Names)-1 do
      if LegacyName179(Names[I]) then Exit;
  Result := False;
end;

function LegacyStartup179(Folder: String): Boolean;
var Entry: TFindRec; Link, Shell: Variant;
begin
  Result := False;
  if not FindFirst(Folder + '\*', Entry) then Exit;
  try
    repeat
      if LegacyName179(Entry.Name) then begin Result := True; Exit; end;
      if CompareText(ExtractFileExt(Entry.Name), '.lnk') = 0 then begin
        Shell := CreateOleObject('WScript.Shell');
        Link := Shell.CreateShortcut(Folder + '\' + Entry.Name);
        if LegacyName179(Link.TargetPath) or LegacyName179(Link.Arguments) then begin
          Result := True;
          Exit;
        end;
      end;
    until not FindNext(Entry);
  finally
    FindClose(Entry);
  end;
end;

function CandidateBlock179(): String;
var Home: String;
begin
  Result := 'Esta prueba requiere una cuenta de Windows limpia, sin Luma, Playnite ni accesos de inicio anteriores. No se actualizará tu instalación.';
  try
    if DirExists(ExpandConstant('{localappdata}\LumaPC')) or
       FileExists(ExpandConstant('{localappdata}\LumaPC')) or
       DirExists(ExpandConstant('{localappdata}\LumaConsole')) or
       DirExists(ExpandConstant('{localappdata}\ManbaConsola')) or
       DirExists(ExpandConstant('{localappdata}\Playnite')) or
       DirExists(ExpandConstant('{userappdata}\Playnite')) or
       DirExists(ExpandConstant('{commonpf64}\Playnite')) or
       DirExists(ExpandConstant('{commonpf32}\Playnite')) or
       DirExists(ExpandConstant('{userprograms}\Luma Deck')) or
       FileExists(ExpandConstant('{userprograms}\Luma Hub.lnk')) or
       FileExists(ExpandConstant('{userdesktop}\Luma Hub.lnk')) or
       CheckForMutexes('Local\ManbaConsolaSwitch') or
       LegacyRegistry179(HKCU) or LegacyRegistry179(HKLM64) or LegacyRegistry179(HKLM32) or
       LegacyStartup179(ExpandConstant('{userstartup}')) or
       LegacyStartup179(ExpandConstant('{commonstartup}')) then Exit;
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\GamingConfiguration',
       'GamingHomeApp', Home) and LegacyName179(Home) then Exit;
    Result := '';
  except
    Result := 'No se pudo confirmar un entorno de prueba limpio. Se canceló la instalación.';
  end;
end;

<event('InitializeSetup')>
function CandidateReady179(): Boolean;
var Reason: String;
begin
  Reason := CandidateBlock179();
  Result := Reason = '';
  if not Result then begin
    Log(Reason);
    if not WizardSilent then MsgBox(Reason, mbError, MB_OK);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := CandidateBlock179();
  if CompareText(ExpandConstant('{app}'), ExpandConstant('{localappdata}\LumaPC')) <> 0 then
    Result := 'Esta prueba solo se instala en la ruta predeterminada de una cuenta limpia.';
end;
#endif
#include "Readiness120.iss"
#include "Modules110.iss"
function MissingBus: Boolean;
begin
  Result := (not WizardSilent) and (not RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\ViGEmBus'));
end;

function ExistingManba: Boolean;
var Shell, Shortcut: Variant;
begin
  Result := False;
  if not FileExists(ExpandConstant('{userstartup}\Manba Consola.lnk')) then Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Shortcut := Shell.CreateShortcut(ExpandConstant('{userstartup}\Manba Consola.lnk'));
    Result := (CompareText(Shortcut.TargetPath, ExpandConstant('{localappdata}\ManbaConsola\ManbaConsola.exe'))=0) and FileExists(Shortcut.TargetPath);
  except
    Log('No se pudo validar la ruta de Manba.');
  end;
end;

var
  WakeNote: String;
  FinalStatus: String;
#ifdef PlaynitePath
  PlayniteDownload: TDownloadWizardPage;
  PlayniteVerified: Boolean;

#include "Playnite.iss"
#endif

#include "Presets122.iss"

function Dependency(Name: String): Integer;
var
  Params: String;
  Code: Integer;
begin
  Result := -1;
  if (Name = 'OpenRGB') or (Name = 'RepairRGB') then begin
    try
      DownloadTemporaryFile('https://codeberg.org/OpenRGB/OpenRGB/releases/download/release_1.1/OpenRGB_1.1_Windows_64_8e16de2.zip',
        'OpenRGB-1.1.zip', '63291726c6fc84eb479ef2ee752e97e1187f6ce9c49fd27eee40ded588a8172a', nil);
    except
      Log('OpenRGB · ' + GetExceptionMessage);
      Exit;
    end;
  end;
  Params := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' +
    ExpandConstant('{tmp}\Deps65.ps1') + '" -Component ' + Name;
  if ExecAsOriginalUser(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'),
    Params, ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, Code) then Result := Code;
  Log(Name + ' · ' + IntToStr(Result));
end;


function ConfigureRgb120(): String;
var State: Integer; Action: String;
begin
  Result := 'OpenRGB pendiente. Repite el instalador con Iluminación para reintentarlo.';
  repeat
    WizardForm.StatusLabel.Caption := 'Verificando el motor OpenRGB y sus dependencias…';
    State := Dependency('CheckRGB');
    if State = 10 then begin Result := 'OpenRGB verificado.'; Exit; end;
    if State = 14 then begin Result := 'Abre el instalador sin permisos de administrador para instalar OpenRGB.'; Exit; end;
    if (State <> 20) and (State <> 21) then Break;
    Action := 'OpenRGB';
    if State = 21 then begin
      Result := 'Se conservó la carpeta Rgb51 anterior. Comprueba su contenido antes de usar OpenRGB.';
      if WizardSilent then Exit;
      if MsgBox('Tu motor OpenRGB está incompleto o es distinto del oficial. ¿Quieres repararlo con OpenRGB 1.1? Se guardará la carpeta actual como Rgb51-backup en LumaPC, con un identificador único. No se cargarán personalizaciones de esa copia automáticamente.',
        mbConfirmation, MB_YESNO or MB_DEFBUTTON2) <> IDYES then Exit;
      Action := 'RepairRGB';
    end;
    WizardForm.StatusLabel.Caption := 'Descargando y verificando OpenRGB 1.1 desde Codeberg…';
    State := Dependency(Action);
    if State = 10 then begin Result := 'OpenRGB instalado y verificado.'; Exit; end;
    if State = 22 then begin Result := 'OpenRGB reparado. Encontrarás la copia anterior en LumaPC\Rgb51-backup-…'; Exit; end;
  until not Retry120('Iluminación', 'No se pudo instalar el motor. Revisa la conexión, cierra OpenRGB y comprueba el espacio libre.');
end;

function ConfigureBus(): String;
var
  State: Integer;
begin
  Result := 'No se pudo descargar o verificar ViGEmBus.';
  WizardForm.StatusLabel.Caption := 'Descargando y comprobando ViGEmBus 1.22.0 de Nefarius…';
  try
    DownloadTemporaryFile('https://github.com/nefarius/ViGEmBus/releases/download/v1.22.0/ViGEmBus_1.22.0_x64_x86_arm64.exe',
      'ViGEmBus_1.22.0_x64_x86_arm64.exe', '89220a7865076b342892f98865f3499fb7c4cfd673159e89d352c360fd014c6a', nil);
  except
    Log('ViGEmBus · ' + GetExceptionMessage);
    Exit;
  end;
  WizardForm.StatusLabel.Caption := 'Completa el asistente oficial de ViGEmBus para usar mandos virtuales…';
  State := Dependency('ViGEmBus');
  case State of
    10: if MissingBus() then Result := 'No se detectó ViGEmBus tras cerrar su asistente.'
        else Result := 'ViGEmBus instalado.';
    11: Result := 'Reinicia Windows cuando quieras para activar ViGEmBus.';
    12: Result := 'Cancelaste la instalación de ViGEmBus.';
    14: Result := 'Vuelve a abrir Luma Setup sin ejecutarlo como administrador.';
    15: Result := 'No se completó la instalación de ViGEmBus.';
  end;
end;

function ConfigureFilter(): String;
var
  State, Code: Integer;
  Helper: String;
begin
  Result := 'HidHide pendiente. Repite la instalación con el puente de mandos.';
  Helper := ExpandConstant('{app}\Controller\LumaFilter.exe');
  if ExistingManba() then Helper := ExpandConstant('{localappdata}\ManbaConsola\LumaFilter.exe');
  if not FileExists(Helper) then Exit;
  WizardForm.StatusLabel.Caption := 'Verificando HidHide y preparando los mandos…';
  State := Dependency('HidHide');
  case State of
    12: Result := 'Cancelaste la instalación de HidHide.';
    13: Result := 'No se pudo verificar el instalador de HidHide.';
    14: Result := 'Vuelve a abrir Luma Setup sin ejecutarlo como administrador.';
  end;
  if (State <> 10) and (State <> 11) then Exit;
  if not ExecAsOriginalUser(Helper, '--configure', ExtractFileDir(Helper), SW_HIDE,
    ewWaitUntilTerminated, Code) then Exit;
  Log('LumaFilter · ' + IntToStr(Code));
  if (Code = 3010) or ((Code = 0) and (State = 11)) then
    Result := 'Reinicia Windows cuando quieras para activar HidHide.'
  else if Code = 0 then
    Result := 'HidHide configurado. Consulta cada mando en Luma.';
end;

function ConfigureNintendo122(): String;
var Params, Shell: String; Code: Integer;
begin
  Result := 'Nintendo virtual pendiente. Se conserva la salida física.';
  if WizardSilent then Exit;
  Shell := ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe');
  Params := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' + ExpandConstant('{tmp}\Nintendo122.ps1') + '" -Install';
  WizardForm.StatusLabel.Caption := 'Comprobando Nintendo virtual y el controlador de USB…';
  if not ExecAsOriginalUser(Shell,Params,ExpandConstant('{tmp}'),SW_HIDE,ewWaitUntilTerminated,Code) then Exit;
  if Code = 15 then begin
    if MsgBox('Nintendo virtual necesita el controlador USBip. Su asistente reinicia los concentradores USB. Guarda tu trabajo y termina las transferencias a discos USB antes de continuar.' + #13#10#13#10 +
      '¿Abrir el instalador oficial ahora? Si dices No, los mandos físicos siguen disponibles.',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2) <> IDYES then Exit;
    if not ExecAsOriginalUser(Shell,Params+' -AllowUsbSetup',ExpandConstant('{tmp}'),SW_HIDE,ewWaitUntilTerminated,Code) then Exit;
  end;
  Log('Nintendo virtual · ' + IntToStr(Code));
  case Code of
    0: Result := 'Nintendo virtual listo. Activa Switch 2 Pro virtual en Mando solo cuando lo necesites.';
    11: Result := 'Reinicia Windows antes de probar Nintendo virtual.';
    12: Result := 'Cancelaste el asistente de USBip. Se conserva el mando físico.';
    13: Result := 'No se pudo descargar o verificar VIIPER o USBip. Reintenta con conexión.';
    14: Result := 'No se pudo verificar la compatibilidad o la firma del controlador USBip.';
    16: Result := 'Se conservó una instalación previa de VIIPER o USBip. Revisa su versión.';
    17: Result := 'USBip no está listo. Comprueba el resultado del asistente y reinicia si lo solicita.';
  end;
end;

{ Archive only an obsolete transaction after a complete verified core install.
  The backup itself and the user's other update attempts are never modified. }
function Attributes130(Path: String): LongWord;
  external 'GetFileAttributesW@kernel32.dll stdcall';
function Plain130(Path: String): Boolean;
begin
  Result := (Attributes130(Path) and $400) = 0;
end;
procedure CompleteRepair130();
var Root, Folder, Pending, Archived, Panel, Worker: String;
begin
  Root := ExpandConstant('{app}');
  Folder := Root + '\Updates\Core';
  Pending := Folder + '\pending130.txt';
  Panel := Root + '\Luma.exe';
  Worker := Root + '\LumaUpdate.exe';
  if not FileExists(Pending) then Exit;
  if not (Plain130(Root) and Plain130(Root + '\Updates') and Plain130(Folder) and
    Plain130(Pending) and Plain130(Panel) and Plain130(Worker)) then Exit;
#ifdef SignedCore
  if CompareText(GetSHA256OfFile(Panel), '{#GetSHA256OfFile("..\build\signed\Luma.exe")}') <> 0 then Exit;
  if CompareText(GetSHA256OfFile(Worker), '{#GetSHA256OfFile("..\build\signed\LumaUpdate.exe")}') <> 0 then Exit;
#else
#ifdef NativeCandidate179
  if CompareText(GetSHA256OfFile(Panel), '{#GetSHA256OfFile("..\build\classic\Luma.exe")}') <> 0 then Exit;
#else
  if CompareText(GetSHA256OfFile(Panel), '{#GetSHA256OfFile("..\build\Luma.exe")}') <> 0 then Exit;
#endif
  if CompareText(GetSHA256OfFile(Worker), '{#GetSHA256OfFile("..\build\LumaUpdate.exe")}') <> 0 then Exit;
#endif
  Archived := Folder + '\repair-' + GetDateTimeString('yyyymmdd-hhnnss-zzz', '-', '-') + '.txt';
  if not FileExists(Archived) and RenameFile(Pending, Archived) then
    Log('Luma 16.0 · Transacción anterior archivada tras verificar la instalación.');
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
  Lines: TArrayOfString;
  Note, Params: String;
begin
#ifdef PlaynitePath
  if CurStep = ssInstall then PrepareToInstallPlaynite();
#endif
  if CurStep <> ssPostInstall then Exit;
  CompleteRepair130();
  Note := 'Luma instalado. Abre Menú → Mi equipo para configurar los módulos.';
#ifdef IncludeWidget
  if WizardIsTaskSelected('widgets') then begin
  Note := 'No se pudo iniciar la integración de Xbox Game Bar.';
#ifdef OnlineWidget
  Params := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' + ExpandConstant('{app}\GameBar\Web-6.7\Widget122.ps1') + '"';
  WizardForm.StatusLabel.Caption := 'Comprobando Game Bar y las dependencias de Microsoft…';
  if ExecAsOriginalUser(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'),Params,'',SW_HIDE,ewWaitUntilTerminated,Code) then begin
    Log('Resultado de Game Bar ' + IntToStr(Code));
    if LoadStringsFromFile(ExpandConstant('{app}\GameBar\Web-6.7\estado.txt'),Lines) then
      if GetArrayLength(Lines)>0 then Note := Lines[0];
  end;
#else
  Params := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' + ExpandConstant('{app}\GameBar\6.7\GameBar.ps1') + '"';
  WizardForm.StatusLabel.Caption := 'Configurando Luma RGB en Xbox Game Bar…';
  if Exec(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'),Params,'',SW_HIDE,ewWaitUntilTerminated,Code) then begin
    Log('Resultado de Game Bar ' + IntToStr(Code));
    if LoadStringsFromFile(ExpandConstant('{app}\GameBar\6.7\estado.txt'),Lines) then
      if GetArrayLength(Lines)>0 then Note := Lines[0];
  end;
#endif
  end;
#endif
  Log(Note);
  if WizardIsTaskSelected('rgb') then
    Note := Note + #13#10 + ConfigureRgb120();
  if MissingBus() and WizardIsTaskSelected('mando') and WizardIsTaskSelected('mando\vigembus') then
    Note := Note + #13#10 + ConfigureBus();
  if (not WizardSilent) and WizardIsTaskSelected('mando') and WizardIsTaskSelected('mando\hidhide') then
    Note := Note + #13#10 + ConfigureFilter();
  if (not WizardSilent) and WizardIsTaskSelected('mando') and WizardIsTaskSelected('mando\nintendo') then
    Note := Note + #13#10 + ConfigureNintendo122();
#ifdef NativeCandidate179
  if (not WizardSilent) and WizardIsTaskSelected('epicnative') then begin
    WizardForm.StatusLabel.Caption := 'Comprobando Legendary para Epic Games…';
    repeat
      Code := Dependency('Legendary');
      if Code = 10 then Break;
    until not Retry120('Epic Games', 'No se pudo verificar Legendary. Puedes continuar sin este complemento.');
    if Code <> 10 then Note := Note + #13#10 + 'Legendary pendiente. Puedes seguir abriendo los juegos que ya tienes instalados.';
  end;
#endif
#ifdef PlaynitePath
  if WizardIsTaskSelected('playnite') then begin
    if (not WizardSilent) and WizardIsTaskSelected('playnite\legendary') then begin
      WizardForm.StatusLabel.Caption := 'Descargando y verificando Legendary para Epic…';
      repeat
        Code := Dependency('Legendary');
        if Code = 10 then Break;
      until not Retry120('Legendary', 'No se completó la descarga o verificación. Comprueba la conexión y los permisos.');
      if Code <> 10 then Note := Note + #13#10 + 'Legendary pendiente. Reintenta con conexión.';
    end;
    Note := Note + #13#10 + ConfigureDeck();
  end;
#endif
  InstallModules110(Note);
#ifdef NativeCandidate179
  StringChangeEx(Note, #13#10 + 'Para la biblioteca integrada, abre Playnite 10.67 con Luma Deck en el escritorio. El uso independiente sigue disponible.', '', True);
#endif
  FinalStatus := Note;
end;

procedure CurPageChanged(CurPageID: Integer);
var
  Summary: TNewMemo;
  Y: Integer;
begin
  if CurPageID = wpSelectTasks then begin
    ApplyPreset122();
    DescribeModules110();
    WizardForm.PageDescriptionLabel.Caption := 'Revisa los módulos. Los controladores del sistema requieren tu selección y permisos de Windows.';
  end;
  if (CurPageID <> wpFinished) or (FinalStatus = '') then Exit;
  { Keep the launch checkbox below the report even with large text. }
  WizardForm.FinishedLabel.Visible := False;
  Y := WizardForm.FinishedLabel.Top;
  Summary := TNewMemo.Create(WizardForm);
  Summary.Parent := WizardForm.FinishedPage;
  Summary.Left := WizardForm.FinishedLabel.Left;
  Summary.Width := WizardForm.FinishedLabel.Width;
  Summary.Top := Y;
  Summary.Height := WizardForm.FinishedPage.ClientHeight - Y - ScaleY(82);
  Summary.ReadOnly := True;
  Summary.ScrollBars := ssVertical;
  Summary.WordWrap := True;
  Summary.Text := FinalStatus;
  WizardForm.RunList.Top := Y + Summary.Height + ScaleY(8);
  WizardForm.RunList.Height := ScaleY(70);
  FinalStatus := '';
end;

procedure InitializeWizard();
var
  ExitCode: Integer;
  Lines: TArrayOfString;
begin
#ifdef PlaynitePath
  PlayniteDownload := CreateDownloadPage('Descargando Playnite 10.67', 'Se comprobará el SHA-256 antes de abrir el asistente.', nil);
#endif
  InitModules110();
  InitPreset122();
  WakeNote := 'No se pudo comprobar el adaptador.';
  try
    ExtractTemporaryFile('WakeScan.exe');
    if Exec(ExpandConstant('{tmp}\WakeScan.exe'), '', '', SW_HIDE, ewWaitUntilTerminated, ExitCode) and (ExitCode = 0) then
      if LoadStringsFromFile(ExpandConstant('{tmp}\wake-state.txt'), Lines) then
        if GetArrayLength(Lines)>0 then WakeNote := Lines[0];
  except
    Log('Detector de Ethernet no disponible.');
  end;
  Log('Wake-on-LAN · ' + WakeNote);
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
begin
  Result := 'Luma   /   '+ Role110.CheckListBox.ItemCaption[Role110.SelectedValueIndex] + NewLine + NewLine +
    'Windows x64   ·   .NET Framework 4.8+   ·   PowerShell 5.1 comprobado' + NewLine +
    'Wake-on-LAN   ·   ' + WakeNote + NewLine + NewLine +
#ifdef NativeCandidate179
    'Prueba nativa sin firma. Usa una cuenta de prueba sin instalaciones previas.' + NewLine + NewLine + MemoDirInfo + NewLine + MemoTasksInfo;
#else
    'Se conservan perfiles y teléfonos vinculados. Cierra Luma desde la bandeja antes de actualizar.' + NewLine + NewLine + MemoDirInfo + NewLine + MemoTasksInfo;
#endif
#ifdef OnlineWidget
  if WizardIsTaskSelected('widgets') then
    Result := Result + NewLine + 'Game Bar   ·   Widget de prueba. Se conservará una instalación previa o se descargarán dependencias de Microsoft desde NuGet.'
  else if not WidgetReady120() then
    Result := Result + NewLine + 'Game Bar   ·   El widget de prueba necesita Game Bar, VCLibs x64 y el modo desarrollador ya habilitado. Luma funciona sin él.';
#endif
  if WizardIsTaskSelected('mando\nintendo') then
    Result := Result + NewLine + 'Nintendo virtual   ·   Requiere VIIPER y USBip. Te pediremos confirmación antes de abrir el asistente que reinicia los puertos USB.';
  if WizardIsTaskSelected('mobile') then
    Result := Result + NewLine + NewLine + 'Móvil   ·   Usa una red de confianza. El vínculo requiere un certificado local y autorización desde la PC. Revisa Licencias\PRIVACIDAD.md.';
  if WizardIsTaskSelected('rgb') then
    Result := Result + NewLine + NewLine + 'Iluminación   ·   Se comprobará OpenRGB. Si falta, se descargará de Codeberg. Para reemplazar una versión distinta se pedirá confirmación.';
  if WizardIsTaskSelected('stream') then begin
    if EditionName110('') = 'desktop' then
      Result := Result + NewLine + NewLine + 'Servidor   ·   Se usará el existente o se abrirá el instalador de Sunshine. Windows puede pedir permisos de administrador. Elige en Luma qué juegos compartir.'
    else
      Result := Result + NewLine + NewLine + 'Cliente   ·   Se buscará Moonlight. Si falta, se descargará la versión portátil desde GitHub. Vincula el escritorio en Luma.';
#ifndef NativeCandidate179
    if not IntegratedLibrary120() then
      Result := Result + NewLine + 'La biblioteca integrada requiere Playnite 10.67 con Luma Deck. Sin él podrás usar el servidor o cliente de forma independiente.';
#endif
  end;
#ifdef PlaynitePath
  if WizardIsTaskSelected('playnite') then begin
    if PlayniteCompatible120() then
      Result := Result + NewLine + NewLine + 'Playnite 10.67 detectado.'
    else if DirExists(ExpandConstant('{localappdata}\Playnite')) then
      Result := Result + NewLine + NewLine + 'Playnite incompatible o incompleto. Se conservará tu instalación. Repara Playnite 10.67 desde su asistente oficial y abre Inicio → Configurar Luma Deck.'
    else if not WizardIsTaskSelected('playnite\download') then
      Result := Result + NewLine + NewLine + 'El tema quedará pendiente hasta instalar Playnite 10.67 por usuario y abrir Inicio → Configurar Luma Deck.';
  end;
#endif
  if WizardIsTaskSelected('emulators') and (SystemSelection110()<>'') then Result := Result + NewLine + 'Consolas seleccionadas   ·   ' + SystemSelection110() + NewLine;
  if MissingBus() and WizardIsTaskSelected('mando\vigembus') then
    Result := Result + NewLine + NewLine + 'ViGEmBus 1.22.0 es opcional y ya no recibe mantenimiento. Tras verificar la descarga se abrirá el asistente oficial de Nefarius. Windows puede pedir permiso de administrador. Elige tú cuándo reiniciar.';
  if (not WizardSilent) and WizardIsTaskSelected('mando\hidhide') then
    Result := Result + NewLine + NewLine + 'Se instalará HidHide 1.5.230 si hace falta. Su instalador solicitará permisos de administrador. Si debes reiniciar, elige tú cuándo hacerlo.';
#ifdef PlaynitePath
  if WizardIsTaskSelected('nativeconsole') then
    Result := Result + NewLine + 'Se abrirá la biblioteca nativa de Luma al iniciar sesión. Esta opción tiene prioridad sobre el inicio clásico.';
  if WizardIsTaskSelected('playnite\extras') then
    Result := Result + NewLine + 'Se descargarán los importadores de Steam, Epic, GOG y Xbox, IGDB, Universal Steam Metadata y Controller Manager. Vincula cada cuenta en Playnite.';
  if (not WizardSilent) and WizardIsTaskSelected('playnite\startup') and (not WizardIsTaskSelected('nativeconsole')) then
    Result := Result + NewLine + 'Al iniciar sesión, Luma Deck usará el modo Xbox en equipos compatibles o se abrirá en pantalla completa. Se conservarán los accesos de otros programas.';
  if WizardIsTaskSelected('playnite') then
    Result := Result + NewLine + NewLine + 'Cierra Playnite para aplicar el tema y el complemento. Si está abierto, usa Configurar Luma Deck desde Inicio cuando termines. Conservamos las cuentas y la biblioteca.';
#endif
end;
