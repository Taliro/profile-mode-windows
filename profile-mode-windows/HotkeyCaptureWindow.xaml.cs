using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace profile_mode_windows;

public partial class HotkeyCaptureWindow : Window
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;
    private readonly HashSet<int> _modifiers = [];
    private readonly LowLevelKeyboardProc _keyboardProc;
    private IntPtr _keyboardHook;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc callback, IntPtr module, uint threadId);
    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
    private delegate IntPtr LowLevelKeyboardProc(int code, IntPtr wParam, IntPtr lParam);

    public string? CapturedHotkey { get; private set; }

    public HotkeyCaptureWindow()
    {
        _keyboardProc = KeyboardHook;
        InitializeComponent();
        SourceInitialized += (_, _) => { Services.MicaService.Apply(this); _keyboardHook = SetWindowsHookEx(WhKeyboardLl, _keyboardProc, GetModuleHandle(null), 0); };
        Loaded += (_, _) => { Activate(); Focus(); Keyboard.Focus(this); ResetCapture(); };
        Closed += (_, _) => { if (_keyboardHook != IntPtr.Zero) UnhookWindowsHookEx(_keyboardHook); };
    }

    private IntPtr KeyboardHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0) return IntPtr.Zero;
        var message = wParam.ToInt32();
        var virtualKey = Marshal.ReadInt32(lParam);
        var modifier = NormalizeModifier(virtualKey);
        if (message is WmKeyDown or WmSysKeyDown)
        {
            if (modifier != 0) { _modifiers.Add(modifier); ShowModifierPreview(); }
            else CaptureKey(virtualKey);
        }
        else if ((message is WmKeyUp or WmSysKeyUp) && modifier != 0) _modifiers.Remove(modifier);
        return new IntPtr(1);
    }

    private void CaptureKey(int virtualKey)
    {
        if (_modifiers.Count == 0 || virtualKey is 0x09 or 0x1B) return;
        var key = KeyInterop.KeyFromVirtualKey(virtualKey);
        if (key == Key.None) return;
        var parts = ModifierNames();
        parts.Add(key.ToString());
        CapturedHotkey = string.Join("+", parts);
        CapturedText.Text = string.Join(" + ", parts);
        AcceptButton.IsEnabled = true;
    }

    private void ShowModifierPreview()
    {
        var parts = ModifierNames();
        CapturedText.Text = parts.Count == 0 ? "Appuyez sur les touches…" : string.Join(" + ", parts) + " + …";
    }

    private List<string> ModifierNames()
    {
        var parts = new List<string>();
        if (_modifiers.Contains(0x11)) parts.Add("Ctrl");
        if (_modifiers.Contains(0x12)) parts.Add("Alt");
        if (_modifiers.Contains(0x10)) parts.Add("Shift");
        if (_modifiers.Contains(0x5B)) parts.Add("Win");
        return parts;
    }

    private static int NormalizeModifier(int key) => key switch
    {
        0x10 or 0xA0 or 0xA1 => 0x10,
        0x11 or 0xA2 or 0xA3 => 0x11,
        0x12 or 0xA4 or 0xA5 => 0x12,
        0x5B or 0x5C => 0x5B,
        _ => 0
    };

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e) => e.Handled = true;
    private void ResetCapture() { _modifiers.Clear(); CapturedHotkey = null; CapturedText.Text = "Appuyez sur les touches…"; AcceptButton.IsEnabled = false; }
    private void Retry_Click(object sender, RoutedEventArgs e) => ResetCapture();
    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    private void Accept_Click(object sender, RoutedEventArgs e) { if (CapturedHotkey is null) return; DialogResult = true; Close(); }
}
