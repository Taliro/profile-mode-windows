using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Interop;
using profile_mode_windows.Models;

namespace profile_mode_windows.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private static readonly IReadOnlyDictionary<ConfigurationSection, ActionType> ActionTypesBySection =
        new Dictionary<ConfigurationSection, ActionType>
        {
            [ConfigurationSection.Raccourcis] = ActionType.Raccourci,
            [ConfigurationSection.Scripts] = ActionType.Script,
            [ConfigurationSection.Commandes] = ActionType.Commande
        };
    private readonly IProfileConfigurationService _configuration;
    private readonly IProfileOrchestrator _orchestrator;
    private readonly IGlobalHotkeyService _hotkeys;
    private readonly IStartupService _startup;
    private readonly IAppLogger _logger;
    private readonly IProfileCloneService _profileCloner;
    private readonly IScreenCatalog _screenCatalog;
    private readonly IWindowLayoutService _layoutService;
    private readonly IActionDefinitionEditorDelegator _actionEditors;
    private readonly IPopupDialogService _popupDialogs;
    private readonly IFilePickerService _filePicker;
    private readonly bool _activateDefaultOnLoad;
    private ProfileDefinition? _editingOriginal;
    private bool _startWithWindows;
    private ProfileDefinition? _selected;
    private ConfigurationSection _selectedConfigurationSection = ConfigurationSection.Applications;
    private Guid? _defaultProfileId;
    private bool _isDefaultProfileDraft;
    private Guid? _activeId;
    private bool _isConfigOpen;
    private bool _isNewProfile;
    private string _status = "Prêt";
    private Window? _window;
    public ObservableCollection<ProfileDefinition> Profiles { get; } = [];
    public ObservableCollection<ScreenOption> Screens { get; } = [];

    public ProfileDefinition? SelectedProfile
    {
        get => _selected;
        set
        {
            if (Set(ref _selected, value)) Raise(nameof(VisibleActions));
        }
    }
    public ConfigurationSection SelectedConfigurationSection
    {
        get => _selectedConfigurationSection;
        set
        {
            if (!Set(ref _selectedConfigurationSection, value)) return;
            Raise(nameof(VisibleActions));
            Raise(nameof(IsActionSection));
            Raise(nameof(SelectedSectionTitle));
        }
    }
    public IReadOnlyList<ShortcutDefinition> VisibleActions => SelectedProfile is null || !ActionTypesBySection.TryGetValue(SelectedConfigurationSection, out var type)
        ? []
        : SelectedProfile.Shortcuts.Where(action => action.Type == type).ToList();
    public bool IsActionSection => SelectedConfigurationSection != ConfigurationSection.Applications;
    public string SelectedSectionTitle => SelectedConfigurationSection switch
    {
        ConfigurationSection.Raccourcis => "Raccourcis",
        ConfigurationSection.Scripts => "Scripts",
        ConfigurationSection.Commandes => "Commandes",
        _ => "Applications et placement"
    };
    public bool IsDefaultProfileDraft { get => _isDefaultProfileDraft; set => Set(ref _isDefaultProfileDraft, value); }

    public Guid? ActiveId
    {
        get => _activeId;
        private set
        {
            Set(ref _activeId, value);
            Raise(nameof(HasActiveProfile));
        }
    }

    public bool HasActiveProfile => ActiveId.HasValue;

    public bool IsConfigOpen
    {
        get => _isConfigOpen;
        set => Set(ref _isConfigOpen, value);
    }

    public bool IsNewProfile
    {
        get => _isNewProfile;
        private set
        {
            if (Set(ref _isNewProfile, value)) Raise(nameof(ConfigurationTitle));
        }
    }

    public string ConfigurationTitle => IsNewProfile ? "Créer un profil" : "Modifier le profil";

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set
        {
            if (!Set(ref _startWithWindows, value)) return;
            _startup.SetEnabled(value);
            _ = PersistAsync();
        }
    }

    public RelayCommand ActivateCommand { get; }
    public RelayCommand AddProfileCommand { get; }
    public RelayCommand DeleteProfileCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand AddApplicationCommand { get; }
    public RelayCommand SelectConfigurationSectionCommand { get; }
    public RelayCommand AddSelectedActionCommand { get; }
    public RelayCommand EditActionCommand { get; }
    public RelayCommand RemoveActionCommand { get; }
    public RelayCommand StopCommand { get; }
    public event EventHandler? ProfilesChanged;
    public event EventHandler? ActiveProfileChanged;

    public MainViewModel(IProfileConfigurationService configuration, IProfileOrchestrator orchestrator, IGlobalHotkeyService hotkeys,
        IStartupService startup, IAppLogger logger, IApplicationLaunchContext launchContext,
        IProfileCloneService profileCloner, IScreenCatalog screenCatalog,
        IWindowLayoutService layoutService, IActionDefinitionEditorDelegator actionEditors,
        IPopupDialogService popupDialogs, IFilePickerService filePicker)
    {
        _configuration = configuration;
        _orchestrator = orchestrator;
        _hotkeys = hotkeys;
        _startup = startup;
        _logger = logger;
        _activateDefaultOnLoad = launchContext.ActivateDefaultProfile;
        _profileCloner = profileCloner;
        _screenCatalog = screenCatalog;
        _layoutService = layoutService;
        _actionEditors = actionEditors;
        _popupDialogs = popupDialogs;
        _filePicker = filePicker;
        RefreshScreens();
        ActivateCommand = new(async p =>
        {
            if (p is ProfileDefinition profile) await ActivateAsync(profile);
        });
        AddProfileCommand = new(_ =>
        {
            _editingOriginal = null;
            SelectedProfile = new ProfileDefinition { Name = "", Description = "" };
            IsDefaultProfileDraft = false;
            IsNewProfile = true;
            IsConfigOpen = true;
        });
        DeleteProfileCommand = new(async _ =>
        {
            if (SelectedProfile is null) return;
            if (!IsNewProfile && _editingOriginal is not null)
            {
                if (_defaultProfileId == _editingOriginal.Id) _defaultProfileId = null;
                Profiles.Remove(_editingOriginal);
                await PersistAsync();
                _hotkeys.Refresh(Profiles);
                Status = "Profil supprimé";
                ProfilesChanged?.Invoke(this, EventArgs.Empty);
            }

            CancelEditing();
        });
        SaveCommand = new(async _ => await SaveAsync());
        AddApplicationCommand = new(_ => AddApplication());
        SelectConfigurationSectionCommand = new(parameter =>
        {
            if (Enum.TryParse<ConfigurationSection>(parameter?.ToString(), out var section)) SelectedConfigurationSection = section;
        });
        AddSelectedActionCommand = new(_ => AddActionForSelectedSection());
        EditActionCommand = new(EditAction);
        RemoveActionCommand = new(RemoveAction);
        StopCommand = new(async _ =>
        {
            await _orchestrator.StopAsync();
            ActiveId = null;
            ActiveProfileChanged?.Invoke(this, EventArgs.Empty);
            Status = "Profil arrêté";
        });
        _ = LoadAsync();
    }

    public void Attach(Window window)
    {
        _window = window;
        _hotkeys.Attach(new WindowInteropHelper(window).Handle, Profiles, p => _ = ActivateAsync(p));
    }

    private async Task LoadAsync()
    {
        try
        {
            var config = await _configuration.LoadAsync();
            foreach (var profile in config.Profiles) Profiles.Add(profile);
            _defaultProfileId = config.DefaultProfileId;
            _startWithWindows = _startup.IsEnabled();
            if (_startWithWindows) _startup.SetEnabled(true);
            Raise(nameof(StartWithWindows));
            SelectedProfile = Profiles.FirstOrDefault();
            _hotkeys.Refresh(Profiles);
            ProfilesChanged?.Invoke(this, EventArgs.Empty);
            if (_activateDefaultOnLoad && _defaultProfileId is { } defaultId && Profiles.FirstOrDefault(profile => profile.Id == defaultId) is { } defaultProfile)
            {
                _logger.Info($"Activation automatique du profil par défaut '{defaultProfile.Name}'.");
                await ActivateAsync(defaultProfile);
            }
        }
        catch (Exception exception) { _logger.Error("Impossible de charger la configuration.", exception); Status = "Erreur de chargement de la configuration"; }
    }

    private async Task ActivateAsync(ProfileDefinition profile)
    {
        Status = $"Activation de {profile.Name}…";
        try
        {
            await _orchestrator.ActivateAsync(profile);
            ActiveId = profile.Id;
            ActiveProfileChanged?.Invoke(this, EventArgs.Empty);
            Status = $"{profile.Name} est actif";
        }
        catch (Exception ex)
        {
            _logger.Error($"Activation impossible pour le profil '{profile.Name}'.", ex);
            Status = ex.Message;
        }
    }

    private async Task SaveAsync()
    {
        if (SelectedProfile is null || string.IsNullOrWhiteSpace(SelectedProfile.Name))
        {
            Status = "Le nom du profil est obligatoire";
            return;
        }

        if (IsNewProfile) Profiles.Add(SelectedProfile);
        else if (_editingOriginal is not null)
        {
            var index = Profiles.IndexOf(_editingOriginal);
            if (index >= 0) Profiles[index] = SelectedProfile;
        }

        IsNewProfile = false;
        _editingOriginal = null;
        if (IsDefaultProfileDraft) _defaultProfileId = SelectedProfile.Id;
        else if (_defaultProfileId == SelectedProfile.Id) _defaultProfileId = null;
        try
        {
            await PersistAsync();
            _hotkeys.Refresh(Profiles);
            ProfilesChanged?.Invoke(this, EventArgs.Empty);
            Status = "Configuration enregistrée";
            IsConfigOpen = false;
        }
        catch (Exception exception) { _logger.Error("Impossible d'enregistrer la configuration.", exception); Status = "Erreur d'enregistrement"; }
    }

    private Task PersistAsync() =>
        _configuration.SaveAsync(Profiles, StartWithWindows, _defaultProfileId);

    private void AddApplication()
    {
        if (SelectedProfile is null) return;
        var path = _filePicker.SelectApplication();
        if (path is not null)
        {
            var screen = Screens.FirstOrDefault();
            SelectedProfile.Applications.Add(new()
            {
                Path = path, Screen = screen?.Index ?? 0, Width = screen?.Width ?? 1100,
                Height = screen?.Height ?? 750, Layout = "Plein écran"
            });
            RefreshSelection();
        }
    }

    private void AddActionForSelectedSection()
    {
        if (SelectedProfile is null) return;
        if (!ActionTypesBySection.TryGetValue(SelectedConfigurationSection, out var type)) return;
        var action = _actionEditors.Create(type);
        if (action is not null) SelectedProfile.Shortcuts.Add(action);
        RefreshSelection();
    }

    private void EditAction(object? parameter)
    {
        if (parameter is not ShortcutDefinition action) return;
        _actionEditors.Edit(action);
        RefreshSelection();
    }

    private void RemoveAction(object? parameter)
    {
        if (parameter is not ShortcutDefinition action || SelectedProfile is null) return;
        SelectedProfile.Shortcuts.Remove(action);
        RefreshSelection();
    }

    public void CancelEditing()
    {
        IsConfigOpen = false;
        IsNewProfile = false;
        _editingOriginal = null;
        SelectedProfile = Profiles.FirstOrDefault();
    }

    public void BeginEdit(ProfileDefinition profile)
    {
        _editingOriginal = profile;
        SelectedProfile = _profileCloner.Clone(profile);
        IsDefaultProfileDraft = _defaultProfileId == profile.Id;
        IsNewProfile = false;
        IsConfigOpen = true;
    }

    public void CaptureHotkey()
    {
        if (SelectedProfile is null) return;
        var hotkey = _popupDialogs.CaptureHotkey();
        if (hotkey is not null) SelectedProfile.Hotkey = hotkey;
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        Raise(nameof(SelectedProfile));
        Raise(nameof(VisibleActions));
    }

    public void ApplyLayout(ApplicationDefinition app, string layout)
    {
        var screen = Screens.FirstOrDefault(s => s.Index == app.Screen) ?? Screens.FirstOrDefault();
        if (screen is null) return;
        _layoutService.Apply(app, screen, layout);
        RefreshSelection();
    }

    public void RemoveApplication(ApplicationDefinition app)
    {
        if (SelectedProfile?.Applications.Remove(app) == true) RefreshSelection();
    }

    private void RefreshScreens()
    {
        Screens.Clear();
        foreach (var screen in _screenCatalog.GetScreens()) Screens.Add(screen);
    }
}

public enum ConfigurationSection { Applications, Raccourcis, Scripts, Commandes }
