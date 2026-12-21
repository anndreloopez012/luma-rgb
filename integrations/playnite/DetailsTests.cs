// Compile only in the test target. No Playnite runtime, window or physical input.
using System;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

// WPF expects a presentation source for KeyEventArgs even offscreen.
internal sealed class DetailSource : PresentationSource
{
    public override Visual RootVisual { get; set; }
    public override bool IsDisposed { get { return false; } }
    protected override CompositionTarget GetCompositionTargetCore(){ return null; }
}

// Stand-in for the bubbling Key.None event sent by Playnite for the right stick.
namespace Playnite.Input
{
    internal sealed class GameControllerInputEventArgs : KeyEventArgs
    {
        public string Button { get; private set; }
        public GameControllerInputEventArgs(string button)
            :base(Keyboard.PrimaryDevice,new DetailSource(),0,Key.None)
        {
            Button=button;
            RoutedEvent=Keyboard.KeyDownEvent;
        }
    }
}

internal static class LumaDetailsTests
{
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Check(bool pass,string message){ if(!pass) throw new Exception(message); }

    static bool Send(Button target,string key)
    {
        InputEventArgs args;
        if(key=="Wheel"){
            args=new MouseWheelEventArgs(Mouse.PrimaryDevice,0,-120);
            args.RoutedEvent=Mouse.PreviewMouseWheelEvent;
        }else if(key.StartsWith("RightStick",StringComparison.Ordinal) || key=="Y"){
            args=new Playnite.Input.GameControllerInputEventArgs(key);
        }else{
            args=new KeyEventArgs(Keyboard.PrimaryDevice,new DetailSource(),0,(Key)Enum.Parse(typeof(Key),key));
            args.RoutedEvent=Keyboard.PreviewKeyDownEvent;
        }
        target.RaiseEvent(args);
        return args.Handled;
    }

    [STAThread]
    public static void Main()
    {
        var owner=new Control();
        owner.Template=(ControlTemplate)XamlReader.Parse(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' "+
            "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Control'>"+
            "<DockPanel><Button DockPanel.Dock='Bottom' x:Name='LumaCenter' Height='80' Content='Centro'/>"+
            "<ScrollViewer x:Name='PART_ScrollHtmlDescription' Focusable='False' CanContentScroll='False'>"+
            "<Border Height='3600' Background='Transparent'/></ScrollViewer></DockPanel></ControlTemplate>");
        var bounds=new Rect(0,0,1280,720);
        owner.Measure(bounds.Size);
        owner.Arrange(bounds);
        owner.UpdateLayout();
        var page=(ScrollViewer)owner.Template.FindName("PART_ScrollHtmlDescription",owner);
        var button=(Button)owner.Template.FindName("LumaCenter",owner);
        Check(page.ScrollableHeight>2500,"Missing scroll extent");
        // Synthetic WPF events don't change the foreground user's keyboard.
        // Model the modifiers explicitly, regardless of what is held on the PC.
        ModifierKeys modifiers=ModifierKeys.None;
        Func<ModifierKeys> readModifiers=()=>modifiers;
        LumaDetailInput.Attach(owner,readModifiers);
        LumaDetailInput.Attach(owner,readModifiers);

        // Offscreen controls have no render loop. Check each requested target,
        // then apply that offset synchronously and verify the actual viewport.
        var type=typeof(LumaDetailInput);
        var map=type.GetField("attached",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        object[] query={owner,null};
        Check((bool)map.GetType().GetMethod("TryGetValue").Invoke(map,query),"Input not attached");
        var input=query[1];
        var destination=type.GetField("destination",Private);
        var stop=type.GetMethod("Stop",Private);
        double fixedY=button.TranslatePoint(new Point(),owner).Y;
        foreach(string key in new[]{"Up","Down","PageUp","PageDown","Home","End","Wheel","RightStickUp","RightStickDown"}){
            page.ScrollToVerticalOffset(1000);
            owner.UpdateLayout();
            Check(Send(button,key),"Unconsumed "+key);
            double offset=(double)destination.GetValue(input);
            stop.Invoke(input,null);
            bool up=key=="Up" || key=="Home" || key=="PageUp" || key=="RightStickUp";
            Check(up?offset<1000:offset>1000,"Wrong direction "+key);
            if(key=="Home") Check(offset==0,"Home bound");
            if(key=="End") Check(offset==page.ScrollableHeight,"End bound");
            if(key.StartsWith("Page",StringComparison.Ordinal))
                Check(Math.Abs(1000-offset)>page.ViewportHeight*.7,"Page distance "+key);
            page.ScrollToVerticalOffset(offset);
            owner.UpdateLayout();
            Check(Math.Abs(offset-page.VerticalOffset)<1,"Viewport mismatch "+key);
            Check(button.TranslatePoint(new Point(),owner).Y==fixedY,"Action bar moved");
        }
        foreach(string key in new[]{"Left","Right","Y"})
            Check(!Send(button,key),"Intercepted unrelated "+key);
        double previous=(double)destination.GetValue(input);
        double viewport=page.VerticalOffset;
        foreach(var held in new[]{ModifierKeys.Shift,ModifierKeys.Control,ModifierKeys.Alt,
                ModifierKeys.Windows,ModifierKeys.Control|ModifierKeys.Shift}){
            modifiers=held;
            foreach(string key in new[]{"Up","Down","PageUp","PageDown","Home","End","Wheel"}){
                Check(!Send(button,key),"Intercepted "+held+"+"+key);
                owner.UpdateLayout();
                Check((double)destination.GetValue(input)==previous&&page.VerticalOffset==viewport,
                    "Moved description with "+held+"+"+key);
            }
        }
        modifiers=ModifierKeys.None;
        owner.DataContext=new object();
        owner.UpdateLayout();
        Check(page.VerticalOffset==0,"Previous game offset carried over");
        Console.WriteLine("PASS details: scroll, page, stick, wheel, focus keys, modifiers, fixed dock and reset");
    }
}
