using System.Collections.ObjectModel;
using profile_mode_windows.Models;

namespace profile_mode_windows.ViewModels;

public sealed class ProfileEditorViewModel : ObservableObject
{
    private static readonly IReadOnlyDictionary<ConfigurationSection, ActionType> ActionTypesBySection =
        new Dictionary<ConfigurationSection, ActionType>
        {
            [ConfigurationSection.Raccourcis] = ActionType.Raccourci,
            [ConfigurationSection.Scripts] = ActionType.Script,
            [ConfigurationSection.Commandes] = ActionType.Commande
        };

    private readonly ProfileCatalog _catalog;
    private readonly IGlobalHotkeyService _hotkeys;
    private readonly IProfileCloneService _profileCloner;
    private readonly IWindowLayoutService _layoutService;
    private readonly IActionDefinitionEditorDelegator _actionEditors;
    private readonly IPopupDialogService _popupDialogs;
    private readonly IFilePickerService _filePicker;
    private readonly IAppLogger _logger;
    private ProfileDefinition? _editingOriginal;
    private ProfileDefinition? _selectedProfile;
    private ConfigurationSection _selectedSection = ConfigurationSection.Applications;
    private bool _isDefaultProfileDraft;
    private bool _isConfigOpen;
    private bool _isNewProfile;

    public ProfileEditorViewModel(ProfileCatalog catalog, IGlobalHotkeyService hotkeys,
        IProfileCloneService profileCloner, IScreenCatalog screenCatalog, IWindowLayoutService layoutService,
        IActionDefinitionEditorDelegator actionEditors, IPopupDialogService popupDialogs,
        IFilePickerService filePicker, IAppLogger logger)
    {
        _catalog = catalog;
        _hotkeys = hotkeys;
        _profileCloner = profileCloner;
        _layoutService = layoutService;
        _actionEditors = actionEditors;
        _popupDialogs = popupDialogs;
        _filePicker = filePicker;
        _logger = logger;
        foreach (var screen in screenCatalog.GetScreens()) Screens.Add(screen);

        AddProfileCommand = new(_ => BeginCreate());
        DeleteProfileCommand = new(async _ => await DeleteAsync());
        SaveCommand = new(async _ => await SaveAsync());
        AddApplicationCommand = new(_ => AddApplication());
        SelectConfigurationSectionCommand = new(SelectSection);
        AddSelectedActionCommand = new(_ => AddAction());
        EditActionCommand = new(EditAction);
        RemoveActionCommand = new(RemoveAction);
    }

    public ObservableCollection<ScreenOption> Screens { get; } = [];
    public RelayCommand AddProfileCommand { get; }
    public RelayCommand DeleteProfileCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand AddApplicationCommand { get; }
    public RelayCommand SelectConfigurationSectionCommand { get; }
    public RelayCommand AddSelectedActionCommand { get; }
    public RelayCommand EditActionCommand { get; }
    public RelayCommand RemoveActionCommand { get; }

    public ProfileDefinition? SelectedProfile
    {
        get => _selectedProfile;
        private set
        {
            if (!Set(ref _selectedProfile, value)) return;
            Raise(nameof(VisibleActions));
            Raise(nameof(SelectedHotkey));
        }
    }

    public string SelectedHotkey => SelectedProfile?.Hotkey ?? string.Empty;

    public ConfigurationSection SelectedConfigurationSection
    {
        get => _selectedSection;
        set
        {
            if (!Set(ref _selectedSection, value)) return;
            Raise(nameof(VisibleActions));
            Raise(nameof(IsActionSection));
            Raise(nameof(SelectedSectionTitle));
        }
    }

    public IReadOnlyList<ShortcutDefinition> VisibleActions =>
        SelectedProfile is null || !ActionTypesBySection.TryGetValue(SelectedConfigurationSection, out var type)
            ? [] : SelectedProfile.Shortcuts.Where(action => action.Type == type).ToList();
    public bool IsActionSection => SelectedConfigurationSection != ConfigurationSection.Applications;
    public string SelectedSectionTitle => SelectedConfigurationSection switch
    {
        ConfigurationSection.Raccourcis => "Raccourcis",
        ConfigurationSection.Scripts => "Scripts",
        ConfigurationSection.Commandes => "Commandes",
        _ => "Applications et placement"
    };
    public bool IsDefaultProfileDraft { get => _isDefaultProfileDraft; set => Set(ref _isDefaultProfileDraft, value); }
    public bool IsConfigOpen { get => _isConfigOpen; private set => Set(ref _isConfigOpen, value); }
    public bool IsNewProfile
    {
        get => _isNewProfile;
        private set { if (Set(ref _isNewProfile, value)) Raise(nameof(ConfigurationTitle)); }
    }
    public string ConfigurationTitle => IsNewProfile ? "Créer un profil" : "Modifier le profil";

    public void BeginCreate()
    {
        _editingOriginal = null;
        SelectedProfile = new ProfileDefinition { Name = "", Description = "" };
        IsDefaultProfileDraft = false;
        IsNewProfile = true;
        IsConfigOpen = true;
    }

    public void BeginEdit(ProfileDefinition profile)
    {
        _editingOriginal = profile;
        SelectedProfile = _profileCloner.Clone(profile);
        IsDefaultProfileDraft = _catalog.DefaultProfileId == profile.Id;
        IsNewProfile = false;
        IsConfigOpen = true;
    }

    public void CancelEditing()
    {
        IsConfigOpen = false;
        IsNewProfile = false;
        _editingOriginal = null;
        SelectedProfile = null;
    }

    public void CaptureHotkey()
    {
        if (SelectedProfile is null) return;
        var hotkey = _popupDialogs.CaptureHotkey();
        if (hotkey is not null) SelectedProfile.Hotkey = hotkey;
        Raise(nameof(SelectedHotkey));
        RefreshDraft();
    }

    public void ApplyLayout(ApplicationDefinition application, string layout)
    {
        var screen = Screens.FirstOrDefault(item => item.Index == application.Screen) ?? Screens.FirstOrDefault();
        if (screen is null) return;
        _layoutService.Apply(application, screen, layout);
        RefreshDraft();
    }

    public void ConfigureLayout(ApplicationDefinition application)
    {
        var selection = _popupDialogs.SelectLayout(Screens, application.Screen);
        if (selection is null) return;
        application.Screen = selection.Screen;
        ApplyLayout(application, selection.Layout);
    }

    public void RemoveApplication(ApplicationDefinition application)
    {
        if (SelectedProfile?.Applications.Remove(application) == true) RefreshDraft();
    }

    private async Task SaveAsync()
    {
        if (SelectedProfile is null || string.IsNullOrWhiteSpace(SelectedProfile.Name)) return;
        if (IsNewProfile) _catalog.Add(SelectedProfile);
        else if (_editingOriginal is not null) _catalog.Replace(_editingOriginal, SelectedProfile);
        _catalog.DefaultProfileId = IsDefaultProfileDraft ? SelectedProfile.Id :
            _catalog.DefaultProfileId == SelectedProfile.Id ? null : _catalog.DefaultProfileId;
        try
        {
            await _catalog.SaveAsync();
            RefreshHotkeys();
            CancelEditing();
        }
        catch (Exception exception) { _logger.Error("Impossible d'enregistrer la configuration.", exception); }
    }

    private async Task DeleteAsync()
    {
        if (!IsNewProfile && _editingOriginal is not null)
        {
            _catalog.Remove(_editingOriginal);
            await _catalog.SaveAsync();
            RefreshHotkeys();
        }
        CancelEditing();
    }

    private void AddApplication()
    {
        if (SelectedProfile is null || _filePicker.SelectApplication() is not { } path) return;
        var screen = Screens.FirstOrDefault();
        SelectedProfile.Applications.Add(new ApplicationDefinition
        {
            Path = path, Screen = screen?.Index ?? 0, Width = screen?.Width ?? 1100,
            Height = screen?.Height ?? 750, Layout = "Plein écran"
        });
        RefreshDraft();
    }

    private void SelectSection(object? parameter)
    {
        if (Enum.TryParse<ConfigurationSection>(parameter?.ToString(), out var section))
            SelectedConfigurationSection = section;
    }

    private void AddAction()
    {
        if (SelectedProfile is null || !ActionTypesBySection.TryGetValue(SelectedConfigurationSection, out var type)) return;
        if (_actionEditors.Create(type) is { } action) SelectedProfile.Shortcuts.Add(action);
        RefreshDraft();
    }

    private void EditAction(object? parameter)
    {
        if (parameter is ShortcutDefinition action) _actionEditors.Edit(action);
        RefreshDraft();
    }

    private void RemoveAction(object? parameter)
    {
        if (parameter is ShortcutDefinition action) SelectedProfile?.Shortcuts.Remove(action);
        RefreshDraft();
    }

    private void RefreshDraft()
    {
        Raise(nameof(SelectedProfile));
        Raise(nameof(VisibleActions));
    }

    private void RefreshHotkeys() => _hotkeys.Refresh(_catalog.Profiles);
}

public enum ConfigurationSection { Applications, Raccourcis, Scripts, Commandes }
