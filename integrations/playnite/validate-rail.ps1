param([string]$Base="$PSScriptRoot\bundle\LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721")
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$dict=[xml][IO.File]::ReadAllText("$Base\CustomControls\FilterPresetSelector.xaml")
$label=$dict.SelectSingleNode('//*[local-name()="TextBlock" and @Text="{Binding Name}"]')
$labels=@('Installed','Recently Played','Favorites','Steam','Epic','GOG','Xbox Game Pass','PC','Nintendo Switch','PlayStation 2','All','Most Played')
$width=0
foreach($v in $labels) {
    $over=$dict.SelectSingleNode('//*[local-name()="DataTrigger" and @Value="'+$v+'"]/*[local-name()="Setter" and @TargetName="label"]')
    $txt=New-Object System.Windows.Controls.TextBlock
    $txt.FontFamily=$label.FontFamily
    $txt.FontSize=$label.FontSize
    $txt.FontWeight=$label.FontWeight
    $txt.Margin=$label.Margin
    $txt.Text=if($over){$over.Value}else{$v}
    $txt.Measure([Windows.Size]::new(9999,100))
    $width+=[Math]::Ceiling($txt.DesiredSize.Width)
}
$available=1920-2*(78+18+65)
if($width -ge $available){throw "Tab widths $width exceed $available"}
"OK · $width / $available"
