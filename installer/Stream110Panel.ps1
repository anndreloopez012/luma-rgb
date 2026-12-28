#requires -Version 5.1
# Loaded only for Configure. Never open a window from a Playnite refresh.
function Show-StreamPanel110([string]$Kind,[switch]$Probe){
    Add-Type -AssemblyName PresentationFramework
    Add-Type -AssemblyName PresentationCore
    $entryPoint=Join-Path $PSScriptRoot 'Stream110.ps1'
    $isServer=$Kind -eq 'desktop'
    $native181=Get-Variable LumaNativeStream181 -ValueOnly -ErrorAction SilentlyContinue
    $panel181=Get-Variable LumaStreamPanel181 -ValueOnly -ErrorAction SilentlyContinue
    [xml]$markup=@'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
 Title="Luma · Moonlight" WindowStartupLocation="CenterScreen" Width="950" Height="655" MinWidth="810" MinHeight="435"
 Background="#101117" Foreground="#F6F7FF" FontFamily="Segoe UI" FontSize="14" UseLayoutRounding="True">
 <Window.Resources>
  <LinearGradientBrush x:Key="Accent" StartPoint="0,0" EndPoint="1,1"><GradientStop Color="#826BF0"/><GradientStop Offset="1" Color="#6046C7"/></LinearGradientBrush>
  <LinearGradientBrush x:Key="Violet" StartPoint="0,0" EndPoint="1,1"><GradientStop Color="#202438"/><GradientStop Offset="1" Color="#2D293F"/></LinearGradientBrush>
  <LinearGradientBrush x:Key="Sea" StartPoint="0,0" EndPoint="1,1"><GradientStop Color="#1F2538"/><GradientStop Offset="1" Color="#22333D"/></LinearGradientBrush>
  <Style TargetType="TextBlock"><Setter Property="TextWrapping" Value="Wrap"/></Style>
  <Style x:Key="Sub" TargetType="TextBlock"><Setter Property="TextWrapping" Value="Wrap"/><Setter Property="Foreground" Value="#C4C8DF"/><Setter Property="FontSize" Value="13.5"/></Style>
  <Style x:Key="Section" TargetType="TextBlock"><Setter Property="TextWrapping" Value="Wrap"/><Setter Property="FontSize" Value="17"/><Setter Property="FontWeight" Value="SemiBold"/></Style>
  <Style x:Key="Tile" TargetType="Border">
    <Setter Property="Background" Value="#1B1D2B"/><Setter Property="CornerRadius" Value="16"/><Setter Property="Padding" Value="16,12"/>
    <Setter Property="BorderBrush" Value="#34384D"/><Setter Property="BorderThickness" Value="1"/>
  </Style>
  <Style TargetType="Button">
    <Setter Property="Background" Value="#32354C"/><Setter Property="Foreground" Value="#F6F6FF"/><Setter Property="Cursor" Value="Hand"/>
    <Setter Property="MinHeight" Value="36"/><Setter Property="FontSize" Value="13.5"/><Setter Property="Padding" Value="13,6"/>
    <Setter Property="Margin" Value="0,3,7,3"/><Setter Property="BorderBrush" Value="#464963"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
      <Border Name="Edge" Background="{TemplateBinding Background}" CornerRadius="10" Padding="{TemplateBinding Padding}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1">
        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="True"/>
      </Border>
      <ControlTemplate.Triggers>
        <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Edge" Property="BorderBrush" Value="#BDAFFF"/></Trigger>
        <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Edge" Property="BorderBrush" Value="#82F7D8"/></Trigger>
        <Trigger Property="IsPressed" Value="True"><Setter TargetName="Edge" Property="Opacity" Value=".7"/></Trigger>
        <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Edge" Property="Opacity" Value=".46"/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key="Go" TargetType="Button" BasedOn="{StaticResource {x:Type Button}}">
    <Setter Property="Background" Value="{StaticResource Accent}"/><Setter Property="BorderBrush" Value="#9384F7"/><Setter Property="FontWeight" Value="SemiBold"/>
  </Style>
   <Style TargetType="ScrollBar" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Style.Triggers><Trigger Property="Orientation" Value="Vertical">
     <Setter Property="Width" Value="12"/>
     <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar">
      <Grid Background="Transparent">
       <Track x:Name="PART_Track" Orientation="Vertical" IsDirectionReversed="True">
        <Track.Resources>
         <Style TargetType="RepeatButton">
          <Setter Property="Focusable" Value="False"/>
          <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="RepeatButton"><Border Background="Transparent"/></ControlTemplate></Setter.Value></Setter>
         </Style>
        </Track.Resources>
        <Track.DecreaseRepeatButton><RepeatButton Command="ScrollBar.PageUpCommand"/></Track.DecreaseRepeatButton>
        <Track.Thumb><Thumb Cursor="Hand"><Thumb.Template><ControlTemplate TargetType="Thumb">
         <Border x:Name="Grip" Background="#484962" Margin="3,2" CornerRadius="4"/>
         <ControlTemplate.Triggers>
          <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Grip" Property="Background" Value="#9784ED"/></Trigger>
          <Trigger Property="IsDragging" Value="True"><Setter TargetName="Grip" Property="Background" Value="#8DF0DD"/></Trigger>
         </ControlTemplate.Triggers>
        </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        <Track.IncreaseRepeatButton><RepeatButton Command="ScrollBar.PageDownCommand"/></Track.IncreaseRepeatButton>
       </Track>
      </Grid>
     </ControlTemplate></Setter.Value></Setter>
    </Trigger></Style.Triggers>
   </Style>
  <Style TargetType="TextBox">
   <Setter Property="Foreground" Value="#F1F4FE"/><Setter Property="Background" Value="#121622"/><Setter Property="CaretBrush" Value="#8EF8DE"/>
   <Setter Property="Padding" Value="8,4"/><Setter Property="MinHeight" Value="37"/><Setter Property="BorderBrush" Value="#414961"/>
   <Setter Property="VerticalContentAlignment" Value="Center"/>
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="TextBox">
    <Border Name="Entry" Background="{TemplateBinding Background}" CornerRadius="9" BorderThickness="1" BorderBrush="{TemplateBinding BorderBrush}">
     <ScrollViewer x:Name="PART_ContentHost"/>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Entry" Property="BorderBrush" Value="#85EFD6"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="CheckBox">
   <Setter Property="Foreground" Value="#E6E9F9"/><Setter Property="MinHeight" Value="36"/><Setter Property="Cursor" Value="Hand"/>
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="CheckBox">
    <Border Name="Frame" Padding="6,5" Background="Transparent" CornerRadius="8" BorderThickness="1" BorderBrush="Transparent">
     <DockPanel>
      <Border Name="Box" Width="19" Height="19" VerticalAlignment="Center" Margin="0,0,9,0" CornerRadius="6" BorderThickness="1" BorderBrush="#717995" Background="#151927">
       <Path Name="Check" Visibility="Collapsed" Data="M1,6 L5,10 L12,2" Stroke="#103D37" StrokeThickness="2" VerticalAlignment="Center" HorizontalAlignment="Center" StrokeLineJoin="Round"/>
      </Border>
      <ContentPresenter VerticalAlignment="Center" RecognizesAccessKey="True"/>
     </DockPanel>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property="IsChecked" Value="True"><Setter TargetName="Check" Property="Visibility" Value="Visible"/><Setter TargetName="Box" Property="Background" Value="#84EED3"/><Setter TargetName="Box" Property="BorderBrush" Value="#84EED3"/><Setter TargetName="Frame" Property="Background" Value="#1D284443"/></Trigger>
     <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Frame" Property="Background" Value="#34374B"/></Trigger>
     <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Frame" Property="BorderBrush" Value="#85EFD6"/></Trigger>
     <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Frame" Property="Opacity" Value=".46"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="ComboBoxItem">
   <Setter Property="Foreground" Value="#F3F4FF"/><Setter Property="Cursor" Value="Hand"/>
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBoxItem">
    <Border Name="Option" CornerRadius="7" Background="#24273B" Padding="10,7"><ContentPresenter/></Border>
    <ControlTemplate.Triggers>
     <Trigger Property="IsSelected" Value="True"><Setter TargetName="Option" Property="Background" Value="#4E437B"/></Trigger>
     <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Option" Property="Background" Value="#384962"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType="ComboBox">
   <Setter Property="Foreground" Value="#F3F4FF"/><Setter Property="MinHeight" Value="37"/><Setter Property="MaxDropDownHeight" Value="212"/>
   <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBox">
    <Grid>
     <ToggleButton Focusable="False" ClickMode="Press" Cursor="Hand" IsChecked="{Binding IsDropDownOpen,Mode=TwoWay,RelativeSource={RelativeSource TemplatedParent}}">
      <ToggleButton.Template><ControlTemplate TargetType="ToggleButton">
       <Border Background="Transparent"><Path Data="M1,1 L6,6 L11,1" StrokeThickness="1.75" Stroke="#BFB6EE" StrokeLineJoin="Round" Margin="0,0,13,0" HorizontalAlignment="Right" VerticalAlignment="Center"/></Border>
      </ControlTemplate></ToggleButton.Template>
     </ToggleButton>
     <ContentPresenter IsHitTestVisible="False" Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}" Margin="11,0,32,0" VerticalAlignment="Center"/>
     <Border Name="Select" CornerRadius="9" BorderThickness="1" BorderBrush="#434B64" Background="#131725" Panel.ZIndex="-1"/>
     <Popup Name="PART_Popup" Placement="Bottom" AllowsTransparency="True" Focusable="False" IsOpen="{TemplateBinding IsDropDownOpen}">
      <Border CornerRadius="10" Background="#24273B" BorderBrush="#5A6080" BorderThickness="1" Padding="4" MinWidth="{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}">
       <ScrollViewer MaxHeight="{TemplateBinding MaxDropDownHeight}" HorizontalScrollBarVisibility="Disabled" VerticalScrollBarVisibility="Auto"><ItemsPresenter KeyboardNavigation.DirectionalNavigation="Contained"/></ScrollViewer>
      </Border>
     </Popup>
    </Grid>
    <ControlTemplate.Triggers>
     <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Select" Property="BorderBrush" Value="#BDAFFF"/></Trigger>
     <Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Select" Property="BorderBrush" Value="#85EFD6"/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate></Setter.Value></Setter>
  </Style>
 </Window.Resources>
 <Grid Margin="12,8,12,6">
  <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
  <DockPanel Margin="0,0,0,12">
   <Border DockPanel.Dock="Right" CornerRadius="12" Background="#243540" Padding="12,6" VerticalAlignment="Center"><TextBlock FontWeight="SemiBold" Foreground="#92F3DB" FontSize="13">Moonlight</TextBlock></Border>
   <Border Width="38" Height="38" CornerRadius="19" Background="#263D48" VerticalAlignment="Center">
    <TextBlock HorizontalAlignment="Center" VerticalAlignment="Center" FontFamily="Segoe MDL2 Assets" Text="&#xE701;" FontSize="22" Foreground="#81F2D8"/>
   </Border>
   <TextBlock VerticalAlignment="Center" Margin="12,0,0,0" FontSize="22" FontWeight="SemiBold" Name="Title"/>
   <Grid HorizontalAlignment="Left"><Viewbox Width="226" Height="32" IsHitTestVisible="False" Margin="23,0,0,0">
  <Canvas Width="228" Height="32">
    <Canvas.Resources><LinearGradientBrush x:Key="Pulse" StartPoint="0,0" EndPoint="1,0"><GradientStop Color="#A587FF"/><GradientStop Color="#609CFA" Offset=".5"/><GradientStop Color="#73EECE" Offset="1"/></LinearGradientBrush></Canvas.Resources>
    <Path Stroke="{StaticResource Pulse}" StrokeThickness="1" Opacity="0.28" Data="M0,16 C66,18 74,43.2 110,16 S174,14.4 228,16"/>
    <Path Stroke="{StaticResource Pulse}" StrokeThickness="1" Opacity="0.48" Data="M0,16 C66,18 74,34.7 110,16 S174,14.9 228,16"/>
    <Path Stroke="{StaticResource Pulse}" StrokeThickness="1" Opacity="0.7" Data="M0,16 C66,18 74,26.2 110,16 S174,15.4 228,16"/>
    <Path Stroke="{StaticResource Pulse}" StrokeThickness="1" Opacity="1" Data="M0,16 C66,18 74,19.4 110,16 S174,15.8 228,16"/>
    <Path Stroke="{StaticResource Pulse}" StrokeThickness="1" Opacity="1" Data="M0,16 C66,18 74,12.6 110,16 S174,16.2 228,16"/>
    <Path Stroke="{StaticResource Pulse}" StrokeThickness="1" Opacity="0.7" Data="M0,16 C66,18 74,5.800000000000001 110,16 S174,16.6 228,16"/>
    <Path Stroke="{StaticResource Pulse}" StrokeThickness="1" Opacity="0.48" Data="M0,16 C66,18 74,-2.6999999999999993 110,16 S174,17.1 228,16"/>
    <Path Stroke="{StaticResource Pulse}" StrokeThickness="1" Opacity="0.28" Data="M0,16 C66,18 74,-11.2 110,16 S174,17.6 228,16"/>
  </Canvas>
</Viewbox></Grid>
  </DockPanel>
  <Grid Name="Controls" Grid.Row="1">
   <Grid.ColumnDefinitions><ColumnDefinition Width="312"/><ColumnDefinition/></Grid.ColumnDefinitions>
   <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled" Focusable="False" Margin="0,0,12,0">
    <StackPanel>
     <Border Style="{StaticResource Tile}" Background="{StaticResource Sea}" BorderBrush="#395A65" Padding="16,14">
      <StackPanel>
       <DockPanel><TextBlock FontFamily="Segoe MDL2 Assets" VerticalAlignment="Center" Foreground="#86F3D7" Text="&#xE839;" FontSize="18" Margin="0,0,10,0"/><TextBlock Style="{StaticResource Section}" Text="Conexión local"/></DockPanel>
       <TextBlock Name="Intro" Style="{StaticResource Sub}" Margin="0,6,0,0"/>
       <StackPanel Name="HostPane" Visibility="Collapsed">
        <TextBlock Style="{StaticResource Sub}" Text="Dirección del servidor" Margin="0,16,0,3"/>
        <Border Background="#19212D" Padding="10,8" CornerRadius="10">
         <TextBlock Name="Endpoint" FontSize="17" Foreground="#95F5DF" FontWeight="SemiBold"/>
        </Border>
        <TextBlock Margin="0,12,0,8" Style="{StaticResource Sub}" Text="Añade esta dirección en Moonlight y confirma aquí el PIN de la portátil."/>
        <Button Name="Web" Margin="0,3" Style="{StaticResource Go}">Abrir servidor y PIN</Button>
        <Button Name="Params" Margin="0,4,0,0">Vídeo, audio y mandos</Button>
       </StackPanel>
       <StackPanel Name="Connection" Visibility="Collapsed">
        <TextBlock Text="IP y puerto del escritorio" Style="{StaticResource Sub}" Margin="0,12,0,4"/>
        <TextBox Name="Address" MaxLength="21" ToolTip="IP privada o IP:puerto" AutomationProperties.Name="Dirección del escritorio"/>
        <UniformGrid Columns="2" Margin="0,6,0,0"><Button Name="Pair" Style="{StaticResource Go}">Vincular</Button><Button Name="Open" Margin="0,3">Moonlight</Button></UniformGrid>
        <Button Name="Measure" Margin="0,6,0,0" ToolTip="Envía seis pings solo al escritorio indicado. No mide el ancho de banda.">Probar conexión</Button>
        <TextBlock Name="LinkQuality" Margin="0,6,0,0" Style="{StaticResource Sub}" Foreground="#8FF2D6" AutomationProperties.LiveSetting="Polite"/>
        <Button Name="UsePreset" Visibility="Collapsed" Margin="0,6,0,0" Background="#223C42">Aplicar sugerencia</Button>
       </StackPanel>
      </StackPanel>
     </Border>
     <Border Style="{StaticResource Tile}" Margin="0,11,0,0" Visibility="{Binding ElementName=HostPane,Path=Visibility}">
      <StackPanel>
       <DockPanel><TextBlock FontFamily="Segoe MDL2 Assets" VerticalAlignment="Center" Foreground="#C3B4FE" Text="&#xE8F1;" FontSize="18" Margin="0,0,10,0"/><TextBlock Style="{StaticResource Section}" Text="Biblioteca compartida"/></DockPanel>
       <TextBlock Style="{StaticResource Sub}" FontSize="13" Margin="0,5,0,0" Text="Publica tu selección y sincroniza la portátil. Las demás apps del servidor se conservan."/>
      </StackPanel>
     </Border>
     <Border Name="PickerBar" Style="{StaticResource Tile}" Margin="0,11,0,0" Visibility="Collapsed">
      <StackPanel>
       <DockPanel><TextBlock FontFamily="Segoe MDL2 Assets" VerticalAlignment="Center" Foreground="#C3B4FE" Text="&#xE8B7;" FontSize="18" Margin="0,0,10,0"/><TextBlock Style="{StaticResource Section}" Text="Cliente Moonlight"/></DockPanel>
       <TextBlock Name="Player" Style="{StaticResource Sub}" FontSize="13" Margin="0,5,0,7"/>
       <WrapPanel><Button Name="Pick" Padding="10,5" ToolTip="Elegir Moonlight.exe">Elegir archivo</Button><Button Name="Auto" Padding="10,5">Detectar</Button></WrapPanel>
      </StackPanel>
     </Border>
    </StackPanel>
   </ScrollViewer>
   <Border Name="InstallBox" Grid.Column="1" Style="{StaticResource Tile}" Background="{StaticResource Violet}" BorderBrush="#50496B" Visibility="Collapsed">
    <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled">
     <StackPanel VerticalAlignment="Center">
      <DockPanel><TextBlock FontFamily="Segoe MDL2 Assets" VerticalAlignment="Center" Foreground="#C3B4FE" Text="&#xE896;" FontSize="18" Margin="0,0,10,0"/><TextBlock Style="{StaticResource Section}" Text="Preparar el equipo"/></DockPanel>
      <TextBlock Name="Need" Style="{StaticResource Sub}" Margin="0,8,0,12"/>
      <Button Name="Install" HorizontalAlignment="Left" Style="{StaticResource Go}">Instalar componente</Button>
     </StackPanel>
    </ScrollViewer>
   </Border>
   <Border Name="Catalog" Grid.Column="1" Style="{StaticResource Tile}" Visibility="Collapsed">
    <Grid>
     <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
     <StackPanel>
      <DockPanel Margin="0,0,0,8">
       <TextBlock Name="Count" DockPanel.Dock="Right" Foreground="#91EBD6" FontSize="13" VerticalAlignment="Center"/>
       <DockPanel><TextBlock FontFamily="Segoe MDL2 Assets" VerticalAlignment="Center" Foreground="#C3B4FE" Text="&#xE7FC;" FontSize="18" Margin="0,0,10,0"/><TextBlock Style="{StaticResource Section}" Text="Juegos en streaming"/></DockPanel>
      </DockPanel>
      <Grid Margin="0,0,0,6">
       <TextBox Name="Search" Padding="32,4,8,4" AutomationProperties.Name="Buscar por título o tienda"/>
       <TextBlock FontFamily="Segoe MDL2 Assets" Text="&#xE721;" FontSize="15" VerticalAlignment="Center" Margin="11,0,0,0" Foreground="#BCAFF2" IsHitTestVisible="False"/>
       <TextBlock Foreground="#ABB3CE" Text="Buscar por título o tienda" Margin="35,0,0,0" VerticalAlignment="Center" IsHitTestVisible="False">
        <TextBlock.Style><Style TargetType="TextBlock"><Setter Property="Visibility" Value="Collapsed"/><Style.Triggers><DataTrigger Binding="{Binding ElementName=Search,Path=Text}" Value=""><Setter Property="Visibility" Value="Visible"/></DataTrigger></Style.Triggers></Style></TextBlock.Style>
       </TextBlock>
      </Grid>
     </StackPanel>
     <ListBox Name="Games" Grid.Row="1" Margin="0,4,0,5" Background="Transparent" BorderThickness="0" AutomationProperties.Name="Juegos instalados" ScrollViewer.HorizontalScrollBarVisibility="Disabled" VirtualizingPanel.IsVirtualizing="True" VirtualizingPanel.VirtualizationMode="Recycling" VirtualizingPanel.ScrollUnit="Pixel">
      <ListBox.ItemContainerStyle><Style TargetType="ListBoxItem">
       <Setter Property="HorizontalContentAlignment" Value="Stretch"/><Setter Property="Focusable" Value="False"/>
       <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ListBoxItem"><Border Background="Transparent"><ContentPresenter HorizontalAlignment="Stretch"/></Border></ControlTemplate></Setter.Value></Setter>
      </Style></ListBox.ItemContainerStyle>
     </ListBox>
     <TextBlock Name="Empty" Grid.Row="1" Style="{StaticResource Sub}" Text="Aún no hay juegos instalados en la biblioteca." TextAlignment="Center" HorizontalAlignment="Center" VerticalAlignment="Center" Margin="12"/>
     <WrapPanel Grid.Row="2" Margin="0,5,0,0"><Button Name="All">Marcar visibles</Button><Button Name="None">Desmarcar visibles</Button></WrapPanel>
    </Grid>
   </Border>
   <Border Name="ClientPane" Grid.Column="1" Style="{StaticResource Tile}" Visibility="Collapsed" Padding="0">
    <ScrollViewer Name="Quality" VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled" Padding="16,12" Focusable="False">
     <StackPanel>
      <DockPanel><TextBlock FontFamily="Segoe MDL2 Assets" VerticalAlignment="Center" Foreground="#C3B4FE" Text="&#xE9D9;" FontSize="18" Margin="0,0,10,0"/><TextBlock Style="{StaticResource Section}" Text="Calidad de la sesión"/></DockPanel>
      <WrapPanel Margin="0,8,0,9">
       <Button Name="Travel" ToolTip="720p a 60 FPS y 8 Mbps">Ahorro · 720p</Button>
       <Button Name="Balance" ToolTip="800p a 60 FPS y 15 Mbps">Equilibrado · 800p</Button>
       <Button Name="Detail" ToolTip="1080p a 60 FPS y 25 Mbps">Nítido · 1080p</Button>
      </WrapPanel>
      <Grid>
       <Grid.ColumnDefinitions><ColumnDefinition Width="1.5*"/><ColumnDefinition/><ColumnDefinition/></Grid.ColumnDefinitions>
       <StackPanel Margin="0,0,10,0"><TextBlock Text="Resolución" Style="{StaticResource Sub}" Margin="0,0,0,5"/><ComboBox Name="Resolution" AutomationProperties.Name="Resolución"/></StackPanel>
       <Grid Grid.Column="1"><StackPanel Margin="0,0,10,0"><TextBlock Text="FPS" Style="{StaticResource Sub}" Margin="0,0,0,5"/><ComboBox Name="Rate" AutomationProperties.Name="FPS"/></StackPanel></Grid>
       <StackPanel Grid.Column="2"><TextBlock Text="Mbps" Style="{StaticResource Sub}" Margin="0,0,0,5"/><TextBox Name="Bits" MaxLength="3" AutomationProperties.Name="Mbps"/></StackPanel>
      </Grid>
      <UniformGrid Columns="2" Margin="0,8,0,10">
       <StackPanel Margin="0,0,10,0"><TextBlock Text="Códec" Style="{StaticResource Sub}" Margin="0,0,0,5"/><ComboBox Name="Codec" AutomationProperties.Name="Códec"/></StackPanel>
       <StackPanel Margin="0"><TextBlock Text="Audio" Style="{StaticResource Sub}" Margin="0,0,0,5"/><ComboBox Name="Audio" AutomationProperties.Name="Audio"/></StackPanel>
      </UniformGrid>
      <UniformGrid Columns="2" Margin="0,0,0,6"><CheckBox Name="Multi">Varios mandos</CheckBox><CheckBox Name="Overlay">Estadísticas</CheckBox><CheckBox Name="LocalSound">Audio en la PC</CheckBox><CheckBox Name="Hdr">HDR</CheckBox></UniformGrid>
      <Border Background="#192D35" BorderBrush="#325058" BorderThickness="1" CornerRadius="12" Padding="12,8,12,10">
       <StackPanel>
        <CheckBox Name="Adaptive">Calidad automática</CheckBox>
        <TextBlock Style="{StaticResource Sub}" Text="Con batería, hasta 800p y 15 Mbps. Con poca carga o un enlace lento, hasta 720p y 8 Mbps. Se ajusta al iniciar cada partida y conserva tus valores como máximo."/>
       </StackPanel>
      </Border>
     </StackPanel>
    </ScrollViewer>
   </Border>
  </Grid>
  <Border Grid.Row="2" BorderBrush="#303344" BorderThickness="0,1,0,0" Padding="0,7,0,0" Margin="0,10,0,0">
   <DockPanel>
    <StackPanel Orientation="Horizontal" DockPanel.Dock="Right" Margin="12,0,0,0">
     <Button Name="Save" MinHeight="39" Visibility="Collapsed" Background="#202230">Guardar</Button>
     <Button Name="Apply" MinHeight="39" Style="{StaticResource Go}" Margin="0,3,0,3">Publicar selección</Button>
    </StackPanel>
    <StackPanel VerticalAlignment="Center">

     <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled" MaxHeight="57" Focusable="False">
      <TextBlock Name="Note" Style="{StaticResource Sub}" Foreground="#B7BBD0" AutomationProperties.LiveSetting="Polite"/>
     </ScrollViewer>
    </StackPanel>
   </DockPanel>
  </Border>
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
        if($state.job){return}
        if($Mode -eq 'Measure'){$destination=ConvertTo-StreamHost110 $ui.Address.Text.Trim()}
        $state.step=$Mode
        $state.job=[PowerShell]::Create()
        $null=$state.job.AddCommand($entryPoint).AddParameter('Action',$Mode).AddParameter('Edition',$Kind)
        if($Mode -eq 'Measure'){$null=$state.job.AddParameter('Id',$destination)}
        $state.async=$state.job.BeginInvoke()
        Set-StreamEnabled110 $false
        $timer.Start()
        if($Mode -eq 'Measure'){Set-StreamNote110 'Midiendo el tiempo de ida y vuelta al escritorio…'}
        elseif($Mode -eq 'Refresh'){Set-StreamNote110 'Consultando la biblioteca de tu PC…'}else{Set-StreamNote110 'Comprobando el componente oficial. Espera al asistente.'}
    }
    function Save-StreamProfile110 {
        $item=[ordered]@{address=(ConvertTo-StreamHost110 $ui.Address.Text.Trim());resolution=$ui.Resolution.SelectedItem;fps=[int]$ui.Rate.SelectedItem
            mbps=[int]$ui.Bits.Text;codec=$ui.Codec.SelectedItem;audio=$ui.Audio.SelectedItem;hdr=[bool]$ui.Hdr.IsChecked;overlay=[bool]$ui.Overlay.IsChecked
            multi=[bool]$ui.Multi.IsChecked;localAudio=[bool]$ui.LocalSound.IsChecked;adaptive=[bool]$ui.Adaptive.IsChecked}
        $null=Get-StreamOptions110 $item
        Write-StreamJson110 (Join-Path $LumaStreamRoot 'stream-client.json') $item
        $ui.Address.Text=$item.address
    }
    function Set-StreamFilter110 {
        $text=$ui.Search.Text.Trim()
        $count=0;$matches110=0
        foreach($cb in $state.rows){
            if($cb.IsChecked){$count++}
            $cb.Visibility=if($cb.ToolTip.IndexOf($text,[StringComparison]::OrdinalIgnoreCase) -ge 0){$matches110++;'Visible'}else{'Collapsed'}
        }
        $ui.Empty.Visibility=if($matches110){'Collapsed'}else{'Visible'}
        $ui.Empty.Text=if($state.rows.Count){'No se encontraron juegos. Prueba con otra búsqueda.'}else{'Aún no hay juegos instalados en la biblioteca.'}
        $ui.All.IsEnabled=$ui.None.IsEnabled=($matches110 -gt 0)
        $ui.Count.Text="$count de $($state.rows.Count) marcados"
    }

    function Update-StreamPreset117 {
        $current=[string]$ui.Resolution.SelectedItem+'|'+[string]$ui.Rate.SelectedItem+'|'+$ui.Bits.Text
        foreach($choice in $ui.Travel,$ui.Balance,$ui.Detail){
            $on=$current -eq $choice.Tag
            $choice.Background=if($on){'#493D7A'}else{'#32354C'}
            $choice.BorderBrush=if($on){'#9C8DF5'}else{'#464963'}
            [Windows.Automation.AutomationProperties]::SetName($choice,([string]$choice.Content+$(if($on){', seleccionado'})))
        }
    }
    function Initialize-StreamView110 {
        $ui.InstallBox.Visibility='Collapsed'
        $ui.Catalog.Visibility=$ui.Connection.Visibility=$ui.HostPane.Visibility='Collapsed'
        $ui.Apply.Visibility='Collapsed'
        $ui.Apply.IsEnabled=$false
        if($isServer){
            $ui.Title.Text='Transmite desde tu PC'
            $ui.Intro.Text='Comparte los juegos que elijas con todos los equipos vinculados.'
            $state.server=Get-StreamServer110
            if(!$state.server){
                $ui.InstallBox.Visibility='Visible'
                $ui.Need.Text='Instala Sunshine para compartir juegos. El asistente de Windows puede pedir autorización.'
                $ui.Install.Content='Instalar Sunshine'
                return
            }
            $srv=$state.server
            $ui.HostPane.Visibility=$ui.Catalog.Visibility=$ui.Apply.Visibility='Visible'
            $ui.Title.Text=$srv.name+'  ·  Escritorio'
            $ips=foreach($nic in [Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces()){
                if($nic.OperationalStatus -ne 'Up'){continue}
                foreach($a in $nic.GetIPProperties().UnicastAddresses){
                    try{ConvertTo-StreamHost110 ($a.Address.ToString()+':'+$srv.port)}catch{}
                }
            }
            $ui.Endpoint.Text=if($ips){$ips -join '    ·    '}else{'Conecta el escritorio a tu red local'}
            if(![IO.File]::Exists($srv.file) -or $srv.custom){
                Set-StreamNote110 'Completa la configuración del servidor con apps.json predeterminado.' -Warn
                return
            }
            try{
                $selected=@{}
                if($native181){
                    if(!$panel181 -or !$srv.active){throw 'Inicia el servicio y vuelve a abrir Streaming.'}
                    $model=ConvertFrom-Json -InputObject $panel181.Invoke($srv.file,'',$null)
                    $state.stamp=$model.stamp
                    $items=$model.games
                    foreach($game in $items){if($game.picked){$selected[$game.id]=$true}}
                }else{
                    if(![IO.File]::Exists($LumaShelf)){throw 'Completa la configuración de Luma Deck en Playnite.'}
                    $state.stamp=(Get-FileHash -LiteralPath $srv.file).Hash
                    $catalog=Read-StreamJson110 $srv.file
                    foreach($entry in $catalog.apps){if(Test-StreamOwned110 $entry){$selected[$entry.uuid]=$true}}
                    $items=Get-StreamLocal110 $LumaShelf
                }
                $ui.Games.Items.Clear()
                $ui.All.IsEnabled=$ui.None.IsEnabled=$false
                $state.rows=@(foreach($g in ($items|Sort-Object name)){
                    $row=[Windows.Controls.CheckBox]::new()
                    $row.Tag=$g
                    $row.ToolTip=$g.name+'    ·    '+$g.source
                    $label=[Windows.Controls.TextBlock]::new()
                    $label.Text=$g.name
                    $entry=[Windows.Controls.DockPanel]::new()
                    $shop=[Windows.Controls.TextBlock]::new()
                    $shop.Text=if($native181 -and $g.shared){"En servidor · "+$g.source}else{$g.source}
                    $shop.FontSize=12.5
                    $shop.MaxWidth=125
                    $shop.TextWrapping='Wrap'
                    $shop.VerticalAlignment='Center'
                    $shop.Margin='10,0,3,0'
                    $shop.Foreground='#BFB1F1'
                    [Windows.Controls.DockPanel]::SetDock($shop,'Right')
                    [void]$entry.Children.Add($shop)
                    [void]$entry.Children.Add($label)
                    [Windows.Automation.AutomationProperties]::SetName($row,$row.ToolTip)
                    $label.TextWrapping='Wrap'
                    $row.Content=$entry
                    $row.IsChecked=!!$selected[$g.id]
                    if($native181 -and $g.missing){$row.IsEnabled=$false}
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
            $ui.Intro.Text='Usa la dirección que muestra Luma en tu PC y confirma allí el PIN de Moonlight.'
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
            $ui.ClientPane.Visibility=$ui.Connection.Visibility=$ui.Apply.Visibility='Visible'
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
            $ui.Adaptive.IsChecked=($p.adaptive -is [bool] -and $p.adaptive)
            $file152=Join-Path $LumaStreamRoot 'stream.json'
            if([IO.File]::Exists($file152)){
                try{if((Read-StreamJson110 $file152).address -ceq $p.address){$ui.LinkQuality.Text='Último cambio del catálogo · '+[IO.File]::GetLastWriteTime($file152).ToString('dd/MM HH:mm')}}catch{}
            }
            Set-StreamNote110 'Vincula Moonlight y sincroniza para ver los títulos en la biblioteca.'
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
            if($state.step -eq 'Measure'){
                $ui.LinkQuality.Text=$result[0].label
                $ui.UsePreset.Tag=$result[0].suggestion
                $ui.UsePreset.Visibility=if($ui.UsePreset.Tag){'Visible'}else{'Collapsed'}
                Set-StreamNote110 'Prueba local de latencia. La calidad de vídeo también depende del ancho de banda.'
            }elseif($state.step -eq 'Refresh'){
                if([int]$result[0] -gt 0){Set-StreamNote110 "$($result[0]) juegos sincronizados. Actualiza la biblioteca."}
                else{Set-StreamNote110 'No se encontraron títulos publicados por Luma. Revisa el escritorio.'}
            }else{Initialize-StreamView110}
        }catch{Set-StreamNote110 $_.Exception.GetBaseException().Message -Warn}
        finally{$state.job.Dispose();$state.job=$null}
    })
    $window.add_Closing({param($sender,$args110)if($state.job){$args110.Cancel=$true;Set-StreamNote110 'Espera a que finalice la operación.'}})
    $ui.Web.add_Click({Open-StreamPortal110 'pin'})
    $ui.Params.add_Click({Open-StreamPortal110 'config'})
    $ui.Search.add_TextChanged({Set-StreamFilter110})
    $ui.All.add_Click({foreach($row in $state.rows){if($row.Visibility -eq 'Visible' -and $row.IsEnabled){$row.IsChecked=$true}};Set-StreamFilter110})
    $ui.None.add_Click({foreach($row in $state.rows){if($row.Visibility -eq 'Visible'){$row.IsChecked=$false}};Set-StreamFilter110})
    $ui.Install.add_Click({try{Start-StreamWork110 'Install'}catch{Set-StreamNote110 $_.Exception.Message -Warn}})
    $ui.Apply.add_Click({
        try{
            if($isServer){
                $games=@($state.rows|Where-Object IsChecked|ForEach-Object {$_.Tag})
                $changes=if($native181){
                    $removed=@($state.rows|Where-Object {$_.Tag.shared -and !$_.IsChecked}).Count
                    "Se retirarán $removed accesos sin marcar, incluidos los que ya no estén instalados."
                }else{'Se retirarán los juegos de Luma que desmarques.'}
                $chosen=[Windows.MessageBox]::Show("Tu lista de Luma tendrá $($games.Count) juegos. $changes Todos los clientes vinculados verán la selección. La biblioteca y las demás aplicaciones se conservarán. ¿Guardar los cambios?",'Publicar selección','YesNo','Question','No')
                if($chosen -ne 'Yes'){return}
                if($native181){
                    $ids=[string[]]@($games|ForEach-Object {$_.id})
                    $result=ConvertFrom-Json -InputObject $panel181.Invoke($state.server.file,$state.stamp,$ids)
                    Initialize-StreamView110
                    if(!$result.draftSaved){Set-StreamNote110 'Servidor actualizado. No se pudo actualizar la selección local.' -Warn;return}
                }else{
                    Set-StreamLibrary110 $state.server $games $state.stamp $LumaPlaynite
                    $state.stamp=(Get-FileHash -LiteralPath $state.server.file).Hash
                }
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
    $ui.Address.add_TextChanged({$ui.LinkQuality.Text='';$ui.UsePreset.Visibility='Collapsed';$ui.UsePreset.Tag=$null})
    $ui.Measure.add_Click({try{$ui.UsePreset.Visibility='Collapsed';$ui.LinkQuality.Text='';Start-StreamWork110 'Measure'}catch{Set-StreamNote110 $_.Exception.Message -Warn}})
    $ui.UsePreset.add_Click({
        if($ui.UsePreset.Tag -cin @('Travel','Balance','Detail')){
            $ui[$ui.UsePreset.Tag].RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
            Set-StreamNote110 'Comprueba la calidad elegida. Pulsa Guardar para conservarla.'
        }
    })
    $ui.Pair.add_Click({
        try{
            $address=ConvertTo-StreamHost110 $ui.Address.Text.Trim()
            Start-StreamClient110 ('pair '+$address)
            Set-StreamNote110 'Confirma el PIN en el escritorio. Después pulsa Guardar y sincronizar.'
        }catch{Set-StreamNote110 $_.Exception.Message -Warn}
    })
    $ui.Save.add_Click({try{Save-StreamProfile110;Set-StreamNote110 'Perfil guardado. Sincroniza si cambiaste el escritorio.'}catch{Set-StreamNote110 $_.Exception.Message -Warn}})
    $ui.Travel.Tag='1280x720|60|8'
    $ui.Balance.Tag='1280x800|60|15'
    $ui.Detail.Tag='1920x1080|60|25'
    $ui.Resolution.add_SelectionChanged({Update-StreamPreset117})
    $ui.Rate.add_SelectionChanged({Update-StreamPreset117})
    $ui.Bits.add_TextChanged({Update-StreamPreset117})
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
