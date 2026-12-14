// Optional Playnite support. Its downloads are limited to the Deck bundle.
// The digest is the one published for Playnite1067.exe in JosefNemec/Playnite, tag 10.67.
const
  PlayniteSource = 'https://github.com/JosefNemec/Playnite/releases/download/10.67/Playnite1067.exe';
  PlayniteHash = '1d48626e8912c8dd8e63c7bacb4a8b5843311b1999a7fdab18b92750d1137289';

function PlayniteAvailable(): Boolean;
begin
  Result := FileExists(ExpandConstant('{localappdata}\Playnite\Playnite.FullscreenApp.exe'));
end;

function PlayniteMissing(): Boolean;
begin
  // Never install over an existing or incomplete installation.
  Result := (not WizardSilent) and (not DirExists(ExpandConstant('{localappdata}\Playnite')));
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID <> wpReady then Exit;
  PlayniteVerified := False;
  if (not WizardIsTaskSelected('playnite')) or (not PlayniteMissing()) or (not WizardIsTaskSelected('playnite\download')) then Exit;
  PlayniteDownload.Clear;
  PlayniteDownload.Add(PlayniteSource, 'Playnite1067.exe', PlayniteHash);
  PlayniteDownload.Show;
  try
    try
      PlayniteDownload.Download;
      PlayniteVerified := True;
    except
      Log('Playnite · ' + GetExceptionMessage);
      if PlayniteDownload.AbortedByUser then
        Result := False
      else
        Result := MsgBox('No se pudo descargar o verificar Playnite. ¿Continuar solo con Luma y guardar el complemento para más tarde?', mbConfirmation, MB_YESNO) = IDYES;
    end;
  finally
    PlayniteDownload.Hide;
  end;
end;

procedure PrepareToInstallPlaynite();
var
  FileName: String;
  Code: Integer;
begin
  if (not WizardIsTaskSelected('playnite')) or (not PlayniteVerified) or (not PlayniteMissing()) or
    (not WizardIsTaskSelected('playnite\download')) then Exit;
  PlayniteVerified := False;
  FileName := ExpandConstant('{tmp}\Playnite1067.exe');
  try
    if CompareText(GetSHA256OfFile(FileName), PlayniteHash) <> 0 then begin
      Log('Playnite · el archivo descargado cambió, se omitió el asistente.');
      Exit;
    end;
    WizardForm.StatusLabel.Caption := 'Completa el asistente de Playnite con tu cuenta de Windows…';
    if ExecAsOriginalUser(FileName, '', ExpandConstant('{tmp}'), SW_SHOWNORMAL, ewWaitUntilTerminated, Code) then
      Log('Resultado del instalador oficial de Playnite ' + IntToStr(Code))
    else
      Log('No se pudo abrir el instalador oficial de Playnite.');
  except
    Log('Asistente de Playnite · ' + GetExceptionMessage);
  end;
end;

function ConfigureDeck(): String;
var
  Code: Integer;
  Params, Folder: String;
begin
  Result := 'Luma Deck pendiente. Vuelve a intentarlo desde Inicio → Configurar Luma Deck.';
  if not PlayniteAvailable() then begin
    Result := 'Instala Playnite 10.67 por usuario. Luego elige Inicio → Configurar Luma Deck.';
    Exit;
  end;
  Folder := ExpandConstant('{app}\Integraciones\Playnite');
  Params := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' + Folder + '\deploy.ps1" -Apply';
  WizardForm.StatusLabel.Caption := 'Configurando Luma Deck en Playnite…';
  if ExecAsOriginalUser(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'), Params,
    Folder, SW_HIDE, ewWaitUntilTerminated, Code) then begin
    Log('Resultado de Luma Deck ' + IntToStr(Code));
    case Code of
      0: Result := 'Luma Deck listo. Elige Jugar con Luma Deck desde Inicio.';
      2: Result := 'Cierra Playnite y elige Inicio → Configurar Luma Deck.';
      3: Result := 'Abre Playnite en ambos modos, ciérralo y elige Inicio → Configurar Luma Deck.';
      4: Result := 'Se necesita Playnite 10.67 por usuario. Consulta la guía de Luma Deck en Inicio.';
    end;
  end;
end;

function ConfigurePlayniteAddons(): String;
var
  Code: Integer;
  Params: String;
begin
  Result := 'Amigos y logros pendientes. Cierra Playnite y repite la instalación con conexión.';
  if not PlayniteAvailable() then Exit;
  WizardForm.StatusLabel.Caption := 'Comprobando Steam Friends Fullscreen y SuccessStory…';
  Params := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' +
    ExpandConstant('{tmp}\PlayniteAddons.ps1') + '" -Apply';
  if ExecAsOriginalUser(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'), Params,
    ExpandConstant('{tmp}'), SW_HIDE, ewWaitUntilTerminated, Code) then begin
    Log('Resultado de amigos y logros ' + IntToStr(Code));
    if Code = 0 then Result := 'Amigos y logros disponibles. Vincula tus cuentas en Playnite.';
  end;
end;
