using System;
using System.IO;
using Avalonia;
using Avalonia.Styling;

namespace POS.Desktop.Services;

public enum AppThemeMode
{
    System,
    Light,
    Dark
}

public static class ThemeService
{
    private static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RetailPOS",
        "theme.txt");

    public static AppThemeMode CurrentMode { get; private set; } = AppThemeMode.System;

    public static event Action<AppThemeMode>? ModeChanged;

    public static void Initialize()
    {
        var saved = AppThemeMode.System;
        try
        {
            if (File.Exists(ConfigPath))
            {
                var raw = File.ReadAllText(ConfigPath).Trim();
                if (Enum.TryParse<AppThemeMode>(raw, ignoreCase: true, out var parsed))
                {
                    saved = parsed;
                }
            }
        }
        catch
        {
            saved = AppThemeMode.System;
        }

        ApplyTheme(saved, persist: false);
    }

    public static void SetTheme(AppThemeMode mode) => ApplyTheme(mode, persist: true);

    private static void ApplyTheme(AppThemeMode mode, bool persist)
    {
        CurrentMode = mode;

        if (Application.Current != null)
        {
            Application.Current.RequestedThemeVariant = mode switch
            {
                AppThemeMode.Light => ThemeVariant.Light,
                AppThemeMode.Dark => ThemeVariant.Dark,
                _ => ThemeVariant.Default
            };
        }

        if (persist)
        {
            try
            {
                var dir = Path.GetDirectoryName(ConfigPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(ConfigPath, mode.ToString());
            }
            catch
            {
                // Ignore persistence errors so theme switching still works in memory
            }
        }

        ModeChanged?.Invoke(mode);
    }
}
