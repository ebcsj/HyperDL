using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace HyperDL.Platform;

/// <summary>
/// Registers the <c>hyperdl://</c> URL scheme under the current user so the
/// Chrome extension can hand downloads to the desktop app. The installer uses
/// the same layout.
/// </summary>
public static class ProtocolRegistration
{
    public const string Scheme = "hyperdl";
    private const string SchemeKeyPath = @"Software\Classes\hyperdl";

    public static void Register()
    {
        var executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
        {
            throw new InvalidOperationException("Could not locate HyperDL.exe.");
        }

        using var scheme = Registry.CurrentUser.CreateSubKey(SchemeKeyPath)
            ?? throw new InvalidOperationException("Could not create the protocol registry key.");
        scheme.SetValue(null, "URL:HyperDL Download Protocol");
        scheme.SetValue("URL Protocol", string.Empty);

        using var icon = scheme.CreateSubKey("DefaultIcon")
            ?? throw new InvalidOperationException("Could not create the protocol icon key.");
        icon.SetValue(null, $"\"{executable}\",0");

        using var command = scheme.CreateSubKey(@"shell\open\command")
            ?? throw new InvalidOperationException("Could not create the protocol command key.");
        command.SetValue(null, $"\"{executable}\" \"%1\"");
    }

    public static bool IsRegistered()
    {
        using var command = Registry.CurrentUser.OpenSubKey($@"{SchemeKeyPath}\shell\open\command");
        var value = command?.GetValue(null) as string;
        var executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(executable))
        {
            return false;
        }

        // Compare the actual command path, not an arbitrary substring.
        var trimmed = value.TrimStart();
        string commandPath;
        if (trimmed.StartsWith('"'))
        {
            var end = trimmed.IndexOf('"', 1);
            commandPath = end > 0 ? trimmed[1..end] : trimmed.Trim('"');
        }
        else
        {
            var end = trimmed.IndexOf(' ');
            commandPath = end > 0 ? trimmed[..end] : trimmed;
        }

        return string.Equals(
                   Path.GetFullPath(commandPath),
                   Path.GetFullPath(executable),
                   StringComparison.OrdinalIgnoreCase) &&
               value.Contains("%1", StringComparison.Ordinal);
    }

    private static readonly string[] NativeHostKeyPaths =
    [
        @"Software\Google\Chrome\NativeMessagingHosts\com.ebcsj.hyperdl",
        @"Software\Microsoft\Edge\NativeMessagingHosts\com.ebcsj.hyperdl"
    ];

    /// <summary>
    /// Chrome/Edge extension IDs are 32 characters from the a-p alphabet.
    /// </summary>
    public static bool IsValidExtensionId(string? extensionId)
    {
        if (string.IsNullOrWhiteSpace(extensionId))
        {
            return false;
        }

        var value = extensionId.Trim().ToLowerInvariant();
        return value.Length == 32 &&
               value.All(character => character is >= 'a' and <= 'p');
    }

    /// <summary>
    /// Registers the native-messaging host for the supplied extension ID and
    /// returns the manifest path. The manifest points Chrome/Edge at
    /// HyperDL.exe in stdio mode; repeated calls refresh the manifest.
    /// </summary>
    public static string RegisterNativeHost(string extensionId)
    {
        if (!IsValidExtensionId(extensionId))
        {
            throw new ArgumentException(
                "The Chrome extension ID must be 32 characters from a-p.",
                nameof(extensionId));
        }

        var normalizedId = extensionId.Trim().ToLowerInvariant();
        var executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable) || !File.Exists(executable))
        {
            throw new InvalidOperationException("Could not locate HyperDL.exe.");
        }

        var manifestPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HyperDL",
            "com.ebcsj.hyperdl.json");
        var manifest = JsonSerializer.Serialize(
            new
            {
                name = NativeHost.HostName,
                description = "HyperDL native messaging host",
                path = executable,
                type = "stdio",
                allowed_origins = new[] { $"chrome-extension://{normalizedId}/" }
            },
            new JsonSerializerOptions { WriteIndented = true });
        Directory.CreateDirectory(Path.GetDirectoryName(manifestPath)!);
        File.WriteAllText(manifestPath, manifest, new UTF8Encoding(false));

        foreach (var keyPath in NativeHostKeyPaths)
        {
            using var key = Registry.CurrentUser.CreateSubKey(keyPath)
                ?? throw new InvalidOperationException(
                    "Could not create the native host registry key.");
            key.SetValue(null, manifestPath);
        }

        return manifestPath;
    }

    public static void UnregisterNativeHost()
    {
        foreach (var keyPath in NativeHostKeyPaths)
        {
            Registry.CurrentUser.DeleteSubKeyTree(keyPath, false);
        }

        try
        {
            var manifestPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HyperDL",
                "com.ebcsj.hyperdl.json");
            if (File.Exists(manifestPath))
            {
                File.Delete(manifestPath);
            }
        }
        catch
        {
            // The registry entries are the effective registration.
        }
    }
}
