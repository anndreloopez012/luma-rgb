[Setup]
AppId=LumaRGB.Desktop
AppName=Luma Hub
AppVersion=5.4.1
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
OutputDir=..\build
OutputBaseFilename=Luma-Setup-541
Compression=lzma2
SolidCompression=yes
CloseApplications=yes
CloseApplicationsFilter=Luma.exe,OpenRGB.exe
RestartApplications=no
UsePreviousTasks=yes
LicenseFile=Avisos.txt
[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
[Tasks]
Name: "startup"; Description: "Iniciar Luma en la bandeja al entrar en Windows"
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; Flags: unchecked
[Files]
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
Name: "{userprograms}\Luma Hub"; Filename: "{app}\Luma.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\Luma Hub"; Filename: "{app}\Luma.exe"; Tasks: desktopicon
Name: "{userstartup}\Luma RGB"; Filename: "{app}\Luma.exe"; Parameters: "--bandeja"; WorkingDir: "{app}"; Tasks: startup
[Run]
Filename: "{app}\Luma.exe"; Description: "Abrir Luma Hub"; Flags: nowait postinstall skipifsilent
[Code]
var
  WakeNote: String;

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
end;
