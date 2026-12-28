using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;

internal sealed partial class ClassicHost {
    // Read only the system battery. No controller queries or power-plan
    // changes are needed to show the classic handheld status strip.
    [StructLayout(LayoutKind.Sequential)]
    struct PowerState183 {
        public byte line,flags,percent,saver;
        public uint remaining,total;
    }
    [DllImport("kernel32.dll",EntryPoint="GetSystemPowerStatus",ExactSpelling=true)]
    static extern bool ReadPower183(out PowerState183 status);
    void UpdateBattery183(){
        if(test)return;
        // Read the raw percentage. WinForms clamps the unknown value
        // (255) to 100 percent, making a missing reading look like full power.
        PowerState183 status;
        if(!ReadPower183(out status)){Part<StackPanel>("Battery183").Visibility=Visibility.Collapsed;return;}
        ShowBattery183((Forms.BatteryChargeStatus)status.flags,status.percent,(Forms.PowerLineStatus)status.line);
    }
    void ShowBattery183(Forms.BatteryChargeStatus flags,byte level,Forms.PowerLineStatus line){
        var group=Part<StackPanel>("Battery183");
        if(flags==Forms.BatteryChargeStatus.Unknown||(flags&Forms.BatteryChargeStatus.NoSystemBattery)!=0||level>100){
            group.Visibility=Visibility.Collapsed;
            return;
        }
        bool charging=(flags&Forms.BatteryChargeStatus.Charging)!=0&&line!=Forms.PowerLineStatus.Offline;
        var bar=Part<Border>("BatteryFill183");
        bar.Width=26*level/100d;
        if(SystemParameters.HighContrast)bar.SetResourceReference(Border.BackgroundProperty,SystemColors.HighlightBrushKey);
        else if(charging||level>25)bar.SetResourceReference(Border.BackgroundProperty,"LumaSecondary62");
        else bar.Background=level<=10?Brushes.LightCoral:Brushes.Gold;
        Part<FrameworkElement>("BatteryCharge183").Visibility=charging?Visibility.Visible:Visibility.Collapsed;
        string value=level+" %";
        string label="Batería del equipo · "+value+
            (charging?" · Cargando":line==Forms.PowerLineStatus.Online?" · Con corriente":"");
        Part<TextBlock>("BatteryText183").Text=value;
        AutomationProperties.SetName(group,label);
        group.ToolTip=label;
        group.Visibility=Visibility.Visible;
    }
}
