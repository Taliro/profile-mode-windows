using System.Windows;
using profile_mode_windows.Services;
using profile_mode_windows.ViewModels;

namespace profile_mode_windows;

public partial class App : System.Windows.Application
{
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var logger = new FileAppLogger();
        DispatcherUnhandledException += (_, args) => logger.Error("Erreur UI non gérée.", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception) logger.Error("Erreur non gérée.", exception);
        };
        var processService = new ProcessService(logger);
        var placementService = new WindowPlacementService(logger);
        var orchestrator = new ProfileOrchestrator(processService, placementService, logger);
        var launchedByWindows =
            e.Args.Any(argument => argument.Equals("--startup", StringComparison.OrdinalIgnoreCase));
        var vm = new MainViewModel(new JsonConfigurationStore(), orchestrator, new GlobalHotkeyService(),
            new StartupService(), logger, launchedByWindows);
        var window = new MainWindow(vm);
        MainWindow = window;
        _tray = new TrayService(window, vm);
        vm.ProfilesChanged += (_, _) => _tray.Refresh();
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}