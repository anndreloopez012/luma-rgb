[CmdletBinding()]
param([ValidateSet('Configure','Probe')][string]$Action='Configure')
$ErrorActionPreference='Stop'
if($Action -eq 'Configure' -and !(Get-Variable LumaPage116 -ValueOnly -ErrorAction SilentlyContinue)){
    $route=Join-Path $PSScriptRoot 'Route116.ps1'
    if((Test-Path -LiteralPath $route) -and (& $route '--luz-consola')){return}
}
Add-Type -AssemblyName System.Runtime.WindowsRuntime,System.Windows.Forms,System.Drawing
function Wait-LumaLamp110($Operation,[Type]$Result){
    $asTask=[System.WindowsRuntimeSystemExtensions].GetMethods()|Where-Object {
        $_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetGenericArguments().Length -eq 1 -and $_.GetParameters().Length -eq 1 -and $_.GetParameters()[0].ParameterType.Name -like 'IAsyncOperation*'
    }|Select-Object -First 1
    $job=$asTask.MakeGenericMethod(@($Result)).Invoke($null,@($Operation))
    if(!$job.Wait(5000)){throw 'El dispositivo no respondió.'}
    return $job.Result
}
function Find-LumaLamp110{
    $null=[Windows.Devices.Lights.LampArray,Windows.Devices.Lights,ContentType=WindowsRuntime]
    $null=[Windows.Devices.Enumeration.DeviceInformation,Windows.Devices.Enumeration,ContentType=WindowsRuntime]
    $collection=[Windows.Devices.Enumeration.DeviceInformationCollection,Windows.Devices.Enumeration,ContentType=WindowsRuntime]
    $query=[Windows.Devices.Lights.LampArray]::GetDeviceSelector()
    $devices=Wait-LumaLamp110 ([Windows.Devices.Enumeration.DeviceInformation]::FindAllAsync($query)) $collection
    foreach($item in $devices){[pscustomobject]@{Name=$item.Name;Device=$item.Id}}
}
$reason=''
try{$lamps=@(Find-LumaLamp110)}catch{$lamps=@();$reason='Iluminación dinámica no disponible en esta versión de Windows.'}
if($Action -eq 'Probe'){"LampArray devices=$($lamps.Count) supported=$(!$reason)";exit 0}
[Windows.Forms.Application]::EnableVisualStyles()
$view=[Windows.Forms.Form]@{Text='Luma   /   Luz de consola';ClientSize=[Drawing.Size]::new(586,366);StartPosition='CenterScreen';Font=[Drawing.Font]::new('Segoe UI',10);BackColor='#10131E';ForeColor='#FCFAFF';FormBorderStyle='FixedDialog';MaximizeBox=$false;AutoScaleMode='Dpi'}
$caption=[Windows.Forms.Label]@{Text='Iluminación de la consola';Font=[Drawing.Font]::new('Segoe UI Semibold',18);AutoSize=$true;Left=22;Top=20}
$combo=[Windows.Forms.ComboBox]@{DropDownStyle='DropDownList';Left=27;Top=80;Width=530;FlatStyle='Flat';BackColor='#2A3144';ForeColor='#F6F8FF'}
$help=[Windows.Forms.Label]@{Text='Elige el dispositivo y un color. Windows gestiona la prioridad entre aplicaciones.';Left=26;Top=127;Width=526;Height=60}
$view.Controls.AddRange(@($caption,$combo,$help))
foreach($lamp in $lamps){[void]$combo.Items.Add($lamp.Name)}
if(!$lamps.Count){
    [void]$combo.Items.Add('Sin dispositivos LampArray')
    $help.Text=if($reason){$reason}else{'El dispositivo no anuncia luces compatibles con Windows. Consulta Luces en Luma para los dispositivos reconocidos por OpenRGB.'}
}
$combo.SelectedIndex=0
function Set-LumaColor110([Drawing.Color]$color){
    try{
        $name=$lamps[$combo.SelectedIndex].Device
        $lamp=Wait-LumaLamp110 ([Windows.Devices.Lights.LampArray]::FromIdAsync($name)) ([Windows.Devices.Lights.LampArray])
        if(!$lamp -or !$lamp.IsAvailable){throw 'Comprueba la prioridad de iluminación en Windows o cierra la otra aplicación de luces.'}
        $c=[Windows.UI.Color]::FromArgb(255,$color.R,$color.G,$color.B)
        $lamp.SetColor($c)
        $view.Tag=$lamp
        $help.Text='Color enviado. Windows puede devolver el control a otra aplicación al cerrar este panel.'
    }catch{$help.Text=$_.Exception.Message}
}
$i=0
foreach($hex in '#7C62FE','#E54793','#FF6A51','#FFB82E','#35C99D','#17B6EC','#467BF8','#FFFFFF','#000000'){
    $b=[Windows.Forms.Button]@{FlatStyle='Flat';BackColor=$hex;Top=191;Left=(28+59*$i);Width=52;Height=53;Enabled=!!$lamps.Count;AccessibleName="Color $hex"}
    $b.FlatAppearance.BorderSize=0;$b.Add_Click({Set-LumaColor110 $this.BackColor})
    $view.Controls.Add($b);$i++
}
$cfg=[Windows.Forms.Button]@{Text='Iluminación de Windows';Top=282;Left=27;Width=262;Height=50;FlatStyle='Flat'}
$pick=[Windows.Forms.Button]@{Text='Personalizar';Top=282;Left=302;Width=254;Height=50;FlatStyle='Flat';BackColor='#5444B6';Enabled=!!$lamps.Count}
$cfg.Add_Click({Start-Process 'ms-settings:personalization-lighting' -WindowStyle Normal})
$pick.Add_Click({$p=[Windows.Forms.ColorDialog]::new();try{if($p.ShowDialog($view) -eq 'OK'){Set-LumaColor110 $p.Color}}finally{$p.Dispose()}})
$view.Controls.AddRange(@($cfg,$pick));try{if(Get-Variable -Name LumaPage116 -ValueOnly -ErrorAction SilentlyContinue){$LumaPage116.Invoke($view)}else{[void]$view.ShowDialog()}}finally{$view.Dispose()}
