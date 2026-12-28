{ Interactive presets are applied once. Going back from Ready never resets edits. }
var
  Preset122: TInputOptionWizardPage;
  Applied122: Integer;
  Initial122: String;
  Captured122: Boolean;

procedure InitPreset122();
var Previous: String; Upgrading: Boolean;
begin
  Applied122 := -1;
  Captured122 := False;
  Upgrading := RegQueryStringValue(HKCU,'Software\LumaPC','Modules',Previous) or
    FileExists(ExpandConstant('{localappdata}\LumaPC\Luma.exe'));
  Preset122 := CreateInputOptionPage(Role110.ID,'¿Cómo quieres instalar Luma?',
    'Elige una opción. Podrás revisar los módulos antes de instalar.',
    'La opción completa prepara el acceso móvil, la iluminación, los mandos, las partidas y la transmisión. Elige después tus consolas. Los servicios externos se descargan con Internet.',True,False);
#ifdef PlaynitePath
  Preset122.Add('Completa   ·   Biblioteca nativa, mandos e inicio en pantalla completa');
#else
  Preset122.Add('Completa   ·   Biblioteca de Luma, mandos, Epic e inicio a pantalla completa');
#endif
  if Upgrading then
    Preset122.Add('Conservar mi selección   ·   Revisar o añadir módulos')
  else
    Preset122.Add('Personalizada   ·   Instalar solo lo que elija');
  if Upgrading or WizardSilent then Preset122.SelectedValueIndex := 1
  else Preset122.SelectedValueIndex := 0;
end;

procedure ApplyPreset122();
var Selected: Integer;
begin
  if WizardSilent then Exit;
  if not Captured122 then begin
    Initial122 := WizardSelectedTasks(False);
    Captured122 := True;
  end;
  Selected := Preset122.SelectedValueIndex;
  if Selected=Applied122 then Exit;
  if Selected=0 then begin
    WizardSelectTasks('mobile,stream,saves,saves\local,emulators,rgb,mando,startup,nativeconsole');
#ifdef NativeCandidate179
    WizardSelectTasks('epicnative');
#endif
#ifdef PlaynitePath
    WizardSelectTasks('!playnite\extras,!playnite\addons,!playnite\legendary,!playnite\startup,!playnite\frontend,!playnite\download,!playnite');
#endif
  end else if Applied122=0 then begin
#ifdef PlaynitePath
    WizardSelectTasks('!playnite\extras,!playnite\addons,!playnite\legendary,!playnite\startup,!playnite\frontend,!playnite\download,!playnite');
#endif
    WizardSelectTasks('!mando\nintendo,!mando\hidhide,!mando\vigembus,!mando,!rgb,!emulators,!saves\local,!saves,!stream,!mobile,!nativeconsole,!startup,!desktopicon');
#ifdef NativeCandidate179
    WizardSelectTasks('!epicnative');
#endif
    if Initial122<>'' then WizardSelectTasks(Initial122);
  end;
  Applied122 := Selected;
  Log('Luma preset '+IntToStr(Selected)+' · '+WizardSelectedTasks(False));
end;
