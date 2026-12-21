using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// Per-view only. No global keyboard hook, polling thread, focus capture or change
// to the Playnite settings. Navigation buttons stay visible while the page moves.
internal sealed class LumaDetailInput
{
    static readonly ConditionalWeakTable<FrameworkElement,LumaDetailInput> attached =
        new ConditionalWeakTable<FrameworkElement,LumaDetailInput>();

    public static void Attach(FrameworkElement gameDetails)
    {
        Attach(gameDetails,()=>Keyboard.Modifiers);
    }

    internal static void Attach(FrameworkElement gameDetails,Func<ModifierKeys> readModifiers)
    {
        Control owner=gameDetails as Control;
        if(owner==null || owner.Template==null) return;
        var page=owner.Template.FindName("PART_ScrollHtmlDescription",owner) as ScrollViewer;
        if(page==null || owner.Template.FindName("LumaCenter",owner)==null) return;
        LumaDetailInput previous;
        if(attached.TryGetValue(owner,out previous)){
            if(previous.page==page) return;
            previous.Detach();
            attached.Remove(owner);
        }
        attached.Add(owner,new LumaDetailInput(owner,page,readModifiers));
    }

    readonly ScrollViewer page;
    readonly Control owner;
    readonly Func<ModifierKeys> modifiers;
    readonly Stopwatch elapsed=new Stopwatch();
    bool moving;
    double destination;
    double origin;

    LumaDetailInput(Control view, ScrollViewer scroll,Func<ModifierKeys> readModifiers)
    {
        owner=view;
        page=scroll;
        modifiers=readModifiers;
        owner.PreviewMouseWheel+=Wheel;
        owner.PreviewKeyDown+=Arrow;
        owner.KeyDown+=Stick;
        owner.DataContextChanged+=Reset;
        owner.IsVisibleChanged+=Reset;
        owner.Unloaded+=Unload;
        owner.PreviewMouseDown+=MouseDown;
        // Playnite 10.67 splits large text after 10,000 characters. Its extra
        // button would be unreachable from the fixed console navigation dock.
        // Override only this instance, preserving the app-wide preference.
        var html=owner.Template.FindName("PART_HtmlDescription",owner) as StackPanel;
        if(html==null) return;
        var flag=TypeDescriptor.GetProperties(html)["PartialLoadEnabled"];
        if(flag==null || flag.IsReadOnly || !true.Equals(flag.GetValue(html))) return;
        flag.SetValue(html,false);
        // The binding may already have loaded its first fragment before Loaded.
        var more=html.Children.Count>1?html.Children[1] as Button:null;
        if(more==null || more.Visibility!=Visibility.Visible) return;
        // The property itself has no change callback in 10.67. A local size
        // change makes HtmlTextView re-render with its full bound text, without
        // disturbing Playnite's binding or firing a synthetic button click.
        var size=TypeDescriptor.GetProperties(html)["HtmlFontSize"];
        if(size!=null && !size.IsReadOnly) size.SetValue(html,Convert.ToDouble(size.GetValue(html))+1.0);
    }

    void Detach()
    {
        Stop();
        owner.PreviewMouseWheel-=Wheel;
        owner.PreviewKeyDown-=Arrow;
        owner.KeyDown-=Stick;
        owner.DataContextChanged-=Reset;
        owner.IsVisibleChanged-=Reset;
        owner.Unloaded-=Unload;
        owner.PreviewMouseDown-=MouseDown;
    }

    void Unload(object sender,RoutedEventArgs e){ Stop(); }
    void MouseDown(object sender,MouseButtonEventArgs e){ Stop(); }
    void Reset(object sender,DependencyPropertyChangedEventArgs e)
    {
        Stop();
        page.ScrollToTop();
    }

    void Wheel(object sender,MouseWheelEventArgs e)
    {
        if(e.Delta==0 || modifiers()!=ModifierKeys.None) return;
        Travel(-e.Delta*1.12);
        e.Handled=true;
    }

    // Playnite converts D-pad and left stick to VK_UP / VK_DOWN. LT / RT
    // arrive as PageUp / PageDown. Do not process their raw events twice.
    void Arrow(object sender,KeyEventArgs e)
    {
        if(modifiers()!=ModifierKeys.None) return;
        switch(e.Key){
            case Key.Up:       Travel(-92); break;
            case Key.Down:     Travel(92); break;
            case Key.PageUp:   Travel(-page.ViewportHeight*.82); break;
            case Key.PageDown: Travel(page.ViewportHeight*.82); break;
            case Key.Home:     Travel(-page.ScrollableHeight); break;
            case Key.End:      Travel(page.ScrollableHeight); break;
            default: return;
        }
        e.Handled=true;
    }

    // The right stick emits a bubbling KeyDown (Key.None), no virtual key.
    // Keep the plugin SDK-only; do not ship Playnite internal assemblies.
    void Stick(object sender,KeyEventArgs e)
    {
        if(e.Key!=Key.None || e.GetType().FullName!="Playnite.Input.GameControllerInputEventArgs") return;
        var prop=e.GetType().GetProperty("Button");
        if(prop==null) return;
        switch(Convert.ToString(prop.GetValue(e,null))){
            case "RightStickDown": Travel(72); break;
            case "RightStickUp": Travel(-72); break;
            default: return;
        }
        e.Handled=true;
    }

    void Travel(double delta)
    {
        double max=page.ScrollableHeight;
        if(max<=0) return;
        origin=page.VerticalOffset;
        // Preserve rapid repeated steps, but reverse instantly on direction change.
        var from=moving && (destination-origin)*delta>0?destination:origin;
        destination=Math.Max(0,Math.Min(max,from+delta));
        if(!SystemParameters.ClientAreaAnimation || Math.Abs(destination-origin)<1){
            Stop();
            page.ScrollToVerticalOffset(destination);
            return;
        }
        elapsed.Restart();
        if(moving) return;
        moving=true;
        CompositionTarget.Rendering+=Frame;
    }

    void Frame(object sender,EventArgs e)
    {
        if(!owner.IsVisible){Stop();return;}
        double remaining=Math.Max(0,1-elapsed.Elapsed.TotalMilliseconds/180.0);
        page.ScrollToVerticalOffset(destination+(origin-destination)*remaining*remaining*remaining);
        if(remaining==0) Stop();
    }

    void Stop()
    {
        if(!moving) return;
        moving=false;
        elapsed.Stop();
        CompositionTarget.Rendering-=Frame;
    }
}
