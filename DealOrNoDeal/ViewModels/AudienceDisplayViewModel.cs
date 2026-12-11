// Edited on Dec 11, 2026 @ 08:23:00 -> Keep FinalResult Subtext spoiler-free until leftover case is opened; track IsCaseRevealSequenceActive
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using Lyracist.Shared;

namespace DealOrNoDeal.ViewModels;

public partial class AudienceDisplayViewModel : ObservableObject
{
    private CancellationTokenSource? _revealCts;
    private CancellationTokenSource? _introFadeCts;
    private CaseRevealEventArgs? _pendingReveal;
    private TaskCompletionSource<bool>? _pendingBadgeClearTcs;
    private decimal? _pendingEliminationAmount;
    private bool _holdBoardForBadgeClear;
    private int _badgeClearDelayMs = 2400;
    private bool _hasExplicitBadgeClearDelayOverride;
    private DealGameEngine? _lastEngine;
    private DealSettings? _lastSettings;
    private PrizeBoardPreset? _lastPreset;
    private string _cachedLogoPath = string.Empty;
    private long _cachedLogoTicks = -1;
    private BitmapImage? _cachedLogoBitmap;
    private string _cachedLogoDataUri = string.Empty;

    public int RevealOpenSoundDelayMs { get; set; } = 840;
    public int RevealOverlayHoldMs { get; set; } = 3250;
    public int BadgeClearDelayMs
    {
        get => _hasExplicitBadgeClearDelayOverride
            ? _badgeClearDelayMs
            : (int)Math.Round(Math.Clamp(_lastSettings?.BadgeAutoRemoveSeconds ?? 2.5, 0.0, 15.0) * 1000.0);
        set
        {
            _badgeClearDelayMs = Math.Max(0, value);
            _hasExplicitBadgeClearDelayOverride = true;
        }
    }
    public int PostBadgeClearSceneHoldMs { get; set; } = 900;
    public int OpeningIntroFadeOutMs { get; set; } = 1150;

    public event EventHandler<CaseRevealEventArgs>? CaseRevealStarted;
    public event EventHandler? CaseRevealCancelled;
    public event EventHandler? CaseRevealTimelineFinished;

    public bool IsCaseRevealSequenceActive =>
        IsRevealAnimationVisible || IsAwaitingBadgeClear || _holdBoardForBadgeClear || _pendingReveal != null;
    public event EventHandler? OpeningIntroStarted;
    public event EventHandler<int>? OpeningIntroFadeOutStarted;
    public event EventHandler? OpeningIntroCancelled;
    public event EventHandler? PhotoBackdropActivated;

    public ObservableCollection<PrizeSlot> LowSlots { get; } = [];
    public ObservableCollection<PrizeSlot> HighSlots { get; } = [];
    public ObservableCollection<BriefcaseItem> Cases { get; } = [];
    public ObservableCollection<AudienceOfferBadge> PreviousOffers { get; } = [];

    [ObservableProperty]
    private bool _hasPreviousOffers;

    [ObservableProperty]
    private AudienceSceneMode _sceneOverride = AudienceSceneMode.Auto;

    [ObservableProperty]
    private AudienceSceneMode _effectiveScene = AudienceSceneMode.TitleScreen;

    [ObservableProperty]
    private string _welcomeTitle = "DEAL OR NO DEAL";

    [ObservableProperty]
    private string _welcomeSubtitle = "Pick Your Case • Beat The Banker";

    [ObservableProperty]
    private string _venueName = string.Empty;

    [ObservableProperty]
    private bool _isVenueBrandingEnabled = true;

    [ObservableProperty]
    private string _venueTagline = string.Empty;

    [ObservableProperty]
    private string _venueBrandAccentHex = "#F59E0B";

    [ObservableProperty]
    private BitmapImage? _venueLogoImage;

    [ObservableProperty]
    private string _venueLogoDataUri = string.Empty;

    [ObservableProperty]
    private bool _showVenueLogo;

    [ObservableProperty]
    private bool _showBoardVenueTagline;

    [ObservableProperty]
    private bool _showBoardDefaultFooter = true;

    [ObservableProperty]
    private bool _showFinalResultVenueBrand;

    [ObservableProperty]
    private string _preGameEditionBadge = "💼 LIVE GAME SHOW EDITION";

    [ObservableProperty]
    private string _preGameHostLine = string.Empty;

    [ObservableProperty]
    private string _preGameVenueLine = string.Empty;

    [ObservableProperty]
    private string _preGameTopPrizeLabel = "TOP PRIZE";

    [ObservableProperty]
    private string _preGameTopPrizeFormatted = "$1,000,000";

    [ObservableProperty]
    private string _preGamePromoMessage = string.Empty;

    [ObservableProperty]
    private bool _showPreGameVenueLine;

    [ObservableProperty]
    private bool _showPreGameHostLine;

    [ObservableProperty]
    private bool _showPreGameTopPrizeBlock = true;

    [ObservableProperty]
    private bool _showPreGamePromoLine;

    [ObservableProperty]
    private string _contestantName = string.Empty;

    [ObservableProperty]
    private string _statusBanner = "READY TO PLAY";

    [ObservableProperty]
    private string _lastRevealBanner = string.Empty;

    [ObservableProperty]
    private int? _contestantCaseNumber;

    [ObservableProperty]
    private int? _stagedCaseNumber;

    [ObservableProperty]
    private int? _finalOtherCaseNumber;

    [ObservableProperty]
    private string _formattedBankerOffer = "$0";

    [ObservableProperty]
    private string _bankerMessage = string.Empty;

    [ObservableProperty]
    private string _resultHeadline = "GAME OVER";

    [ObservableProperty]
    private string _formattedFinalPayout = "$0";

    [ObservableProperty]
    private string _resultSubtext = string.Empty;

    [ObservableProperty]
    private bool _isTitleScreenVisible = true;

    [ObservableProperty]
    private bool _isBankerCallingVisible;

    [ObservableProperty]
    private bool _isBankerOfferVisible;

    [ObservableProperty]
    private bool _isProveoutOfferVisible;

    [ObservableProperty]
    private string _proveoutDealTakenText = string.Empty;

    [ObservableProperty]
    private string _proveoutComparisonText = string.Empty;

    [ObservableProperty]
    private string _proveoutComparisonColor = "#FDE047";

    [ObservableProperty]
    private bool _isFinalTwoVisible;

    [ObservableProperty]
    private bool _isFinalResultVisible;

    [ObservableProperty]
    private bool _isBlackoutVisible;

    [ObservableProperty]
    private bool _isContestantDrawVisible;

    [ObservableProperty]
    private bool _isDrawSpinning;

    [ObservableProperty]
    private bool _isDrawWinnerSelected;

    [ObservableProperty]
    private string _drawStatusBadge = "🎟️ CONTESTANT DRAW";

    [ObservableProperty]
    private string _drawPrevName = string.Empty;

    [ObservableProperty]
    private string _drawCurrentName = "SCAN TO ENTER!";

    [ObservableProperty]
    private string _drawNextName = string.Empty;

    [ObservableProperty]
    private string _drawSubtitle = string.Empty;

    [ObservableProperty]
    private string _drawThinkingPhaseText = string.Empty;

    [ObservableProperty]
    private string _drawTelemetryText = string.Empty;

    [ObservableProperty]
    private double _drawProgressPercent;

    [ObservableProperty]
    private bool _drawChasePhase;

    [ObservableProperty]
    private bool _drawChasePhaseInverse = true;

    [ObservableProperty]
    private string _drawAccentHex = "#F59E0B";

    [ObservableProperty]
    private double _drawBarrelTiltAngle;

    [ObservableProperty]
    private double _drawBar1 = 18;

    [ObservableProperty]
    private double _drawBar2 = 34;

    [ObservableProperty]
    private double _drawBar3 = 52;

    [ObservableProperty]
    private double _drawBar4 = 28;

    [ObservableProperty]
    private double _drawBar5 = 60;

    [ObservableProperty]
    private double _drawBar6 = 40;

    [ObservableProperty]
    private double _drawBar7 = 24;

    [ObservableProperty]
    private double _drawBar8 = 46;

    [ObservableProperty]
    private int _drawApplicantCount;

    [ObservableProperty]
    private string _joinApplyUrl = string.Empty;

    [ObservableProperty]
    private string _joinQrDataUri = string.Empty;

    [ObservableProperty]
    private BitmapImage? _joinQrImage;

    [ObservableProperty]
    private bool _showJoinQrCard;

    [ObservableProperty]
    private bool _showSymmetricRightBarrel = true;

    [ObservableProperty]
    private bool _showDrawQrCard;

    [ObservableProperty]
    private string _drawEntriesBadgeText = "0 PLAYERS ENTERED";

    [ObservableProperty]
    private bool _isBarrelStyle;

    [ObservableProperty]
    private bool _isBriefcaseStyle = true;

    [ObservableProperty]
    private bool _isStagedBannerVisible;

    [ObservableProperty]
    private string _stagedBannerText = string.Empty;

    [ObservableProperty]
    private int _caseGridColumns = 6;

    [ObservableProperty]
    private int _titleCaseNumber = 26;

    // Animated briefcase opening overlay properties
    [ObservableProperty]
    private bool _isRevealAnimationVisible;

    [ObservableProperty]
    private int _revealSequenceId;

    [ObservableProperty]
    private int _revealCaseNumber;

    [ObservableProperty]
    private string _revealFormattedAmount = string.Empty;

    [ObservableProperty]
    private string _revealCustomLabel = string.Empty;

    [ObservableProperty]
    private bool _revealHasCustomLabel;

    [ObservableProperty]
    private string _revealMoodText = string.Empty;

    [ObservableProperty]
    private string _revealAccentHex = "#38BDF8";

    [ObservableProperty]
    private string _revealGlowHex = "#2563EB";

    [ObservableProperty]
    private bool _revealIsHighTier;

    [ObservableProperty]
    private bool _revealIsContestantCase;

    [ObservableProperty]
    private double _revealBackdropOpacity = 0.55;

    [ObservableProperty]
    private bool _isAwaitingBadgeClear;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PendingBadgeBannerSubtext))]
    private bool _isManualBadgeClearMode;

    [ObservableProperty]
    private string _pendingBadgeBannerTitle = string.Empty;

    public string PendingBadgeBannerSubtext => IsManualBadgeClearMode
        ? "Manual mode — click 'Remove Dollar Badge' (or click the highlighted amount on the Prize Board) when ready!"
        : "Auto-removing from Prize Board shortly — or click to remove immediately.";

    // Animated Opening Screen Intro overlay properties (triggered when New Game is clicked; stays on screen until released by host)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowReleaseOpeningBanner))]
    private bool _isOpeningIntroVisible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowReleaseOpeningBanner))]
    private bool _isOpeningIntroFadingOut;

    public bool ShowReleaseOpeningBanner => IsOpeningIntroVisible && !IsOpeningIntroFadingOut;

    [ObservableProperty]
    private int _openingIntroSequenceId;

    [ObservableProperty]
    private string _openingIntroSubtitle = string.Empty;

    [ObservableProperty]
    private string _openingIntroHostLine = string.Empty;

    [ObservableProperty]
    private bool _showOpeningIntroHostLine;

    // End-of-Game Winner Photo Backdrop scene properties
    [ObservableProperty]
    private bool _isPhotoBackdropVisible;

    [ObservableProperty]
    private string _photoWinnerName = "CONGRATULATIONS!";

    [ObservableProperty]
    private string _photoAmountWon = "$0.00";

    [ObservableProperty]
    private string _photoHostLine = string.Empty;

    [ObservableProperty]
    private bool _showPhotoHostLine;

    public void StartOpeningIntro(string contestantName, string topPrizeFormatted, string hostName, IDealSoundService? sound)
    {
        CancelIntroFadeTimer();
        IsOpeningIntroFadingOut = false;
        sound?.StopOpeningIntro();

        string cleanName = contestantName?.Trim() ?? string.Empty;
        string cleanPrize = string.IsNullOrWhiteSpace(topPrizeFormatted) ? string.Empty : $"  •  TOP PRIZE {topPrizeFormatted}";
        OpeningIntroSubtitle = !string.IsNullOrWhiteSpace(cleanName)
            ? $"NOW PLAYING: {cleanName.ToUpperInvariant()}{cleanPrize}"
            : $"PICK YOUR PERSONAL CASE{cleanPrize}";

        string cleanHost = hostName?.Trim() ?? string.Empty;
        OpeningIntroHostLine = !string.IsNullOrWhiteSpace(cleanHost)
            ? $"🎙️ HOSTED BY  {cleanHost}"
            : string.Empty;
        ShowOpeningIntroHostLine = !string.IsNullOrWhiteSpace(OpeningIntroHostLine);

        OpeningIntroSequenceId++;
        IsOpeningIntroVisible = true;
        OpeningIntroStarted?.Invoke(this, EventArgs.Empty);
        SyncAudioIfAvailable(sound);
        sound?.PlayOpeningIntro();
    }

    public void ReleaseOpeningIntro(IDealSoundService? sound = null, bool playChooseCaseCue = false)
    {
        if (!IsOpeningIntroVisible || IsOpeningIntroFadingOut)
        {
            return;
        }

        int fadeMs = Math.Max(0, OpeningIntroFadeOutMs);
        if (fadeMs == 0)
        {
            CancelOpeningIntro(sound);
            if (playChooseCaseCue && _lastEngine?.Phase == GamePhase.SelectContestantCase)
            {
                sound?.PlayChooseCase();
            }
            SyncAudioIfAvailable(sound);
            return;
        }

        CancelIntroFadeTimer();
        IsOpeningIntroFadingOut = true;
        sound?.FadeOutOpeningIntro(fadeMs);
        OpeningIntroFadeOutStarted?.Invoke(this, fadeMs);

        var cts = new CancellationTokenSource();
        _introFadeCts = cts;
        _ = CompleteOpeningIntroFadeAsync(fadeMs, sound, playChooseCaseCue, cts.Token);
    }

    public void CancelOpeningIntro(IDealSoundService? sound = null)
    {
        CancelIntroFadeTimer();
        bool wasVisible = IsOpeningIntroVisible;
        IsOpeningIntroFadingOut = false;
        IsOpeningIntroVisible = false;
        sound?.StopOpeningIntro();
        SyncAudioIfAvailable(sound);
        if (wasVisible)
        {
            OpeningIntroCancelled?.Invoke(this, EventArgs.Empty);
        }
    }

    private void CancelIntroFadeTimer()
    {
        if (_introFadeCts != null)
        {
            try { _introFadeCts.Cancel(); } catch { }
            _introFadeCts.Dispose();
            _introFadeCts = null;
        }
    }

    private async Task CompleteOpeningIntroFadeAsync(int fadeMs, IDealSoundService? sound, bool playChooseCaseCue, CancellationToken token)
    {
        try
        {
            await Task.Delay(fadeMs, token);
            RunOnUi(() =>
            {
                if (token.IsCancellationRequested) return;
                IsOpeningIntroFadingOut = false;
                IsOpeningIntroVisible = false;
                OpeningIntroCancelled?.Invoke(this, EventArgs.Empty);
                if (playChooseCaseCue && _lastEngine?.Phase == GamePhase.SelectContestantCase)
                {
                    sound?.PlayChooseCase();
                }
                SyncAudioIfAvailable(sound);
            });
        }
        catch (OperationCanceledException)
        {
            // Cancelled by New Game or Blackout
        }
    }

    private void SyncAudioIfAvailable(IDealSoundService? sound)
    {
        if (sound != null && _lastEngine != null)
        {
            sound.SyncGameAudioState(_lastEngine.Phase, EffectiveScene, IsOpeningIntroVisible);
        }
    }

    public void StartCaseReveal(CaseRevealEventArgs args, IDealSoundService? sound)
    {
        ArgumentNullException.ThrowIfNull(args);

        CancelCaseReveal(resyncBoard: false);

        _pendingReveal = args;
        _pendingEliminationAmount = args.Amount;
        _holdBoardForBadgeClear = true;

        RevealCaseNumber = args.CaseNumber;
        RevealFormattedAmount = CurrencyFormatter.Format(args.Amount, args.CurrencySymbol);
        RevealCustomLabel = args.CustomLabel?.Trim() ?? string.Empty;
        RevealHasCustomLabel = !string.IsNullOrWhiteSpace(RevealCustomLabel);
        RevealIsHighTier = args.Tier == PrizeTier.High;
        RevealIsContestantCase = args.IsContestantCase;

        if (args.IsContestantCase)
        {
            RevealMoodText = "🏆 INSIDE YOUR CASE!";
            RevealAccentHex = "#FDE047";
            RevealGlowHex = "#D97706";
        }
        else if (args.IsTopPrize)
        {
            RevealMoodText = "💔 TOP PRIZE ELIMINATED!";
            RevealAccentHex = "#FCA5A5";
            RevealGlowHex = "#DC2626";
        }
        else if (args.Tier == PrizeTier.High)
        {
            RevealMoodText = "😬 OUCH! BIG MONEY GONE!";
            RevealAccentHex = "#FBBF24";
            RevealGlowHex = "#B45309";
        }
        else
        {
            RevealMoodText = "🎉 GREAT PICK! LOW VALUE GONE!";
            RevealAccentHex = "#6EE7B7";
            RevealGlowHex = "#2563EB";
        }

        RevealSequenceId++;
        IsRevealAnimationVisible = true;
        IsAwaitingBadgeClear = false;
        IsManualBadgeClearMode = _lastSettings?.BadgeRemovalMode == BadgeRemovalMode.ManualByHost;
        PendingBadgeBannerTitle = $"✨ DOLLAR BADGE LIT ON BOARD: CASE #{args.CaseNumber}  →  {RevealFormattedAmount}"
            + (RevealHasCustomLabel ? $" ({RevealCustomLabel})" : string.Empty);
        ResyncCachedState();
        CaseRevealStarted?.Invoke(this, args);

        sound?.PlayCaseLatch();

        var cts = new CancellationTokenSource();
        _revealCts = cts;
        var token = cts.Token;

        _ = RunRevealTimelineAsync(args, sound, token);
    }

    /// <summary>Clears the lit dollar badge. Ignored while the case-opening animation is still on screen.</summary>
    public bool ClearPendingBadgeNow()
    {
        if (IsRevealAnimationVisible)
        {
            return false;
        }

        if (_pendingBadgeClearTcs != null)
        {
            return _pendingBadgeClearTcs.TrySetResult(true);
        }

        if (_pendingEliminationAmount.HasValue)
        {
            CancelCaseReveal(resyncBoard: true);
            return true;
        }

        return false;
    }

    public void CancelCaseReveal() => CancelCaseReveal(resyncBoard: true);

    /// <summary>Jumps past the animation but keeps the sound cue that a round-ending case still owes.</summary>
    public void SkipCaseReveal(IDealSoundService? sound)
    {
        var skipped = _pendingReveal;
        CancelCaseReveal(resyncBoard: true);
        SyncAudioIfAvailable(sound);
        PlayRoundEndCue(skipped, sound);
    }

    private static void PlayRoundEndCue(CaseRevealEventArgs? args, IDealSoundService? sound)
    {
        if (args?.TriggeredBankerCall == true)
        {
            sound?.PlayBankerRing();
        }
        else if (args?.TriggeredProveoutOffer == true)
        {
            sound?.PlayOfferReveal();
        }
    }

    private void CancelCaseReveal(bool resyncBoard)
    {
        if (_revealCts != null)
        {
            try { _revealCts.Cancel(); } catch { }
            _revealCts.Dispose();
            _revealCts = null;
        }
        _pendingBadgeClearTcs = null;
        _pendingReveal = null;
        bool hadPending = _pendingEliminationAmount.HasValue || _holdBoardForBadgeClear;
        _pendingEliminationAmount = null;
        _holdBoardForBadgeClear = false;
        IsRevealAnimationVisible = false;
        IsAwaitingBadgeClear = false;
        CaseRevealCancelled?.Invoke(this, EventArgs.Empty);

        if (resyncBoard && hadPending)
        {
            RunOnUi(ResyncCachedState);
        }
        if (hadPending)
        {
            RunOnUi(() => CaseRevealTimelineFinished?.Invoke(this, EventArgs.Empty));
        }
    }

    private static void RunOnUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(action);
        }
        else
        {
            action();
        }
    }

    private void ResyncCachedState()
    {
        if (_lastEngine != null && _lastSettings != null)
        {
            SyncFromEngine(_lastEngine, _lastSettings, SceneOverride, _lastPreset);
        }
    }

    private async Task RunRevealTimelineAsync(CaseRevealEventArgs args, IDealSoundService? sound, CancellationToken token)
    {
        try
        {
            // 1. Fire the reveal sting at the exact moment the lid finishes opening (~840ms)
            await Task.Delay(Math.Max(0, RevealOpenSoundDelayMs), token);

            if (args.IsContestantCase)
            {
                sound?.PlayGrandWinner();
            }
            else if (args.IsTopPrize)
            {
                sound?.PlayTopPrizeEliminated();
            }
            else if (args.Tier == PrizeTier.High)
            {
                sound?.PlayHighReveal();
            }
            else
            {
                sound?.PlayLowReveal();
            }

            // 2. Hold for full crowd reading & smooth fade-out (~3.25s after lid opens -> 4.09s total), then return to Game Board
            //    while keeping the corresponding side dollar badge LIT!
            await Task.Delay(Math.Max(0, RevealOverlayHoldMs), token);

            var clearTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingBadgeClearTcs = clearTcs;
            bool manualMode = false;

            RunOnUi(() =>
            {
                if (!token.IsCancellationRequested)
                {
                    manualMode = _lastSettings?.BadgeRemovalMode == BadgeRemovalMode.ManualByHost;
                    IsManualBadgeClearMode = manualMode;
                    IsRevealAnimationVisible = false;
                    IsAwaitingBadgeClear = true;
                }
            });

            // 3. Either wait for the configured auto-remove delay (X seconds, or early host click) OR hold indefinitely in Manual mode until host clears it!
            using (token.Register(() => clearTcs.TrySetCanceled(token)))
            {
                if (manualMode)
                {
                    await clearTcs.Task;
                }
                else
                {
                    int autoDelayMs = Math.Max(0, BadgeClearDelayMs);
                    await Task.WhenAny(Task.Delay(autoDelayMs, token), clearTcs.Task);
                    token.ThrowIfCancellationRequested();
                }
            }

            if (ReferenceEquals(_pendingBadgeClearTcs, clearTcs))
            {
                _pendingBadgeClearTcs = null;
            }

            bool hasDeferredSceneTransition = false;
            RunOnUi(() =>
            {
                if (!token.IsCancellationRequested)
                {
                    IsAwaitingBadgeClear = false;
                    _pendingEliminationAmount = null;
                    hasDeferredSceneTransition = args.TriggeredBankerCall
                        || args.TriggeredProveoutOffer
                        || (_lastEngine?.Phase is GamePhase.BankerCalling or GamePhase.ProveoutOffer or GamePhase.GameOver);

                    if (!hasDeferredSceneTransition)
                    {
                        _holdBoardForBadgeClear = false;
                    }

                    ResyncCachedState();
                    SyncAudioIfAvailable(sound);
                    sound?.PlayCaseSelect();
                }
            });

            // 4. If this case ended a round (Banker Calling / Proveout Offer / Game Over), pause briefly on the cleared board
            //    and THEN transition to the overlay and play the Banker ring / offer chime!
            if (hasDeferredSceneTransition && !token.IsCancellationRequested)
            {
                await Task.Delay(Math.Max(0, PostBadgeClearSceneHoldMs), token);
                if (!token.IsCancellationRequested)
                {
                    _pendingReveal = null;
                    RunOnUi(() =>
                    {
                        _holdBoardForBadgeClear = false;
                        ResyncCachedState();
                        SyncAudioIfAvailable(sound);
                        CaseRevealTimelineFinished?.Invoke(this, EventArgs.Empty);
                    });

                    PlayRoundEndCue(args, sound);
                }
            }
            else if (!token.IsCancellationRequested)
            {
                RunOnUi(() =>
                {
                    _pendingReveal = null;
                    CaseRevealTimelineFinished?.Invoke(this, EventArgs.Empty);
                });
            }
        }
        catch (OperationCanceledException)
        {
            // Replaced by next case or cancelled by host
        }
    }

    public void SyncFromEngine(DealGameEngine engine, DealSettings settings, AudienceSceneMode sceneOverride, PrizeBoardPreset? selectedPreset = null)
    {
        _lastEngine = engine;
        _lastSettings = settings;
        _lastPreset = selectedPreset;

        if (engine.Phase is GamePhase.Ready or GamePhase.SelectContestantCase)
        {
            _pendingEliminationAmount = null;
            _holdBoardForBadgeClear = false;
        }

        SceneOverride = sceneOverride;
        IsBarrelStyle = settings.CaseVisualStyle == CaseVisualStyle.BourbonBarrel;
        IsBriefcaseStyle = !IsBarrelStyle;

        WelcomeTitle = string.IsNullOrWhiteSpace(settings.WelcomeTitle) ? "DEAL OR NO DEAL" : settings.WelcomeTitle;
        WelcomeSubtitle = string.IsNullOrWhiteSpace(settings.WelcomeSubtitle) ? "Pick Your Case • Beat The Banker" : settings.WelcomeSubtitle;

        IsVenueBrandingEnabled = settings.EnableVenueBranding;
        VenueBrandAccentHex = NormalizeHexColor(settings.VenueBrandColorHex, "#F59E0B");

        string rawVenue = !string.IsNullOrWhiteSpace(settings.VenueName)
            ? settings.VenueName.Trim()
            : (engine.VenueName?.Trim() ?? string.Empty);

        if (IsVenueBrandingEnabled)
        {
            VenueName = rawVenue;
            VenueTagline = settings.VenueTagline?.Trim() ?? string.Empty;
            var (logoBmp, logoUri) = LoadCachedLogo(settings.VenueLogoPath);
            VenueLogoImage = logoBmp;
            VenueLogoDataUri = logoUri;
        }
        else
        {
            VenueName = string.Empty;
            VenueTagline = string.Empty;
            VenueLogoImage = null;
            VenueLogoDataUri = string.Empty;
        }

        ShowVenueLogo = IsVenueBrandingEnabled && VenueLogoImage != null;
        ShowBoardVenueTagline = IsVenueBrandingEnabled && !string.IsNullOrWhiteSpace(VenueTagline);
        ShowBoardDefaultFooter = !ShowBoardVenueTagline;
        ShowFinalResultVenueBrand = IsVenueBrandingEnabled && (!string.IsNullOrWhiteSpace(VenueName) || ShowVenueLogo);

        ContestantName = NameFormatting.ProperCase(engine.ContestantName?.Trim() ?? string.Empty);

        // Pre-Game Announcement Banner fields (Audience Displays & Smart TV WebCast only)
        PreGameEditionBadge = string.IsNullOrWhiteSpace(settings.PreGameEditionBadge)
            ? "💼 LIVE GAME SHOW EDITION"
            : settings.PreGameEditionBadge.Trim();

        string activeVenue = VenueName?.Trim() ?? string.Empty;
        PreGameVenueLine = string.IsNullOrWhiteSpace(activeVenue) ? string.Empty : $"LIVE AT {activeVenue.ToUpperInvariant()}";
        ShowPreGameVenueLine = IsVenueBrandingEnabled && settings.ShowPreGameVenue && !string.IsNullOrWhiteSpace(activeVenue);

        string activeHosts = !string.IsNullOrWhiteSpace(settings.HostName)
            ? settings.HostName.Trim()
            : (!string.IsNullOrWhiteSpace(engine.HostName) ? engine.HostName.Trim() : "Guest DJ");
        PreGameHostLine = $"HOSTED BY  {activeHosts}";
        ShowPreGameHostLine = settings.ShowPreGameHosts && !string.IsNullOrWhiteSpace(activeHosts);

        decimal topPrizeVal = engine.BoardTopPrize > 0m
            ? engine.BoardTopPrize
            : (selectedPreset?.TopPrize ?? 1000000m);
        string curSym = engine.BoardTopPrize > 0m
            ? engine.CurrencySymbol
            : (selectedPreset?.CurrencySymbol ?? "$");
        PreGameTopPrizeLabel = string.IsNullOrWhiteSpace(settings.PreGameTopPrizeLabel)
            ? "TOP PRIZE"
            : settings.PreGameTopPrizeLabel.Trim().ToUpperInvariant();
        PreGameTopPrizeFormatted = CurrencyFormatter.Format(topPrizeVal, curSym);
        ShowPreGameTopPrizeBlock = settings.ShowPreGameTopPrize && topPrizeVal > 0m;

        PreGamePromoMessage = settings.PreGamePromoMessage?.Trim() ?? string.Empty;
        ShowPreGamePromoLine = !string.IsNullOrWhiteSpace(PreGamePromoMessage);
        ContestantCaseNumber = engine.ContestantCaseNumber;
        StagedCaseNumber = engine.StagedCaseNumber;
        FinalOtherCaseNumber = engine.FinalOtherCase?.CaseNumber;
        RevealBackdropOpacity = Math.Clamp(settings.RevealBackdropOpacity, 0.0, 0.95);

        // Compute nice grid columns for case count
        int total = engine.Cases.Count;
        TitleCaseNumber = total > 0 ? total : selectedPreset?.CaseCount ?? 26;
        CaseGridColumns = total switch
        {
            <= 12 => 4,
            <= 20 => 5,
            _ => 6
        };

        // Sync prize slots (split low / high)
        int half = engine.PrizeSlotDefinitions.Count / 2;
        // Reuse existing items when the board shape is unchanged so bindings update in place (no full visual rebuild per click)
        bool reuseSlots = LowSlots.Count == half && HighSlots.Count == engine.PrizeSlotDefinitions.Count - half;
        if (!reuseSlots)
        {
            LowSlots.Clear();
            HighSlots.Clear();
        }

        // Track how many opened cases match each amount (handles duplicate custom amounts safely).
        // While a case reveal + post-reveal board pause is active (_pendingEliminationAmount), hold back 1 count
        // so that side dollar badge stays LIT on the board until the pause finishes!
        var openedAmountCounts = engine.Cases
            .Where(c => c.IsOpened)
            .GroupBy(c => c.Amount)
            .ToDictionary(g => g.Key, g => g.Count());

        if (_pendingEliminationAmount.HasValue &&
            openedAmountCounts.TryGetValue(_pendingEliminationAmount.Value, out int curPendingCnt) &&
            curPendingCnt > 0)
        {
            openedAmountCounts[_pendingEliminationAmount.Value] = curPendingCnt - 1;
        }

        bool pendingHighlightAssigned = false;
        for (int i = 0; i < engine.PrizeSlotDefinitions.Count; i++)
        {
            var def = engine.PrizeSlotDefinitions[i];
            bool eliminated = false;
            if (openedAmountCounts.TryGetValue(def.Amount, out int cnt) && cnt > 0)
            {
                eliminated = true;
                openedAmountCounts[def.Amount] = cnt - 1;
            }

            bool isPendingElim = false;
            if (!eliminated && !pendingHighlightAssigned &&
                _pendingEliminationAmount.HasValue &&
                _pendingEliminationAmount.Value == def.Amount)
            {
                isPendingElim = true;
                pendingHighlightAssigned = true;
            }

            var slot = reuseSlots ? (i < half ? LowSlots[i] : HighSlots[i - half]) : new PrizeSlot();
            slot.SortOrder = def.SortOrder;
            slot.Amount = def.Amount;
            slot.CustomLabel = def.CustomLabel;
            slot.CurrencySymbol = engine.CurrencySymbol;
            slot.Tier = i < half ? PrizeTier.Low : PrizeTier.High;
            slot.IsEliminated = eliminated;
            slot.IsPendingElimination = isPendingElim;
            slot.IsJustRevealed = eliminated && engine.LastRevealedAmount.HasValue && engine.LastRevealedAmount.Value == def.Amount;

            if (!reuseSlots)
            {
                if (i < half) LowSlots.Add(slot);
                else HighSlots.Add(slot);
            }
        }

        // Sync cases (in place when the count is unchanged)
        bool reuseCases = Cases.Count == engine.Cases.Count;
        if (!reuseCases) Cases.Clear();
        for (int ci = 0; ci < engine.Cases.Count; ci++)
        {
            var c = engine.Cases[ci];
            var item = reuseCases ? Cases[ci] : new BriefcaseItem();
            item.CaseNumber = c.CaseNumber;
            item.Amount = c.Amount;
            item.CustomLabel = c.CustomLabel;
            item.CurrencySymbol = engine.CurrencySymbol;
            item.Tier = c.Tier;
            item.IsOpened = c.IsOpened;
            item.IsContestantCase = c.IsContestantCase;
            item.IsStagedForReveal = engine.StagedCaseNumber == c.CaseNumber;
            item.IsFinalOtherCase = engine.Phase == GamePhase.FinalTwoDecision && !c.IsOpened && !c.IsContestantCase;
            item.OpenedInRound = c.OpenedInRound;
            if (!reuseCases) Cases.Add(item);
        }

        // Status banner
        string dealStr = engine.AcceptedDealAmount.HasValue
            ? CurrencyFormatter.FormatOffer(engine.AcceptedDealAmount.Value, engine.CurrencySymbol)
            : string.Empty;

        StatusBanner = engine.Phase switch
        {
            GamePhase.Ready => "READY TO PLAY",
            GamePhase.SelectContestantCase => "PICK YOUR PERSONAL CASE",
            GamePhase.OpenCases => $"ROUND {engine.CurrentRound}  •  OPEN {engine.CasesRemainingToOpenThisRound} {(engine.CasesRemainingToOpenThisRound == 1 ? "CASE" : "CASES")}",
            GamePhase.CaseStaged => $"OPENING CASE #{engine.StagedCaseNumber}...",
            GamePhase.BankerCalling => _holdBoardForBadgeClear ? $"ROUND {engine.CurrentRound} COMPLETE" : "INCOMING CALL FROM THE BANKER",
            GamePhase.BankerOffer => $"ROUND {engine.CurrentRound}  •  BANKER OFFER",
            GamePhase.FinalTwoDecision => "FINAL TWO CASES  •  KEEP OR SWAP?",
            GamePhase.Proveout => engine.UnopenedCasesCount == 1
                ? $"PROVEOUT  •  OPEN YOUR CASE!  (DEAL TAKEN: {dealStr})"
                : $"PROVEOUT RD {engine.CurrentRound}  •  OPEN {engine.CasesRemainingToOpenThisRound} {(engine.CasesRemainingToOpenThisRound == 1 ? "CASE" : "CASES")}  •  DEAL TAKEN: {dealStr}",
            GamePhase.ProveoutOffer => "PROVEOUT  •  IF YOU HAD SAID 'NO DEAL'",
            GamePhase.GameOver => "GAME COMPLETE",
            _ => "DEAL OR NO DEAL"
        };

        LastRevealBanner = engine.LastRevealedCaseNumber.HasValue && engine.LastRevealedAmount.HasValue
            ? $"LAST OPENED: CASE #{engine.LastRevealedCaseNumber} → {CurrencyFormatter.Format(engine.LastRevealedAmount.Value, engine.CurrencySymbol)}"
            : string.Empty;

        FormattedBankerOffer = engine.CurrentBankerOffer.HasValue
            ? CurrencyFormatter.FormatOffer(engine.CurrentBankerOffer.Value, engine.CurrencySymbol)
            : CurrencyFormatter.FormatOffer(0m, engine.CurrencySymbol);
        BankerMessage = engine.CurrentBankerMessage;

        // Build chronological Previous Banker Offers list (excluding the active pending/current-proveout offer already shown in the giant center card)
        var priorRecords = engine.OfferHistory
            .Where(o => !string.Equals(o.Decision, "Pending", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (engine.Phase == GamePhase.ProveoutOffer && priorRecords.Count > 0 &&
            string.Equals(priorRecords[^1].Decision, "WHAT IF", StringComparison.OrdinalIgnoreCase))
        {
            priorRecords.RemoveAt(priorRecords.Count - 1);
        }

        decimal highestPrior = priorRecords.Count > 0 ? priorRecords.Max(o => o.ActualAmount) : 0m;
        PreviousOffers.Clear();
        foreach (var o in priorRecords)
        {
            bool isDeal = string.Equals(o.Decision, "DEAL", StringComparison.OrdinalIgnoreCase);
            bool isWhatIf = string.Equals(o.Decision, "WHAT IF", StringComparison.OrdinalIgnoreCase);
            PreviousOffers.Add(new AudienceOfferBadge
            {
                RoundNumber = o.RoundNumber,
                RoundLabel = isWhatIf ? $"RD {o.RoundNumber} (IF)" : (isDeal ? $"RD {o.RoundNumber} ✓" : $"RD {o.RoundNumber}"),
                FormattedAmount = CurrencyFormatter.FormatOffer(o.ActualAmount, engine.CurrencySymbol),
                Decision = o.Decision,
                IsDealAccepted = isDeal,
                IsWhatIf = isWhatIf,
                IsHighestOffer = priorRecords.Count > 1 && o.ActualAmount == highestPrior
            });
        }
        HasPreviousOffers = PreviousOffers.Count > 0;

        // Proveout Deal vs Hypothetical Offer comparison
        if (engine.AcceptedDealAmount.HasValue && engine.CurrentBankerOffer.HasValue)
        {
            decimal dealAmt = engine.AcceptedDealAmount.Value;
            decimal whatIfAmt = engine.CurrentBankerOffer.Value;
            decimal delta = whatIfAmt - dealAmt;
            ProveoutDealTakenText = $"DEAL ACCEPTED EARLIER: {CurrencyFormatter.FormatOffer(dealAmt, engine.CurrencySymbol)}";

            if (delta > 0)
            {
                ProveoutComparisonText = $"WOULD HAVE BEEN {CurrencyFormatter.FormatOffer(delta, engine.CurrencySymbol)} HIGHER THAN YOUR DEAL!";
                ProveoutComparisonColor = "#F87171";
            }
            else if (delta < 0)
            {
                ProveoutComparisonText = $"GREAT DEAL! YOU BEAT THIS OFFER BY {CurrencyFormatter.FormatOffer(Math.Abs(delta), engine.CurrencySymbol)}!";
                ProveoutComparisonColor = "#34D399";
            }
            else
            {
                ProveoutComparisonText = "EXACT SAME AMOUNT AS YOUR ACCEPTED DEAL!";
                ProveoutComparisonColor = "#FDE047";
            }
        }
        else
        {
            ProveoutDealTakenText = string.Empty;
            ProveoutComparisonText = string.Empty;
            ProveoutComparisonColor = "#FDE047";
        }

        IsStagedBannerVisible = engine.Phase == GamePhase.CaseStaged && engine.StagedCaseNumber.HasValue;
        StagedBannerText = engine.StagedCaseNumber.HasValue
            ? $"OPENING CASE #{engine.StagedCaseNumber}..."
            : string.Empty;

        // Result text (preserve intentional mixed-case names such as McLamb and DeaR)
        string winnerPrefix = string.IsNullOrWhiteSpace(ContestantName)
            ? "CONGRATULATIONS!"
            : $"CONGRATULATIONS, {ContestantName}!";

        ResultHeadline = engine.Outcome switch
        {
            GameOutcome.DealAccepted => $"DEAL ACCEPTED!  •  {winnerPrefix}",
            GameOutcome.NoDealSwappedCase => $"SWAPPED CASE!  •  {winnerPrefix}",
            GameOutcome.NoDealKeptCase => $"KEPT YOUR CASE!  •  {winnerPrefix}",
            _ => winnerPrefix
        };

        FormattedFinalPayout = engine.FinalPayout.HasValue
            ? (engine.Outcome == GameOutcome.DealAccepted
                ? CurrencyFormatter.FormatOffer(engine.FinalPayout.Value, engine.CurrencySymbol)
                : CurrencyFormatter.Format(engine.FinalPayout.Value, engine.CurrencySymbol))
            : CurrencyFormatter.Format(0m, engine.CurrencySymbol);

        // Populate Winner Photo Backdrop fields (Winner Name, Amount Won, and Host Name)
        PhotoWinnerName = !string.IsNullOrWhiteSpace(ContestantName)
            ? ContestantName
            : "CONGRATULATIONS!";
        PhotoAmountWon = engine.FinalPayout.HasValue
            ? FormattedFinalPayout
            : (engine.AcceptedDealAmount.HasValue
                ? CurrencyFormatter.FormatOffer(engine.AcceptedDealAmount.Value, engine.CurrencySymbol)
                : FormattedFinalPayout);
        PhotoHostLine = !string.IsNullOrWhiteSpace(activeHosts)
            ? $"🎙️ HOSTED BY  {activeHosts}"
            : string.Empty;
        ShowPhotoHostLine = !string.IsNullOrWhiteSpace(PhotoHostLine);

        if (IsOpeningIntroVisible)
        {
            string cleanPrize = ShowPreGameTopPrizeBlock && !string.IsNullOrWhiteSpace(PreGameTopPrizeFormatted)
                ? $"  •  TOP PRIZE {PreGameTopPrizeFormatted}"
                : string.Empty;
            OpeningIntroSubtitle = !string.IsNullOrWhiteSpace(ContestantName)
                ? $"NOW PLAYING: {ContestantName.ToUpperInvariant()}{cleanPrize}"
                : $"PICK YOUR PERSONAL CASE{cleanPrize}";
            OpeningIntroHostLine = PhotoHostLine;
            ShowOpeningIntroHostLine = ShowPhotoHostLine;
        }

        if (engine.Outcome == GameOutcome.DealAccepted && engine.ContestantCase != null)
        {
            string caseValText = engine.ContestantCase.IsOpened
                ? $"Your Case #{engine.ContestantCase.CaseNumber} held {CurrencyFormatter.FormatWithLabel(engine.ContestantCase.Amount, engine.ContestantCase.CustomLabel, engine.CurrencySymbol)}"
                : $"Your Case #{engine.ContestantCase.CaseNumber} is still sealed!";
            if (engine.ContestantCase.IsOpened && engine.FinalPayout.HasValue)
            {
                decimal diff = engine.FinalPayout.Value - engine.ContestantCase.Amount;
                string verdict = diff > 0
                    ? $"YOU BEAT THE BANKER BY {CurrencyFormatter.FormatOffer(diff, engine.CurrencySymbol)}!"
                    : diff < 0
                        ? $"The Banker came out ahead by {CurrencyFormatter.FormatOffer(Math.Abs(diff), engine.CurrencySymbol)}."
                        : "An exact dead heat with the Banker!";
                ResultSubtext = $"{caseValText}\n{verdict}";
            }
            else
            {
                ResultSubtext = caseValText;
            }
        }
        else if (engine.ContestantCase != null)
        {
            var unopenedLeftover = engine.Cases.FirstOrDefault(c => !c.IsOpened);
            if (engine.SwappedFinalCase)
            {
                int? chosenCaseNum = unopenedLeftover != null
                    ? engine.LastRevealedCaseNumber
                    : null;

                var chosenCase = chosenCaseNum.HasValue
                    ? engine.Cases.FirstOrDefault(c => c.CaseNumber == chosenCaseNum.Value)
                    : engine.Cases.FirstOrDefault(c => c.IsOpened && !c.IsContestantCase && c.CaseNumber != engine.LastRevealedCaseNumber && c.OpenedInRound == engine.CurrentRound && c.Amount == engine.FinalPayout)
                      ?? engine.Cases.FirstOrDefault(c => c.IsOpened && !c.IsContestantCase && c.OpenedInRound == engine.CurrentRound && c.Amount == engine.FinalPayout)
                      ?? engine.Cases.LastOrDefault(c => c.IsOpened && !c.IsContestantCase);
                string chosenPrefix = chosenCase != null
                    ? $"You swapped into Case #{chosenCase.CaseNumber}!"
                    : "You swapped for the final stage case!";

                if (engine.ContestantCase.IsOpened)
                {
                    decimal swappedAwayVal = engine.ContestantCase.Amount;
                    string swappedAwayFormatted = CurrencyFormatter.FormatWithLabel(swappedAwayVal, engine.ContestantCase.CustomLabel, engine.CurrencySymbol);
                    decimal diff = (engine.FinalPayout ?? 0m) - swappedAwayVal;
                    string swapVerdict = diff > 0
                        ? $"BRILLIANT SWAP — gained +{CurrencyFormatter.Format(diff, engine.CurrencySymbol)}!"
                        : diff < 0
                            ? $"Left {CurrencyFormatter.Format(Math.Abs(diff), engine.CurrencySymbol)} behind in Case #{engine.ContestantCase.CaseNumber}."
                            : "Both final cases held the exact same amount!";
                    ResultSubtext = $"{chosenPrefix} Your original Case #{engine.ContestantCase.CaseNumber} held {swappedAwayFormatted}.\n{swapVerdict}";
                }
                else
                {
                    ResultSubtext = $"{chosenPrefix}\nYour original Case #{engine.ContestantCase.CaseNumber} is still sealed — open it next to see what was left behind!";
                }
            }
            else
            {
                if (unopenedLeftover != null)
                {
                    ResultSubtext = $"You trusted Case #{engine.ContestantCase.CaseNumber} all the way to the end!\nCase #{unopenedLeftover.CaseNumber} is still sealed — open it next to see the prize left over!";
                }
                else
                {
                    var otherOpened = engine.LastRevealedCaseNumber.HasValue && engine.LastRevealedCaseNumber.Value != engine.ContestantCase.CaseNumber
                        ? engine.Cases.FirstOrDefault(c => c.CaseNumber == engine.LastRevealedCaseNumber.Value)
                        : null;
                    if (otherOpened != null)
                    {
                        string otherFormatted = CurrencyFormatter.FormatWithLabel(otherOpened.Amount, otherOpened.CustomLabel, engine.CurrencySymbol);
                        decimal diff = (engine.FinalPayout ?? 0m) - otherOpened.Amount;
                        string keepVerdict = diff > 0
                            ? $"GREAT CALL KEEPING IT — beat Case #{otherOpened.CaseNumber} by {CurrencyFormatter.Format(diff, engine.CurrencySymbol)}!"
                            : diff < 0
                                ? $"Case #{otherOpened.CaseNumber} held {CurrencyFormatter.Format(Math.Abs(diff), engine.CurrencySymbol)} more!"
                                : "Both final cases held the exact same amount!";
                        ResultSubtext = $"You trusted Case #{engine.ContestantCase.CaseNumber} all the way! The last remaining Case #{otherOpened.CaseNumber} held {otherFormatted}.\n{keepVerdict}";
                    }
                    else
                    {
                        ResultSubtext = $"You trusted Case #{engine.ContestantCase.CaseNumber} all the way to the end!";
                    }
                }
            }
        }
        else
        {
            ResultSubtext = string.Empty;
        }

        // Resolve Effective Scene — while _holdBoardForBadgeClear is true (during case reveal + post-reveal board pause),
        // stay on GameBoard so the audience returns to the board and watches the side dollar badge clear before Banker Calling!
        EffectiveScene = sceneOverride != AudienceSceneMode.Auto
            ? sceneOverride
            : _holdBoardForBadgeClear
                ? AudienceSceneMode.GameBoard
                : engine.Phase switch
                {
                    GamePhase.Ready => settings.ShowPreGameBanner ? AudienceSceneMode.TitleScreen : AudienceSceneMode.GameBoard,
                    GamePhase.BankerCalling => AudienceSceneMode.BankerCalling,
                    GamePhase.BankerOffer => AudienceSceneMode.BankerOffer,
                    GamePhase.ProveoutOffer => AudienceSceneMode.ProveoutOffer,
                    GamePhase.GameOver => AudienceSceneMode.FinalResult,
                    _ => AudienceSceneMode.GameBoard
                };

        bool wasPhotoVisible = IsPhotoBackdropVisible;
        IsTitleScreenVisible = EffectiveScene == AudienceSceneMode.TitleScreen;
        IsContestantDrawVisible = EffectiveScene == AudienceSceneMode.ContestantDraw;
        IsBankerCallingVisible = EffectiveScene == AudienceSceneMode.BankerCalling;
        IsBankerOfferVisible = EffectiveScene == AudienceSceneMode.BankerOffer;
        IsProveoutOfferVisible = EffectiveScene == AudienceSceneMode.ProveoutOffer;
        IsFinalTwoVisible = EffectiveScene == AudienceSceneMode.GameBoard && engine.Phase == GamePhase.FinalTwoDecision;
        IsFinalResultVisible = EffectiveScene == AudienceSceneMode.FinalResult;
        IsPhotoBackdropVisible = EffectiveScene == AudienceSceneMode.PhotoBackdrop;
        IsBlackoutVisible = EffectiveScene == AudienceSceneMode.Blackout;
        if (!wasPhotoVisible && IsPhotoBackdropVisible)
        {
            PhotoBackdropActivated?.Invoke(this, EventArgs.Empty);
        }
        RefreshJoinQrVisibility();
    }

    public void UpdateJoinPortalState(bool showQr, string applyUrl, BitmapImage? qrImage, int eligibleCount, string qrDataUri = "")
    {
        DrawApplicantCount = eligibleCount;
        DrawEntriesBadgeText = eligibleCount == 1
            ? "🎟️ 1 PLAYER ENTERED"
            : $"🎟️ {eligibleCount} PLAYERS ENTERED";
        JoinApplyUrl = showQr ? (applyUrl ?? string.Empty) : string.Empty;
        JoinQrImage = showQr ? qrImage : null;
        JoinQrDataUri = showQr ? (qrDataUri ?? string.Empty) : string.Empty;
        if (!IsDrawSpinning && !IsDrawWinnerSelected)
        {
            DrawStatusBadge = "🎟️ CONTESTANT DRAW";
            DrawPrevName = string.Empty;
            DrawCurrentName = eligibleCount > 0
                ? $"{eligibleCount} {(eligibleCount == 1 ? "PLAYER" : "PLAYERS")} ENTERED"
                : "SCAN TO ENTER!";
            DrawNextName = string.Empty;
            DrawThinkingPhaseText = "CONTESTANT SELECTION COMPUTER  •  STANDBY";
            DrawTelemetryText = eligibleCount > 0 ? $"POOL READY: {eligibleCount} VERIFIED ENTRIES" : "WAITING FOR CONTESTANT ENTRIES";
            DrawProgressPercent = 0;
            DrawBarrelTiltAngle = 0;
            DrawAccentHex = "#F59E0B";
            DrawSubtitle = showQr && !string.IsNullOrWhiteSpace(applyUrl)
                ? $"Scan the QR code or visit {applyUrl} on your phone to enter!"
                : "Give your name to the host to enter the Contestant Draw!";
        }
        RefreshJoinQrVisibility();
    }

    private static readonly string[] ThinkingPalette = ["#FDE047", "#38BDF8", "#F97316", "#A78BFA", "#EC4899", "#22D3EE"];

    public void UpdateContestantDrawFrame(
        bool isSpinning,
        bool isWinnerSelected,
        string displayName,
        string subtitle,
        int eligibleCount,
        string prevName = "",
        string nextName = "",
        double progressPercent = 0,
        string phaseText = "",
        string telemetryText = "",
        int tickIndex = 0)
    {
        IsDrawSpinning = isSpinning;
        IsDrawWinnerSelected = isWinnerSelected;
        DrawApplicantCount = eligibleCount;
        DrawPrevName = isSpinning ? prevName : string.Empty;
        DrawCurrentName = displayName;
        DrawNextName = isSpinning ? nextName : string.Empty;
        DrawSubtitle = subtitle;
        DrawProgressPercent = isWinnerSelected ? 100.0 : Math.Clamp(progressPercent, 0.0, 100.0);
        DrawThinkingPhaseText = phaseText;
        DrawTelemetryText = telemetryText;

        if (isSpinning)
        {
            DrawStatusBadge = "🤖 COMPUTER ANALYZING & SHUFFLING CONTESTANTS...";
            DrawChasePhase = (tickIndex % 2) == 0;
            DrawChasePhaseInverse = !DrawChasePhase;
            DrawAccentHex = ThinkingPalette[Math.Abs(tickIndex) % ThinkingPalette.Length];
            DrawBarrelTiltAngle = (tickIndex % 2 == 0 ? 1 : -1) * (10.0 + (tickIndex % 3) * 4.0);

            // Dynamic 8-channel analyzer bar heights
            DrawBar1 = 18 + ((tickIndex * 23) % 52);
            DrawBar2 = 18 + ((tickIndex * 37 + 11) % 52);
            DrawBar3 = 18 + ((tickIndex * 19 + 29) % 52);
            DrawBar4 = 18 + ((tickIndex * 43 + 7) % 52);
            DrawBar5 = 18 + ((tickIndex * 31 + 17) % 52);
            DrawBar6 = 18 + ((tickIndex * 29 + 3) % 52);
            DrawBar7 = 18 + ((tickIndex * 41 + 23) % 52);
            DrawBar8 = 18 + ((tickIndex * 17 + 31) % 52);
        }
        else if (isWinnerSelected)
        {
            DrawStatusBadge = "🏆 TARGET LOCKED — NEXT CONTESTANT!";
            DrawChasePhase = true;
            DrawChasePhaseInverse = true;
            DrawAccentHex = "#34D399";
            DrawBarrelTiltAngle = 0;
            DrawBar1 = DrawBar2 = DrawBar3 = DrawBar4 = DrawBar5 = DrawBar6 = DrawBar7 = DrawBar8 = 64;
        }
        else
        {
            DrawStatusBadge = "🎟️ CONTESTANT DRAW";
            DrawAccentHex = "#F59E0B";
            DrawBarrelTiltAngle = 0;
        }

        RefreshJoinQrVisibility();
    }

    private void RefreshJoinQrVisibility()
    {
        bool hasQr = !string.IsNullOrWhiteSpace(JoinApplyUrl) && (JoinQrImage != null || !string.IsNullOrWhiteSpace(JoinQrDataUri));
        ShowJoinQrCard = hasQr;
        ShowSymmetricRightBarrel = !hasQr;
        ShowDrawQrCard = hasQr && !IsDrawSpinning && !IsDrawWinnerSelected;
    }

    public static (BitmapImage? Bitmap, string DataUri) LoadVenueLogoAssets(string? logoPath)
    {
        if (string.IsNullOrWhiteSpace(logoPath))
        {
            return (null, string.Empty);
        }

        string trimmed = logoPath.Trim();
        if (!File.Exists(trimmed))
        {
            return (null, string.Empty);
        }

        try
        {
            byte[] bytes = File.ReadAllBytes(trimmed);
            if (bytes.Length == 0 || bytes.Length > 8 * 1024 * 1024)
            {
                return (null, string.Empty);
            }

            string ext = Path.GetExtension(trimmed).ToLowerInvariant();
            string mime = ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                _ => "image/png"
            };
            string dataUri = $"data:{mime};base64,{Convert.ToBase64String(bytes)}";

            BitmapImage? bmp = null;
            try
            {
                using var ms = new MemoryStream(bytes);
                var img = new BitmapImage();
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.StreamSource = ms;
                img.EndInit();
                img.Freeze();
                bmp = img;
            }
            catch
            {
                // Keep DataUri valid even if headless or unsupported WIC codec
            }

            return (bmp, dataUri);
        }
        catch
        {
            return (null, string.Empty);
        }
    }

    private (BitmapImage? Bitmap, string DataUri) LoadCachedLogo(string? logoPath)
    {
        string normalized = logoPath?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized) || !File.Exists(normalized))
        {
            _cachedLogoPath = string.Empty;
            _cachedLogoTicks = -1;
            _cachedLogoBitmap = null;
            _cachedLogoDataUri = string.Empty;
            return (null, string.Empty);
        }

        long writeTicks = File.GetLastWriteTimeUtc(normalized).Ticks;
        if (string.Equals(_cachedLogoPath, normalized, StringComparison.OrdinalIgnoreCase) &&
            _cachedLogoTicks == writeTicks)
        {
            return (_cachedLogoBitmap, _cachedLogoDataUri);
        }

        var loaded = LoadVenueLogoAssets(normalized);
        _cachedLogoPath = normalized;
        _cachedLogoTicks = writeTicks;
        _cachedLogoBitmap = loaded.Bitmap;
        _cachedLogoDataUri = loaded.DataUri;
        return loaded;
    }

    public static string NormalizeHexColor(string? raw, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        string s = raw.Trim();
        if (s.Length is 7 or 9 && s[0] == '#' && s.Skip(1).All(Uri.IsHexDigit))
        {
            return s.ToUpperInvariant();
        }
        return fallback;
    }

    public AudienceBroadcastPayload ToBroadcastPayload()
    {
        return new AudienceBroadcastPayload
        {
            EffectiveScene = EffectiveScene.ToString(),
            WelcomeTitle = WelcomeTitle,
            WelcomeSubtitle = WelcomeSubtitle,
            IsVenueBrandingEnabled = IsVenueBrandingEnabled,
            VenueName = VenueName,
            VenueTagline = VenueTagline,
            VenueLogoDataUri = VenueLogoDataUri,
            VenueBrandAccentHex = VenueBrandAccentHex,
            PreGameEditionBadge = PreGameEditionBadge,
            PreGameVenueLine = ShowPreGameVenueLine ? PreGameVenueLine : string.Empty,
            PreGameHostLine = ShowPreGameHostLine ? PreGameHostLine : string.Empty,
            PreGameTopPrizeLabel = ShowPreGameTopPrizeBlock ? PreGameTopPrizeLabel : string.Empty,
            PreGameTopPrizeFormatted = ShowPreGameTopPrizeBlock ? PreGameTopPrizeFormatted : string.Empty,
            PreGamePromoMessage = ShowPreGamePromoLine ? PreGamePromoMessage : string.Empty,
            ContestantName = ContestantName,
            StatusBanner = StatusBanner,
            LastRevealBanner = LastRevealBanner,
            ContestantCaseNumber = ContestantCaseNumber,
            FormattedBankerOffer = FormattedBankerOffer,
            BankerMessage = BankerMessage,
            ProveoutDealTakenText = ProveoutDealTakenText,
            ProveoutComparisonText = ProveoutComparisonText,
            ProveoutComparisonColor = ProveoutComparisonColor,
            ResultHeadline = ResultHeadline,
            FormattedFinalPayout = FormattedFinalPayout,
            ResultSubtext = ResultSubtext,
            RevealSequenceId = RevealSequenceId,
            IsRevealAnimationVisible = IsRevealAnimationVisible,
            RevealCaseNumber = RevealCaseNumber,
            RevealFormattedAmount = RevealFormattedAmount,
            RevealCustomLabel = RevealCustomLabel,
            RevealMoodText = RevealMoodText,
            RevealIsHighTier = RevealIsHighTier,
            RevealIsContestantCase = RevealIsContestantCase,
            RevealBackdropOpacity = RevealBackdropOpacity,
            OpeningIntroSequenceId = OpeningIntroSequenceId,
            IsOpeningIntroVisible = IsOpeningIntroVisible,
            IsOpeningIntroFadingOut = IsOpeningIntroFadingOut,
            OpeningIntroSubtitle = OpeningIntroSubtitle,
            OpeningIntroHostLine = OpeningIntroHostLine,
            PhotoWinnerName = PhotoWinnerName,
            PhotoAmountWon = PhotoAmountWon,
            PhotoHostLine = PhotoHostLine,
            IsBarrelStyle = IsBarrelStyle,
            TitleCaseNumber = TitleCaseNumber,
            IsDrawSpinning = IsDrawSpinning,
            IsDrawWinnerSelected = IsDrawWinnerSelected,
            DrawPrevName = DrawPrevName,
            DrawCurrentName = DrawCurrentName,
            DrawNextName = DrawNextName,
            DrawSubtitle = DrawSubtitle,
            DrawThinkingPhaseText = DrawThinkingPhaseText,
            DrawTelemetryText = DrawTelemetryText,
            DrawProgressPercent = DrawProgressPercent,
            DrawAccentHex = DrawAccentHex,
            DrawApplicantCount = DrawApplicantCount,
            JoinApplyUrl = JoinApplyUrl,
            JoinQrDataUri = JoinQrDataUri,
            LowSlots = LowSlots.Select(s => new BroadcastSlotDto
            {
                DisplayText = s.DisplayText,
                IsEliminated = s.IsEliminated,
                IsPendingElimination = s.IsPendingElimination
            }).ToList(),
            HighSlots = HighSlots.Select(s => new BroadcastSlotDto
            {
                DisplayText = s.DisplayText,
                IsEliminated = s.IsEliminated,
                IsPendingElimination = s.IsPendingElimination
            }).ToList(),
            Cases = Cases.Select(c => new BroadcastCaseDto
            {
                CaseNumber = c.CaseNumber,
                IsOpened = c.IsOpened,
                IsContestantCase = c.IsContestantCase,
                IsStaged = c.IsStagedForReveal,
                OpenedDisplay = c.IsOpened ? c.FormattedValue : string.Empty
            }).ToList(),
            PreviousOffers = PreviousOffers.Select(o => new BroadcastOfferDto
            {
                RoundLabel = o.RoundLabel,
                FormattedAmount = o.FormattedAmount,
                IsDealAccepted = o.IsDealAccepted,
                IsWhatIf = o.IsWhatIf,
                IsHighestOffer = o.IsHighestOffer
            }).ToList()
        };
    }
}
