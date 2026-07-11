using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Profiles.Editing;

public interface IWindowLayoutService
{
    void Apply(ApplicationDefinition application, ScreenOption screen, string layout);
}

public sealed class WindowLayoutService : IWindowLayoutService
{
    private readonly IReadOnlyDictionary<string, Action<ApplicationDefinition, ScreenOption>> _strategies =
        new Dictionary<string, Action<ApplicationDefinition, ScreenOption>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Moitié gauche"] = (app, screen) => app.Width = screen.Width / 2,
            ["Moitié droite"] = (app, screen) => { app.X = screen.Width / 2; app.Width = screen.Width - app.X; },
            ["Deux tiers"] = (app, screen) => app.Width = screen.Width * 2 / 3,
            ["Tiers droit"] = (app, screen) => { app.X = screen.Width * 2 / 3; app.Width = screen.Width - app.X; },
            ["Haut gauche"] = (app, screen) => { app.Width = screen.Width / 2; app.Height = screen.Height / 2; },
            ["Haut droit"] = (app, screen) => { app.X = screen.Width / 2; app.Width = screen.Width - app.X; app.Height = screen.Height / 2; },
            ["Bas gauche"] = (app, screen) => { app.Y = screen.Height / 2; app.Width = screen.Width / 2; app.Height = screen.Height - app.Y; },
            ["Bas droit"] = (app, screen) => { app.X = screen.Width / 2; app.Y = screen.Height / 2; app.Width = screen.Width - app.X; app.Height = screen.Height - app.Y; }
        };

    public void Apply(ApplicationDefinition application, ScreenOption screen, string layout)
    {
        application.X = 0; application.Y = 0;
        application.Width = screen.Width; application.Height = screen.Height;
        application.Layout = layout;
        if (_strategies.TryGetValue(layout, out var strategy)) strategy(application, screen);
    }
}
