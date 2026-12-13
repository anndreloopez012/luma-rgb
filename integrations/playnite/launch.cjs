'use strict';

// Fullscreen 10.67 creates the action button and binds the cover and status
// in GameStatus.OnApplyTemplate. Never substitute an action or hardcode a
// launch message, since the same template is shown while a game is running.
module.exports = function launch(original) {
  const parts = s => Array.from(s.matchAll(/\bName="(PART_[^"]+)"/g), m => m[1]).sort().join('|');
  const button = /<Style x:Key="ButtonGameStatusAction"[^>]*>[\s\S]*?<\/Style>/;
  const body = /<Grid\b[\s\S]*?<\/ControlTemplate>/;
  if (parts(original) !== 'PART_ImageCover|PART_PanelActionButtons|PART_TextStatus|PART_ViewHost' ||
      !button.test(original) || !body.test(original)) {
    throw Error('Unexpected Playnite template: Views/GameStatus');
  }

  // Reuse Luma's offline artwork even if a background is configured but
  // cannot be loaded. The template checks the rendered image sources.
  const horizon = require('./horizon.cjs')(true)
    .replace(/<Grid.Style>[\s\S]*?<\/Grid.Style>/, '')
    .replaceAll('{Binding Source.Name}', '{Binding Game.Game.Source.Name}');

  const action = `<Style x:Key="ButtonGameStatusAction" BasedOn="{StaticResource {x:Type ButtonEx}}" TargetType="ButtonEx">
    <Setter Property="MinWidth" Value="216"/>
    <Setter Property="MinHeight" Value="74"/>
    <Setter Property="Margin" Value="6"/>
    <Setter Property="Padding" Value="32,12"/>
    <Setter Property="Foreground" Value="#F0FAFF"/>
    <Setter Property="FontFamily" Value="Segoe UI Semibold"/>
    <Setter Property="FontSize" Value="27"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ButtonEx">
          <Border Name="ring" BorderBrush="Transparent" BorderThickness="3" Padding="4" CornerRadius="22">
            <Border Name="pill" CornerRadius="16" BorderThickness="1" BorderBrush="#6989AC" Background="#233950"
                    Padding="{TemplateBinding Padding}">
              <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="True"/>
            </Border>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="pill" Property="Background" Value="#315576"/>
              <Setter TargetName="ring" Property="BorderBrush" Value="#8DE5FF"/>
            </Trigger>
            <Trigger Property="IsKeyboardFocusWithin" Value="True">
              <Setter Property="Foreground" Value="#051825"/>
              <Setter TargetName="ring" Property="BorderBrush" Value="#ADFFF2"/>
              <Setter TargetName="pill" Property="BorderBrush" Value="#90FFF1"/>
              <Setter TargetName="pill" Property="Background">
                <Setter.Value>
                  <LinearGradientBrush StartPoint="0,0" EndPoint="1,.7">
                    <GradientStop Color="#ADFFEA" Offset="0"/>
                    <GradientStop Color="#66FFE0" Offset=".5"/>
                    <GradientStop Color="#7DDEFF" Offset="1"/>
                  </LinearGradientBrush>
                </Setter.Value>
              </Setter>
            </Trigger>
            <Trigger Property="IsPressed" Value="True">
              <Setter TargetName="pill" Property="Background" Value="#50D6CF"/>
              <Setter Property="Foreground" Value="#051825"/>
            </Trigger>
            <Trigger Property="IsEnabled" Value="False">
              <Setter TargetName="ring" Property="Opacity" Value=".55"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>`;

  const view = `<Grid x:Name="PART_ViewHost" Background="#060D19" ClipToBounds="True"
      KeyboardNavigation.DirectionalNavigation="Contained"
      KeyboardNavigation.TabNavigation="Cycle" KeyboardNavigation.ControlTabNavigation="Cycle">
    <Grid IsHitTestVisible="False" ClipToBounds="True">
      <Grid Name="mountains" Visibility="Collapsed">${horizon}</Grid>
      <Image Name="nativeScene" Stretch="UniformToFill" HorizontalAlignment="Center"
             VerticalAlignment="Center" RenderOptions.BitmapScalingMode="LowQuality"/>
      <Image Name="scene" Source="{DynamicResource LumaLaunchHero}" Stretch="UniformToFill"
             HorizontalAlignment="Center" VerticalAlignment="Center" RenderOptions.BitmapScalingMode="LowQuality"/>
      <Border>
        <Border.Background>
          <LinearGradientBrush StartPoint="0,.5" EndPoint="1,.5">
            <GradientStop Color="#D707101D" Offset="0"/>
            <GradientStop Color="#9E091322" Offset=".21"/>
            <GradientStop Color="#120A1628" Offset=".64"/>
            <GradientStop Color="#2007111F" Offset="1"/>
          </LinearGradientBrush>
        </Border.Background>
      </Border>
      <Border>
        <Border.Background>
          <LinearGradientBrush StartPoint="0,0" EndPoint="0,1">
            <GradientStop Color="#E507101D" Offset="0"/>
            <GradientStop Color="#1807101D" Offset=".22"/>
            <GradientStop Color="#0007101D" Offset=".46"/>
            <GradientStop Color="#AC07111E" Offset=".76"/>
            <GradientStop Color="#F8050C18" Offset=".88"/>
            <GradientStop Color="#050B14" Offset="1"/>
          </LinearGradientBrush>
        </Border.Background>
      </Border>
    </Grid>
    <Grid Margin="92,56,92,58">
      <Grid.RowDefinitions>
        <RowDefinition Height="Auto"/>
        <RowDefinition Height="*"/>
        <RowDefinition Height="Auto"/>
      </Grid.RowDefinitions>
      <DockPanel IsHitTestVisible="False">
        <Path VerticalAlignment="Center" Data="M0,34 L13,0 24,0 11,34Z M17,34 L30,0 41,0 28,34Z M34,34 L47,0 58,0 45,34Z">
          <Path.Fill>
            <LinearGradientBrush StartPoint="0,1" EndPoint="1,0">
              <GradientStop Color="#70FBD4" Offset="0"/><GradientStop Color="#74C9FF" Offset="1"/>
            </LinearGradientBrush>
          </Path.Fill>
        </Path>
        <TextBlock Text="L U M A" Foreground="#FAFCFF" FontFamily="Segoe UI Bold" FontSize="29" Margin="16,0,24,0"/>
        <Viewbox HorizontalAlignment="Right" MaxHeight="44" StretchDirection="DownOnly">
          <TextBlock Text="{Binding Game.Library}" Foreground="#DCEFFF" FontFamily="Segoe UI Semibold" FontSize="28"/>
        </Viewbox>
      </DockPanel>
      <Grid Grid.Row="1" Name="identity" IsHitTestVisible="False" Margin="0,44,0,60">
        <Grid.RenderTransform><TranslateTransform/></Grid.RenderTransform>
        <Grid.ColumnDefinitions><ColumnDefinition Width="46*"/><ColumnDefinition Width="54*"/></Grid.ColumnDefinitions>
        <Image Name="mark" Source="{DynamicResource LumaLaunchLogo}" MaxWidth="690" MaxHeight="302"
               VerticalAlignment="Bottom" HorizontalAlignment="Left" Stretch="Uniform" RenderOptions.BitmapScalingMode="Fant"/>
        <Border Name="sleeve" Visibility="Collapsed" Padding="7" VerticalAlignment="Bottom" HorizontalAlignment="Left"
                Background="#B20B1727" CornerRadius="10" BorderBrush="#678ACED9" BorderThickness="1">
          <Image Name="PART_ImageCover" MaxWidth="590" MaxHeight="470" Stretch="Uniform" RenderOptions.BitmapScalingMode="Fant"/>
        </Border>
      </Grid>
      <Grid Grid.Row="2">
        <Grid.ColumnDefinitions><ColumnDefinition Width="*"/><ColumnDefinition Width="Auto"/></Grid.ColumnDefinitions>
        <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
        <Border Grid.ColumnSpan="2" Height="2" Margin="0,0,0,26" IsHitTestVisible="False">
          <Border.Background>
            <LinearGradientBrush StartPoint="0,0" EndPoint="1,0">
              <GradientStop Color="#69FCD9" Offset="0"/><GradientStop Color="#7288E5FE" Offset=".18"/>
              <GradientStop Color="#39547392" Offset=".57"/><GradientStop Color="#4F7A99AF" Offset="1"/>
            </LinearGradientBrush>
          </Border.Background>
        </Border>
        <Border Grid.ColumnSpan="2" Height="4" Margin="0,0,0,26" Opacity=".82" IsHitTestVisible="False" ClipToBounds="True">
          <Border.Background>
            <LinearGradientBrush StartPoint="0,0" EndPoint="1,0" SpreadMethod="Pad">
              <LinearGradientBrush.RelativeTransform><TranslateTransform X="-1"/></LinearGradientBrush.RelativeTransform>
              <GradientStop Offset="0" Color="#0051CFDE"/>
              <GradientStop Offset=".22" Color="#A456E6FF"/>
              <GradientStop Offset=".33" Color="#F1CCFFEC"/>
              <GradientStop Offset=".36" Color="#0056E6FF"/>
            </LinearGradientBrush>
          </Border.Background>
          <Border.Style><Style TargetType="Border"><Style.Triggers>
            <MultiDataTrigger><MultiDataTrigger.Conditions>
              <Condition Binding="{Binding IsVisible, RelativeSource={RelativeSource Self}}" Value="True"/>
              <Condition Binding="{Binding Source={x:Static SystemParameters.ClientAreaAnimation}}" Value="True"/>
            </MultiDataTrigger.Conditions>
              <MultiDataTrigger.EnterActions><BeginStoryboard><Storyboard FillBehavior="Stop">
                <DoubleAnimation Storyboard.TargetProperty="(Border.Background).(Brush.RelativeTransform).(TranslateTransform.X)" From="-.36" To="1" Duration="0:0:1.5" RepeatBehavior="3x"/>
              </Storyboard></BeginStoryboard></MultiDataTrigger.EnterActions>
            </MultiDataTrigger>
          </Style.Triggers></Style></Border.Style>
        </Border>
        <DockPanel Grid.Row="1" Margin="0,0,42,0" IsHitTestVisible="False">
          <Grid Width="44" Height="44" VerticalAlignment="Center" Margin="0,0,20,0">
            <Ellipse Name="signal" Stroke="#A25EFFE0" StrokeThickness="2" Opacity=".72"/>
            <Ellipse Width="16" Height="16" Fill="#70FFE0"/>
          </Grid>
          <Viewbox HorizontalAlignment="Left" MaxHeight="162" StretchDirection="DownOnly">
            <TextBlock Name="PART_TextStatus" Style="{StaticResource TextBlockBaseStyle}"
                       TextWrapping="Wrap" MaxWidth="1250" FontFamily="Segoe UI Semibold" FontSize="36" Foreground="#F3FAFF"/>
          </Viewbox>
        </DockPanel>
        <StackPanel Grid.Column="1" Grid.Row="1" Name="PART_PanelActionButtons" Orientation="Horizontal" VerticalAlignment="Center"/>
      </Grid>
    </Grid>
  </Grid>
  <ControlTemplate.Triggers>
    <Trigger SourceName="scene" Property="Source" Value="{x:Null}">
      <Setter TargetName="nativeScene" Property="Source" Value="{Binding Game.DisplayBackgroundImageObject, Mode=OneWay}"/>
      <Setter TargetName="scene" Property="Visibility" Value="Collapsed"/>
    </Trigger>
    <MultiTrigger>
      <MultiTrigger.Conditions>
        <Condition SourceName="scene" Property="Source" Value="{x:Null}"/>
        <Condition SourceName="nativeScene" Property="Source" Value="{x:Null}"/>
      </MultiTrigger.Conditions>
      <Setter TargetName="mountains" Property="Visibility" Value="Visible"/>
    </MultiTrigger>
    <Trigger SourceName="mark" Property="Source" Value="{x:Null}">
      <Setter TargetName="sleeve" Property="Visibility" Value="Visible"/>
    </Trigger>
    <Trigger SourceName="PART_ImageCover" Property="Source" Value="{x:Null}">
      <Setter TargetName="sleeve" Property="Visibility" Value="Collapsed"/>
    </Trigger>
    <MultiDataTrigger>
      <MultiDataTrigger.Conditions>
        <Condition Binding="{Binding IsVisible, RelativeSource={RelativeSource Self}}" Value="True"/>
        <Condition Binding="{Binding Source={x:Static SystemParameters.ClientAreaAnimation}}" Value="True"/>
      </MultiDataTrigger.Conditions>
      <MultiDataTrigger.EnterActions>
        <BeginStoryboard>
          <Storyboard FillBehavior="Stop">
            <DoubleAnimation Storyboard.TargetName="identity" Storyboard.TargetProperty="Opacity"
                             From=".3" To="1" Duration="0:0:0.18"/>
            <DoubleAnimation Storyboard.TargetName="identity" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.Y)"
                             From="20" To="0" Duration="0:0:0.46" DecelerationRatio=".9"/>
            <DoubleAnimation Storyboard.TargetName="signal" Storyboard.TargetProperty="Opacity"
                             From=".22" To=".95" Duration="0:0:0.48" RepeatBehavior="3x" AutoReverse="True"/>
          </Storyboard>
        </BeginStoryboard>
      </MultiDataTrigger.EnterActions>
    </MultiDataTrigger>
  </ControlTemplate.Triggers>
  </ControlTemplate>`;
  const result = original.replace(button, () => action).replace(body, () => view);
  if (parts(result) !== parts(original)) throw Error('GameStatus control contract changed');
  return result;
};
