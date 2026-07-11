using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using profile_mode_windows.Infrastructure;
using profile_mode_windows.Models;
using profile_mode_windows.Services;
using Forms = System.Windows.Forms;

namespace profile_mode_windows.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IConfigurationStore _store;
    private readonly IProfileOrchestrator _orchestrator;
    private readonly IGlobalHotkeyService _hotkeys;
    private readonly IStartupService _startup;
    private readonly IAppLogger _logger;
    private readonly bool _activateDefaultOnLoad;
    private ProfileDefinition? _editingOriginal;
    private bool _startWithWindows;
    private ProfileDefinition? _selected;
    private ShortcutDefinition? _selectedAction;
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
        set => Set(ref _selected, value);
    }
    public ShortcutDefinition? SelectedAction { get => _selectedAction; set => Set(ref _selectedAction, value); }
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
    public RelayCommand AddShortcutCommand { get; }
    public RelayCommand AddScriptCommand { get; }
    public RelayCommand EditActionCommand { get; }
    public RelayCommand RemoveActionCommand { get; }
    public RelayCommand StopCommand { get; }
    public event EventHandler? ProfilesChanged;

    public MainViewModel(IConfigurationStore store, IProfileOrchestrator orchestrator, IGlobalHotkeyService hotkeys,
        IStartupService startup, IAppLogger logger, bool activateDefaultOnLoad)
    {
        _store = store;
        _orchestrator = orchestrator;
        _hotkeys = hotkeys;
        _startup = startup;
        _logger = logger;
        _activateDefaultOnLoad = activateDefaultOnLoad;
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
        AddShortcutCommand = new(_ => AddAction(ActionType.Raccourci));
        AddScriptCommand = new(_ => AddAction(ActionType.Script));
        EditActionCommand = new(_ => EditSelectedAction());
        RemoveActionCommand = new(_ => RemoveSelectedAction());
        StopCommand = new(async _ =>
        {
            await _orchestrator.StopAsync();
            ActiveId = null;
            Status = "Profil arrêté";
        });
        _ = LoadAsync();
    }

    public void Attach(Window window)
    {
        _window = window;
        _hotkeys.Attach(window, Profiles, p => _ = ActivateAsync(p));
    }

    private async Task LoadAsync()
    {
        try
        {
            var config = await _store.LoadAsync();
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
        _store.SaveAsync(new() { Profiles = Profiles.ToList(), StartWithWindows = StartWithWindows, DefaultProfileId = _defaultProfileId });

    private void AddApplication()
    {
        if (SelectedProfile is null) return;
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Applications (*.exe)|*.exe|Tous les fichiers|*.*" };
        if (dialog.ShowDialog(_window) == true)
        {
            var screen = Screens.FirstOrDefault();
            SelectedProfile.Applications.Add(new()
            {
                Path = dialog.FileName, Screen = screen?.Index ?? 0, Width = screen?.Width ?? 1100,
                Height = screen?.Height ?? 750, Layout = "Plein écran"
            });
            RefreshSelection();
        }
    }

    private void AddAction(ActionType type)
    {
        if (SelectedProfile is null || _window is null) return;
        if (type == ActionType.Raccourci)
        {
            var capture = new HotkeyCaptureWindow { Owner = _window };
            if (capture.ShowDialog() == true && capture.CapturedHotkey is { } keys)
                SelectedProfile.Shortcuts.Add(new() { Type = type, Name = keys, Keys = keys });
        }
        else
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
                { Filter = "Scripts|*.ps1;*.bat;*.cmd|Tous les fichiers|*.*" };
            if (dialog.ShowDialog(_window) == true)
                SelectedProfile.Shortcuts.Add(new()
                    { Type = type, Name = Path.GetFileNameWithoutExtension(dialog.FileName), Path = dialog.FileName });
        }

        RefreshSelection();
    }

    private void EditSelectedAction()
    {
        if (SelectedAction is null || _window is null) return;
        if (SelectedAction.Type == ActionType.Raccourci)
        {
            var capture = new HotkeyCaptureWindow { Owner = _window };
            if (capture.ShowDialog() == true && capture.CapturedHotkey is { } keys) { SelectedAction.Keys = keys; SelectedAction.Name = keys; }
        }
        else
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Scripts|*.ps1;*.bat;*.cmd|Tous les fichiers|*.*", FileName = SelectedAction.Path };
            if (dialog.ShowDialog(_window) == true) { SelectedAction.Path = dialog.FileName; SelectedAction.Name = Path.GetFileNameWithoutExtension(dialog.FileName); }
        }
        SelectedAction = null;
        IsDefaultProfileDraft = false;
        RefreshSelection();
    }

    private void RemoveSelectedAction()
    {
        if (SelectedAction is null || SelectedProfile is null) return;
        SelectedProfile.Shortcuts.Remove(SelectedAction);
        SelectedAction = null;
        RefreshSelection();
    }

    public void CancelEditing()
    {
        IsConfigOpen = false;
        IsNewProfile = false;
        _editingOriginal = null;
        SelectedAction = null;
        SelectedProfile = Profiles.FirstOrDefault();
    }

    public void BeginEdit(ProfileDefinition profile)
    {
        _editingOriginal = profile;
        SelectedProfile = Clone(profile);
        IsDefaultProfileDraft = _defaultProfileId == profile.Id;
        IsNewProfile = false;
        IsConfigOpen = true;
    }

    public void CaptureHotkey()
    {
        if (SelectedProfile is null || _window is null) return;
        var dialog = new HotkeyCaptureWindow { Owner = _window };
        if (dialog.ShowDialog() == true) SelectedProfile.Hotkey = dialog.CapturedHotkey ?? "";
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        var value = SelectedProfile;
        SelectedProfile = null;
        SelectedProfile = value;
    }

    public void ApplyLayout(ApplicationDefinition app, string layout)
    {
        var screen = Screens.FirstOrDefault(s => s.Index == app.Screen) ?? Screens.FirstOrDefault();
        if (screen is null) return;
        app.X = 0;
        app.Y = 0;
        app.Width = screen.Width;
        app.Height = screen.Height;
        app.Layout = layout;
        switch (layout)
        {
            case "Moitié gauche": app.Width = screen.Width / 2; break;
            case "Moitié droite":
                app.X = screen.Width / 2;
                app.Width = screen.Width - app.X;
                break;
            case "Deux tiers": app.Width = screen.Width * 2 / 3; break;
            case "Tiers droit":
                app.X = screen.Width * 2 / 3;
                app.Width = screen.Width - app.X;
                break;
            case "Haut gauche":
                app.Width = screen.Width / 2;
                app.Height = screen.Height / 2;
                break;
            case "Haut droit":
                app.X = screen.Width / 2;
                app.Width = screen.Width - app.X;
                app.Height = screen.Height / 2;
                break;
            case "Bas gauche":
                app.Y = screen.Height / 2;
                app.Width = screen.Width / 2;
                app.Height = screen.Height - app.Y;
                break;
            case "Bas droit":
                app.X = screen.Width / 2;
                app.Y = screen.Height / 2;
                app.Width = screen.Width - app.X;
                app.Height = screen.Height - app.Y;
                break;
        }

        RefreshSelection();
    }

    public void RemoveApplication(ApplicationDefinition app)
    {
        if (SelectedProfile?.Applications.Remove(app) == true) RefreshSelection();
    }

    private void RefreshScreens()
    {
        Screens.Clear();
        var screens = Forms.Screen.AllScreens;
        for (var i = 0; i < screens.Length; i++)
        {
            var area = screens[i].WorkingArea;
            Screens.Add(new(i,
                $"Écran {i + 1} · {area.Width} × {area.Height}{(screens[i].Primary ? " · Principal" : "")}", area.Width,
                area.Height));
        }
    }

    private static ProfileDefinition Clone(ProfileDefinition p) => new()
    {
        Id = p.Id, Name = p.Name, Description = p.Description, AccentColor = p.AccentColor, Hotkey = p.Hotkey,
        Applications = p.Applications.Select(a => new ApplicationDefinition
        {
            Path = a.Path, Arguments = a.Arguments, Screen = a.Screen, X = a.X, Y = a.Y, Width = a.Width,
            Height = a.Height, Layout = a.Layout
        }).ToList(),
        Shortcuts = p.Shortcuts.Select(a => new ShortcutDefinition
        {
            Type = a.Type, Name = a.Name, Path = a.Path, Keys = a.Keys, Arguments = a.Arguments,
            WorkingDirectory = a.WorkingDirectory, DelayMilliseconds = a.DelayMilliseconds
        }).ToList()
    };
}

public sealed record ScreenOption(int Index, string Label, int Width, int Height)
{
    public override string ToString() => Label;
}
