param([string]$Base="$PSScriptRoot\bundle\LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$pn="$env:LOCALAPPDATA\Playnite"
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach($lib in 'Playnite.SDK.dll','Playnite.dll','Playnite.FullscreenApp.exe'){
    $assembly=[Reflection.Assembly]::LoadFrom("$pn\$lib")
}
$defaults="$pn\Themes\Fullscreen\Default"
# Playnite loads the global styles before view resources. Reproduce the same lookup
# chain in an isolated WPF application. Do not create any windows or start Playnite.
$app=New-Object Windows.Application
$app.Resources.Add("True",$true)
$context=$app.Resources.MergedDictionaries
$basePath=(Resolve-Path -LiteralPath $Base).ProviderPath
$foundation=@('Constants.xaml','DefaultControls\Button.xaml','DefaultControls\CheckBox.xaml','DefaultControls\ComboBox.xaml','DefaultControls\Slider.xaml','DefaultControls\TextBox.xaml','DefaultControls\ToggleButton.xaml')
$files=Get-ChildItem $basePath -Filter *.xaml -Recurse
$ordered=@($foundation)+@($files|ForEach-Object {$_.FullName.Substring($basePath.Length+1)}|Where-Object {$_ -notin $foundation})
foreach($path in $ordered){
    $file=Join-Path $basePath $path
    if(!(Test-Path $file)){$file=Join-Path $defaults $path}
    $raw=[IO.File]::ReadAllText($file)
    $before=[IO.File]::ReadAllText("$defaults\$path")
    $partPattern='\bName="PART_[^"]+"'
    if((([regex]::Matches($before,$partPattern)|ForEach-Object Value|Sort-Object)-join '|') -ne (([regex]::Matches($raw,$partPattern)|ForEach-Object Value|Sort-Object)-join '|')){throw "PART_ $path"}
    try{
      [xml]$doc=$raw
      if($path -like '*ListGameItemTemplate.xaml'){
          if($doc.SelectNodes('//*[local-name()="Style.Triggers"]//*[local-name()="Setter" and @TargetName]').Count){throw 'Named setters must live on the card template'}
          # Playnite's Settings extension produces a non-shareable expression outside its app.
          $raw=$raw.Replace('{Settings Fullscreen.ShowGameTitles}', 'Collapsed').Replace('{Settings CoverArtStretch}','UniformToFill').Replace('{Settings Fullscreen.DarkenUninstalledGamesGrid}','{Binding Darken}')
      }
      $dict=[Windows.Markup.XamlReader]::Parse($raw)
      $context.Add($dict)
      foreach($k in $dict.Keys){$val=$dict[$k];if($val -is [Windows.Style]){$val.Seal()}}
      "OK "+$path+" ("+$dict.Count+" resources)"
    }catch{
       $err=$_.Exception
       while($err){Write-Host $err.Message;$err=$err.InnerException}
       throw
    }
}

# Force construction of the entire generated card, including nested styles.
# Seal() alone defers target resolution until Playnite realizes its first tile.
$card=$app.TryFindResource('ListGameItemTemplate')
if(!$card -or $card.TargetType.Name -ne 'GameListItem'){throw 'Missing game item template'}
$template=($card.Setters|Where-Object {$_.Property.Name -eq 'Template'}|Select-Object -First 1).Value
$layout=$template.LoadContent()
if(!$layout){throw 'Empty game item template'}
$layout.Measure([Windows.Size]::new(198,258))
$layout.Arrange([Windows.Rect]::new(0,0,198,258))
$layout.UpdateLayout()
foreach($name in 'download','origin','LumaCardAwards','heart','emptyCover','missing'){
    if(!$layout.FindName($name)){throw "Missing child $name"}
}
'PASS instantiated game item template'

. "$PSScriptRoot\validate-categories.ps1"
