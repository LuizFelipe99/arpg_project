using System.Runtime.InteropServices;

namespace ArpgLauncher.App;

public static class ExecutableIcon
{
    private const int ItemUpdated = 0x00002000;
    private const uint UnicodePath = 0x0005;

    public static void Refresh(string executablePath)
    {
        NotifyShell(ItemUpdated, UnicodePath, executablePath, IntPtr.Zero);
    }

    [DllImport("shell32.dll", EntryPoint = "SHChangeNotify", CharSet = CharSet.Unicode)]
    private static extern void NotifyShell(int change, uint flags, string path, IntPtr unused);
}
