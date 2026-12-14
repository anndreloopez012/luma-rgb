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
. "$PSScriptRoot\Panel110.ps1"
$embedded=!!(Get-Variable LumaPage116 -ValueOnly -ErrorAction SilentlyContinue)
$view=[Luma.Modules.Page117]::new($true,$embedded)
$combo=$view.Choice
# Keep the live device reference separate from the selected row. Never write a
# colour before an explicit click, including after rescan or selection changes.
$state=[pscustomobject]@{devices=$lamps;reason=$reason;active='';loading=$false}
$cfg=$view.Key('windows','Iluminación de Windows',0xe713,10,490,263,$false)
$reload=$view.Key('refresh','Actualizar',0xe72c,286,490,169,$false)
$pick=$view.Key('custom','Personalizar',0xe790,646,387,205,$true)
$done=$view.Key('done','Listo',0xe73e,698,490,176,$false)
$done.Add_Click({$view.Close()})
$names='Violeta','Rosa','Coral','Ámbar','Menta','Turquesa','Azul','Blanco','Apagar'
$tiles=@()
foreach($hex in '#7C62FE','#E54793','#FF6A51','#FFB82E','#35C99D','#17B6EC','#467BF8','#FFFFFF','#000000'){
    $tile=$view.Tile("$($names[$tiles.Count]) · $hex",$tiles.Count,[Drawing.ColorTranslator]::FromHtml($hex))
    $tile.Add_Click({Set-LumaColor110 $this.Swatch})
    $tiles+=$tile
}
$tabs=@($combo)+$tiles+@($pick,$cfg,$reload,$done)
for($i=0;$i -lt $tabs.Count;$i++){$tabs[$i].TabIndex=$i}
function Reset-LumaLamp110 {
    $view.ShowColor([Drawing.Color]::Empty)
    $view.Preview=[Drawing.ColorTranslator]::FromHtml('#BCAAFF')
    $view.StateText=if($view.Available){'Selecciona un color'}else{'Paleta en espera'}
    if($view.Available){
        $view.Message('Pulsa un tono para enviarlo al dispositivo seleccionado.')
        $view.Details='Con Personalizar puedes elegir otro color.'
    }else{
        $view.Message($(if($state.reason){$state.reason}else{'Windows no detecta dispositivos con iluminación dinámica.'}))
        $view.Details='Revisa los ajustes de iluminación de Windows o vuelve a buscar.'
    }
    $view.Invalidate()
}
function Show-LampDevices110([string]$preferred){
    $state.loading=$true
    $combo.BeginUpdate()
    try{
        $combo.Items.Clear()
        $selected=0
        foreach($lamp in $state.devices){
            if($preferred -and $lamp.Device -eq $preferred){$selected=$combo.Items.Count}
            [void]$combo.Items.Add($(if($lamp.Name){$lamp.Name}else{'Dispositivo de iluminación'}))
        }
        if(!$combo.Items.Count){[void]$combo.Items.Add('Sin dispositivos LampArray')}
        $combo.SelectedIndex=$selected
        $combo.Enabled=$view.Available=$pick.Enabled=!!$state.devices.Count
        foreach($tile in $tiles){$tile.Enabled=$view.Available}
    }finally{$combo.EndUpdate();$state.loading=$false}
    Reset-LumaLamp110
}
function Set-LumaColor110([Drawing.Color]$color){
    if(!$view.Available -or $combo.SelectedIndex -lt 0){return}
    try{
        $name=$state.devices[$combo.SelectedIndex].Device
        $lamp=$view.Tag
        if(!$lamp -or $name -ne $state.active -or !$lamp.IsAvailable){
            $lamp=Wait-LumaLamp110 ([Windows.Devices.Lights.LampArray]::FromIdAsync($name)) ([Windows.Devices.Lights.LampArray])
        }
        if(!$lamp -or !$lamp.IsAvailable){throw 'Revisa la prioridad en Windows o cierra la otra aplicación de luces.'}
        $c=[Windows.UI.Color]::FromArgb(255,$color.R,$color.G,$color.B)
        $lamp.SetColor($c)
        $view.Tag=$lamp;$state.active=$name
        $view.ShowColor($color)
        $view.StateText='Color enviado  ·  #{0:X2}{1:X2}{2:X2}' -f $color.R,$color.G,$color.B
        $view.Message('El color se envió al dispositivo seleccionado.')
        $view.Details='Windows puede cambiar la prioridad al cerrar este panel.'
    }catch{
        $state.active='';$view.Tag=$null
        Reset-LumaLamp110
        $view.StateText='No se pudo enviar el color'
        $view.Message($_.Exception.Message)
        $view.Details='Comprueba el dispositivo, pulsa Actualizar y vuelve a intentarlo.'
    }finally{$view.Invalidate()}
}
$combo.Add_SelectedIndexChanged({if(!$state.loading){Reset-LumaLamp110}})
$reload.Add_Click({
    $preferred=if($state.devices.Count -and $combo.SelectedIndex -ge 0){$state.devices[$combo.SelectedIndex].Device}
    $view.UseWaitCursor=$true
    try{
        $state.devices=@(Find-LumaLamp110)
        $state.reason=''
    }catch{
        $state.devices=@()
        $state.reason='No fue posible consultar la iluminación dinámica de Windows.'
    }finally{$view.UseWaitCursor=$false}
    Show-LampDevices110 $preferred
})
$cfg.Add_Click({
    try{Start-Process 'ms-settings:personalization-lighting' -WindowStyle Normal}
    catch{$view.Message('No se pudieron abrir los ajustes de Windows. Revisa Personalización.')}
})
$pick.Add_Click({
    $p=[Windows.Forms.ColorDialog]::new()
    try{
        $p.Color=$view.Preview
        if($p.ShowDialog($view) -eq 'OK'){Set-LumaColor110 $p.Color}
    }finally{$p.Dispose()}
})
try{
    Show-LampDevices110 ''
    if($embedded){$LumaPage116.Invoke($view)}else{[void]$view.ShowDialog()}
}finally{$view.Dispose()}
