using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Interop;
using profile_mode_windows.Models;

namespace profile_mode_windows.ViewModels;

public sealed class ProfileDashboardViewModel : ObservableObject
{
    private readonly ProfileCatalog _catalog;
    private readonly IProfileOrchestrator _orchestrator;
    private readonly IGlobalHotkeyService _hotkeys;
    private readonly IStartupService _startup;
    private readonly IAppLogger _logger;
    private readonly bool _activateDefaultOnLoad;
    private bool _startWithWindows;
    private Guid? _activeId;
    private string _status = "Prêt";

    public ProfileDashboardViewModel(ProfileCatalog catalog, IProfileOrchestrator orchestrator,
        IGlobalHotkeyService hotkeys, IStartupService startup, IAppLogger logger,
        IApplicationLaunchContext launchContext)
    {
        _catalog = catalog;
        _orchestrator = orchestrator;
        _hotkeys = hotkeys;
        _startup = startup;
        _logger = logger;
        _activateDefaultOnLoad = launchContext.ActivateDefaultProfile;
        ActivateCommand = new(async parameter =>
        {
            if (parameter is ProfileDefinition profile) await ActivateAsync(profile);
        });
        StopCommand = new(async _ => await StopAsync());
    }

    public ObservableCollection<ProfileDefinition> Profiles => _catalog.Profiles;
    public RelayCommand ActivateCommand { get; }
    public RelayCommand StopCommand { get; }
    public event EventHandler? ActiveProfileChanged;

    public Guid? ActiveId
    {
        get => _activeId;
        private set
        {
            if (!Set(ref _activeId, value)) return;
            Raise(nameof(HasActiveProfile));
            ActiveProfileChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool HasActiveProfile => ActiveId.HasValue;
    public string Status { get => _status; private set => Set(ref _status, value); }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set
        {
            if (!Set(ref _startWithWindows, value)) return;
            _catalog.StartWithWindows = value;
            _startup.SetEnabled(value);
            _ = PersistStartupSettingAsync();
        }
    }

    public async Task InitializeAsync()
    {
        try
        {
            await _catalog.LoadAsync();
            _startWithWindows = _startup.IsEnabled();
            _catalog.StartWithWindows = _startWithWindows;
            Raise(nameof(StartWithWindows));
            RefreshHotkeys();
            if (_activateDefaultOnLoad && FindDefaultProfile() is { } profile)
            {
                _logger.Info($"Activation automatique du profil par défaut '{profile.Name}'.");
                await ActivateAsync(profile);
            }
        }
        catch (Exception exception)
        {
            _logger.Error("Impossible de charger la configuration.", exception);
            Status = "Erreur de chargement de la configuration";
        }
    }

    public void Attach(Window window) =>
        _hotkeys.Attach(new WindowInteropHelper(window).Handle, Profiles, profile => _ = ActivateAsync(profile));

    public void RefreshHotkeys() => _hotkeys.Refresh(Profiles);

    private ProfileDefinition? FindDefaultProfile() =>
        _catalog.DefaultProfileId is { } id ? Profiles.FirstOrDefault(profile => profile.Id == id) : null;

    private async Task ActivateAsync(ProfileDefinition profile)
    {
        Status = $"Activation de {profile.Name}…";
        try
        {
            await _orchestrator.ActivateAsync(profile);
            ActiveId = profile.Id;
            Status = $"{profile.Name} est actif";
        }
        catch (Exception exception)
        {
            _logger.Error($"Activation impossible pour le profil '{profile.Name}'.", exception);
            Status = exception.Message;
        }
    }

    private async Task StopAsync()
    {
        await _orchestrator.StopAsync();
        ActiveId = null;
        Status = "Profil arrêté";
    }

    private async Task PersistStartupSettingAsync()
    {
        try { await _catalog.SaveAsync(); }
        catch (Exception exception) { _logger.Error("Impossible d'enregistrer le démarrage Windows.", exception); }
    }
}
