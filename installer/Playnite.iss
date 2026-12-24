// Optional Playnite support. Its downloads are limited to the Deck bundle.
// The digest is the one published for Playnite1067.exe in JosefNemec/Playnite, tag 10.67.
const
  PlayniteSource = 'https://github.com/JosefNemec/Playnite/releases/download/10.67/Playnite1067.exe';
  PlayniteHash = '1d48626e8912c8dd8e63c7bacb4a8b5843311b1999a7fdab18b92750d1137289';

function PlayniteAvailable(): Boolean;
begin
  Result := PlayniteCompatible120();
end;

function PlayniteMissing(): Boolean;
begin
  // Never install over an existing or incomplete installation.
  Result := (not WizardSilent) and (not DirExists(ExpandConstant('{localappdata}\Playnite')));
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var Choice: Integer; Failed: Boolean;
begin
  Result := True;
  if WizardSilent then Exit;
  if (CurPageID = wpSelectTasks) and WizardIsTaskSelected('stream') and
    (not IntegratedLibrary120()) and (not WizardIsTaskSelected('playnite')) then begin
    Choice := MsgBox('¿Quieres añadir la biblioteca de Playnite a la transmisión?' + #13#10#13#10 +
      'Sí   ·   Revisar las opciones de Luma Deck y Playnite 10.67.' + #13#10 +
      'No   ·   Usar el servidor o el cliente de forma independiente.',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2);
    if Choice = IDYES then begin
      WizardSelectTasks('playnite');
      if PlayniteMissing() then WizardSelectTasks('playnite\download');
      Result := False;
    end;
    Exit;
  end;
  if CurPageID <> wpReady then Exit;
  PlayniteVerified := False;
  if (not WizardIsTaskSelected('playnite')) or (not PlayniteMissing()) or (not WizardIsTaskSelected('playnite\download')) then Exit;
  repeat
    Failed := False;
    PlayniteDownload.Clear;
    PlayniteDownload.Add(PlayniteSource, 'Playnite1067.exe', PlayniteHash);
    PlayniteDownload.Show;
    try
      try
        PlayniteDownload.Download;
        PlayniteVerified := True;
      except
        Log('Playnite · ' + GetExceptionMessage);
        Failed := True;
        if PlayniteDownload.AbortedByUser then begin Result := False; Exit; end;
      end;
    finally
      PlayniteDownload.Hide;
    end;
    if not Failed then Exit;
  until not Retry120('Playnite 10.67', 'No se pudo descargar o verificar Playnite. Si continúas, se guardará el complemento para instalarlo después.');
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

function DeckOptions122(Param: String): String;
begin
  Result := '';
  if WizardSilent then Exit;
  if WizardIsTaskSelected('playnite\addons') then Result := Result + ' -Social';
  if WizardIsTaskSelected('playnite\extras') then Result := Result + ' -ConsoleExtras';
  if WizardIsTaskSelected('playnite\startup') and (not WizardIsTaskSelected('nativeconsole')) then Result := Result + ' -ConsoleStartup';
end;

function ConfigureDeck(): String;
var
  Code: Integer;
  Params, Folder, Details: String;
  Pending: Boolean;
begin
  Result := 'Luma Deck pendiente. Vuelve a intentarlo desde Inicio → Configurar Luma Deck.';
  if not PlayniteAvailable() then begin
    if DirExists(ExpandConstant('{localappdata}\Playnite')) then
      Result := 'Se conservó tu instalación anterior. Revisa Playnite 10.67 por usuario y elige Inicio → Configurar Luma Deck.'
    else Result := 'Falta Playnite 10.67. Repite el asistente con la descarga de Playnite activada.';
    Exit;
  end;
  Folder := ExpandConstant('{app}\Integraciones\Playnite');
  Params := '-NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -File "' + Folder + '\FinishDeck122.ps1"' + DeckOptions122('');
  repeat
    WizardForm.StatusLabel.Caption := 'Preparando Luma Deck y comprobando los complementos elegidos…';
    if not ExecAsOriginalUser(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'), Params,
        Folder, SW_HIDE, ewWaitUntilTerminated, Code) then Exit;
    Log('Resultado de Luma Deck ' + IntToStr(Code));
    { FinishDeck122 adds 20 if an optional add-on failed after startup setup. }
    Pending := (Code=20) or (Code=26) or (Code=30) or (Code=31);
    if Pending then Code := Code-20;
    case Code of
      0: begin
        if (not WizardSilent) and WizardIsTaskSelected('playnite\startup') and (not WizardIsTaskSelected('nativeconsole')) then
          Details := 'Luma Deck listo para el modo Xbox al iniciar sesión.'
        else Details := 'Luma Deck listo. Abre Jugar con Luma Deck desde Inicio.';
      end;
      2: Details := 'Termina las actualizaciones o el asistente de Playnite y ciérralo también desde la bandeja.';
      3: Details := 'Abre Playnite en pantalla completa una vez y ciérralo.';
      4: Details := 'Se necesita Playnite 10.67 instalado para tu usuario.';
      5: Details := 'Luma Deck listo. Quedaron complementos pendientes. Revisa Internet y cierra Playnite.';
      6: Details := 'El tema está listo. No se pudo configurar el inicio directo. Revisa los permisos de tu perfil o repara Luma Deck con el instalador.';
      10: Details := 'Luma Deck se abrirá en pantalla completa al iniciar sesión. El modo Xbox de Windows no está disponible.';
      11: Details := 'Se conservó tu configuración de inicio. Revisa si otro acceso ya abre Playnite o si Luma Consola está deshabilitado en Aplicaciones de inicio.';
    else Details := 'No se pudo aplicar el tema. Revisa los archivos de Playnite y los permisos de tu perfil.';
    end;
    if Pending then
      Details := Details + ' Hay complementos pendientes. Revisa Internet y cierra Playnite.'
    else if (Code=0) or (Code=10) then begin
      Result := Details;
      if (not WizardSilent) and (WizardIsTaskSelected('playnite\addons') or WizardIsTaskSelected('playnite\extras')) then
        Result := Result + ' Vincula tus cuentas en Playnite.';
      Exit;
    end;
    Result := Details + ' Puedes continuar desde Inicio → Configurar Luma Deck.';
  until not Retry120('Playnite',Details);
end;
