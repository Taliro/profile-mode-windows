using System.Diagnostics;
using System.IO;
using profile_mode_windows.Models;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.ComponentModel;

namespace profile_mode_windows.Services;

public interface IProcessService
{
    Task<Process?> StartAsync(ApplicationDefinition app);
    Task ExecuteShortcutAsync(ShortcutDefinition shortcut);
    Task StopAsync(IEnumerable<Process> processes);
}

public sealed class ProcessService(IAppLogger logger) : IProcessService
{
    private const uint InputKeyboard = 1;
    private const uint KeyUp = 0x0002;
    private const uint ExtendedKey = 0x0001;
    private const uint ScanCode = 0x0008;
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint inputCount, Input[] inputs, int inputSize);
    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint Type; public InputUnion Data; }
    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public HardwareInput Hardware;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput { public int X; public int Y; public uint MouseData; public uint Flags; public uint Time; public UIntPtr ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput { public ushort VirtualKey; public ushort ScanCode; public uint Flags; public uint Time; public UIntPtr ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    private struct HardwareInput { public uint Message; public ushort ParameterLow; public ushort ParameterHigh; }

    public async Task<Process?> StartAsync(ApplicationDefinition app)
    {
        var path = Environment.ExpandEnvironmentVariables(app.Path);
        if (!File.Exists(path)) { logger.Info($"Application introuvable : {path}"); return null; }
        logger.Info($"Lancement de l'application : {path} {app.Arguments}");
        var started = Process.Start(new ProcessStartInfo(path, app.Arguments) { UseShellExecute = true });
        var processName = Path.GetFileNameWithoutExtension(path);
        for (var attempt = 0; attempt < 80; attempt++)
        {
            var candidate = FindWindowProcess(processName, started);
            if (candidate is not null) { logger.Info($"Fenêtre résolue : {candidate.ProcessName} (PID {candidate.Id}, HWND 0x{candidate.MainWindowHandle:X})."); return candidate; }
            await Task.Delay(100);
        }
        logger.Info($"Aucune fenêtre principale trouvée pour {processName}.");
        return started is { HasExited: false } ? started : null;
    }

    private static Process? FindWindowProcess(string processName, Process? started)
    {
        try { if (started is not null && !started.HasExited) { started.Refresh(); if (started.MainWindowHandle != IntPtr.Zero) return started; } } catch (InvalidOperationException) { }
        return Process.GetProcessesByName(processName).Where(process => { try { process.Refresh(); return !process.HasExited && process.MainWindowHandle != IntPtr.Zero; } catch { return false; } }).OrderByDescending(process => { try { return process.StartTime; } catch { return DateTime.MinValue; } }).FirstOrDefault();
    }

    public async Task ExecuteShortcutAsync(ShortcutDefinition shortcut)
    {
        if (shortcut.DelayMilliseconds > 0) await Task.Delay(shortcut.DelayMilliseconds);
        if (shortcut.Type == ActionType.Raccourci)
        {
            logger.Info($"Exécution du raccourci clavier : {shortcut.Keys}");
            await SendShortcutAsync(shortcut.Keys);
            logger.Info($"Raccourci clavier exécuté : {shortcut.Keys}");
            return;
        }

        var value = Environment.ExpandEnvironmentVariables(shortcut.Path);
        if (!File.Exists(value) && !Directory.Exists(value)) return;
        var workingDirectory = string.IsNullOrWhiteSpace(shortcut.WorkingDirectory)
            ? Path.GetDirectoryName(value) ?? ""
            : Environment.ExpandEnvironmentVariables(shortcut.WorkingDirectory);
        ProcessStartInfo start;
        if (shortcut.Type == ActionType.Script && value.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase))
            start = new("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{value}\" {shortcut.Arguments}")
                { UseShellExecute = false, WorkingDirectory = workingDirectory, CreateNoWindow = true };
        else if (shortcut.Type == ActionType.Script && (value.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) ||
                                                        value.EndsWith(".bat", StringComparison.OrdinalIgnoreCase)))
            start = new("cmd.exe", $"/c \"\"{value}\" {shortcut.Arguments}\"")
                { UseShellExecute = false, WorkingDirectory = workingDirectory, CreateNoWindow = true };
        else start = new(value, shortcut.Arguments) { UseShellExecute = true, WorkingDirectory = workingDirectory };
        Process.Start(start);
    }

    private async Task SendShortcutAsync(string shortcut)
    {
        var keys = shortcut.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var virtualKeys = new List<ushort>();
        foreach (var part in keys)
        {
            if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) virtualKeys.Add(0x11);
            else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase)) virtualKeys.Add(0x12);
            else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase)) virtualKeys.Add(0x10);
            else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase)) virtualKeys.Add(0x5B);
            else if (new KeyConverter().ConvertFromString(part) is Key key)
                virtualKeys.Add((ushort)KeyInterop.VirtualKeyFromKey(key));
        }

        if (virtualKeys.Count == 0) { logger.Info($"Aucune touche valide dans le raccourci : {shortcut}"); return; }
        foreach (var key in virtualKeys) { SendKeyboardInput(CreateKeyboardInput(key, false)); await Task.Delay(25); }
        await Task.Delay(75);
        foreach (var key in virtualKeys.AsEnumerable().Reverse()) { SendKeyboardInput(CreateKeyboardInput(key, true)); await Task.Delay(25); }
    }

    private void SendKeyboardInput(Input input)
    {
        var sent = SendInput(1, [input], Marshal.SizeOf<Input>());
        logger.Info($"SendInput : {sent}/1 événement accepté (scan=0x{input.Data.Keyboard.ScanCode:X2}, flags=0x{input.Data.Keyboard.Flags:X}).");
        if (sent != 1) throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows n’a pas pu injecter le raccourci clavier.");
    }

    private static Input CreateKeyboardInput(ushort key, bool released)
    {
        var mapped = MapVirtualKey(key, 4);
        var extended = (mapped & 0xFF00) is 0xE000 or 0xE100 || IsExtendedKey(key);
        return new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion { Keyboard = new KeyboardInput { ScanCode = (ushort)(mapped & 0xFF), Flags = ScanCode | (released ? KeyUp : 0) | (extended ? ExtendedKey : 0) } }
        };
    }

    private static bool IsExtendedKey(ushort key) => key is 0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28 or 0x2D or 0x2E or 0x5B or 0x5C;

    public async Task StopAsync(IEnumerable<Process> items)
    {
        foreach (var process in items)
            try
            {
                if (process.HasExited) continue;
                process.CloseMainWindow();
                using var timeout = new CancellationTokenSource(2000);
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException)
                {
                    process.Kill(true);
                }
            }
            catch (InvalidOperationException)
            {
            }
    }
}
