using System.IO;
using System.Runtime.InteropServices;

namespace HyperDL.Platform;

/// <summary>
/// Attaches the detached WPF process to the parent console so CLI commands
/// (--list, --pause-all, …) can print their JSON output.
/// </summary>
internal static class ConsoleOutput
{
    private const int AttachParentProcess = -1;
    private static bool _attached;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeConsole();

    public static void Attach()
    {
        try
        {
            _attached = AttachConsole(AttachParentProcess);
        }
        catch
        {
            // Console output is best effort.
            _attached = false;
        }
    }

    public static void WriteLine(string message)
    {
        try
        {
            Console.WriteLine(message);
            Console.Out.Flush();
        }
        catch (IOException)
        {
            // No usable console (e.g. launched from Explorer).
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public static void Detach()
    {
        // Do not free a console we inherited but never attached to.
        if (!_attached)
        {
            return;
        }

        try
        {
            FreeConsole();
        }
        catch
        {
        }
        finally
        {
            _attached = false;
        }
    }
}
