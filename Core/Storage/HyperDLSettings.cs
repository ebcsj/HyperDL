using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HyperDL.Core;

public enum AppLanguage
{
    System,
    English,
    TraditionalChinese
}

public enum ThemeMode
{
    System,
    Light,
    Dark
}

public sealed record HyperDLSettings
{
    public string DownloadDirectory { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads");
    public int ConnectionCount { get; init; }
    public int MaximumConcurrentDownloads { get; init; } = 2;
    public int GlobalConnectionLimit { get; init; } = DownloadEngine.MaximumSegmentCount;
    public BufferMode BufferMode { get; init; } = BufferMode.Auto;
    public bool DynamicSegmentation { get; init; } = true;
    public bool AutoResume { get; init; } = true;
    public AppLanguage Language { get; init; } = AppLanguage.System;
    public int SpeedLimitKBps { get; init; }
    public int MaxConnectionsPerHost { get; init; }
    public bool ConfirmExternalDownloads { get; init; } = true;
    public bool ClipboardMonitoring { get; init; }
    public bool MinimizeToTray { get; init; } = true;
    public bool ShowNotifications { get; init; } = true;
    public bool ShutdownWhenComplete { get; init; }
    public bool CheckForUpdates { get; init; } = true;
    public bool AutoUpdateDownload { get; init; } = true;
    public string SkippedUpdateTag { get; init; } = string.Empty;
    public bool Http2Enabled { get; init; }
    public bool NativeMessagingEnabled { get; init; }
    public string ExtensionId { get; init; } = string.Empty;
    public bool DarkMode { get; init; }

    /// <summary>
    /// Three-state theme selection. DarkMode above is kept as a legacy field so
    /// older settings.json files keep a sane value after downgrade.
    /// </summary>
    public ThemeMode ThemeMode { get; init; } = ThemeMode.System;
    public bool LegalUseAcknowledged { get; init; }
    public double WindowWidth { get; init; } = 1080;
    public double WindowHeight { get; init; } = 760;
    public double? WindowLeft { get; init; }
    public double? WindowTop { get; init; }
    public Dictionary<string, double> ColumnWidths { get; init; } = new();

    /// <summary>
    /// Legacy setting retained so older settings.json files migrate cleanly.
    /// </summary>
    public bool LowRamMode { get; init; }

    public DownloadEngineOptions ToEngineOptions() => new()
    {
        BufferMode = BufferMode,
        DynamicSegmentation = DynamicSegmentation,
        MaximumConnectionsPerHost = MaxConnectionsPerHost,
        SpeedLimitKBps = SpeedLimitKBps,
        UseHttp2 = Http2Enabled
    };
}

public static class UserSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HyperDL",
        "settings.json");

    public static HyperDLSettings Load() => LoadFrom(SettingsPath);

    public static HyperDLSettings LoadFrom(string path)
    {
        if (!File.Exists(path))
        {
            return new HyperDLSettings();
        }

        var json = File.ReadAllText(path);
        using var document = JsonDocument.Parse(json);
        var hasBufferMode = document.RootElement.TryGetProperty(nameof(HyperDLSettings.BufferMode), out _);
        var hasThemeMode = document.RootElement.TryGetProperty(nameof(HyperDLSettings.ThemeMode), out _);
        var settings = JsonSerializer.Deserialize<HyperDLSettings>(json, JsonOptions);
        if (settings is null)
        {
            throw new InvalidDataException("HyperDL settings file is empty or invalid.");
        }

        if (!hasBufferMode && settings.LowRamMode)
        {
            settings = settings with { BufferMode = BufferMode.LowRam };
        }

        if (!hasThemeMode && settings.DarkMode)
        {
            // Settings written before ThemeMode existed: keep the explicit dark choice.
            settings = settings with { ThemeMode = ThemeMode.Dark };
        }

        Validate(settings);
        return settings;
    }

    public static void Validate(HyperDLSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.ExtensionId is null ||
            settings.ExtensionId.Length > 128 ||
            (settings.NativeMessagingEnabled && !IsValidExtensionId(settings.ExtensionId)) ||
            settings.SkippedUpdateTag is null ||
            settings.SkippedUpdateTag.Length > 128 ||
            string.IsNullOrWhiteSpace(settings.DownloadDirectory) ||
            settings.ConnectionCount is not (0 or 1 or 2 or 4 or 8 or 16 or 32 or 64) ||
            settings.MaximumConcurrentDownloads is < 1 or > 64 ||
            settings.GlobalConnectionLimit is < 1 or > DownloadEngine.MaximumSegmentCount ||
            settings.MaxConnectionsPerHost is < 0 or > DownloadEngine.MaximumSegmentCount ||
            settings.SpeedLimitKBps is < 0 or > 1_000_000 ||
            !Enum.IsDefined(settings.BufferMode) ||
            !Enum.IsDefined(settings.ThemeMode) ||
            !Enum.IsDefined(settings.Language) ||
            settings.ColumnWidths is null ||
            settings.ColumnWidths.Any(pair =>
                string.IsNullOrWhiteSpace(pair.Key) ||
                !double.IsFinite(pair.Value) ||
                pair.Value < 0 || pair.Value > 10_000) ||
            !double.IsFinite(settings.WindowWidth) ||
            !double.IsFinite(settings.WindowHeight) ||
            settings.WindowWidth < 640 || settings.WindowWidth > 7680 ||
            settings.WindowHeight < 480 || settings.WindowHeight > 4320 ||
            settings.WindowLeft is { } left &&
                (!double.IsFinite(left) || left is < -100_000 or > 100_000) ||
            settings.WindowTop is { } top &&
                (!double.IsFinite(top) || top is < -100_000 or > 100_000))
        {
            throw new InvalidDataException("HyperDL settings file contains invalid values.");
        }
    }

    private static bool IsValidExtensionId(string extensionId)
    {
        var value = extensionId.Trim().ToLowerInvariant();
        return value.Length == 32 &&
               value.All(character => character is >= 'a' and <= 'p');
    }

    public static Task SaveAsync(
        HyperDLSettings settings,
        CancellationToken cancellationToken = default) =>
        SaveToAsync(settings, SettingsPath, cancellationToken);

    public static async Task SaveToAsync(
        HyperDLSettings settings,
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Validate(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporaryPath = path + ".tmp";
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        await File.WriteAllTextAsync(temporaryPath, json, cancellationToken).ConfigureAwait(false);
        File.Move(temporaryPath, path, overwrite: true);
    }
}
