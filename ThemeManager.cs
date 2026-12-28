using Microsoft.Win32;
using System.Windows;
using HyperDL.Core;

namespace HyperDL;

/// <summary>
/// Resolves the effective theme and swaps the theme resource dictionary at
/// runtime. The <see cref="ThemeMode.System"/> mode follows the Windows
/// "app mode" personalization setting and keeps listening for changes while
/// the app runs. Shared control styles live in Themes/Controls.xaml, which is
/// merged once in App.xaml and is never touched here.
/// </summary>
public static class ThemeManager
{
    private const string PersonalizeKey =
        @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AppsUseLightTheme = "AppsUseLightTheme";
    private static bool _hooked;

    /// <summary>Raised when Windows may have changed its app-mode theme.</summary>
    public static event Action? SystemThemeChanged;

    public static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            if (key?.GetValue(AppsUseLightTheme) is int value)
            {
                return value == 0;
            }
        }
        catch
        {
            // An unreadable registry must never break startup; assume dark.
        }

        return true;
    }

    public static bool IsDark(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => false,
        ThemeMode.Dark => true,
        _ => IsSystemDark()
    };

    public static void Apply(ThemeMode mode) => ApplyDark(IsDark(mode));

    public static void ApplyDark(bool dark)
    {
        if (Application.Current is null)
        {
            return;
        }

        try
        {
            var source = new Uri(
                $"Themes/{(dark ? "Dark" : "Light")}.xaml",
                UriKind.Relative);
            var dictionary = new ResourceDictionary { Source = source };
            var merged = Application.Current.Resources.MergedDictionaries;

            // Remove only previous theme dictionaries; Controls.xaml and any
            // other merged dictionaries must survive the swap.
            for (var i = merged.Count - 1; i >= 0; i--)
            {
                var uri = merged[i].Source?.OriginalString;
                if (uri is not null &&
                    (uri.EndsWith("Light.xaml", StringComparison.OrdinalIgnoreCase) ||
                     uri.EndsWith("Dark.xaml", StringComparison.OrdinalIgnoreCase)))
                {
                    merged.RemoveAt(i);
                }
            }

            merged.Insert(0, dictionary);
        }
        catch (Exception exception)
        {
            DiagnosticsLog.Error("Theme could not be loaded", exception);
        }
    }

    /// <summary>
    /// Hooks the process-wide user preference listener exactly once. SystemEvents
    /// is available because the project already references Windows Forms.
    /// </summary>
    public static void ListenForSystemTheme()
    {
        if (_hooked)
        {
            return;
        }

        _hooked = true;
        SystemEvents.UserPreferenceChanged += (_, args) =>
        {
            if (args.Category == UserPreferenceCategory.General)
            {
                try
                {
                    SystemThemeChanged?.Invoke();
                }
                catch
                {
                    // A failing handler must never crash the broadcaster.
                }
            }
        };
    }
}
