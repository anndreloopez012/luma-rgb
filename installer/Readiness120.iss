{ Detect and explain dependencies before any changes. Never open pages in silent mode. }
function Retry120(Feature, Details: String): Boolean;
begin
  Result := False;
  if WizardSilent then Exit;
  Result := MsgBox(Feature + #13#10#13#10 + Details + #13#10#13#10 +
    '¿Quieres reintentar ahora? Si eliges No, la instalación seguirá sin este paso.',
    mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
end;

function FrameworkReady120(): Boolean;
var Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM32, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
end;

function ShellReady120(): Boolean;
var Code: Integer; Shell: String;
begin
  Shell := ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe');
  Result := FileExists(Shell) and Exec(Shell,
    '-NoProfile -NonInteractive -Command "if ($PSVersionTable.PSVersion -ge [version]''5.1'' -and [Environment]::Is64BitProcess) { exit 0 }; exit 1"',
    '', SW_HIDE, ewWaitUntilTerminated, Code) and (Code = 0);
end;

function InitializeSetup(): Boolean;
var Code: Integer;
begin
  Result := False;
  if not FrameworkReady120() then begin
    Log('Luma requiere .NET Framework 4.8.');
    if WizardSilent then Exit;
    if MsgBox('Falta .NET Framework 4.8. ¿Abrir la descarga oficial de Microsoft? Elige Runtime. Puedes dejar este asistente abierto.',
      mbConfirmation, MB_YESNO) <> IDYES then Exit;
    if not ShellExec('open', 'https://dotnet.microsoft.com/es-es/download/dotnet-framework/net48',
      '', '', SW_SHOWNORMAL, ewNoWait, Code) then begin
      MsgBox('No se pudo abrir el navegador. Instala .NET Framework 4.8 desde dotnet.microsoft.com y vuelve a abrir Luma.', mbError, MB_OK);
      Exit;
    end;
    while not FrameworkReady120() do
      if MsgBox('Termina la instalación de Microsoft y pulsa Reintentar. Si Windows pide reiniciar, cancela y vuelve a abrir este archivo después.', mbInformation, MB_RETRYCANCEL) <> IDRETRY then Exit;
  end;
  while not ShellReady120() do begin
    Log('Windows PowerShell 5.1 x64 no disponible.');
    if WizardSilent then Exit;
    if MsgBox('No se pudo iniciar Windows PowerShell 5.1 x64. Comprueba Windows Update y los permisos de tu cuenta. Si tu organización lo restringe, consulta a su administrador.', mbError, MB_RETRYCANCEL) <> IDRETRY then Exit;
  end;
  Result := True;
end;

function PlayniteCompatible120(): Boolean;
var MS, LS: Cardinal;
begin
  Result := FileExists(ExpandConstant('{localappdata}\Playnite\Playnite.FullscreenApp.exe')) and
    GetVersionNumbers(ExpandConstant('{localappdata}\Playnite\Playnite.dll'), MS, LS) and (MS = 655427) and (LS = 0);
end;

function IntegratedLibrary120(): Boolean;
begin
  Result := PlayniteCompatible120() and FileExists(ExpandConstant('{localappdata}\LumaPC\Console\library.json')) and
    FileExists(ExpandConstant('{userappdata}\Playnite\Extensions\LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39\LumaCollections.dll'));
end;

#ifdef IncludeWidget
function WidgetReady120(): Boolean;
var Code: Integer; Dev: Cardinal;
begin
  Result := False;
  if WizardSilent then Exit;
#ifndef SignedWidget
  if not RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock', 'AllowDevelopmentWithoutDevLicense', Dev) or (Dev <> 1) then Exit;
#endif
  Result := Exec(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -Command "if ([Environment]::OSVersion.Version.Build -ge 19041 -and (Get-AppxPackage Microsoft.XboxGamingOverlay | Where-Object Status -eq ''Ok'') -and (Get-AppxPackage Microsoft.VCLibs.140.00 | Where-Object { $_.Status -eq ''Ok'' -and $_.Architecture -eq ''X64'' })) { exit 0 }; exit 1"',
    '', SW_HIDE, ewWaitUntilTerminated, Code) and (Code = 0);
end;
#endif
