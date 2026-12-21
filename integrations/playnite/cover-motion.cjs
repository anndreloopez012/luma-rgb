'use strict';

// Keep the travelling reflection on the printed artwork, below the ribbon
// and status badges. Its local coordinate system scales with each cover.
exports.motion = `
    <Condition Binding="{Binding Source={x:Static SystemParameters.ClientAreaAnimation}}" Value="True"/>
    <Condition Binding="{Binding Source={x:Static SystemParameters.HighContrast}}" Value="False"/>`;

exports.reflection = `
    <Viewbox x:Name="coverLight" Stretch="Fill" IsHitTestVisible="False" Visibility="Collapsed" Opacity="0">
        <Canvas Width="200" Height="260" ClipToBounds="True">
            <Path x:Name="specular" Data="M0,260 L90,0 226,0 136,260 Z">
                <Path.RenderTransform><TranslateTransform X="-226"/></Path.RenderTransform>
                <Path.Fill>
                    <LinearGradientBrush StartPoint=".23,.42" EndPoint=".77,.58">
                        <GradientStop Offset="0" Color="#00ECFFFF"/>
                        <GradientStop Offset=".29" Color="#1DA3F9FF"/>
                        <GradientStop Offset=".47" Color="#49FFF7E2"/>
                        <GradientStop Offset=".51" Color="#29FEFFFF"/>
                        <GradientStop Offset=".56" Color="#15B3FFF9"/>
                        <GradientStop Offset=".74" Color="#22C4FFF9"/>
                        <GradientStop Offset="1" Color="#00CBFFFD"/>
                    </LinearGradientBrush>
                </Path.Fill>
            </Path>
        </Canvas>
    </Viewbox>`;

// The delay suppresses flashes on fast controller repeats. Cancel on blur
// so the outgoing card never finishes its sweep behind the next selection.
exports.sweep = function sweep(inList) {
    return `
        <MultiDataTrigger>
            <MultiDataTrigger.Conditions>
                ${exports.motion}
                <Condition Binding="{Binding IsVisible,ElementName=PART_ImageCover}" Value="True"/>
                ${inList?'<Condition Binding="{Binding IsSelected,RelativeSource={RelativeSource AncestorType=ListBoxItem},FallbackValue=False}" Value="True"/>':''}
            </MultiDataTrigger.Conditions>
            <Setter TargetName="coverLight" Property="Visibility" Value="Visible"/>
            <MultiDataTrigger.EnterActions>
                <BeginStoryboard Name="lightPass">
                    <Storyboard FillBehavior="Stop" BeginTime="0:0:0.135">
                        <DoubleAnimation Storyboard.TargetName="specular" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.X)"
                                         From="-226" To="200" Duration="0:0:0.68" AccelerationRatio=".2" DecelerationRatio=".43"/>
                        <DoubleAnimationUsingKeyFrames Storyboard.TargetName="coverLight" Storyboard.TargetProperty="Opacity">
                            <LinearDoubleKeyFrame KeyTime="0:0:0" Value="0"/>
                            <LinearDoubleKeyFrame KeyTime="0:0:0.16" Value=".78"/>
                            <LinearDoubleKeyFrame KeyTime="0:0:0.41" Value=".65"/>
                            <LinearDoubleKeyFrame KeyTime="0:0:0.68" Value="0"/>
                        </DoubleAnimationUsingKeyFrames>
                    </Storyboard>
                </BeginStoryboard>
            </MultiDataTrigger.EnterActions>
            <MultiDataTrigger.ExitActions><RemoveStoryboard BeginStoryboardName="lightPass"/></MultiDataTrigger.ExitActions>
        </MultiDataTrigger>`;
};
