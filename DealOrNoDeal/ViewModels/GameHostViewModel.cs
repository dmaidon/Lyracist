// Edited on Dec 11, 2026 @ 08:16:00 -> Add post-Final-Two RevealRemainingFinalCase command shown only after contestant's chosen case has opened
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using Lyracist.Shared;

namespace DealOrNoDeal.ViewModels;

public partial class GameHostViewModel : ObservableObject
{
    private readonly DealGameEngine _engine;
    private readonly IDealDatabaseService _db;
    private readonly IDealSoundService _sound;
    private readonly AudienceDisplayViewModel _audienceVm;
    private readonly IGameRecoveryService? _recovery;
    private readonly IAiTelemetryService? _aiTelemetry;
    private readonly Action<string> _notify;
    private readonly Action _onHistoryChanged;
    private DealSettings _settings;
    private AudienceSceneMode _sceneBeforeBlackout = AudienceSceneMode.Auto;

    public AudienceDisplayViewModel AudienceVm => _audienceVm;

    public ObservableCollection<PrizeBoardPreset> AvailablePresets { get; } = [];
    public ObservableCollection<PrizeSlot> LowSlots { get; } = [];
    public ObservableCollection<PrizeSlot> HighSlots { get; } = [];
    public ObservableCollection<BriefcaseItem> Cases { get; } = [];
    public ObservableCollection<BankerOfferRecord> OfferHistory { get; } = [];
    public ObservableCollection<GameEventEntry> EventLog { get; } = [];

    [ObservableProperty]
    private PrizeBoardPreset? _selectedPreset;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasContestantName))]
    [NotifyCanExecuteChangedFor(nameof(StartNewGameCommand))]
    private string _contestantName = string.Empty;

    public bool HasContestantName => !string.IsNullOrWhiteSpace(ContestantName);

    [ObservableProperty]
    private string _gameNotes = string.Empty;

    [ObservableProperty]
    private bool _hostPeekEnabled;

    [ObservableProperty]
    private bool _suspenseModeEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSceneAuto))]
    [NotifyPropertyChangedFor(nameof(IsSceneTitle))]
    [NotifyPropertyChangedFor(nameof(IsSceneDraw))]
    [NotifyPropertyChangedFor(nameof(IsSceneBoard))]
    [NotifyPropertyChangedFor(nameof(IsSceneRinging))]
    [NotifyPropertyChangedFor(nameof(IsSceneOffer))]
    [NotifyPropertyChangedFor(nameof(IsSceneResult))]
    [NotifyPropertyChangedFor(nameof(IsScenePhotoBackdrop))]
    [NotifyPropertyChangedFor(nameof(IsSceneBlackout))]
    [NotifyPropertyChangedFor(nameof(PhotoBackdropButtonText))]
    private AudienceSceneMode _selectedSceneOverride = AudienceSceneMode.Auto;

    public bool IsSceneAuto => SelectedSceneOverride == AudienceSceneMode.Auto;
    public bool IsSceneTitle => SelectedSceneOverride == AudienceSceneMode.TitleScreen;
    public bool IsSceneDraw => SelectedSceneOverride == AudienceSceneMode.ContestantDraw;
    public bool IsSceneBoard => SelectedSceneOverride == AudienceSceneMode.GameBoard;
    public bool IsSceneRinging => SelectedSceneOverride == AudienceSceneMode.BankerCalling;
    public bool IsSceneOffer => SelectedSceneOverride == AudienceSceneMode.BankerOffer;
    public bool IsSceneResult => SelectedSceneOverride == AudienceSceneMode.FinalResult;
    public bool IsScenePhotoBackdrop => SelectedSceneOverride == AudienceSceneMode.PhotoBackdrop;
    public bool IsSceneBlackout => SelectedSceneOverride == AudienceSceneMode.Blackout;
    public string PhotoBackdropButtonText => IsScenePhotoBackdrop
        ? "📸 Hide Photo Backdrop (Back to Result)"
        : "📸 Show Winner Photo Backdrop";

    [ObservableProperty]
    private string _phaseBanner = "Enter a Contestant Name, configure a preset, and click New Game to begin.";

    [ObservableProperty]
    private string _roundInfo = "Ready";

    [ObservableProperty]
    private string _contestantCaseLabel = "—";

    [ObservableProperty]
    private string _expectedValueText = "$0";

    [ObservableProperty]
    private string _suggestedOfferText = "$0";

    [ObservableProperty]
    private string _topRemainingText = "$0";

    [ObservableProperty]
    private string _lowRemainingText = "$0";

    [ObservableProperty]
    private string _customOfferInput = string.Empty;

    [ObservableProperty]
    private string _bankerMessageInput = string.Empty;

    [ObservableProperty]
    private string _activeOfferDisplay = "$0";

    [ObservableProperty]
    private int _caseGridColumns = 6;

    [ObservableProperty]
    private bool _isGameActive;

    [ObservableProperty]
    private bool _isGameOver;

    [ObservableProperty]
    private bool _isCaseStaged;

    [ObservableProperty]
    private string _stagedCaseLabel = string.Empty;

    [ObservableProperty]
    private bool _isBankerCalling;

    [ObservableProperty]
    private bool _isBankerOfferActive;

    [ObservableProperty]
    private bool _isFinalTwoPhase;

    [ObservableProperty]
    private bool _isBarrelStyle;

    [ObservableProperty]
    private bool _isBriefcaseStyle = true;

    [ObservableProperty]
    private string _keepCaseButtonText = "Keep Case";

    [ObservableProperty]
    private string _swapCaseButtonText = "Swap Case";

    [ObservableProperty]
    private bool _canStartProveout;

    [ObservableProperty]
    private bool _isProveoutActive;

    [ObservableProperty]
    private bool _isProveoutOfferActive;

    [ObservableProperty]
    private bool _canShowProveoutOfferNow;

    [ObservableProperty]
    private string _proveoutBannerSummary = string.Empty;

    [ObservableProperty]
    private bool _canRevealContestantCase;

    [ObservableProperty]
    private bool _canRevealRemainingFinalCase;

    [ObservableProperty]
    private string _revealRemainingFinalCaseButtonText = "💼 Open Last Remaining Case";

    [ObservableProperty]
    private bool _canTriggerBankerNow;

    [ObservableProperty]
    private bool _canUndo;

    [ObservableProperty]
    private bool _isSoundEnabled = true;

    [ObservableProperty]
    private bool _isBgmEnabled = true;

    [ObservableProperty]
    private double _soundVolume = 0.85;

    [ObservableProperty]
    private bool _showExpectedValue = true;

    [ObservableProperty]
    private string _swapCaseAInput = string.Empty;

    [ObservableProperty]
    private string _swapCaseBInput = string.Empty;

    [ObservableProperty]
    private bool _canManualSwapBeforeStart;

    public GameHostViewModel(
        DealGameEngine engine,
        IDealDatabaseService db,
        IDealSoundService sound,
        AudienceDisplayViewModel audienceVm,
        DealSettings settings,
        Action<string> notify,
        Action onHistoryChanged,
        IGameRecoveryService? recovery = null,
        IAiTelemetryService? aiTelemetry = null)
    {
        _engine = engine;
        _db = db;
        _sound = sound;
        _audienceVm = audienceVm;
        _recovery = recovery;
        _aiTelemetry = aiTelemetry;
        _settings = settings;
        _notify = notify;
        _onHistoryChanged = onHistoryChanged;

        _suspenseModeEnabled = settings.SuspenseRevealMode;
        _isSoundEnabled = settings.EnableSoundEffects;
        _isBgmEnabled = settings.EnableBackgroundMusic;
        _soundVolume = settings.SoundVolume;
        _showExpectedValue = settings.ShowExpectedValueToHost;
        _isBarrelStyle = settings.CaseVisualStyle == CaseVisualStyle.BourbonBarrel;
        _isBriefcaseStyle = !IsBarrelStyle;
        _sound.IsEnabled = _isSoundEnabled;
        _sound.IsBgmEnabled = _isBgmEnabled;
        _sound.Volume = _soundVolume;
        _engine.DramaticProveoutOffers = settings.DramaticProveoutOffers;
        _engine.OfferRoundingStep = settings.OfferRoundingStep;

        // The badge timer updates the audience banner without an engine change
        _audienceVm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AudienceDisplayViewModel.StatusBanner))
            {
                PhaseBanner = _audienceVm.StatusBanner;
            }
            else if (e.PropertyName is nameof(AudienceDisplayViewModel.IsRevealAnimationVisible)
                     or nameof(AudienceDisplayViewModel.IsAwaitingBadgeClear))
            {
                UpdatePostGameCaseRevealButtons();
            }
        };
        _audienceVm.CaseRevealTimelineFinished += (_, _) => UpdatePostGameCaseRevealButtons();

        _engine.StateChanged += (_, _) => RefreshFromEngine();
        _engine.CaseOpened += (_, args) =>
        {
            _audienceVm.StartCaseReveal(args, _sound);
            UpdatePostGameCaseRevealButtons();
        };

        ReloadPresets();
        RefreshFromEngine();
    }

    public void ApplySettings(DealSettings settings)
    {
        _settings = settings;
        SuspenseModeEnabled = settings.SuspenseRevealMode;
        IsSoundEnabled = settings.EnableSoundEffects;
        IsBgmEnabled = settings.EnableBackgroundMusic;
        SoundVolume = settings.SoundVolume;
        ShowExpectedValue = settings.ShowExpectedValueToHost;
        IsBarrelStyle = settings.CaseVisualStyle == CaseVisualStyle.BourbonBarrel;
        IsBriefcaseStyle = !IsBarrelStyle;
        _engine.BankerPersonality = settings.BankerPersonality;
        _engine.DramaticProveoutOffers = settings.DramaticProveoutOffers;
        _engine.OfferRoundingStep = settings.OfferRoundingStep;
        _engine.HostName = settings.HostName;
        _engine.VenueName = settings.VenueName;
        _audienceVm.SyncFromEngine(_engine, _settings, SelectedSceneOverride, SelectedPreset);
        if (_settings.BadgeRemovalMode == BadgeRemovalMode.Automatic && _audienceVm.IsManualBadgeClearMode && _audienceVm.IsAwaitingBadgeClear)
        {
            _audienceVm.ClearPendingBadgeNow();
        }
        RefreshFromEngine();
    }

    partial void OnSelectedPresetChanged(PrizeBoardPreset? value)
    {
        _audienceVm.SyncFromEngine(_engine, _settings, SelectedSceneOverride, value);
    }

    public void ReloadPresets(long? preferredPresetId = null)
    {
        long targetId = preferredPresetId ?? SelectedPreset?.Id ?? _settings.ActivePresetId;
        var presets = _db.GetAllPresets();
        AvailablePresets.Clear();
        foreach (var p in presets) AvailablePresets.Add(p);

        SelectedPreset = AvailablePresets.FirstOrDefault(p => p.Id == targetId)
            ?? AvailablePresets.FirstOrDefault(p => p.IsDefault)
            ?? AvailablePresets.FirstOrDefault();
    }

    partial void OnIsSoundEnabledChanged(bool value)
    {
        _sound.IsEnabled = value;
        _settings.EnableSoundEffects = value;
        _db.SaveSettings(_settings);
    }

    partial void OnIsBgmEnabledChanged(bool value)
    {
        _sound.IsBgmEnabled = value;
        _settings.EnableBackgroundMusic = value;
        _db.SaveSettings(_settings);
    }

    partial void OnSoundVolumeChanged(double value)
    {
        _sound.Volume = value;
        _settings.SoundVolume = value;

        // Persist after the slider settles instead of writing on every tick
        _volumeSaveTimer ??= new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _volumeSaveTimer.Tick -= OnVolumeSaveTick;
        _volumeSaveTimer.Tick += OnVolumeSaveTick;
        _volumeSaveTimer.Stop();
        _volumeSaveTimer.Start();
    }

    private System.Windows.Threading.DispatcherTimer? _volumeSaveTimer;

    private void OnVolumeSaveTick(object? sender, EventArgs e)
    {
        _volumeSaveTimer?.Stop();
        try { _db.SaveSettings(_settings); } catch { }
    }

    partial void OnSuspenseModeEnabledChanged(bool value)
    {
        _settings.SuspenseRevealMode = value;
        _db.SaveSettings(_settings);
        if (!value && _engine.Phase == GamePhase.CaseStaged)
        {
            if (_engine.RevealStagedCase())
            {
                AutoSaveIfEnabled();
            }
        }
    }

    partial void OnSelectedSceneOverrideChanged(AudienceSceneMode value)
    {
        if (value == AudienceSceneMode.Blackout)
        {
            _audienceVm.CancelCaseReveal();
            _audienceVm.CancelOpeningIntro(_sound);
        }
        _audienceVm.SyncFromEngine(_engine, _settings, value, SelectedPreset);
        _sound.SyncGameAudioState(_engine.Phase, _audienceVm.EffectiveScene, _audienceVm.IsOpeningIntroVisible);
        _aiTelemetry?.WriteProgress(_engine);
        _recovery?.SaveCheckpoint(_engine, value, isCleanExit: false);
        _notify($"Audience display scene set to: {value}");
    }

    partial void OnContestantNameChanged(string value)
    {
        // Once a game has a result, the name box belongs to the next player
        if (_engine.Outcome != GameOutcome.InProgress) return;

        _engine.ContestantName = NameFormatting.ProperCase(value?.Trim() ?? string.Empty);
        _audienceVm.SyncFromEngine(_engine, _settings, SelectedSceneOverride, SelectedPreset);
        _recovery?.SaveCheckpoint(_engine, SelectedSceneOverride, isCleanExit: false);
        _aiTelemetry?.WriteProgress(_engine);
    }

    public void NormalizeContestantName()
    {
        string formatted = NameFormatting.ProperCase(ContestantName?.Trim() ?? string.Empty);
        if (!string.Equals(ContestantName, formatted, StringComparison.Ordinal))
        {
            ContestantName = formatted;
        }
    }

    partial void OnGameNotesChanged(string value)
    {
        _engine.Notes = value;
        _recovery?.SaveCheckpoint(_engine, SelectedSceneOverride, isCleanExit: false);
        _aiTelemetry?.WriteProgress(_engine);
    }

    [RelayCommand(CanExecute = nameof(HasContestantName))]
    public void StartNewGame()
    {
        if (string.IsNullOrWhiteSpace(ContestantName))
        {
            _notify("⚠️ Please enter or draw a Contestant Name before starting a new game.");
            return;
        }

        var preset = SelectedPreset ?? _db.GetActiveDefaultPreset();
        if (preset == null)
        {
            _notify("No prize board preset found.");
            return;
        }

        if (IsGameInProgress() && MessageBox.Show(
                "A game is still in progress. Start a new game and discard it?",
                "Deal or No Deal", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        _settings.ActivePresetId = preset.Id;
        _db.SaveSettings(_settings);

        NormalizeContestantName();
        _aiTelemetry?.PurgeExpiredFiles(AiTelemetryService.DefaultRetentionDays);
        _audienceVm.CancelCaseReveal();
        _audienceVm.CancelOpeningIntro(_sound);
        SelectedSceneOverride = AudienceSceneMode.Auto;
        _aiTelemetry?.WriteProgress(_engine, isFinal: _engine.Outcome != GameOutcome.InProgress);
        _engine.StartNewGame(
            preset,
            ContestantName,
            _settings.HostName,
            _settings.VenueName,
            _settings.BankerPersonality);
        _engine.DramaticProveoutOffers = _settings.DramaticProveoutOffers;

        string topPrizeFormatted = CurrencyFormatter.Format(preset.TopPrize, _engine.CurrencySymbol);
        _audienceVm.StartOpeningIntro(_engine.ContestantName, topPrizeFormatted, _settings.HostName, _sound);

        _notify($"Started new {preset.CaseCount}-case game ({preset.Name}). Opening Screen held on Audience TV — click 'Release Opening Screen' (or pick a case) when ready!");
        AutoSaveIfEnabled();
    }

    public void LaunchWithPreset(PrizeBoardPreset preset)
    {
        ReloadPresets(preset.Id);
        SelectedPreset = AvailablePresets.FirstOrDefault(p => p.Id == preset.Id) ?? preset;
        if (string.IsNullOrWhiteSpace(ContestantName))
        {
            _notify($"Selected prize board '{SelectedPreset.Name}' — enter or draw a Contestant Name and click '🚀 New Game' to begin.");
            return;
        }
        StartNewGame();
    }

    public void LoadSavedGame(SavedGameRecord record)
    {
        var snap = DealGameEngine.DeserializeSnapshot(record.SnapshotJson);
        if (snap == null)
        {
            _notify("Unable to read saved game snapshot.");
            return;
        }

        if (IsGameInProgress() && _engine.SavedGameId != record.Id && MessageBox.Show(
                "A game is still in progress. Load the saved game and replace it?",
                "Deal or No Deal", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        _audienceVm.CancelCaseReveal();
        _audienceVm.CancelOpeningIntro(_sound);
        snap.SavedGameId = record.Id;
        SelectedSceneOverride = AudienceSceneMode.Auto;
        _aiTelemetry?.WriteProgress(_engine, isFinal: _engine.Outcome != GameOutcome.InProgress);
        _engine.RestoreFromSnapshot(snap);
        // Set the boxes after the restore so they can't write onto the game being replaced
        ContestantName = snap.ContestantName;
        GameNotes = snap.Notes;
        _notify($"Loaded game '{record.SaveTitle}' ({record.OutcomeLabel}).");
    }

    public void RestoreFromRecoveryCheckpoint(RecoveryCheckpoint checkpoint)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        _audienceVm.CancelCaseReveal();
        _audienceVm.CancelOpeningIntro(_sound);
        SelectedSceneOverride = checkpoint.SceneOverride;
        _engine.RestoreFromSnapshot(checkpoint.Snapshot);
        ContestantName = checkpoint.Snapshot.ContestantName;
        GameNotes = checkpoint.Snapshot.Notes;
        AutoSaveIfEnabled();
        _notify($"⚡ Restored game right where you left off (Round {_engine.CurrentRound}, {_engine.UnopenedCasesCount}/{_engine.Cases.Count} cases left).");
    }

    public void FlushOnCleanExit()
    {
        if (_engine.Cases.Count > 0 && (_recovery?.IsRecoverablePhase(_engine.Phase) ?? false))
        {
            AutoSaveIfEnabled();
            _recovery?.SaveCheckpoint(_engine, SelectedSceneOverride, isCleanExit: true);
        }
        else
        {
            _recovery?.ClearCheckpoint();
        }

        // Make sure the last queued background checkpoint and AI telemetry write are on disk before the process exits
        _recovery?.WaitForPendingWrites();
        _aiTelemetry?.WaitForPendingWrites();
    }

    /// <summary>
    /// Stores an interrupted game in History &amp; Saves (used when the host declines to restore it), so
    /// declining never loses the game even when auto-save is off. Does not touch the live engine.
    /// </summary>
    public void ArchiveRecoveryCheckpoint(RecoveryCheckpoint checkpoint)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        try
        {
            var temp = new DealGameEngine();
            temp.RestoreFromSnapshot(checkpoint.Snapshot);
            var record = temp.BuildSavedGameRecord();
            // SaveGame inserts a new row if the original record no longer exists
            long savedId = _db.SaveGame(record);
            temp.SavedGameId = savedId;
            _aiTelemetry?.WriteProgress(temp);
        }
        catch (Exception ex)
        {
            Globals.LogError("DealOrNoDeal", "GameHostViewModel.ArchiveRecoveryCheckpoint", ex);
        }
    }

    [RelayCommand]
    private void ClickBriefcase(BriefcaseItem? item)
    {
        if (item == null) return;
        if (_audienceVm.IsOpeningIntroVisible)
        {
            _audienceVm.ReleaseOpeningIntro(_sound, playChooseCaseCue: false);
        }
        if (_engine.InteractWithCase(item.CaseNumber, SuspenseModeEnabled))
        {
            AutoSaveIfEnabled();
            return;
        }

        // After Final Two, once the contestant's chosen case reveal has finished, allow clicking the last remaining case too
        if (CanRevealRemainingFinalCase && _engine.InteractWithCaseAtGameOver(item.CaseNumber))
        {
            SaveGameNow();
            var opened = _engine.LastRevealedCaseNumber.HasValue
                ? _engine.Cases.FirstOrDefault(c => c.CaseNumber == _engine.LastRevealedCaseNumber.Value)
                : null;
            if (opened != null)
            {
                _notify($"Opened last remaining Case #{opened.CaseNumber} — it held {CurrencyFormatter.FormatWithLabel(opened.Amount, opened.CustomLabel, _engine.CurrencySymbol)}!");
            }
        }
    }

    [RelayCommand]
    private void RevealStagedCase()
    {
        if (_engine.RevealStagedCase())
        {
            AutoSaveIfEnabled();
        }
    }

    [RelayCommand]
    private void CancelStagedCase()
    {
        _engine.CancelStagedCase();
    }

    [RelayCommand]
    private void SkipRevealAnimation()
    {
        _audienceVm.SkipCaseReveal(_sound);
    }

    [RelayCommand]
    private void ClearPendingBadge()
    {
        if (_audienceVm.ClearPendingBadgeNow())
        {
            _notify("Cleared opened dollar badge from Prize Board.");
        }
    }

    [RelayCommand]
    private void ClickPrizeSlot(PrizeSlot? slot)
    {
        if (slot is { IsPendingElimination: true } && _audienceVm.ClearPendingBadgeNow())
        {
            _notify($"Cleared {slot.DisplayText} badge from Prize Board.");
        }
    }

    [RelayCommand]
    private void ReleaseOpeningScreen()
    {
        _audienceVm.ReleaseOpeningIntro(_sound, playChooseCaseCue: _engine.Phase == GamePhase.SelectContestantCase);
        _sound.SyncGameAudioState(_engine.Phase, _audienceVm.EffectiveScene, _audienceVm.IsOpeningIntroVisible);
        _aiTelemetry?.WriteProgress(_engine);
        _notify("Fading out Opening Screen to live Game Board...");
    }

    [RelayCommand]
    private void SkipOpeningIntro() => ReleaseOpeningScreen();

    [RelayCommand]
    private void TogglePhotoBackdrop()
    {
        _audienceVm.ReleaseOpeningIntro(_sound);
        if (SelectedSceneOverride == AudienceSceneMode.PhotoBackdrop)
        {
            SelectedSceneOverride = AudienceSceneMode.Auto;
        }
        else
        {
            SelectedSceneOverride = AudienceSceneMode.PhotoBackdrop;
        }
    }

    [RelayCommand]
    private void TriggerBankerCallNow()
    {
        // A still-lit badge would otherwise hold the TV on the Game Board while the phone rings
        _audienceVm.CancelCaseReveal();
        if (_engine.TriggerBankerCallNow())
        {
            _notify("Banker phone ringing on Audience Display! Adjust offer and click Show Offer.");
            AutoSaveIfEnabled();
        }
    }

    [RelayCommand]
    private void ShowBankerOffer()
    {
        // Also cancels the short post-clear pause, so its delayed Banker ring can't play over the offer
        _audienceVm.CancelCaseReveal();
        decimal? overrideAmt = TryParseDecimal(CustomOfferInput);
        if (_engine.PresentBankerOffer(overrideAmt, BankerMessageInput))
        {
            CustomOfferInput = (_engine.CurrentBankerOffer ?? 0m).ToString("F2", CultureInfo.InvariantCulture);
            _notify($"Banker Offer displayed: {CurrencyFormatter.FormatOffer(_engine.CurrentBankerOffer ?? 0m, _engine.CurrencySymbol)}");
            AutoSaveIfEnabled();
        }
    }

    [RelayCommand]
    private void NudgeOfferDown()
    {
        decimal minFloor = Math.Max(0m, _engine.MinRemainingAmount);
        decimal current = TryParseDecimal(CustomOfferInput) ?? _engine.SuggestedBankerOffer ?? minFloor;
        decimal nudged = Math.Max(minFloor, ToVenueStep(BankerEngine.RoundForShow(current * 0.90m, _engine.BoardTopPrize)));
        // A 10% nudge can round back to the same number, so always move at least one step
        if (nudged >= current) nudged = Math.Max(minFloor, current - _engine.OfferRoundingStep);
        CustomOfferInput = nudged.ToString("F2", CultureInfo.InvariantCulture);
    }

    [RelayCommand]
    private void NudgeOfferUp()
    {
        decimal current = TryParseDecimal(CustomOfferInput) ?? _engine.SuggestedBankerOffer ?? 0m;
        decimal nudged = ToVenueStep(BankerEngine.RoundForShow(current * 1.10m, _engine.BoardTopPrize));
        if (nudged <= current) nudged = current + _engine.OfferRoundingStep;
        CustomOfferInput = nudged.ToString("F2", CultureInfo.InvariantCulture);
    }

    [RelayCommand]
    private void MatchExpectedValueOffer()
    {
        decimal evRounded = ToVenueStep(BankerEngine.RoundForShow(_engine.CurrentExpectedValue, _engine.BoardTopPrize));
        CustomOfferInput = evRounded.ToString("F2", CultureInfo.InvariantCulture);
    }

    private decimal ToVenueStep(decimal amount) =>
        BankerEngine.RoundToStep(amount, _engine.OfferRoundingStep, Math.Max(0m, _engine.MinRemainingAmount), decimal.MaxValue);

    [RelayCommand]
    private void ReplayBankerRing() => _sound.PlayBankerRing();

    [RelayCommand]
    private void BackToBoard()
    {
        if (SelectedSceneOverride == AudienceSceneMode.GameBoard)
        {
            SelectedSceneOverride = AudienceSceneMode.Auto;
            return;
        }
        _audienceVm.CancelCaseReveal();
        _sound.StopBankerRing();
        SetSceneMode(nameof(AudienceSceneMode.GameBoard));
    }

    [RelayCommand]
    private void AcceptDeal()
    {
        if (_engine.AcceptDeal())
        {
            SaveGameNow();
            _notify($"DEAL! Contestant won {CurrencyFormatter.FormatOffer(_engine.FinalPayout ?? 0m, _engine.CurrencySymbol)}! Saved to history.");
        }
    }

    [RelayCommand]
    private void RejectDeal()
    {
        if (_engine.RejectDeal(_settings.AllowSwapAtFinalTwo))
        {
            if (_engine.Phase == GamePhase.GameOver)
            {
                SaveGameNow();
            }
            else
            {
                AutoSaveIfEnabled();
            }
            _notify("NO DEAL! Game continues!");
        }
    }

    [RelayCommand]
    private void KeepContestantCase()
    {
        if (_engine.ResolveFinalTwo(swapCase: false))
        {
            SaveGameNow();
            _notify($"Kept Case #{_engine.ContestantCaseNumber}! Won {CurrencyFormatter.Format(_engine.FinalPayout ?? 0m, _engine.CurrencySymbol)}!");
        }
    }

    [RelayCommand]
    private void SwapToOtherCase()
    {
        if (_engine.ResolveFinalTwo(swapCase: true))
        {
            SaveGameNow();
            _notify($"Swapped cases! Won {CurrencyFormatter.Format(_engine.FinalPayout ?? 0m, _engine.CurrencySymbol)}!");
        }
    }

    [RelayCommand]
    private void StartProveout()
    {
        if (_engine.StartProveout())
        {
            SelectedSceneOverride = AudienceSceneMode.Auto;
            AutoSaveIfEnabled();
            _notify("Proveout Mode active — open cases to see what your offers would have been!");
        }
    }

    [RelayCommand]
    private void ShowProveoutOfferNow()
    {
        _audienceVm.CancelCaseReveal();
        decimal? overrideAmt = TryParseDecimal(CustomOfferInput);
        if (_engine.ShowProveoutOfferNow(overrideAmt, BankerMessageInput))
        {
            AutoSaveIfEnabled();
            _notify($"Proveout 'What If?' Offer shown: {CurrencyFormatter.FormatOffer(_engine.CurrentBankerOffer ?? 0m, _engine.CurrencySymbol)}");
        }
    }

    [RelayCommand]
    private void ContinueProveout()
    {
        _audienceVm.CancelCaseReveal();
        if (_engine.ContinueProveout())
        {
            AutoSaveIfEnabled();
            _notify($"Continuing Proveout (Round {_engine.CurrentRound}) — open {_engine.CasesRemainingToOpenThisRound} {(_engine.CasesRemainingToOpenThisRound == 1 ? "case" : "cases")}.");
        }
    }

    [RelayCommand]
    private void RevealContestantCaseNow()
    {
        if (_engine.RevealContestantCaseNow())
        {
            SaveGameNow();
            _notify($"Contestant's Case #{_engine.ContestantCaseNumber} held {CurrencyFormatter.Format(_engine.ContestantCase?.Amount ?? 0m, _engine.CurrencySymbol)}!");
        }
    }

    [RelayCommand]
    private void RevealRemainingFinalCase()
    {
        if (!CanRevealRemainingFinalCase) return;
        if (_engine.RevealRemainingFinalCase())
        {
            SaveGameNow();
            var opened = _engine.LastRevealedCaseNumber.HasValue
                ? _engine.Cases.FirstOrDefault(c => c.CaseNumber == _engine.LastRevealedCaseNumber.Value)
                : null;
            if (opened != null)
            {
                _notify($"Opened last remaining Case #{opened.CaseNumber} — it held {CurrencyFormatter.FormatWithLabel(opened.Amount, opened.CustomLabel, _engine.CurrencySymbol)}!");
            }
        }
    }

    private void UpdatePostGameCaseRevealButtons()
    {
        CanRevealContestantCase = _engine.Phase is GamePhase.GameOver or GamePhase.Proveout or GamePhase.ProveoutOffer
                                  && _engine.Outcome is not (GameOutcome.NoDealKeptCase or GameOutcome.NoDealSwappedCase)
                                  && _engine.ContestantCase != null
                                  && !_engine.ContestantCase.IsOpened;

        var leftover = (_engine.Phase == GamePhase.GameOver
                        && _engine.Outcome is GameOutcome.NoDealKeptCase or GameOutcome.NoDealSwappedCase)
            ? _engine.Cases.FirstOrDefault(c => !c.IsOpened)
            : null;

        bool revealBusy = _audienceVm.IsCaseRevealSequenceActive;
        CanRevealRemainingFinalCase = leftover != null && !revealBusy;
        if (leftover != null)
        {
            RevealRemainingFinalCaseButtonText = leftover.IsContestantCase
                ? $"💼 Open Swapped-Away Case #{leftover.CaseNumber} (See Leftover Prize)"
                : $"💼 Open Last Remaining Case #{leftover.CaseNumber} (See Leftover Prize)";
        }
    }

    [RelayCommand]
    private void SwapManualCases()
    {
        if (int.TryParse(SwapCaseAInput, out int a) && int.TryParse(SwapCaseBInput, out int b))
        {
            if (_engine.SwapCaseAssignmentsBeforeStart(a, b))
            {
                SwapCaseAInput = string.Empty;
                SwapCaseBInput = string.Empty;
                _notify($"Swapped Case #{a} and Case #{b} assignments.");
                AutoSaveIfEnabled();
            }
            else
            {
                _notify("Invalid case numbers for manual swap.");
            }
        }
    }

    [RelayCommand]
    private void UndoLastAction()
    {
        _audienceVm.CancelCaseReveal();
        bool wasFinished = _engine.Outcome != GameOutcome.InProgress;
        if (_engine.Undo())
        {
            // Reopening a finished game: drop any next-player name typed in the meantime
            if (wasFinished && _engine.Outcome == GameOutcome.InProgress)
            {
                ContestantName = _engine.ContestantName;
            }
            _notify("Undid last action.");
            // Keep an already-saved record in step so an undone finish isn't left as "completed"
            if (_settings.AutoSaveInProgress || _engine.SavedGameId.HasValue)
            {
                ForceSaveQuietly();
            }
        }
    }

    [RelayCommand]
    public void SaveGameNow()
    {
        if (_engine.Cases.Count == 0)
        {
            _notify("Start a game before saving.");
            return;
        }

        NormalizeContestantName();
        if (_engine.Outcome == GameOutcome.InProgress) _engine.ContestantName = ContestantName;
        _engine.Notes = GameNotes;
        var record = _engine.BuildSavedGameRecord();
        long id = _db.SaveGame(record);
        _engine.SavedGameId = id;
        _aiTelemetry?.WriteProgress(_engine);
        _onHistoryChanged();
        _notify($"Game saved to database (#{id} • {record.OutcomeLabel}).");
    }

    [RelayCommand]
    private void CopyCaseCheatSheet()
    {
        if (_engine.Cases.Count == 0)
        {
            _notify("Start a game first to generate a Case Packing Cheat Sheet.");
            return;
        }

        string sheet = _engine.GenerateCaseCheatSheet();
        try
        {
            Clipboard.SetText(sheet);
            _notify("Case Packing Cheat Sheet copied to clipboard (for stuffing physical cases/envelopes).");
        }
        catch
        {
            _notify("Could not access Windows clipboard.");
        }
    }

    [RelayCommand]
    private void SetSceneMode(string? modeName)
    {
        if (!Enum.TryParse<AudienceSceneMode>(modeName, out var mode))
        {
            return;
        }

        if (_audienceVm.IsOpeningIntroVisible && mode != AudienceSceneMode.Auto)
        {
            _audienceVm.ReleaseOpeningIntro(_sound);
        }

        if (mode == AudienceSceneMode.Blackout)
        {
            if (SelectedSceneOverride == AudienceSceneMode.Blackout)
            {
                SelectedSceneOverride = _sceneBeforeBlackout;
            }
            else
            {
                _sceneBeforeBlackout = SelectedSceneOverride;
                SelectedSceneOverride = AudienceSceneMode.Blackout;
            }
            return;
        }

        if (mode != AudienceSceneMode.Auto && SelectedSceneOverride == mode)
        {
            SelectedSceneOverride = AudienceSceneMode.Auto;
            return;
        }

        SelectedSceneOverride = mode;
    }

    // Quick DJ Soundboard triggers
    [RelayCommand] private void SfxChooseCase() => _sound.PlayChooseCase();
    [RelayCommand] private void SfxPhoneRing() => _sound.PlayBankerRing();
    [RelayCommand] private void SfxDrumroll() => _sound.PlaySuspenseDrumroll();
    [RelayCommand] private void SfxDeal() => _sound.PlayDealAccepted();
    [RelayCommand] private void SfxFanfare() => _sound.PlayGrandWinner();
    [RelayCommand] private void SfxGroan() => _sound.PlayTopPrizeEliminated();
    [RelayCommand] private void SfxNoDeal() => _sound.PlayNoDeal();
    [RelayCommand] private void SfxStopAll() => _sound.StopAll();

    private void AutoSaveIfEnabled()
    {
        if (!_settings.AutoSaveInProgress) return;
        ForceSaveQuietly();
    }

    private void ForceSaveQuietly()
    {
        if (_engine.Cases.Count == 0) return;
        try
        {
            var record = _engine.BuildSavedGameRecord();
            long id = _db.SaveGame(record);
            _engine.SavedGameId = id;
            _aiTelemetry?.WriteProgress(_engine);
            _onHistoryChanged();
        }
        catch
        {
            // Never interrupt live gameplay on background save hiccup
        }
    }

    private void RefreshFromEngine()
    {
        _audienceVm.SyncFromEngine(_engine, _settings, SelectedSceneOverride, SelectedPreset);
        if (_settings.BadgeRemovalMode == BadgeRemovalMode.Automatic && _audienceVm.IsManualBadgeClearMode && _audienceVm.IsAwaitingBadgeClear)
        {
            _audienceVm.ClearPendingBadgeNow();
        }
        _sound.SyncGameAudioState(_engine.Phase, _audienceVm.EffectiveScene, _audienceVm.IsOpeningIntroVisible);
        _aiTelemetry?.WriteProgress(_engine);

        // The items are shared instances that update in place, so only re-copy when the set itself changed
        MirrorIfChanged(LowSlots, _audienceVm.LowSlots);
        MirrorIfChanged(HighSlots, _audienceVm.HighSlots);
        MirrorIfChanged(Cases, _audienceVm.Cases);

        // Offer records are mutated in place (Decision changes) and aren't observable, so always refresh that small list
        OfferHistory.Clear();
        foreach (var o in _engine.OfferHistory.AsEnumerable().Reverse()) OfferHistory.Add(o);

        // Event log entries are immutable, so skip the rebuild when nothing new was logged
        MirrorIfChanged(EventLog, _engine.EventLog.Take(60).ToList());

        CaseGridColumns = _audienceVm.CaseGridColumns;
        IsGameActive = _engine.Phase != GamePhase.Ready;
        IsGameOver = _engine.Phase == GamePhase.GameOver;
        IsCaseStaged = _engine.Phase == GamePhase.CaseStaged;
        StagedCaseLabel = _engine.StagedCaseNumber.HasValue ? $"CASE #{_engine.StagedCaseNumber}" : string.Empty;
        IsBankerCalling = _engine.Phase == GamePhase.BankerCalling;
        IsBankerOfferActive = _engine.Phase == GamePhase.BankerOffer;
        IsFinalTwoPhase = _engine.Phase == GamePhase.FinalTwoDecision;
        CanUndo = _engine.CanUndo;
        CanTriggerBankerNow = _engine.Phase is GamePhase.OpenCases or GamePhase.CaseStaged or GamePhase.FinalTwoDecision;
        CanStartProveout = _engine.Phase == GamePhase.GameOver && _engine.Outcome == GameOutcome.DealAccepted && _engine.UnopenedCasesCount > 0;
        IsProveoutActive = _engine.Phase is GamePhase.Proveout or GamePhase.ProveoutOffer;
        IsProveoutOfferActive = _engine.Phase == GamePhase.ProveoutOffer;
        CanShowProveoutOfferNow = IsProveoutActive && _engine.UnopenedCasesCount >= 2;
        UpdatePostGameCaseRevealButtons();
        CanManualSwapBeforeStart = _engine.Phase == GamePhase.SelectContestantCase && _engine.OpenedCasesCount == 0;

        ContestantCaseLabel = _engine.ContestantCaseNumber.HasValue
            ? $"#{_engine.ContestantCaseNumber}"
            : "None Yet";

        if (_engine.ContestantCaseNumber.HasValue)
        {
            KeepCaseButtonText = $"💼 KEEP CASE #{_engine.ContestantCaseNumber}";
        }
        if (_engine.FinalOtherCase != null)
        {
            SwapCaseButtonText = $"🔄 SWAP TO CASE #{_engine.FinalOtherCase.CaseNumber}";
        }

        PhaseBanner = _audienceVm.StatusBanner;
        RoundInfo = _engine.Phase == GamePhase.Ready
            ? "No active game"
            : $"Round {_engine.CurrentRound} • {_engine.UnopenedCasesCount}/{_engine.Cases.Count} cases unopened";

        var remainingAmounts = _engine.Cases.Where(c => !c.IsOpened).Select(c => c.Amount).ToList();
        ExpectedValueText = CurrencyFormatter.FormatOffer(_engine.CurrentExpectedValue, _engine.CurrencySymbol);
        TopRemainingText = remainingAmounts.Count > 0
            ? CurrencyFormatter.Format(remainingAmounts.Max(), _engine.CurrencySymbol)
            : "—";
        LowRemainingText = remainingAmounts.Count > 0
            ? CurrencyFormatter.Format(remainingAmounts.Min(), _engine.CurrencySymbol)
            : "—";

        // Always keep live Banker suggestion fresh for DJ reference (including Proveout!)
        if (remainingAmounts.Count > 0 && _engine.Phase is GamePhase.OpenCases or GamePhase.SelectContestantCase or GamePhase.CaseStaged or GamePhase.Proveout)
        {
            var preview = _engine.PreviewBankerOffer();
            SuggestedOfferText = CurrencyFormatter.FormatOffer(preview.SuggestedOffer, _engine.CurrencySymbol);
            CustomOfferInput = preview.SuggestedOffer.ToString("F2", CultureInfo.InvariantCulture);
            BankerMessageInput = preview.SuggestedMessage;
        }
        else if (_engine.SuggestedBankerOffer.HasValue)
        {
            SuggestedOfferText = CurrencyFormatter.FormatOffer(_engine.SuggestedBankerOffer.Value, _engine.CurrencySymbol);
            if (_engine.Phase is GamePhase.BankerCalling or GamePhase.ProveoutOffer)
            {
                CustomOfferInput = (_engine.CurrentBankerOffer ?? _engine.SuggestedBankerOffer.Value).ToString("F2", CultureInfo.InvariantCulture);
                BankerMessageInput = _engine.CurrentBankerMessage;
            }
        }

        ActiveOfferDisplay = _engine.CurrentBankerOffer.HasValue
            ? CurrencyFormatter.FormatOffer(_engine.CurrentBankerOffer.Value, _engine.CurrencySymbol)
            : SuggestedOfferText;

        if (IsProveoutActive)
        {
            string dealTaken = _engine.AcceptedDealAmount.HasValue
                ? CurrencyFormatter.FormatOffer(_engine.AcceptedDealAmount.Value, _engine.CurrencySymbol)
                : "—";
            ProveoutBannerSummary = IsProveoutOfferActive
                ? $"PROVEOUT OFFER SHOWN: {ActiveOfferDisplay}  •  DEAL TAKEN: {dealTaken}"
                : $"PROVEOUT MODE  •  DEAL TAKEN: {dealTaken}  •  NEXT 'WHAT IF?' OFFER: {SuggestedOfferText}";
        }
        else
        {
            ProveoutBannerSummary = string.Empty;
        }

        // Persist atomic disk checkpoint on every state change so sudden power loss never loses a move
        _recovery?.SaveCheckpoint(_engine, SelectedSceneOverride, isCleanExit: false);
    }

    private static void MirrorIfChanged<T>(ObservableCollection<T> target, IList<T> source) where T : class
    {
        if (target.Count == source.Count)
        {
            bool same = true;
            for (int i = 0; i < source.Count; i++)
            {
                if (!ReferenceEquals(target[i], source[i])) { same = false; break; }
            }
            if (same) return;
        }

        target.Clear();
        foreach (var item in source) target.Add(item);
    }

    private bool IsGameInProgress() =>
        _engine.Cases.Count > 0 && _engine.Phase != GamePhase.GameOver && _engine.Phase != GamePhase.Ready
        && !(_settings.AutoSaveInProgress && _engine.SavedGameId.HasValue);

    private static decimal? TryParseDecimal(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string cleaned = raw.Replace("$", "").Replace(",", "").Replace("£", "").Replace("€", "").Trim();
        return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal val) ? val : null;
    }
}
