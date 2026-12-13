// All actions retain the ButtonEx commands and input hints assigned by Playnite.
module.exports = function cinema(scene) {
 const aurora='<LinearGradientBrush StartPoint="0,0" EndPoint="1,.56"><GradientStop Color="#69FFDB" Offset="0"/><GradientStop Color="#57F4DD" Offset=".53"/><GradientStop Color="#7AE7FF" Offset="1"/></LinearGradientBrush>';
 const symbol=(glyph,size,tint)=>'<TextBlock Text="&#x'+glyph+';" FontFamily="Segoe MDL2 Assets" FontSize="'+size+'" Foreground="#'+tint+'" VerticalAlignment="Center"/>';
 function button(name,label,icon,primary,width) {
    const search=name==='Search';
    const hint='<ContentControl Focusable="False" Height="'+(search?29:35)+'" ContentTemplate="{TemplateBinding InputHint}" VerticalAlignment="Center"/>';
    return '<ButtonEx x:Name="PART_Button'+name+'" Content="'+label+'" Focusable="False" Cursor="Hand" Width="'+width+'" Height="'+(search?60:82)+'" Margin="'+(name==='Details'?'19,0,0,0':'0')+'">'+
    '<ButtonEx.Style><Style TargetType="ButtonEx"><Setter Property="Background"><Setter.Value>'+
    (primary?aurora:'<SolidColorBrush Color="#C31C2B3A"/>')+
    '</Setter.Value></Setter><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ButtonEx">'+
    '<Grid RenderTransformOrigin=".5,.5"><Grid.RenderTransform><ScaleTransform x:Name="pop"/></Grid.RenderTransform>'+
    (primary?'<Border Margin="7,7,7,4" CornerRadius="22" Background="#8848FDDC"><Border.Effect><DropShadowEffect ShadowDepth="0" BlurRadius="40" Color="#54F8DF" Opacity=".50"/></Border.Effect></Border>':'')+
    '<Border BorderBrush="#38E7FEFF" BorderThickness="1.4" Background="{TemplateBinding Background}" CornerRadius="'+(search?30:16)+'">'+
    '<Viewbox StretchDirection="DownOnly" Margin="12,5"><StackPanel Orientation="Horizontal" VerticalAlignment="Center">'+
    (primary?'<Border Background="#FF082130" CornerRadius="21" Padding="3">'+hint+'</Border>':search?symbol(icon,23,'E1F3FF'):hint)+
    '<ContentPresenter TextElement.FontSize="'+(search?23:31)+'" TextElement.FontWeight="SemiBold" TextElement.Foreground="'+(primary?'#041922':'#F2FBFF')+'" Margin="'+(search?'14,0,22,0':'17,0,0,0')+'" VerticalAlignment="Center"/>'+
    (search?hint:'')+'</StackPanel></Viewbox></Border></Grid>'+
    '</ControlTemplate></Setter.Value></Setter><Style.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter Property="Background" Value="'+(primary?'#B5FFF2':'#344F68')+'"/></Trigger><Trigger Property="IsPressed" Value="True"><Setter Property="Opacity" Value=".72"/></Trigger></Style.Triggers></Style></ButtonEx.Style></ButtonEx>';
 }
 const caption=(binding)=>'<TextBlock Text="'+binding+'" FontWeight="SemiBold" Foreground="#F1F8FE" FontSize="24" Margin="12,0,31,0" VerticalAlignment="Center" MaxWidth="383" TextTrimming="CharacterEllipsis"/>';
 const metadata='<StackPanel Orientation="Horizontal"><StackPanel.Style><Style TargetType="StackPanel"><Style.Triggers><DataTrigger Binding="{Binding SelectedGame.Playtime}" Value="0"><Setter Property="Visibility" Value="Collapsed"/></DataTrigger></Style.Triggers></Style></StackPanel.Style>'+
    symbol('E916',23,'8EFBE3')+caption('{Binding SelectedGame.Playtime,Converter={StaticResource PlayTimeToStringConverter}}')+'</StackPanel>'+
    symbol('E7F4',24,'BBDAF2')+caption('{Binding SelectedGame.Game.Platforms[0].Name, FallbackValue=PC, TargetNullValue=PC}')+
    '<StackPanel Orientation="Horizontal"><StackPanel.Style><Style TargetType="StackPanel"><Style.Triggers><DataTrigger Binding="{Binding SelectedGame.LastActivity}" Value="{x:Null}"><Setter Property="Visibility" Value="Collapsed"/></DataTrigger></Style.Triggers></Style></StackPanel.Style>'+
    symbol('E787',23,'BBDAF2')+caption('{Binding SelectedGame.LastActivity, Converter={StaticResource DateTimeToLastPlayedConverter}}')+'</StackPanel>';
 return scene.replace('@play',button('Play','Jugar','',true,262))
  .replace('@install',button('Install','Instalar','',true,262))
  .replace('@details',button('Details','Ver ficha','',false,254))
  .replace('@search',button('Search','Buscar','E721',false,223))
  .replace('@metrics',metadata);
};
