using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using profile_mode_windows.Models;
namespace profile_mode_windows.Services;
public interface IGlobalHotkeyService { void Attach(Window window, IEnumerable<ProfileDefinition> profiles, Action<ProfileDefinition> activated); void Refresh(IEnumerable<ProfileDefinition> profiles); }
public sealed class GlobalHotkeyService : IGlobalHotkeyService
{
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    private readonly Dictionary<int, ProfileDefinition> _profiles = [];
    private IntPtr _handle; private Action<ProfileDefinition>? _activated;
    public void Attach(Window window, IEnumerable<ProfileDefinition> profiles, Action<ProfileDefinition> activated)
    {
        _handle = new WindowInteropHelper(window).Handle; _activated = activated;
        HwndSource.FromHwnd(_handle)?.AddHook(WndProc); Refresh(profiles);
    }
    public void Refresh(IEnumerable<ProfileDefinition> profiles)
    {
        foreach (var registeredId in _profiles.Keys) UnregisterHotKey(_handle, registeredId); _profiles.Clear();
        var id = 100;
        foreach (var profile in profiles) if (TryParse(profile.Hotkey, out var modifiers, out var key) && RegisterHotKey(_handle, id, modifiers, key)) _profiles[id++] = profile;
    }
    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) { if (msg == 0x0312 && _profiles.TryGetValue(wParam.ToInt32(), out var profile)) { handled = true; _activated?.Invoke(profile); } return IntPtr.Zero; }
    private static bool TryParse(string text, out uint modifiers, out uint key)
    {
        modifiers = 0x4000; key = 0; if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts) { if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) modifiers |= 0x0002; else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase)) modifiers |= 0x0001; else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase)) modifiers |= 0x0004; else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase)) modifiers |= 0x0008; else { var converter = new KeyConverter(); if (converter.ConvertFromString(part) is not Key parsed) return false; key = (uint)KeyInterop.VirtualKeyFromKey(parsed); } }
        return key != 0;
    }
}
