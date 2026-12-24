#requires -Version 5.1
# Compile a data-only wizard with the real task section and preset code.
# No [Files], [Registry], [Icons] or [Run], no installer helpers, no uninstaller.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Compiler)
$ErrorActionPreference='Stop'
$base=Join-Path (Split-Path $PSScriptRoot -Parent) 'installer'
$dir=Join-Path ([IO.Path]::GetTempPath()) ('luma-wizard-'+[guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($dir)
try{
    $tasks=[regex]::Match([IO.File]::ReadAllText("$base\Luma.iss"),'(?s)\[Tasks\].*?(?=\[Registry\])').Value
    if(!$tasks -or $tasks -match '(?im)^\[(?!Tasks\])'){throw 'Unexpected tasks section'}
    $tasks=$tasks.Replace('Check: not WizardSilent;','Check: Interactive122;')
    $preset=[IO.File]::ReadAllText("$base\Presets122.iss").Replace('if WizardSilent then Exit;','')
    $options=[regex]::Match([IO.File]::ReadAllText("$base\Playnite.iss"),'(?s)function DeckOptions122\(.*?(?=function ConfigureDeck\()').Value
    if(!$options -or !$options.Contains('if WizardSilent then Exit;')){throw 'Missing silent setup guard'}
    $options=$options+$options.Replace('function DeckOptions122','function InteractiveOptions122').Replace('if WizardSilent then Exit;','')
    $header=@'
#define PlaynitePath 1
#define IncludeWidget 1
[Setup]
AppName=Prueba de selección de módulos
AppVersion=1
AppId=LumaPresetFixture122
CreateAppDir=no
Uninstallable=no
PrivilegesRequired=lowest
UsePreviousTasks=no
UsePreviousLanguage=no
DisableProgramGroupPage=yes
OutputBaseFilename=WizardFixture
'@
    $before=@'
[Code]
var Role110: TInputOptionWizardPage;
function PlayniteMissing():Boolean; begin Result:=True; end;
function MissingBus():Boolean; begin Result:=True; end;
function Interactive122():Boolean; begin Result:=True; end;
function WidgetReady120():Boolean; begin Result:=True; end;
'@
    $after=@'
procedure InitializeWizard();
begin
  Role110 := CreateInputOptionPage(wpWelcome,'','','',True,False);
  Role110.Add('Desktop');
  InitPreset122();
end;
procedure CurStepChanged(CurStep: TSetupStep);
var Lines: String; I: Integer;
begin
  if CurStep<>ssInstall then Exit;
  Preset122.SelectedValueIndex:=0;
  ApplyPreset122();
  Lines := 'complete=' + WizardSelectedTasks(False) + #13#10;
  Lines := Lines + 'silent=' + DeckOptions122('') + #13#10;
  Lines := Lines + 'completeoptions=' + InteractiveOptions122('') + #13#10;
  WizardSelectTasks('!stream,!playnite\addons,!playnite\startup');
  ApplyPreset122();
  Lines := Lines+'back='+WizardSelectedTasks(False)+#13#10;
  Lines := Lines+'backoptions='+InteractiveOptions122('')+#13#10;
  Preset122.SelectedValueIndex:=1;
  ApplyPreset122();
  Lines := Lines+'custom='+WizardSelectedTasks(False)+#13#10;
  WizardSelectTasks('mando,mando\nintendo,mando\hidhide,widgets');
  Lines := Lines+'optin='+WizardSelectedTasks(False)+#13#10;
  for I := 0 to WizardForm.TasksList.Items.Count-1 do begin
    if Pos('Añadir Luma Deck',WizardForm.TasksList.ItemCaption[I])=1 then
      WizardForm.TasksList.CheckItem(I,coCheckWithChildren);
  end;
  Lines := Lines+'console='+WizardSelectedTasks(False)+#13#10;
  SaveStringToFile(ExpandConstant('{src}\result.txt'), Lines,False);
end;
'@
    $file=Join-Path $dir 'WizardFixture.iss'
    [IO.File]::WriteAllText($file,(@($header,$tasks,$before,$preset,$options,$after)-join [Environment]::NewLine),[Text.Encoding]::UTF8)
    & $Compiler /Q "/O$dir" $file
    if($LASTEXITCODE){throw 'Cannot compile the isolated fixture'}
    $result=Start-Process -FilePath "$dir\WizardFixture.exe" -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-' -WindowStyle Hidden -Wait -PassThru
    if($result.ExitCode -ne 0){throw "Wizard fixture exited with $($result.ExitCode)"}
    $states=@{}
    foreach($line in Get-Content -LiteralPath "$dir\result.txt"){
        $name,$tasks=$line.Split('=')
        $states[$name]=@($tasks.Split(','))
        Write-Output "$name = $tasks"
    }
    foreach($n in 'mobile','startup','stream','rgb','mando','saves','saves\local','emulators','playnite','playnite\startup','playnite\download','playnite\frontend','playnite\extras','playnite\addons','playnite\legendary'){
        if($n -notin $states.complete){throw "Missing $n in complete mode"}
    }
    foreach($n in 'widgets','mando\nintendo','mando\vigembus','mando\hidhide'){
        if($n -in $states.complete){throw "Unexpected opt-in $n"}
    }
    if('stream' -in $states.back -or 'playnite\addons' -in $states.back -or 'playnite\extras' -notin $states.back){throw 'Changes lost after Back'}
    if($states.silent[0] -ne '' -or $states.completeoptions[0] -ne ' -Social -ConsoleExtras -ConsoleStartup' -or $states.backoptions[0] -ne ' -ConsoleExtras'){throw 'Unexpected startup or add-on selection'}
    if('playnite\startup' -notin $states.console){throw 'Console mode must select startup'}
    if(($states.custom|Sort-Object) -join ',' -ne 'mobile,startup'){throw 'Unexpected defaults'}
    foreach($n in 'widgets','mando\nintendo','mando\hidhide'){if($n -notin $states.optin){throw "Opt-in missing $n"}}
    Write-Output 'PASS Inno Setup interactive selections, edits, custom and explicit opt-in'
}finally{
    if((Get-Item -LiteralPath $dir).FullName -ne $dir -or (Split-Path $dir -Leaf) -notmatch '^luma-wizard-[a-f0-9]{32}$'){throw 'Unexpected fixture directory'}
    Remove-Item -LiteralPath $dir -Recurse -Force
}
