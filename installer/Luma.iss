[Setup]
AppId=LumaRGB.Desktop
AppName=Luma Hub
AppVersion=6.1
AppPublisher=Luma RGB
AppPublisherURL=https://github.com/anndreloopez012/luma-rgb
DefaultDirName={localappdata}\LumaPC
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
WizardSizePercent=115
SetupIconFile=..\src\Desktop\Luma.ico
UninstallDisplayIcon={app}\Luma.exe
#ifdef SplitMedia
OutputDir={#SplitMedia}
DiskSpanning=yes
DiskSliceSize=11000000
SlicesPerDisk=1
#else
OutputDir=..\build
#endif
#ifdef PlaynitePath
OutputBaseFilename=Luma-Bundle-61
#else
OutputBaseFilename=Luma-Setup-61
#endif
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
CloseApplicationsFilter=Luma.exe,ManbaConsola.exe,OpenRGB.exe,LumaPanel.exe
RestartApplications=no
UsePreviousTasks=yes
LicenseFile=Avisos.txt
[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
[Tasks]
Name: "mando"; Description: "Activar el puente Manba para mandos en modo Switch y abrirlo al entrar en Windows"; Flags: unchecked
Name: "startup"; Description: "Iniciar Luma en la bandeja al entrar en Windows"
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; Flags: unchecked
#ifdef PlaynitePath
Name: "playnite"; GroupDescription: "Modo consola opcional"; Description: "Añadir Luma Deck a Playnite 10.67 en pantalla completa"; Flags: unchecked
Name: "playnite\download"; GroupDescription: "Modo consola opcional"; Description: "Descargar Playnite 10.67 de GitHub y abrir su instalador oficial (159 MB)"; Check: PlayniteMissing; Flags: unchecked dontinheritcheck checkedonce
Name: "playnite\frontend"; GroupDescription: "Modo consola opcional"; Description: "Usar Playnite al pulsar Consola en Luma Hub si está instalado"; Flags: unchecked dontinheritcheck checkedonce
#endif
#ifdef PlaynitePath
[Registry]
Root: HKCU; Subkey: "Software\LumaPC"; ValueType: string; ValueName: "ConsoleFrontEnd"; ValueData: "Playnite"; Tasks: playnite\frontend; Check: PlayniteAvailable
#endif
[Files]
Source: "..\build\Controller\*"; DestDir: "{app}\Controller"; Flags: ignoreversion; Tasks: mando
#ifdef PlaynitePath
Source: "{#PlaynitePath}\bundle\*"; DestDir: "{app}\Integraciones\Playnite\bundle"; Tasks: playnite; Flags: ignoreversion recursesubdirs
Source: "{#PlaynitePath}\package.sha256"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "{#PlaynitePath}\deploy.ps1"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "{#PlaynitePath}\Guia-Playnite.md"; DestDir: "{app}\Integraciones\Playnite"; Tasks: playnite; Flags: ignoreversion
Source: "{#PlaynitePath}\Playnite-license.txt"; DestDir: "{app}\Licencias"; Tasks: playnite; Flags: ignoreversion
#endif
Source: "GameBar.ps1"; DestDir: "{app}\GameBar\6.1"; Flags: ignoreversion
Source: "..\.cache\runtime\tools\Appx\Microsoft.NET.CoreRuntime.2.2.appx"; DestDir: "{app}\GameBar\6.1"; Flags: ignoreversion
Source: "..\.cache\sdk\license.txt"; DestDir: "{app}\Licencias"; DestName: "GameBar-SDK.txt"; Flags: ignoreversion
Source: "..\.cache\libs\LICENSE.TXT"; DestDir: "{app}\Licencias"; DestName: "Widget-Libs.txt"; Flags: ignoreversion
Source: "..\.cache\libs\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}\Licencias"; DestName: "Widget-Libs-ThirdParty.txt"; Flags: ignoreversion
Source: "..\.cache\runtime\LICENSE.TXT"; DestDir: "{app}\Licencias"; DestName: "Widget-Runtime.txt"; Flags: ignoreversion
Source: "..\.cache\runtime\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}\Licencias"; DestName: "Widget-Runtime-ThirdParty.txt"; Flags: ignoreversion
#ifdef SignedWidget
Source: "{#SignedWidget}"; DestDir: "{app}\GameBar\6.1"; DestName: "LumaWidget.msix"; Flags: ignoreversion
#else
Source: "..\build\Widget\*"; DestDir: "{app}\GameBar\6.1\Widget"; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
Source: "{#EnginePath}\OpenRGB Windows 64-bit\*"; DestDir: "{app}\Rgb51"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#EnginePath}\openrgb\LICENSE"; DestDir: "{app}\Licencias"; DestName: "OpenRGB-GPL-2.txt"; Flags: ignoreversion
Source: "..\.cache\rgb-source51.tar.gz"; DestDir: "{app}\Licencias"; DestName: "OpenRGB-1.1-source.tar.gz"; Flags: ignoreversion
Source: "..\build\WakeScan.exe"; Flags: dontcopy
Source: "..\build\Luma.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\SharpDX.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\SharpDX.DXGI.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\SharpDX.Direct3D11.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\NAudio.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\QRCoder.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\docs\Guia-Luma.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "Avisos.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "*-license.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\src\Hub\fuse-license.txt"; DestDir: "{app}\Licencias"; Flags: ignoreversion
Source: "..\build\package\LICENSE"; DestDir: "{app}\Licencias"; DestName: "jsQR-license.txt"; Flags: ignoreversion
[Icons]
Name: "{userstartup}\Luma Mando"; Filename: "{app}\Controller\ManbaConsola.exe"; WorkingDir: "{app}\Controller"; Tasks: mando; Check: not ExistingManba
#ifdef PlaynitePath
Name: "{userprograms}\Luma Deck\Jugar con Luma Deck"; Filename: "{localappdata}\Playnite\Playnite.FullscreenApp.exe"; Parameters: "--startfullscreen --hidesplashscreen"; WorkingDir: "{localappdata}\Playnite"; IconFilename: "{app}\Luma.exe"; Tasks: playnite; Check: PlayniteAvailable
Name: "{userprograms}\Luma Deck\Configurar Luma Deck"; Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File ""{app}\Integraciones\Playnite\deploy.ps1"" -Apply -Interactive"; WorkingDir: "{app}\Integraciones\Playnite"; IconFilename: "{app}\Luma.exe"; Tasks: playnite
Name: "{userprograms}\Luma Deck\Guía de Luma Deck"; Filename: "{sys}\notepad.exe"; Parameters: """{app}\Integraciones\Playnite\Guia-Playnite.md"""; IconFilename: "{app}\Luma.exe"; Tasks: playnite
#endif
Name: "{userprograms}\Luma Hub"; Filename: "{app}\Luma.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\Luma Hub"; Filename: "{app}\Luma.exe"; Tasks: desktopicon
Name: "{userstartup}\Luma RGB"; Filename: "{app}\Luma.exe"; Parameters: "--bandeja"; WorkingDir: "{app}"; Tasks: startup
[UninstallRun]
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File ""{app}\GameBar\6.1\GameBar.ps1"" -Uninstall"; Flags: runhidden waituntilterminated 64bit; RunOnceId: "GameBar57"
[Run]
Filename: "{app}\Controller\ManbaConsola.exe"; WorkingDir: "{app}\Controller"; Tasks: mando; Flags: nowait; Check: not ExistingManba
Filename: "{app}\Luma.exe"; Description: "Abrir Luma Hub"; Flags: nowait postinstall skipifsilent
[Code]
function ExistingManba: Boolean;
begin
  Result := FileExists(ExpandConstant('{userstartup}\Manba Consola.lnk'));
end;

var
  WakeNote: String;
#ifdef PlaynitePath
  PlayniteDownload: TDownloadWizardPage;
  PlayniteVerified: Boolean;

#include "Playnite.iss"
#endif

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
  Note := 'No se pudo iniciar la integración de Xbox Game Bar.';
  Params := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' + ExpandConstant('{app}\GameBar\6.1\GameBar.ps1') + '"';
  WizardForm.StatusLabel.Caption := 'Configurando Luma RGB en Xbox Game Bar…';
  if Exec(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'),Params,'',SW_HIDE,ewWaitUntilTerminated,Code) then begin
    Log('Resultado de Game Bar ' + IntToStr(Code));
    if LoadStringsFromFile(ExpandConstant('{app}\GameBar\6.1\estado.txt'),Lines) then
      if GetArrayLength(Lines)>0 then Note := Lines[0];
  end;
  Log(Note);
#ifdef PlaynitePath
  if WizardIsTaskSelected('playnite') then begin
    Note := Note + #13#10#13#10 + ConfigureDeck();
  end;
#endif
  WizardForm.FinishedLabel.Caption := Note;
end;

function InitializeSetup(): Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM32, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
  if not Result then MsgBox('Instala .NET Framework 4.8 o posterior y vuelve a abrir el instalador.', mbError, MB_OK);
end;

procedure InitializeWizard();
var
  ExitCode: Integer;
  Lines: TArrayOfString;
begin
#ifdef PlaynitePath
  PlayniteDownload := CreateDownloadPage('Descargando Playnite 10.67', 'Se comprobará el SHA-256 antes de abrir el asistente.', nil);
#endif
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
  Result := 'Wake-on-LAN' + NewLine + Space + WakeNote + NewLine + NewLine +
    'El panel y el Deck funcionan sin iluminación. El motor RGB está incluido. Abre Periféricos para vincular las luces compatibles.' + NewLine + NewLine +
    'Se conservan los perfiles y teléfonos vinculados. Cierra Luma desde la bandeja antes de actualizar.' + NewLine + NewLine + MemoDirInfo + NewLine + MemoTasksInfo;
#ifdef PlaynitePath
  if WizardIsTaskSelected('playnite') then
    Result := Result + NewLine + NewLine + 'Cierra Playnite para aplicar el tema y el complemento. Si está abierto, usa Configurar Luma Deck desde Inicio cuando termines. Conservamos las cuentas y la biblioteca.';
#endif
end;
