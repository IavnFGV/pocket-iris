using System.IO;
using Microsoft.Win32;

namespace LayoutFixer;

/// <summary>Start together with Windows: a line in HKCU\...\Run. Its name is the old one, or there would be two lines.</summary>
internal static class StartupRegistration
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LayoutFixer";
    /// <summary>Tells that Windows has started the program and not the user.</summary>
    internal const string Argument = "--with-windows";

    internal static bool IsEnabled() => Registered() is { } line && (Same(line, Command) || Same(line, Old));

    /// <summary>Up to version 0.9 the line had no argument.</summary>
    internal static void Renew()
    {
        if (Registered() is { } line && Same(line, Old)) SetEnabled(true);
    }

    private static bool Same(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    internal static bool SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
            if (enabled) key.SetValue(ValueName, Command, RegistryValueKind.String);
            else key.DeleteValue(ValueName, false);
            return IsEnabled() == enabled;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return false; }
    }

    /// <summary>The folder of another copy that starts with Windows, for example of version 0.6.</summary>
    internal static string? OtherCopy()
    {
        var path = Program(Registered());
        return path != null && !IsEnabled() && Path.GetFileName(path).Equals("LayoutFixer.exe", StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(path) : null;
    }

    /// <summary>The program of a line with or without quotes and our argument.</summary>
    internal static string? Program(string? line)
    {
        line = line?.Trim();
        if (line?.EndsWith(" " + Argument, StringComparison.OrdinalIgnoreCase) == true) line = line[..^(Argument.Length + 1)];
        return line?.Trim().Trim('"');
    }

    private static string? Registered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) as string;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException) { return null; }
    }

    private static string Old => $"\"{Environment.ProcessPath}\"";
    private static string Command => $"{Old} {Argument}";
}
