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
        var placementService = new WindowPlacementService(logger);
        var actionDelegator = new ActionExecutionDelegator([
            new KeyboardShortcutStrategy(new KeyboardInputSender(logger), logger),
            new ScriptExecutionStrategy(logger),
            new CommandExecutionStrategy(logger)
        ]);
        var orchestrator = new ProfileOrchestrator(
            new ProfileApplicationCoordinator(new ApplicationLauncher(logger), placementService),
            new ProfileActionCoordinator(actionDelegator, placementService, logger),
            new ProcessTerminator(), logger);
        var launchedByWindows =
            e.Args.Any(argument => argument.Equals("--startup", StringComparison.OrdinalIgnoreCase));
        var popupDialogs = new PopupDialogService();
        var actionEditors = new ActionDefinitionEditorDelegator([
            new HotkeyActionEditor(popupDialogs),
            new ScriptFileActionEditor(),
            new CommandActionEditor(popupDialogs)
        ]);
        var vm = new MainViewModel(new JsonConfigurationStore(), orchestrator, new GlobalHotkeyService(),
            new StartupService(), logger, launchedByWindows, new ProfileCloneService(), new ScreenCatalog(),
            new WindowLayoutService(), actionEditors, popupDialogs);
        var window = new MainWindow(vm, popupDialogs);
        MainWindow = window;
        _tray = new TrayService(window, vm, window.RequestShutdown);
        vm.ProfilesChanged += (_, _) => _tray.Refresh();
        vm.ActiveProfileChanged += (_, _) => _tray.Refresh();
        window.ReducedToTray += (_, _) => _tray.ShowReducedNotification();
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}