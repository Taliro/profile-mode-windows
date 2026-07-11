using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using profile_mode_windows.Models;
using profile_mode_windows.Services;

namespace profile_mode_windows;

public partial class PopupDialogHost : System.Windows.Controls.UserControl
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;
    private readonly HashSet<int> _modifiers = [];
    private readonly LowLevelKeyboardProc _keyboardProc;
    private DispatcherFrame? _dialogFrame;
    private IntPtr _keyboardHook;
    private string? _capturedHotkey;
    private object? _result;

    public PopupDialogHost()
    {
        InitializeComponent();
        _keyboardProc = KeyboardHook;
    }

    public string? CaptureHotkey()
    {
        ResetHotkey();
        ShowPanel(HotkeyPanel);
        _keyboardHook = SetWindowsHookEx(WhKeyboardLl, _keyboardProc, GetModuleHandle(null), 0);
        try { return RunDialog<string>(); }
        finally { StopKeyboardHook(); }
    }

    public string? RequestCommand(string currentCommand)
    {
        CommandTextBox.Text = currentCommand;
        CommandError.Visibility = Visibility.Collapsed;
        ShowPanel(CommandPanel);
        Dispatcher.BeginInvoke(() => { CommandTextBox.Focus(); CommandTextBox.CaretIndex = CommandTextBox.Text.Length; });
        return RunDialog<string>();
    }

    public LayoutSelection? SelectLayout(IEnumerable<ScreenOption> screens, int selectedScreen)
    {
        ScreenBox.ItemsSource = screens.ToList();
        ScreenBox.SelectedValue = selectedScreen;
        ShowPanel(LayoutPanel);
        return RunDialog<LayoutSelection>();
    }

    private T? RunDialog<T>() where T : class
    {
        _result = null;
        _dialogFrame = new DispatcherFrame();
        Dispatcher.PushFrame(_dialogFrame);
        return _result as T;
    }

    private void ShowPanel(UIElement panel)
    {
        HotkeyPanel.Visibility = Visibility.Collapsed;
        CommandPanel.Visibility = Visibility.Collapsed;
        LayoutPanel.Visibility = Visibility.Collapsed;
        panel.Visibility = Visibility.Visible;
        Visibility = Visibility.Visible;
        Focus();
    }

    private void Complete(object? result)
    {
        _result = result;
        Visibility = Visibility.Collapsed;
        StopKeyboardHook();
        if (_dialogFrame is not null) _dialogFrame.Continue = false;
    }

    private void AcceptCommand_Click(object sender, RoutedEventArgs e)
    {
        var command = CommandTextBox.Text.Trim();
        if (command.Length == 0) { CommandError.Visibility = Visibility.Visible; CommandTextBox.Focus(); return; }
        Complete(command);
    }

    private void SelectLayout_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { Tag: string layout }) return;
        var screen = ScreenBox.SelectedValue is int value ? value : 0;
        Complete(new LayoutSelection(screen, layout));
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Complete(null);
    private void RetryHotkey_Click(object sender, RoutedEventArgs e) => ResetHotkey();
    private void AcceptHotkey_Click(object sender, RoutedEventArgs e) { if (_capturedHotkey is not null) Complete(_capturedHotkey); }

    private IntPtr KeyboardHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0) return IntPtr.Zero;
        var message = wParam.ToInt32();
        var virtualKey = Marshal.ReadInt32(lParam);
        var modifier = NormalizeModifier(virtualKey);
        Dispatcher.Invoke(() => HandleKeyboardMessage(message, virtualKey, modifier));
        return new IntPtr(1);
    }

    private void HandleKeyboardMessage(int message, int virtualKey, int modifier)
    {
        if (message is WmKeyDown or WmSysKeyDown)
        {
            if (modifier != 0) { _modifiers.Add(modifier); ShowModifierPreview(); }
            else CaptureKey(virtualKey);
        }
        else if ((message is WmKeyUp or WmSysKeyUp) && modifier != 0) _modifiers.Remove(modifier);
    }

    private void CaptureKey(int virtualKey)
    {
        if (_modifiers.Count == 0 || virtualKey is 0x09 or 0x1B) return;
        var key = KeyInterop.KeyFromVirtualKey(virtualKey);
        if (key == Key.None) return;
        var parts = ModifierNames();
        parts.Add(key.ToString());
        _capturedHotkey = string.Join("+", parts);
        CapturedText.Text = string.Join(" + ", parts);
        AcceptHotkeyButton.IsEnabled = true;
    }

    private void ResetHotkey()
    {
        _modifiers.Clear();
        _capturedHotkey = null;
        CapturedText.Text = "Appuyez sur les touches…";
        AcceptHotkeyButton.IsEnabled = false;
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

    private void StopKeyboardHook()
    {
        if (_keyboardHook == IntPtr.Zero) return;
        UnhookWindowsHookEx(_keyboardHook);
        _keyboardHook = IntPtr.Zero;
    }

    private static int NormalizeModifier(int key) => key switch
    {
        0x10 or 0xA0 or 0xA1 => 0x10, 0x11 or 0xA2 or 0xA3 => 0x11,
        0x12 or 0xA4 or 0xA5 => 0x12, 0x5B or 0x5C => 0x5B, _ => 0
    };

    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc callback, IntPtr module, uint threadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? moduleName);
    private delegate IntPtr LowLevelKeyboardProc(int code, IntPtr wParam, IntPtr lParam);
}
