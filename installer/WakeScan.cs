using System;
using System.IO;
using System.Text;
static class WakeScan
{
    static int Main()
    {
        var state = Wake.Detect(null).state;
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wake-state.txt"), state, Encoding.UTF8);
        return 0;
    }
}
