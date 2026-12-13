using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

// DBT_DEVNODES_CHANGED is broadcast even for virtual devices. Only interface
// arrivals/removals, resume or a missing subscription also invalidate RGB.
internal sealed class DeviceChanges66
{
    internal const int Inventory=1, Lighting=2;
    int pending;
    long deadline, limit;
    internal static int Classify(int message,int code,bool registered)
    {
        if(message==0x007e)return Inventory; // WM_DISPLAYCHANGE
        if(message==0x0218&&(code==18||code==7))return Inventory|Lighting; // resume
        if(message!=0x0219)return 0; // WM_DEVICECHANGE
        if(code==0x8000||code==0x8004||code==0x0018)return Inventory|Lighting;
        if(code==7)return registered?Inventory:Inventory|Lighting;
        return 0;
    }
    internal void Signal(long now,int flags)
    {
        if(flags==0)return;
        if(pending==0)limit=now+1200;
        pending|=flags;
        deadline=Math.Min(now+260,limit);
    }
    internal int Remaining(long now){return pending==0?0:(int)Math.Max(1,deadline-now);}
    internal int Drain(long now)
    {
        if(now<deadline)return 0;
        int flags=pending;pending=0;return flags;
    }
}

// One producer at a time. Invalidation during a scan makes that result stale,
// even if the same number of devices came back. Readers keep the last good
// snapshot while the replacement is collected. WMI never runs under the lock.
internal sealed class InventoryWork66<T>
{
    readonly object gate=new object();
    readonly Func<T[]> collect;
    readonly Stopwatch clock=Stopwatch.StartNew();
    T[] snapshot;
    Task running;
    bool again, stopped;
    long expires;
    int version;
    internal InventoryWork66(Func<T[]> read){collect=read;}
    internal int Version{get{lock(gate)return version;}}
    internal T[] Cached{get{lock(gate)return snapshot;}}
    void Schedule()
    {
        if(stopped||running!=null)return;
        running=Task.Run((Action)Scan);
    }
    internal void Refresh()
    {
        lock(gate){
            if(stopped)return;
            if(running!=null){again=true;return;}
            Schedule();
        }
    }
    internal T[] Read()
    {
        Task first;
        lock(gate){
            if(snapshot==null||clock.ElapsedMilliseconds>=expires)Schedule();
            if(snapshot!=null)return snapshot;
            first=running;
        }
        // Inventory511 is called on the Hub worker or a background task.
        if(first!=null)first.Wait(1800);
        lock(gate)return snapshot??new T[0];
    }
    internal void Stop(){lock(gate)stopped=true;}
    void Scan()
    {
        for(;;){
            T[] next=null;
            try{next=collect();}catch(Exception){/* Preserve the preceding set on a provider error. */}
            lock(gate){
                if(!stopped&&again){again=false;continue;}
                if(!stopped){
                    if(next!=null)snapshot=next;
                    if(snapshot==null)snapshot=new T[0];
                    expires=clock.ElapsedMilliseconds+(next==null?3000:15000);
                    version++;
                }
                running=null;
                return;
            }
        }
    }
}

partial class Luz
{
    [StructLayout(LayoutKind.Sequential)]
    struct DeviceInterface66
    {
        internal int Size,Type,Reserved;
        internal Guid ClassGuid;
        internal ushort Name;
    }
    [DllImport("user32.dll",EntryPoint="RegisterDeviceNotificationW")]
    static extern IntPtr RegisterDevice66(IntPtr window,ref DeviceInterface66 filter,int flags);
    [DllImport("user32.dll",EntryPoint="UnregisterDeviceNotification")]
    static extern bool UnregisterDevice66(IntPtr subscription);
    readonly InventoryWork66<Item511> inventory66=new InventoryWork66<Item511>(ScanInventory66);
    readonly DeviceChanges66 changes66=new DeviceChanges66();
    readonly Stopwatch uptime66=Stopwatch.StartNew();
    IntPtr usb66,hid66;
    Timer changesTimer66;
    bool resumed66;
    internal int InventoryVersion66{get{return inventory66.Version;}}
    void RefreshInventory66(){inventory66.Refresh();}
    void Subscribe66(object sender,EventArgs args)
    {
        if(changesTimer66==null||!IsHandleCreated)return;
        var filter=new DeviceInterface66{Size=Marshal.SizeOf(typeof(DeviceInterface66)),Type=5};
        // Subscribe only to USB and HID interfaces. No device is opened.
        filter.ClassGuid=new Guid("A5DCBF10-6530-11D2-901F-00C04FB951ED");
        if(usb66==IntPtr.Zero)usb66=RegisterDevice66(Handle,ref filter,0);
        filter.ClassGuid=new Guid("4D1E55B2-F16F-11CF-88CB-001111000030");
        if(hid66==IntPtr.Zero)hid66=RegisterDevice66(Handle,ref filter,0);
    }
    void Unsubscribe66(object sender,EventArgs args)
    {
        if(usb66!=IntPtr.Zero)UnregisterDevice66(usb66);
        if(hid66!=IntPtr.Zero)UnregisterDevice66(hid66);
        usb66=hid66=IntPtr.Zero;
    }
    void StartInventory66()
    {
        if(changesTimer66!=null)return;
        changesTimer66=new Timer();
        changesTimer66.Tick+=DrainInventory66;
        HandleCreated+=Subscribe66;
        HandleDestroyed+=Unsubscribe66;
        Subscribe66(this,EventArgs.Empty);
        RefreshInventory66();
    }
    void StopInventory66()
    {
        if(changesTimer66==null)return;
        HandleCreated-=Subscribe66;
        HandleDestroyed-=Unsubscribe66;
        Unsubscribe66(this,EventArgs.Empty);
        changesTimer66.Stop();
        changesTimer66.Dispose();
        changesTimer66=null;
        inventory66.Stop();
    }
    void InventoryMessage66(ref Message m)
    {
        if(changesTimer66==null||m.Msg!=0x0219&&m.Msg!=0x007e&&m.Msg!=0x0218)return;
        int flags=DeviceChanges66.Classify(m.Msg,unchecked((int)m.WParam.ToInt64()),usb66!=IntPtr.Zero&&hid66!=IntPtr.Zero);
        if(flags==0)return;
        if(m.Msg==0x0218)resumed66=true;
        long now=uptime66.ElapsedMilliseconds;
        changes66.Signal(now,flags);
        // Keep the first timer. A burst of driver messages cannot starve it.
        if(changesTimer66.Enabled)return;
        changesTimer66.Interval=changes66.Remaining(now);
        changesTimer66.Start();
    }
    void DrainInventory66(object sender,EventArgs args)
    {
        if(changesTimer66==null)return;
        changesTimer66.Stop();
        long now=uptime66.ElapsedMilliseconds;
        int flags=changes66.Drain(now);
        int next=changes66.Remaining(now);
        if(next>0){changesTimer66.Interval=next;changesTimer66.Start();}
        if((flags&DeviceChanges66.Lighting)!=0){
            if(resumed66)RefreshRgb66();
            else ProbeRgb66();
            resumed66=false;
        }
        if((flags&DeviceChanges66.Inventory)!=0)RefreshInventory66();
    }
}
