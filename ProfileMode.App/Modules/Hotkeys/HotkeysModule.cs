using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.Modules.Hotkeys;

public static class HotkeysModule
{
    public static IServiceCollection AddHotkeysModule(this IServiceCollection services) => services
        .AddSingleton<IGlobalHotkeyService, GlobalHotkeyService>()
        .AddSingleton<IKeyboardInputSender, KeyboardInputSender>();
}
