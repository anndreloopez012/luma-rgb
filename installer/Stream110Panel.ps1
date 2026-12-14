#requires -Version 5.1
# Loaded only for Configure. Never open a window from a Playnite refresh.
function Show-StreamPanel110([string]$Kind,[switch]$Probe){
    Add-Type -AssemblyName PresentationFramework
    Add-Type -AssemblyName PresentationCore
    $entryPoint=Join-Path $PSScriptRoot 'Stream110.ps1'
    $isServer=$Kind -eq 'desktop'
    [xml]$markup=@'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
 Title="Luma · Moonlight" Width="868" Height="718" MinWidth="620" MinHeight="410" FontFamily="Segoe UI" FontSize="14"
 WindowStartupLocation="CenterScreen" Background="#0B0E19" Foreground="#F3F5FF" UseLayoutRounding="True">
 <Window.Resources>
  <Style TargetType="Button">
   <Setter Property="Foreground" Value="#F7F8FF"/><Setter Property="Background" Value="#292F48"/><Setter Property="Cursor" Value="Hand"/>
   <Setter Property="MinHeight" Value="39"/><Setter Property="MinWidth" Value="72"/><Setter Property="Margin" Value="0,4,8,4"/><Setter Property="Padding" Value="16,8"/>
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
    <Border Name="ButtonBox" Background="{TemplateBinding Background}" CornerRadius="10" BorderThickness="1.5" BorderBrush="Transparent" Padding="{TemplateBinding Padding}">
     <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="True"/>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="ButtonBox" Property="BorderBrush" Value="#ACA3FF"/></Trigger>
     <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="ButtonBox" Property="BorderBrush" Value="#74F0CE"/></Trigger>
     <Trigger Property="IsPressed" Value="True"><Setter TargetName="ButtonBox" Property="Opacity" Value="0.65"/></Trigger>
     <Trigger Property="IsEnabled" Value="False"><Setter TargetName="ButtonBox" Property="Opacity" Value=".46"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="TextBlock"><Setter Property="TextWrapping" Value="Wrap"/></Style>
  <Style TargetType="TextBox"><Setter Property="Foreground" Value="#F1F4FE"/><Setter Property="Background" Value="#0B0E19"/><Setter Property="CaretBrush" Value="#8EF8DE"/>
   <Setter Property="Padding" Value="10,8"/><Setter Property="MinHeight" Value="38"/><Setter Property="BorderBrush" Value="#485174"/>
  </Style>
  <Style TargetType="CheckBox"><Setter Property="Foreground" Value="#E3E6FF"/><Setter Property="Margin" Value="4,5,15,5"/><Setter Property="VerticalContentAlignment" Value="Center"/><Setter Property="MinHeight" Value="30"/></Style>
  <Style TargetType="ComboBox"><Setter Property="Margin" Value="0,7,12,5"/><Setter Property="Padding" Value="9,6"/><Setter Property="MinHeight" Value="36"/></Style>
  <Style x:Key="Card" TargetType="Border"><Setter Property="CornerRadius" Value="16"/><Setter Property="Padding" Value="18,14"/><Setter Property="Margin" Value="0,0,0,12"/><Setter Property="Background" Value="#171C2E"/></Style>
  <Style x:Key="Sub" TargetType="TextBlock"><Setter Property="Foreground" Value="#B7BEDC"/><Setter Property="TextWrapping" Value="Wrap"/><Setter Property="Margin" Value="0,5,0,8"/></Style>
 </Window.Resources>
 <Grid Margin="22,16">
  <Grid.RowDefinitions><RowDefinition/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
  <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled">
   <StackPanel Name="Controls" Margin="0,0,6,0">
    <Border Style="{StaticResource Card}" Padding="23,18">
     <Border.Background><LinearGradientBrush StartPoint="0,0" EndPoint="1,1"><GradientStop Color="#222447" Offset="0"/><GradientStop Color="#372C71" Offset=".61"/><GradientStop Color="#194451" Offset="1"/></LinearGradientBrush></Border.Background>
     <DockPanel>
      <Viewbox DockPanel.Dock="Right" Width="118" Height="80" Margin="12,0,0,0" IsHitTestVisible="False">
       <Canvas Width="116" Height="80">
        <Ellipse Width="78" Height="78" Canvas.Left="18" Stroke="#50A785FA" StrokeThickness="2"/>
        <Ellipse Width="62" Height="62" Canvas.Top="8" Canvas.Left="26" Stroke="#638BB3FF" StrokeThickness="2"/>
        <Path Stroke="#BDFFF1" StrokeThickness="3" Data="M2,40 L27,40 36,27 45,57 58,14 69,65 80,32 86,40 114,40" StrokeLineJoin="Round"/>
       </Canvas>
      </Viewbox>
      <StackPanel><TextBlock Foreground="#83F2D8" FontWeight="Bold" FontSize="12" Text="LUMA     /     MOONLIGHT"/>
       <TextBlock Name="Title" Margin="0,3" FontWeight="SemiBold" FontSize="25"/>
       <TextBlock Name="Intro" Foreground="#D9DCF9"/>
      </StackPanel>
     </DockPanel>
    </Border>
    <DockPanel Name="PickerBar" Margin="0,0,0,8" Visibility="Collapsed">
     <StackPanel DockPanel.Dock="Right" Orientation="Horizontal"><Button Name="Pick">Elegir Moonlight.exe</Button><Button Name="Auto">Detectar</Button></StackPanel>
     <TextBlock Name="Player" TextTrimming="CharacterEllipsis" TextWrapping="NoWrap" Foreground="#9CEAD9" VerticalAlignment="Center" Margin="6,0,8,0"/>
    </DockPanel>
    <Border Name="InstallBox" Style="{StaticResource Card}" Visibility="Collapsed">
     <StackPanel><TextBlock Name="Need" Style="{StaticResource Sub}"/><Button Name="Install" HorizontalAlignment="Left" Background="#664ED3">Instalar componente</Button></StackPanel>
    </Border>
    <StackPanel Name="HostPane" Visibility="Collapsed">
     <Border Style="{StaticResource Card}"><StackPanel>
      <TextBlock Name="Endpoint" FontSize="19" Foreground="#86F1D8" FontWeight="SemiBold"/>
      <TextBlock Style="{StaticResource Sub}" Text="En la portátil, escribe la dirección de tu red local. Inicia el enlace y confirma aquí el PIN que muestra Moonlight."/>
      <WrapPanel><Button Name="Web" Background="#6147CD">Abrir servidor y PIN</Button><Button Name="Params">Vídeo, audio y mandos</Button></WrapPanel>
     </StackPanel></Border>
     <Border Style="{StaticResource Card}"><StackPanel>
      <DockPanel><TextBlock Name="Count" DockPanel.Dock="Right" Foreground="#90F2D7" VerticalAlignment="Center"/><TextBlock FontWeight="SemiBold" FontSize="18" Text="Juegos en streaming"/></DockPanel>
      <TextBlock Style="{StaticResource Sub}" Text="Comparte juegos instalados con los clientes vinculados. Las aplicaciones externas se conservan."/>
      <DockPanel Margin="0,0,0,6">
       <StackPanel Orientation="Horizontal" DockPanel.Dock="Right" Margin="10,0,0,0"><Button Name="All">Marcar visibles</Button><Button Name="None">Desmarcar</Button></StackPanel>
       <TextBox Name="Search" VerticalAlignment="Center" ToolTip="Buscar por título o tienda" AutomationProperties.Name="Buscar por título o tienda"/>
      </DockPanel>
      <ListBox Name="Games" MinHeight="100" MaxHeight="205" Background="#0F1321" BorderThickness="0" Foreground="#F6F7FF" ScrollViewer.HorizontalScrollBarVisibility="Disabled">
       <ListBox.ItemContainerStyle><Style TargetType="ListBoxItem"><Setter Property="HorizontalContentAlignment" Value="Stretch"/><Setter Property="Padding" Value="6,1"/><Setter Property="Focusable" Value="False"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ListBoxItem"><Border Background="Transparent"><ContentPresenter/></Border></ControlTemplate></Setter.Value></Setter></Style></ListBox.ItemContainerStyle>
      </ListBox>
     </StackPanel></Border>
    </StackPanel>
    <StackPanel Name="ClientPane" Visibility="Collapsed">
     <Border Style="{StaticResource Card}"><StackPanel>
      <TextBlock Text="Tu escritorio" FontSize="18" FontWeight="SemiBold"/>
      <TextBlock Style="{StaticResource Sub}" Text="Escribe la IP y el puerto que muestra Luma en tu PC. Solo necesitas vincular cada equipo una vez."/>
      <DockPanel><StackPanel DockPanel.Dock="Right" Orientation="Horizontal" Margin="10,0,0,0"><Button Name="Pair" Background="#6249D0">Vincular</Button><Button Name="Open">Moonlight</Button></StackPanel>
       <TextBox Name="Address" ToolTip="IP privada o IP:puerto" VerticalAlignment="Center" MaxLength="21" AutomationProperties.Name="Dirección del escritorio"/></DockPanel>
     </StackPanel></Border>
     <Border Style="{StaticResource Card}"><StackPanel>
      <TextBlock Text="Calidad de la sesión" FontSize="18" FontWeight="SemiBold"/>
      <WrapPanel Margin="0,6,0,8"><Button Name="Travel">Ahorro · 720p</Button><Button Name="Balance">Equilibrado · 800p</Button><Button Name="Detail">Nítido · 1080p</Button></WrapPanel>
      <UniformGrid Columns="3">
       <StackPanel><TextBlock Text="Resolución"/><ComboBox Name="Resolution" AutomationProperties.Name="Resolución"/></StackPanel>
       <StackPanel><TextBlock Text="FPS"/><ComboBox Name="Rate" AutomationProperties.Name="FPS"/></StackPanel>
       <StackPanel><TextBlock Text="Mbps"/><TextBox Name="Bits" Margin="0,7,12,5" MaxLength="3" AutomationProperties.Name="Mbps"/></StackPanel>
      </UniformGrid>
      <UniformGrid Columns="2">
       <StackPanel><TextBlock Text="Códec"/><ComboBox Name="Codec" AutomationProperties.Name="Códec"/></StackPanel>
       <StackPanel><TextBlock Text="Audio"/><ComboBox Name="Audio" AutomationProperties.Name="Audio"/></StackPanel>
      </UniformGrid>
      <WrapPanel Margin="0,5,0,0"><CheckBox Name="Multi">Varios mandos</CheckBox><CheckBox Name="Overlay">Estadísticas</CheckBox><CheckBox Name="LocalSound">Audio en la PC</CheckBox><CheckBox Name="Hdr">HDR</CheckBox></WrapPanel>
      <TextBlock Style="{StaticResource Sub}" Text="Usa Auto si desconoces el códec compatible. El panel de estadísticas muestra la latencia y la pérdida de paquetes durante la sesión."/>
     </StackPanel></Border>
    </StackPanel>
   </StackPanel>
  </ScrollViewer>
  <DockPanel Grid.Row="1" Margin="0,9,0,0">
   <WrapPanel DockPanel.Dock="Right"><Button Name="Save" Visibility="Collapsed">Guardar</Button><Button Name="Apply" Background="#6449D7" FontWeight="SemiBold">Publicar selección</Button></WrapPanel>
   <TextBlock Name="Note" Margin="0,0,10,0" Foreground="#A4EAD5" VerticalAlignment="Center" AutomationProperties.LiveSetting="Polite"/>
  </DockPanel>
 </Grid>
</Window>
'@
    $window=[Windows.Markup.XamlReader]::Load([Xml.XmlNodeReader]::new($markup))
    $work=[Windows.SystemParameters]::WorkArea
    $window.MinWidth=[math]::Min($window.MinWidth,$work.Width)
    $window.MinHeight=[math]::Min($window.MinHeight,$work.Height)
    $window.Width=[math]::Min($window.Width,$work.Width)
    $window.Height=[math]::Min($window.Height,$work.Height)
    $ui=@{}
    foreach($el in $markup.SelectNodes('//*[@Name]')){$ui[$el.Name]=$window.FindName($el.Name)}
    $state=@{server=$null;stamp='';rows=@();job=$null;step='';errors=$false}
    function Set-StreamNote110($Message,[switch]$Warn){
        $ui.Note.Foreground=if($Warn){'#FFB488'}else{'#8FF2D6'}
        $ui.Note.Text=$Message
    }
    function Set-StreamEnabled110([bool]$enabled){
        $ui.Controls.IsEnabled=$enabled
        $ui.Apply.IsEnabled=$enabled
        $ui.Save.IsEnabled=$enabled
    }
    function Start-StreamWork110([string]$Mode){
        $state.step=$Mode
        $state.job=[PowerShell]::Create()
        $null=$state.job.AddCommand($entryPoint).AddParameter('Action',$Mode).AddParameter('Edition',$Kind)
        $state.async=$state.job.BeginInvoke()
        Set-StreamEnabled110 $false
        $timer.Start()
        if($Mode -eq 'Refresh'){Set-StreamNote110 'Consultando la biblioteca de tu PC…'}else{Set-StreamNote110 'Comprobando el componente oficial. Espera al asistente.'}
    }
    function Save-StreamProfile110 {
        $item=[ordered]@{address=(ConvertTo-StreamHost110 $ui.Address.Text.Trim());resolution=$ui.Resolution.SelectedItem;fps=[int]$ui.Rate.SelectedItem
            mbps=[int]$ui.Bits.Text;codec=$ui.Codec.SelectedItem;audio=$ui.Audio.SelectedItem;hdr=[bool]$ui.Hdr.IsChecked;overlay=[bool]$ui.Overlay.IsChecked
            multi=[bool]$ui.Multi.IsChecked;localAudio=[bool]$ui.LocalSound.IsChecked}
        $null=Get-StreamOptions110 $item
        Write-StreamJson110 (Join-Path $LumaStreamRoot 'stream-client.json') $item
        $ui.Address.Text=$item.address
    }
    function Set-StreamFilter110 {
        $text=$ui.Search.Text.Trim()
        $count=0
        foreach($cb in $state.rows){
            if($cb.IsChecked){$count++}
            $cb.Visibility=if($cb.ToolTip.IndexOf($text,[StringComparison]::OrdinalIgnoreCase) -ge 0){'Visible'}else{'Collapsed'}
        }
        $ui.Count.Text="$count de $($state.rows.Count) marcados"
    }

    function Initialize-StreamView110 {
        $ui.InstallBox.Visibility='Collapsed'
        $ui.Apply.IsEnabled=$false
        if($isServer){
            $ui.Title.Text='Transmite desde tu PC'
            $ui.Intro.Text='Selecciona en el escritorio y juega desde tu consola de mano.'
            $state.server=Get-StreamServer110
            if(!$state.server){
                $ui.InstallBox.Visibility='Visible'
                $ui.Need.Text='Instala Sunshine para compartir juegos. El asistente de Windows puede pedir autorización.'
                $ui.Install.Content='Instalar Sunshine'
                return
            }
            $srv=$state.server
            $ui.HostPane.Visibility='Visible'
            $ui.Title.Text=$srv.name+'  ·  Escritorio'
            $ips=foreach($nic in [Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces()){
                if($nic.OperationalStatus -ne 'Up'){continue}
                foreach($a in $nic.GetIPProperties().UnicastAddresses){
                    try{ConvertTo-StreamHost110 ($a.Address.ToString()+':'+$srv.port)}catch{}
                }
            }
            $ui.Endpoint.Text=if($ips){$ips -join '    ·    '}else{'Conecta el escritorio a tu red local'}
            if(![IO.File]::Exists($srv.file) -or ![IO.File]::Exists($LumaShelf) -or $srv.custom){
                Set-StreamNote110 'Completa la configuración del servidor con apps.json predeterminado y abre Playnite con Luma Deck.' -Warn
                return
            }
            try{
                $state.stamp=(Get-FileHash -LiteralPath $srv.file).Hash
                $catalog=Read-StreamJson110 $srv.file
                $selected=@{}
                foreach($entry in $catalog.apps){if(Test-StreamOwned110 $entry){$selected[$entry.uuid]=$true}}
                $ui.Games.Items.Clear()
                $state.rows=@(foreach($g in (Get-StreamLocal110 $LumaShelf|Sort-Object name)){
                    $row=[Windows.Controls.CheckBox]::new()
                    $row.Tag=$g
                    $row.ToolTip=$g.name+'    ·    '+$g.source
                    $label=[Windows.Controls.TextBlock]::new()
                    $label.Text=$row.ToolTip
                    $label.TextWrapping='Wrap'
                    $row.Content=$label
                    $row.IsChecked=!!$selected[$g.id]
                    $row.add_Click({Set-StreamFilter110})
                    [void]$ui.Games.Items.Add($row)
                    $row
                })
                Set-StreamFilter110
                $ui.Apply.IsEnabled=$state.rows.Count -gt 0 -or $selected.Count -gt 0
                if($srv.active){Set-StreamNote110 'Servidor activo. Busca por juego o tienda.'}else{Set-StreamNote110 'El servicio está detenido. Inícialo antes de vincular.' -Warn}
            }catch{Set-StreamNote110 $_.Exception.Message -Warn}
        }else{
            $ui.Title.Text='Juega desde tu portátil'
            $ui.Intro.Text='La PC ejecuta los juegos. Tu pantalla, audio y mandos viajan con Moonlight.'
            $ui.Apply.Content='Guardar y sincronizar'
            $ui.PickerBar.Visibility='Visible'
            $file=Get-StreamMoonlight110
            $ui.Player.Text=if($file){$file}else{'Selecciona tu cliente instalado o portátil'}
            $ui.Player.ToolTip=$ui.Player.Text
            if(!$file){
                $ui.ClientPane.Visibility='Collapsed'
                $ui.Save.Visibility='Collapsed'
                $ui.InstallBox.Visibility='Visible'
                $ui.Need.Text='Para enlazar tu escritorio instala Moonlight 6.2. La instalación portátil es independiente de otros clientes.'
                $ui.Install.Content='Instalar Moonlight'
                return
            }
            $ui.ClientPane.Visibility='Visible'
            $ui.Save.Visibility='Visible'
            $ui.Apply.IsEnabled=$true
            $p=Get-StreamProfile110
            $ui.Address.Text=$p.address
            $ui.Resolution.ItemsSource=@('1280x720','1280x800','1920x1080','1920x1200','2560x1440','2560x1600','3840x2160')
            $ui.Resolution.SelectedItem=$p.resolution
            $ui.Rate.ItemsSource=@(30,40,60,90,120,144)
            $ui.Rate.SelectedItem=[int]$p.fps
            $ui.Bits.Text=[string]$p.mbps
            $ui.Codec.ItemsSource=@('auto','H.264','HEVC','AV1')
            $ui.Codec.SelectedItem=$p.codec
            $ui.Audio.ItemsSource=@('stereo','5.1-surround','7.1-surround')
            $ui.Audio.SelectedItem=$p.audio
            $ui.Multi.IsChecked=$p.multi
            $ui.Overlay.IsChecked=$p.overlay
            $ui.Hdr.IsChecked=$p.hdr
            $modern=(Get-StreamClientMajor110 $file) -ne 5
            $ui.Hdr.IsEnabled=$modern
            $ui.Overlay.IsEnabled=$modern
            if(!$modern){
                $ui.Overlay.IsChecked=$false
                $ui.Hdr.IsChecked=$false
                $ui.Codec.ItemsSource=@('auto','H.264','HEVC')
                $ui.Codec.SelectedItem=if($p.codec -eq 'AV1'){'auto'}else{$p.codec}
            }
            $ui.LocalSound.IsChecked=$p.localAudio
            Set-StreamNote110 'Vincula Moonlight y sincroniza para ver los títulos en Playnite.'
        }
    }
    function Open-StreamPortal110([string]$Page){
        try{
            $server=$state.server
            if($server.port -lt 1024 -or $server.port -gt 65510){throw 'Puerto de servicio no válido.'}
            if($server.name -eq 'Winpollo' -and [IO.File]::Exists((Join-Path $env:LOCALAPPDATA 'WinhancedStreamingCompanion\Winpollo\assets\web\v2\index.html'))){
                $Page=if($Page -eq 'pin'){'v2/pair'}else{'v2/settings'}
            }elseif($server.name -ne 'Sunshine'){$Page=''}
            $url='https://localhost:'+([int]$server.port+1)+'/'+$Page
            [void][Diagnostics.Process]::Start([Diagnostics.ProcessStartInfo]@{FileName=$url;UseShellExecute=$true})
            Set-StreamNote110 'Usa el panel local de tu servidor para ajustar vídeo, audio o el PIN.'
        }catch{Set-StreamNote110 $_.Exception.Message -Warn}
    }
    $timer=[Windows.Threading.DispatcherTimer]::new()
    $timer.Interval=[TimeSpan]::FromMilliseconds(220)
    $timer.add_Tick({
        if(!$state.async.IsCompleted){return}
        $timer.Stop()
        Set-StreamEnabled110 $true
        try{
            $result=$state.job.EndInvoke($state.async)
            if($state.job.Streams.Error.Count -gt 0){throw 'Revisa el enlace con el escritorio y vuelve a intentarlo.'}
            if($state.step -eq 'Refresh'){
                if([int]$result[0] -gt 0){Set-StreamNote110 "$($result[0]) juegos sincronizados. Actualiza la biblioteca en Playnite."}
                else{Set-StreamNote110 'No se encontraron títulos publicados por Luma. Revisa el escritorio.'}
            }else{Initialize-StreamView110}
        }catch{Set-StreamNote110 $_.Exception.GetBaseException().Message -Warn}
        finally{$state.job.Dispose();$state.job=$null}
    })
    $window.add_Closing({param($sender,$args110)if($state.job){$args110.Cancel=$true;Set-StreamNote110 'Espera a que finalice la operación.'}})
    $ui.Web.add_Click({Open-StreamPortal110 'pin'})
    $ui.Params.add_Click({Open-StreamPortal110 'config'})
    $ui.Search.add_TextChanged({Set-StreamFilter110})
    $ui.All.add_Click({foreach($row in $state.rows){if($row.Visibility -eq 'Visible'){$row.IsChecked=$true}};Set-StreamFilter110})
    $ui.None.add_Click({foreach($row in $state.rows){if($row.Visibility -eq 'Visible'){$row.IsChecked=$false}};Set-StreamFilter110})
    $ui.Install.add_Click({try{Start-StreamWork110 'Install'}catch{Set-StreamNote110 $_.Exception.Message -Warn}})
    $ui.Apply.add_Click({
        try{
            if($isServer){
                $games=@($state.rows|Where-Object IsChecked|ForEach-Object {$_.Tag})
                $chosen=[Windows.MessageBox]::Show("Tu lista de Luma tendrá $($games.Count) juegos. Todos los clientes vinculados al servidor podrán verlos. Las entradas de otras aplicaciones se conservarán. ¿Guardar y crear una copia local?",'Publicar selección','YesNo','Question')
                if($chosen -ne 'Yes'){return}
                Set-StreamLibrary110 $state.server $games $state.stamp $LumaPlaynite
                $state.stamp=(Get-FileHash -LiteralPath $state.server.file).Hash
                Set-StreamNote110 'Guardado. Recarga el servidor fuera de una partida y sincroniza la portátil.'
            }else{
                Save-StreamProfile110
                Start-StreamWork110 'Refresh'
            }
        }catch{Set-StreamNote110 $_.Exception.Message -Warn}
    })
    $ui.Pick.add_Click({
        try{
            $dialog=[Microsoft.Win32.OpenFileDialog]::new()
            $dialog.Title='Selecciona el ejecutable oficial de Moonlight'
            $dialog.Filter='Moonlight|Moonlight.exe'
            if($dialog.ShowDialog()){
                if((Get-StreamClientMajor110 $dialog.FileName) -lt 5){throw 'Selecciona Moonlight 5 o posterior en una unidad local.'}
                Write-StreamJson110 (Join-Path $LumaStreamRoot 'moonlight-path.json') @{executable=$dialog.FileName}
                Initialize-StreamView110
            }
        }catch{Set-StreamNote110 $_.Exception.Message -Warn}
    })
    $ui.Auto.add_Click({
        try{
            Write-StreamJson110 (Join-Path $LumaStreamRoot 'moonlight-path.json') @{executable=''}
            Initialize-StreamView110
        }catch{Set-StreamNote110 $_.Exception.Message -Warn}
    })
    $ui.Open.add_Click({try{Start-StreamClient110 ''}catch{Set-StreamNote110 $_.Exception.Message -Warn}})
    $ui.Pair.add_Click({
        try{
            $address=ConvertTo-StreamHost110 $ui.Address.Text.Trim()
            Start-StreamClient110 ('pair '+$address)
            Set-StreamNote110 'Confirma el PIN en el escritorio. Después pulsa Guardar y sincronizar.'
        }catch{Set-StreamNote110 $_.Exception.Message -Warn}
    })
    $ui.Save.add_Click({try{Save-StreamProfile110;Set-StreamNote110 'Perfil guardado. Sincroniza si cambiaste el escritorio.'}catch{Set-StreamNote110 $_.Exception.Message -Warn}})
    $ui.Travel.add_Click({$ui.Resolution.SelectedItem='1280x720';$ui.Rate.SelectedItem=60;$ui.Bits.Text='8'})
    $ui.Balance.add_Click({$ui.Resolution.SelectedItem='1280x800';$ui.Rate.SelectedItem=60;$ui.Bits.Text='15'})
    $ui.Detail.add_Click({$ui.Resolution.SelectedItem='1920x1080';$ui.Rate.SelectedItem=60;$ui.Bits.Text='25'})
    Initialize-StreamView110
    if($Probe){
        $window.Measure([Windows.Size]::new(868,718))
        $window.Arrange([Windows.Rect]::new(0,0,868,718))
        $window.UpdateLayout()
        if($state.errors -or !$ui.Title.Text){throw 'Fallo de carga visual.'}
        $result=[pscustomobject]@{Title=$ui.Title.Text;Rows=$state.rows.Count;Ready=$ui.Apply.IsEnabled;Display=$ui.Resolution.SelectedItem;Message=$ui.Note.Text}
        $window.Close()
        return $result
    }
    if(Get-Variable -Name LumaPage116 -ValueOnly -ErrorAction SilentlyContinue){$LumaPage116.Invoke($window)}else{[void]$window.ShowDialog()}
}
