{ User-selected roles. The server and client are mutually exclusive. }
var
  Role110, Systems110: TInputOptionWizardPage;
  Platforms110: array[0..13] of String;

function EditionName110(Param: String): String;
begin
  if Role110.SelectedValueIndex = 1 then Result := 'handheld' else Result := 'desktop';
end;

procedure AddToken110(var List: String; Token: String);
begin
  if List <> '' then List := List + ',';
  List := List + Token;
end;

function ModulesList110(Param: String): String;
#ifndef IncludeWidget
var Previous: String;
#endif
begin
  Result := '';
#ifdef IncludeWidget
  if WizardIsTaskSelected('widgets') then AddToken110(Result, 'widgets');
#else
  { Do not turn off a separately installed widget during a core upgrade. }
  if RegQueryStringValue(HKCU, 'Software\LumaPC', 'Modules', Previous) and
    (Pos(',widgets,', ','+Previous+',')>0) then AddToken110(Result,'widgets');
#endif
  if WizardIsTaskSelected('mobile') then AddToken110(Result, 'mobile');
  if WizardIsTaskSelected('rgb') then AddToken110(Result, 'lighting');
  if WizardIsTaskSelected('mando') then AddToken110(Result, 'controllers');
  if WizardIsTaskSelected('stream') then AddToken110(Result, 'stream');
  if WizardIsTaskSelected('saves') then AddToken110(Result, 'saves');
  if WizardIsTaskSelected('emulators') then AddToken110(Result, 'emulators');
#ifdef PlaynitePath
  if WizardIsTaskSelected('playnite') then AddToken110(Result, 'playnite');
#endif
end;

function SystemSelection110(): String;
var I: Integer;
begin
  Result := '';
  for I := 0 to 13 do
    if Systems110.Values[I] then AddToken110(Result,Platforms110[I]);
end;

procedure InitModules110();
var
  Previous, List: String;
  I: Integer;
begin
  Role110 := CreateInputOptionPage(wpLicense,'¿Dónde vas a jugar?', 'Elige el tipo de equipo. Después podrás activar cada módulo por separado.',
    'Usa el mismo instalador en ambos equipos. La transmisión siempre se configura por separado.', True, False);
  Role110.Add('PC de escritorio   ·   Biblioteca local, iluminación y servidor para Moonlight');
  Role110.Add('PC de mano   ·   Controles integrados, energía, iluminación y cliente Moonlight');
  Previous := 'desktop';
  RegQueryStringValue(HKCU, 'Software\LumaPC', 'Edition', Previous);
  Previous := ExpandConstant('{param:EDITION|' + Previous + '}');
  if Previous='handheld' then Role110.SelectedValueIndex := 1 else Role110.SelectedValueIndex := 0;
  Systems110 := CreateInputOptionPage(wpSelectTasks,'Tus consolas','Selecciona solo los emuladores que quieras descargar.',
    'Idioma inicial en español. Configura idioma y rutas al terminar o en Luma → Emuladores. Aporta tus juegos, firmware y claves.', False, False);
  Platforms110[0]:='n64'; Systems110.Add('Nintendo 64');
  Platforms110[1]:='nds'; Systems110.Add('Nintendo DS');
  Platforms110[2]:='3ds'; Systems110.Add('Nintendo 3DS');
  Platforms110[3]:='gamecube'; Systems110.Add('Nintendo GameCube');
  Platforms110[4]:='switch'; Systems110.Add('Nintendo Switch');
  Platforms110[5]:='snes'; Systems110.Add('Super Nintendo');
  Platforms110[6]:='gb'; Systems110.Add('Game Boy / Color');
  Platforms110[7]:='gba'; Systems110.Add('Game Boy Advance');
  Platforms110[8]:='ps1'; Systems110.Add('PlayStation');
  Platforms110[9]:='ps2'; Systems110.Add('PlayStation 2');
  Platforms110[10]:='ps3'; Systems110.Add('PlayStation 3');
  Platforms110[11]:='ps4'; Systems110.Add('PlayStation 4   ·   Compatibilidad experimental');
  Platforms110[12]:='arcade'; Systems110.Add('Arcade');
  Platforms110[13]:='sega'; Systems110.Add('Sega');
  List := ','+ExpandConstant('{param:EMULATORS|}')+',';
  for I := 0 to 13 do
    Systems110.Values[I] := Pos(','+Platforms110[I]+',',List)>0;
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = Systems110.ID) and (not WizardIsTaskSelected('emulators'));
end;

procedure DescribeModules110();
var I: Integer; LabelText: String; Portable: Boolean;
begin
  Portable := EditionName110('')='handheld';
  for I := 0 to WizardForm.TasksList.Items.Count-1 do begin
    LabelText := WizardForm.TasksList.ItemCaption[I];
    if Pos('Transmisión',LabelText)=1 then begin
      if Portable then LabelText:='Transmisión   ·   Recibir juegos con Moonlight'
      else LabelText:='Transmisión   ·   Compartir juegos con Winpollo o Sunshine';
    end;
    if Pos('Iluminación',LabelText)=1 then begin
      if Portable then LabelText:='Iluminación de la consola   ·   Windows y OpenRGB'
      else LabelText:='Iluminación del gabinete y periféricos   ·   OpenRGB';
    end;
    if Pos('Mandos',LabelText)=1 then begin
      if Portable then LabelText:='Mandos integrados y externos   ·   Perfiles SDL y salida nativa'
      else LabelText:='Mandos   ·   Perfiles, calibración y salidas virtuales';
    end;
    WizardForm.TasksList.ItemCaption[I] := LabelText;
  end;
end;

function RunModule110(FileName, Args: String): Boolean;
var Code: Integer; Params, Dir: String;
begin
  Dir := ExpandConstant('{app}\Modules');
  Params := '-NoProfile -STA -ExecutionPolicy RemoteSigned -File "'+Dir+'\'+FileName+'" -Action Install '+Args;
  Result := ExecAsOriginalUser(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'), Params, Dir, SW_HIDE, ewWaitUntilTerminated, Code);
  if not Result then Exit;
  Log('Luma · '+FileName+' · '+IntToStr(Code));
  Result := Code = 0;
end;

procedure InstallModules110(var Note: String);
var Installed: Boolean;
begin
  if WizardIsTaskSelected('saves') and WizardIsTaskSelected('saves\local') then begin
    WizardForm.StatusLabel.Caption := 'Preparando carpetas de partidas…';
    if RunModule110('PrepareSaves122.ps1','-Selection "'+SystemSelection110()+'"') then
      Note := Note + #13#10 + 'Partidas preparadas. Se conserva tu destino si ya lo habías configurado.'
    else Note := Note + #13#10 + 'Revisa el destino de las partidas en Mi equipo.';
  end;
  if WizardIsTaskSelected('stream') then begin
    WizardForm.StatusLabel.Caption := 'Comprobando la transmisión…';
    repeat
      Installed := RunModule110('Stream110.ps1','-Edition '+EditionName110(''));
      if Installed then Break;
    until not Retry120('Transmisión', 'Revisa la conexión y los permisos. El servidor de escritorio puede pedir autorización de Windows.');
    if Installed then begin
      Note := Note + #13#10 + 'Transmisión preparada. Comprueba el servidor y vincula tus equipos en Mi equipo.';
      if not IntegratedLibrary120() then
        Note := Note + #13#10 + 'Para la biblioteca integrada, abre Playnite 10.67 con Luma Deck en el escritorio. El uso independiente sigue disponible.';
    end else Note := Note + #13#10 + 'Transmisión pendiente. Reintenta desde Mi equipo con conexión a Internet.';
  end;
  if WizardIsTaskSelected('emulators') and (SystemSelection110()<>'') then begin
    WizardForm.StatusLabel.Caption := 'Descargando y verificando los emuladores elegidos…';
    repeat
      Installed := RunModule110('Emulators110.ps1','-Selection "'+SystemSelection110()+'"');
      if Installed then Break;
    until not Retry120('Emuladores', 'No se completaron todas las descargas. Revisa la conexión y el espacio disponible.');
    if Installed then
      Note := Note + #13#10 + 'Emuladores preparados. Elige tus juegos y firmware desde Mi equipo.'
    else Note := Note + #13#10 + 'Revisa los emuladores pendientes en Mi equipo. Se conservan los que ya funcionan.';
  end;
  if WizardIsTaskSelected('saves') and not WizardIsTaskSelected('saves\local') then
    Note := Note + #13#10 + 'Elige una carpeta en Mi equipo → Partidas portátiles antes de jugar.';
end;
