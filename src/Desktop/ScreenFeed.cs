using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using NAudio.CoreAudioApi;
using D3D = SharpDX.Direct3D11;
using DX = SharpDX.DXGI;

// Only the worker owns COM objects. UI reads the status string.
sealed class ScreenFeed : IDisposable
{
    D3D.Device device;
    DeviceContext context;
    OutputDuplication duplication;
    Texture2D pyramid, staging;
    ShaderResourceView view;
    Rectangle monitor, lastArea;
    int lod, width, height;
    byte[] pixels;
    Color[] last;
    DateTime retry;
    public string Backend = "En reposo";
    void Start(Rectangle target)
    {
        using (var factory = new Factory1())
            for (int a = 0; a < factory.GetAdapterCount1(); a++)
                using (var adapter = factory.GetAdapter1(a))
                    for (int i = 0; i < adapter.GetOutputCount(); i++)
                        using (var output = adapter.GetOutput(i))
                        {
                            var bounds = output.Description.DesktopBounds;
                            if (Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom) != target)
                                continue;
                            if (output.Description.Rotation != DisplayModeRotation.Identity)
                                continue;
                            device = new D3D.Device(adapter, DeviceCreationFlags.BgraSupport);
                            context = device.ImmediateContext;
                            using (var screen = output.QueryInterface<Output1>())
                                duplication = screen.DuplicateOutput(device);
                            monitor = target;
                            width = target.Width;
                            height = target.Height;
                            lod = 0;
                            while (width >= 192 && height >= 108)
                            {
                                width /= 2;
                                height /= 2;
                                lod++;
                            }

                            var desc = new Texture2DDescription
                            {
                                Width = target.Width,
                                Height = target.Height,
                                ArraySize = 1,
                                MipLevels = lod + 1,
                                SampleDescription = new SampleDescription(1, 0),
                                Format = Format.B8G8R8A8_UNorm,
                                Usage = ResourceUsage.Default,
                                BindFlags = BindFlags.RenderTarget | BindFlags.ShaderResource,
                                OptionFlags = ResourceOptionFlags.GenerateMipMaps
                            };
                            pyramid = new Texture2D(device, desc);
                            view = new ShaderResourceView(device, pyramid);
                            desc.Width = width;
                            desc.Height = height;
                            desc.MipLevels = 1;
                            desc.BindFlags = BindFlags.None;
                            desc.OptionFlags = ResourceOptionFlags.None;
                            desc.Usage = ResourceUsage.Staging;
                            desc.CpuAccessFlags = CpuAccessFlags.Read;
                            staging = new Texture2D(device, desc);
                            pixels = new byte[width * height * 4];
                            return;
                        }

        throw new InvalidOperationException("Salida no disponible");
    }

    Color[] Sample(Rectangle area)
    {
        var target = Screen.FromRectangle(area).Bounds;
        if (device == null || target != monitor)
        {
            Dispose();
            Start(target);
        }

        OutputDuplicateFrameInformation info;
        DX.Resource resource;
        var result = duplication.TryAcquireNextFrame(last == null ? 50 : 2, out info, out resource);
        if (result == DX.ResultCode.WaitTimeout)
        {
            if (last != null && lastArea == area)
                return last;
            return null;
        }

        result.CheckError();
        try
        {
            using (resource)
            using (var input = resource.QueryInterface<Texture2D>())
            {
                if (input.Description.Width != monitor.Width || input.Description.Height != monitor.Height)
                    throw new InvalidOperationException("Cambio de resolución");
                context.CopySubresourceRegion(input, 0, null, pyramid, 0);
                context.GenerateMips(view);
                context.CopySubresourceRegion(pyramid, lod, null, staging, 0);
            }
        }
        finally
        {
            duplication.ReleaseFrame();
        }

        var data = context.MapSubresource(staging, 0, MapMode.Read, D3D.MapFlags.None);
        try
        {
            for (int y = 0; y < height; y++)
                Marshal.Copy(IntPtr.Add(data.DataPointer, y * data.RowPitch), pixels, y * width * 4, width * 4);
        }
        finally
        {
            context.UnmapSubresource(staging, 0);
        }

        area.Intersect(monitor);
        using (var b = new Bitmap(48, 27))
        {
            for (int y = 0; y < 27; y++)
                for (int x = 0; x < 48; x++)
                {
                    int sx = (int)((area.Left - monitor.Left + (x + .5) * area.Width / 48) * width / monitor.Width);
                    int sy = (int)((area.Top - monitor.Top + (y + .5) * area.Height / 27) * height / monitor.Height);
                    int index = (sy * width + sx) * 4;
                    b.SetPixel(x, y, Color.FromArgb(pixels[index + 2], pixels[index + 1], pixels[index]));
                }

            lastArea = area;
            return last = Luz.Analyze(b);
        }
    }

    public Color[] Read(Rectangle area, bool gpu)
    {
        if (!gpu && device != null)
            Dispose();
        if (gpu && DateTime.UtcNow >= retry)
        {
            try
            {
                var colors = Sample(area);
                if (colors != null)
                {
                    Backend = "GPU · DXGI";
                    return (Color[])colors.Clone();
                }
            }
            catch (Exception)
            {
                Dispose();
                retry = DateTime.UtcNow.AddSeconds(12);
            }
        }

        Backend = gpu ? "GDI · respaldo" : "GDI";
        return Luz.ScreenColor(area);
    }

    public void Dispose()
    {
        foreach (var o in new IDisposable[]
        {
            view,
            staging,
            pyramid,
            duplication,
            context,
            device
        }

        )
            if (o != null)
                o.Dispose();
        view = null;
        staging = pyramid = null;
        duplication = null;
        context = null;
        device = null;
        last = null;
        Backend = "En reposo";
    }
}

sealed class OutputLevel : IDisposable
{
    MMDevice output;
    DateTime renew;
    double envelope;
    public bool Connected
    {
        get
        {
            return output != null;
        }
    }

    public double Read()
    {
        if (DateTime.UtcNow >= renew)
        {
            Dispose();
            renew = DateTime.UtcNow.AddSeconds(5);
            try
            {
                using (var e = new MMDeviceEnumerator())
                    output = e.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            }
            catch
            {
                output = null;
            }
        }

        double peak = 0;
        try
        {
            if (output != null)
                peak = Math.Sqrt(output.AudioMeterInformation.MasterPeakValue);
        }
        catch
        {
            Dispose();
        }

        return envelope = Math.Max(peak, envelope * .79);
    }

    public void Dispose()
    {
        if (output != null)
            output.Dispose();
        output = null;
    }
}
