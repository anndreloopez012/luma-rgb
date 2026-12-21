'use strict';
// Coordinate system of the panoramic artwork. The UI never follows the particle transforms.
module.exports = function cosmos(detail) {
    let seed=3719, id=0;
    const random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
    const move=(property,from,to,seconds,delay=0,reverse=true)=>
        '<DoubleAnimation Storyboard.TargetProperty="'+property+'" From="'+from+'" To="'+to+
        '" Duration="0:0:'+seconds+'" BeginTime="0:0:'+delay+'" AutoReverse="'+reverse+'" RepeatBehavior="Forever"'+
        (reverse?' AccelerationRatio=".36" DecelerationRatio=".36"':'')+'/>';
    function motion(type,tracks){
        const name='OrbitMotion'+(++id);
        return '<'+type+'.Style><Style TargetType="'+type+'"><Style.Triggers><MultiDataTrigger>'+
          '<MultiDataTrigger.Conditions>'+
          '<Condition Binding="{Binding IsVisible,RelativeSource={RelativeSource Self}}" Value="True"/>'+
          '<Condition Binding="{Binding IsActive, RelativeSource={RelativeSource AncestorType={x:Type Window}}}" Value="True"/>'+
          '<Condition Binding="{Binding Source={x:Static SystemParameters.ClientAreaAnimation}}" Value="True"/>'+
          '<Condition Binding="{Binding Source={x:Static SystemParameters.HighContrast}}" Value="False"/>'+
          '</MultiDataTrigger.Conditions><MultiDataTrigger.EnterActions>'+
          '<BeginStoryboard Name="'+name+'"><Storyboard Timeline.DesiredFrameRate="24">'+tracks+'</Storyboard></BeginStoryboard>'+
          '</MultiDataTrigger.EnterActions><MultiDataTrigger.ExitActions><RemoveStoryboard BeginStoryboardName="'+name+'"/>'+
          '</MultiDataTrigger.ExitActions></MultiDataTrigger></Style.Triggers></Style></'+type+'.Style>';
    }
    // Three depth planes baked into just three geometries. The event horizon stays black.
    function stars(layer){
        let path='';
        for(let n=0;n<120-layer*35;n++){
            const x=Math.floor(random()*2110)-26,y=Math.floor(random()*610);
            const r=(.68+layer*.32+random()*.72).toFixed(2);
            if(Math.hypot(x-1502,y-359)<230 || (x>1670&&y>480))continue;
            path+='M'+x+','+y+'h'+r+'v'+r+'h-'+r+'Z ';
        }
        return '<Path Data="'+path+'" Fill="'+['#B8E0FF','#FFF5DC','#DEFFFF'][layer]+'" Opacity=".52">'+
          '<Path.RenderTransform><TranslateTransform/></Path.RenderTransform>'+
          motion('Path',move('Opacity',.26,.78,(3+layer*1.7).toFixed(2))+
            move('(UIElement.RenderTransform).(TranslateTransform.X)',0,-10-layer*12,21-layer*4)+
            move('(UIElement.RenderTransform).(TranslateTransform.Y)',0,4+layer*3,22-layer*4))+'</Path>';
    }
    // Local pools of light. No full-screen blur or redraw loop on the UI thread.
    function bloom(x,y,w,h,color,t,tilt){
        return '<Ellipse Canvas.Left="'+(x-w/2)+'" Canvas.Top="'+(y-h/2)+'" Width="'+w+'" Height="'+h+
          '" Opacity=".24" RenderTransformOrigin=".5,.5"><Ellipse.RenderTransform><RotateTransform Angle="'+tilt+'"/></Ellipse.RenderTransform>'+
          '<Ellipse.Fill><RadialGradientBrush><GradientStop Offset="0" Color="#C2'+color+'"/>'+
          '<GradientStop Offset=".31" Color="#59'+color+'"/><GradientStop Offset="1" Color="#00'+color+'"/></RadialGradientBrush></Ellipse.Fill>'+
          motion('Ellipse',move('Opacity',.08,.68,t))+'</Ellipse>';
    }
    function orbit(d,duration,offset,width){
        return '<Path Data="'+d+'" Stroke="#FFF6BD" StrokeThickness="'+width+'" StrokeDashCap="Round" StrokeDashArray="3,19,27,76,6,90" Opacity=".44">'+
        motion('Path',move('StrokeDashOffset',offset,offset-221,duration,0,false)+move('Opacity',.16,.78,(duration*.65).toFixed(2)))+'</Path>';
    }
    const effects=[stars(0),stars(1),stars(2),
        orbit('M1005 407 C1220 385 1282 344 1334 268 C1437 115 1581 120 1682 256 C1730 322 1812 343 2034 272',5,0,1.9),
        orbit('M946 462 C1234 403 1538 395 2028 308',3.5,50,1.4),
        orbit('M1188 382 C1318 372 1342 374 1348 413 C1370 505 1475 548 1550 519 C1654 479 1649 401 1683 378 C1730 350 1859 331 2040 298',6,144,1.2),
        bloom(1320,298,290,80,'FFB458',4.2,-38),bloom(1641,230,188,78,'FFD08A',3.3,47),
        bloom(1518,375,680,46,'FFF1AF',5.7,-6),bloom(1510,694,172,103,'FFB04F',2.9,0),
        bloom(1730,535,28,19,'FFF2AD',1.8,0),bloom(1808,620,408,126,'A8F1FF',6.8,-15)
    ].join('');
    // Each sky owns a light source and a separate set of animation clocks.
    // Collapsing a layer cancels its clocks via the IsVisible trigger in motion().
    function layer(index,content) {
        const trigger=n=>'<Trigger Property="Tag" Value="'+n+'"><Setter Property="Visibility" Value="'+
            (index?'Visible':'Collapsed')+'"/></Trigger>';
        return '<Canvas Tag="{DynamicResource LumaScene120}"><Canvas.Style><Style TargetType="Canvas">'+
            (index?'<Setter Property="Visibility" Value="Collapsed"/>':'')+
            '<Style.Triggers>'+(index?trigger(index):trigger(1)+trigger(2))+'</Style.Triggers></Style></Canvas.Style>'+
            content.replace('<Ellipse ','<Ellipse x:Name="OrbitLight120_'+index+'" ')+'</Canvas>';
    }
    function veil(n){
        return '<Path Data="M780,70 Q1100,500 1350,245 T2024,105 L2060,-80 L832,-80 Z" Opacity=".2">'+
            '<Path.Fill><LinearGradientBrush StartPoint="0,0" EndPoint="0,1">'+
            '<GradientStop Offset="0" Color="#001DD8C4"/><GradientStop Offset=".68" Color="#007CE3F5"/>'+
            '<GradientStop Offset="1" Color="'+(n?'#A08887FF':'#BB49FDD6')+'"/></LinearGradientBrush></Path.Fill>'+
            '<Path.RenderTransform><TranslateTransform/></Path.RenderTransform>'+
            motion('Path',move('Opacity',.09,.65,6+n*1.8)+
                move('(UIElement.RenderTransform).(TranslateTransform.X)',n?145:-52,n?-75:178,14+n*4)+
                move('(UIElement.RenderTransform).(TranslateTransform.Y)',n?45:-22,n?-20:65,9+n))+'</Path>';
    }
    const polar=[stars(0),stars(1),stars(2),veil(0),veil(1),
        bloom(1532,342,360,160,'4AFDCE',5.8,-9),bloom(1240,277,515,147,'8074FE',4.9,17),
        bloom(1782,174,512,152,'5BF9DA',7.2,-16),bloom(1520,604,510,90,'81FBFC',5.8,0)].join('');
    const rings=[stars(0),stars(1),stars(2),
        orbit('M1060,456 Q1460,436 1945,184',10,12,1.3),
        orbit('M1050,473 Q1460,467 1952,192',7,50,1.8),
        bloom(1450,413,750,44,'FFB46E',5.1,-17),bloom(1816,271,114,84,'FFF1CE',3.6,0),
        bloom(1250,394,175,56,'FFD2A2',4,-18),bloom(1632,545,624,118,'FE8B64',6.2,0)].join('');
    const canvas='<Viewbox Stretch="UniformToFill" ClipToBounds="True"><Canvas Width="2041" Height="770" ClipToBounds="True">'+
        '<Image Width="2041" Height="770" Source="{DynamicResource LumaCosmos}" Stretch="Fill" RenderOptions.BitmapScalingMode="HighQuality"/>'+
        layer(0,effects)+layer(1,polar)+layer(2,rings)+'</Canvas></Viewbox>';
    return detail?canvas:'<Grid ClipToBounds="True"><Grid.RowDefinitions><RowDefinition Height="58*"/><RowDefinition Height="42*"/></Grid.RowDefinitions>'+canvas+'</Grid>';
};
