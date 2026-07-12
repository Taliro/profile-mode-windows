using System.Windows;
using Microsoft.Extensions.DependencyInjection;

namespace profile_mode_windows;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var launchContext = new ApplicationLaunchContext(
            e.Args.Any(argument => argument.Equals("--startup", StringComparison.OrdinalIgnoreCase)));

        _serviceProvider = new ServiceCollection()
            .AddProfileMode(launchContext)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var logger = _serviceProvider.GetRequiredService<IAppLogger>();
        RegisterGlobalErrorHandlers(logger);
        await _serviceProvider.GetRequiredService<ApplicationHost>().StartAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private void RegisterGlobalErrorHandlers(IAppLogger logger)
    {
        DispatcherUnhandledException += (_, args) => logger.Error("Erreur UI non gérée.", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception) logger.Error("Erreur non gérée.", exception);
        };
    }
}
