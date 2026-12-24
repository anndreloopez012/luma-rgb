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
var Previous: String;
begin
  Result := '';
#ifdef IncludeWidget
  if WizardIsTaskSelected('widgets') then AddToken110(Result, 'widgets')
  else
#endif
  { Do not turn off a separately installed widget during a core upgrade. }
  if RegQueryStringValue(HKCU, 'Software\LumaPC', 'Modules', Previous) and
    (Pos(',widgets,', ','+Previous+',')>0) then AddToken110(Result,'widgets');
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

{ Same DMI hints as Handheld159.Model. Only preselect the role. The user's
  selection is independent of hardware access and of the optional modules. }
function Dmi159(Field: String): String;
var Raw, Ch: String; I: Integer;
begin
  Result := '';
  if not RegQueryStringValue(HKLM, 'HARDWARE\DESCRIPTION\System\BIOS', Field, Raw) then Exit;
  Raw := UpperCase(Copy(Raw, 1, 256));
  for I := 1 to Length(Raw) do begin
    Ch := Copy(Raw, I, 1);
    if Pos(Ch, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789') > 0 then Result := Result + Ch
    else if (Result <> '') and (Copy(Result, Length(Result), 1) <> ' ') then Result := Result + ' ';
  end;
  Result := Trim(Result);
end;

function Named159(Names, Token: String): Boolean;
begin
  Result := Pos(' ' + Token + ' ', Names) > 0;
end;

function Portable159(): Boolean;
var Make, Product, Names, Prefix: String;
begin
  Result := False;
  Make := Dmi159('SystemManufacturer');
  if Make = '' then Exit;
  Product := Dmi159('SystemProductName');
  Names := ' ' + Product + '  ' + Dmi159('SystemVersion') + '  ' +
    Dmi159('SystemFamily') + '  ' + Dmi159('BaseBoardProduct') + ' ';
  if Make = 'LENOVO' then begin
    Prefix := Copy(Product, 1, 4);
    Result := Named159(Names, 'LEGION GO') or
      ((Length(Prefix) = 4) and (Pos(' ', Product) = 0) and
       Named159(' 83E1 83N0 83N1 83L3 83Q2 83Q3 83N6 ', Prefix));
  end else if (Make = 'ASUS') or (Make = 'ASUSTEK') or (Pos('ASUSTEK ', Make) = 1) then
    Result := Named159(Names, 'ROG ALLY') or Named159(Names, 'ROG XBOX ALLY') or
      Named159(Names, 'RC71L') or Named159(Names, 'RC72LA') or
      Named159(Names, 'RC73YA') or Named159(Names, 'RC73XA')
  else if (Make = 'VALVE') or (Make = 'VALVE CORPORATION') then
    Result := Named159(Names, 'STEAM DECK') or Named159(Names, 'JUPITER') or Named159(Names, 'GALILEO')
  else if (Make = 'MSI') or (Pos('MICRO STAR INTERNATIONAL', Make) = 1) then
    Result := Named159(Names, 'CLAW')
  else if Make = 'GPD' then
    Result := Named159(Names, 'WIN MINI') or Named159(Names, 'WIN MAX') or
      Named159(Names, 'WIN 2') or Named159(Names, 'WIN 3') or Named159(Names, 'WIN 4') or Named159(Names, 'WIN 5') or
      ((Length(Product) = 8) and Named159(' G1617 G1618 G1619 ', Copy(Product, 1, 5)) and
       (Copy(Product, 6, 1) = ' ') and (Pos(Copy(Product, 7, 1), '0123456789') > 0) and
       (Pos(Copy(Product, 8, 1), '0123456789') > 0))
  else if (Pos('AYANEO', Make) > 0) or (Make = 'AYA NEO') then
    Result := Named159(Names, 'AIR') or Named159(Names, 'KUN') or Named159(Names, 'NEXT') or
      Named159(Names, 'SLIDE') or Named159(Names, 'FLIP') or Named159(Names, 'AYANEO 2') or
      Named159(Names, 'AYANEO 2S') or Named159(Names, 'AYANEO 3') or Named159(Names, 'AYANEO 2021')
  else if (Pos('ONEXPLAYER', Make) > 0) or (Pos('ONE NETBOOK', Make) > 0) or (Pos('ONENETBOOK', Make) > 0) then
    Result := Named159(Names, 'ONEXPLAYER') or Named159(Names, 'ONE XPLAYER') or Named159(Names, 'ONEXFLY')
  else if Pos('ZOTAC', Make) > 0 then Result := Named159(Names, 'ZONE');
end;

function InitialRole159(): Integer;
var Choice: String;
begin
  Choice := LowerCase(Trim(ExpandConstant('{param:EDITION|}')));
  if (Choice <> 'desktop') and (Choice <> 'handheld') then begin
    if RegQueryStringValue(HKCU, 'Software\LumaPC', 'Edition', Choice) then Choice := LowerCase(Trim(Choice))
    else Choice := '';
  end;
  Result := 0;
  if Choice = 'handheld' then Result := 1
  else if Choice <> 'desktop' then begin
    if Portable159() then Result := 1;
  end;
end;

procedure InitModules110();
var
  List: String;
  I: Integer;
begin
  Role110 := CreateInputOptionPage(wpLicense,'¿Dónde vas a jugar?', 'Elige el tipo de equipo. Después podrás activar cada módulo por separado.',
    'Usa el mismo instalador en ambos equipos. La transmisión siempre se configura por separado.', True, False);
  Role110.Add('PC de escritorio   ·   Biblioteca local, iluminación y servidor para Moonlight');
  Role110.Add('PC de mano   ·   Controles integrados, energía, iluminación y cliente Moonlight');
  Role110.SelectedValueIndex := InitialRole159();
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
