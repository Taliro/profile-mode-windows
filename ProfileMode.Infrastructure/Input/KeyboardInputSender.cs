using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace profile_mode_windows.Infrastructure.Input;

public sealed class KeyboardInputSender(IAppLogger logger) : IKeyboardInputSender
{
    private const uint InputKeyboard = 1;
    private const uint KeyUp = 0x0002;
    private const uint ExtendedKey = 0x0001;
    private const uint ScanCode = 0x0008;

    public async Task SendAsync(string shortcut)
    {
        var keys = ShortcutKeyParser.Parse(shortcut);
        if (keys.Count == 0) return;

        foreach (var key in keys)
        {
            Send(CreateInput(key, false));
            await Task.Delay(25);
        }

        await Task.Delay(75);
        foreach (var key in keys.Reverse())
        {
            Send(CreateInput(key, true));
            await Task.Delay(25);
        }
    }

    private void Send(Input input)
    {
        var sent = SendInput(1, [input], Marshal.SizeOf<Input>());
        if (sent != 1)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows n’a pas pu injecter le raccourci clavier.");
        logger.Info($"SendInput accepté (scan=0x{input.Data.Keyboard.ScanCode:X2}).");
    }

    private static Input CreateInput(ushort key, bool released)
    {
        var mapped = MapVirtualKey(key, 4);
        var flags = ScanCode | (released ? KeyUp : 0) | (IsExtendedKey(key) ? ExtendedKey : 0);
        return new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion { Keyboard = new KeyboardInput { ScanCode = (ushort)(mapped & 0xFF), Flags = flags } }
        };
    }

    private static bool IsExtendedKey(ushort key) => key is 0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28
        or 0x2D or 0x2E or 0x5B or 0x5C;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public HardwareInput Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X;
        public int Y;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HardwareInput
    {
        public uint Message;
        public ushort Low;
        public ushort High;
    }
}

internal static class ShortcutKeyParser
{
    public static IReadOnlyList<ushort> Parse(string shortcut) => shortcut
        .Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Select(ParseKey)
        .Where(key => key.HasValue)
        .Select(key => key!.Value)
        .ToList();

    private static ushort? ParseKey(string value)
    {
        if (value.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) return 0x11;
        if (value.Equals("Alt", StringComparison.OrdinalIgnoreCase)) return 0x12;
        if (value.Equals("Shift", StringComparison.OrdinalIgnoreCase)) return 0x10;
        if (value.Equals("Win", StringComparison.OrdinalIgnoreCase)) return 0x5B;
        return new KeyConverter().ConvertFromString(value) is Key key
            ? (ushort)KeyInterop.VirtualKeyFromKey(key)
            : null;
    }
}