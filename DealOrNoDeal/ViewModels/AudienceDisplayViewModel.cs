// Edited on Dec 4, 2026 @ 13:04:00 -> Integrate Phone Sign-Up QR code, data URI, and step-by-step login instructions into Pre-Game Announcement Banner
using System.Collections.ObjectModel;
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

    public event EventHandler<CaseRevealEventArgs>? CaseRevealStarted;
    public event EventHandler? CaseRevealCancelled;

    public ObservableCollection<PrizeSlot> LowSlots { get; } = [];
    public ObservableCollection<PrizeSlot> HighSlots { get; } = [];
    public ObservableCollection<BriefcaseItem> Cases { get; } = [];

    [ObservableProperty]
    private AudienceSceneMode _sceneOverride = AudienceSceneMode.Auto;

    [ObservableProperty]
    private AudienceSceneMode _effectiveScene = AudienceSceneMode.TitleScreen;

    [ObservableProperty]
    private string _welcomeTitle = "DEAL OR NO DEAL";

    [ObservableProperty]
    private string _welcomeSubtitle = "Pick Your Bourbon Barrel • Beat The Banker";

    [ObservableProperty]
    private string _venueName = string.Empty;

    [ObservableProperty]
    private string _preGameEditionBadge = "🥃 BOURBON BARREL EDITION";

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
    private string _drawEntriesBadgeText = "0 PLAYERS IN THE BARREL";

    [ObservableProperty]
    private bool _isStagedBannerVisible;

    [ObservableProperty]
    private string _stagedBannerText = string.Empty;

    [ObservableProperty]
    private int _caseGridColumns = 6;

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

    public void StartCaseReveal(CaseRevealEventArgs args, IDealSoundService? sound)
    {
        ArgumentNullException.ThrowIfNull(args);

        CancelCaseReveal();

        RevealCaseNumber = args.CaseNumber;
        RevealFormattedAmount = CurrencyFormatter.Format(args.Amount, args.CurrencySymbol);
        RevealCustomLabel = args.CustomLabel?.Trim() ?? string.Empty;
        RevealHasCustomLabel = !string.IsNullOrWhiteSpace(RevealCustomLabel);
        RevealIsHighTier = args.Tier == PrizeTier.High;
        RevealIsContestantCase = args.IsContestantCase;

        if (args.IsContestantCase)
        {
            RevealMoodText = "🏆 INSIDE YOUR BARREL!";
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
        CaseRevealStarted?.Invoke(this, args);

        sound?.PlayCaseLatch();

        var cts = new CancellationTokenSource();
        _revealCts = cts;
        var token = cts.Token;

        _ = RunRevealTimelineAsync(args, sound, token);
    }

    public void CancelCaseReveal()
    {
        if (_revealCts != null)
        {
            try { _revealCts.Cancel(); } catch { }
            _revealCts.Dispose();
            _revealCts = null;
        }
        IsRevealAnimationVisible = false;
        CaseRevealCancelled?.Invoke(this, EventArgs.Empty);
    }

    private async Task RunRevealTimelineAsync(CaseRevealEventArgs args, IDealSoundService? sound, CancellationToken token)
    {
        try
        {
            // Fire the reveal sting at the exact moment the briefcase lid finishes opening (~840ms)
            await Task.Delay(840, token);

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

            // Hold for full crowd reading & smooth fade-out (~3.25s after lid opens -> 4.09s total)
            await Task.Delay(3250, token);

            void FinishOnUi()
            {
                if (!token.IsCancellationRequested)
                {
                    IsRevealAnimationVisible = false;
                }
            }

            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.Invoke(FinishOnUi);
            }
            else
            {
                FinishOnUi();
            }

            // If this case ended a live round, ring the Banker phone; if it triggered a Proveout "What If?" offer, play a clean chime (no phone call)
            if (args.TriggeredBankerCall && !token.IsCancellationRequested)
            {
                await Task.Delay(180, token);
                if (!token.IsCancellationRequested)
                {
                    sound?.PlayBankerRing();
                }
            }
            else if (args.TriggeredProveoutOffer && !token.IsCancellationRequested)
            {
                await Task.Delay(180, token);
                if (!token.IsCancellationRequested)
                {
                    sound?.PlayOfferReveal();
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Replaced by next case or cancelled by host
        }
    }

    public void SyncFromEngine(DealGameEngine engine, DealSettings settings, AudienceSceneMode sceneOverride, PrizeBoardPreset? selectedPreset = null)
    {
        SceneOverride = sceneOverride;
        WelcomeTitle = string.IsNullOrWhiteSpace(settings.WelcomeTitle) ? "DEAL OR NO DEAL" : settings.WelcomeTitle;
        WelcomeSubtitle = string.IsNullOrWhiteSpace(settings.WelcomeSubtitle) ? "Pick Your Bourbon Barrel • Beat The Banker" : settings.WelcomeSubtitle;
        VenueName = !string.IsNullOrWhiteSpace(settings.VenueName)
            ? settings.VenueName.Trim()
            : (engine.VenueName?.Trim() ?? string.Empty);
        ContestantName = NameFormatting.ProperCase(engine.ContestantName?.Trim() ?? string.Empty);

        // Pre-Game Bourbon Barrel Banner fields (Audience Displays & Smart TV WebCast only)
        PreGameEditionBadge = string.IsNullOrWhiteSpace(settings.PreGameEditionBadge)
            ? "🥃 BOURBON BARREL EDITION"
            : settings.PreGameEditionBadge.Trim();

        string activeVenue = VenueName?.Trim() ?? string.Empty;
        PreGameVenueLine = string.IsNullOrWhiteSpace(activeVenue) ? string.Empty : $"LIVE AT {activeVenue.ToUpperInvariant()}";
        ShowPreGameVenueLine = settings.ShowPreGameVenue && !string.IsNullOrWhiteSpace(activeVenue);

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

        // Track how many opened cases match each amount (handles duplicate custom amounts safely)
        var openedAmountCounts = engine.Cases
            .Where(c => c.IsOpened)
            .GroupBy(c => c.Amount)
            .ToDictionary(g => g.Key, g => g.Count());

        for (int i = 0; i < engine.PrizeSlotDefinitions.Count; i++)
        {
            var def = engine.PrizeSlotDefinitions[i];
            bool eliminated = false;
            if (openedAmountCounts.TryGetValue(def.Amount, out int cnt) && cnt > 0)
            {
                eliminated = true;
                openedAmountCounts[def.Amount] = cnt - 1;
            }

            var slot = reuseSlots ? (i < half ? LowSlots[i] : HighSlots[i - half]) : new PrizeSlot();
            slot.SortOrder = def.SortOrder;
            slot.Amount = def.Amount;
            slot.CustomLabel = def.CustomLabel;
            slot.CurrencySymbol = engine.CurrencySymbol;
            slot.Tier = i < half ? PrizeTier.Low : PrizeTier.High;
            slot.IsEliminated = eliminated;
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
            ? CurrencyFormatter.Format(engine.AcceptedDealAmount.Value, engine.CurrencySymbol)
            : string.Empty;

        StatusBanner = engine.Phase switch
        {
            GamePhase.Ready => "READY TO PLAY",
            GamePhase.SelectContestantCase => "PICK YOUR PERSONAL BARREL",
            GamePhase.OpenCases => $"ROUND {engine.CurrentRound}  •  OPEN {engine.CasesRemainingToOpenThisRound} {(engine.CasesRemainingToOpenThisRound == 1 ? "BARREL" : "BARRELS")}",
            GamePhase.CaseStaged => $"OPENING BARREL #{engine.StagedCaseNumber}...",
            GamePhase.BankerCalling => "INCOMING CALL FROM THE BANKER",
            GamePhase.BankerOffer => $"ROUND {engine.CurrentRound}  •  BANKER OFFER",
            GamePhase.FinalTwoDecision => "FINAL TWO BARRELS  •  KEEP OR SWAP?",
            GamePhase.Proveout => engine.UnopenedCasesCount == 1
                ? $"PROVEOUT  •  OPEN YOUR BARREL!  (DEAL TAKEN: {dealStr})"
                : $"PROVEOUT RD {engine.CurrentRound}  •  OPEN {engine.CasesRemainingToOpenThisRound} {(engine.CasesRemainingToOpenThisRound == 1 ? "BARREL" : "BARRELS")}  •  DEAL TAKEN: {dealStr}",
            GamePhase.ProveoutOffer => "PROVEOUT  •  IF YOU HAD SAID 'NO DEAL'",
            GamePhase.GameOver => "GAME COMPLETE",
            _ => "DEAL OR NO DEAL"
        };

        LastRevealBanner = engine.LastRevealedCaseNumber.HasValue && engine.LastRevealedAmount.HasValue
            ? $"LAST OPENED: BARREL #{engine.LastRevealedCaseNumber} → {CurrencyFormatter.Format(engine.LastRevealedAmount.Value, engine.CurrencySymbol)}"
            : string.Empty;

        FormattedBankerOffer = engine.CurrentBankerOffer.HasValue
            ? CurrencyFormatter.Format(engine.CurrentBankerOffer.Value, engine.CurrencySymbol)
            : CurrencyFormatter.Format(0m, engine.CurrencySymbol);
        BankerMessage = engine.CurrentBankerMessage;

        // Proveout Deal vs Hypothetical Offer comparison
        if (engine.AcceptedDealAmount.HasValue && engine.CurrentBankerOffer.HasValue)
        {
            decimal dealAmt = engine.AcceptedDealAmount.Value;
            decimal whatIfAmt = engine.CurrentBankerOffer.Value;
            decimal delta = whatIfAmt - dealAmt;
            ProveoutDealTakenText = $"DEAL ACCEPTED EARLIER: {CurrencyFormatter.Format(dealAmt, engine.CurrencySymbol)}";

            if (delta > 0)
            {
                ProveoutComparisonText = $"WOULD HAVE BEEN {CurrencyFormatter.Format(delta, engine.CurrencySymbol)} HIGHER THAN YOUR DEAL!";
                ProveoutComparisonColor = "#F87171";
            }
            else if (delta < 0)
            {
                ProveoutComparisonText = $"GREAT DEAL! YOU BEAT THIS OFFER BY {CurrencyFormatter.Format(Math.Abs(delta), engine.CurrencySymbol)}!";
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
            ? $"OPENING BARREL #{engine.StagedCaseNumber}..."
            : string.Empty;

        // Result text (preserve intentional mixed-case names such as McLamb and DeaR)
        string winnerPrefix = string.IsNullOrWhiteSpace(ContestantName)
            ? "CONGRATULATIONS!"
            : $"CONGRATULATIONS, {ContestantName}!";

        ResultHeadline = engine.Outcome switch
        {
            GameOutcome.DealAccepted => $"DEAL ACCEPTED!  •  {winnerPrefix}",
            GameOutcome.NoDealSwappedCase => $"SWAPPED BARREL!  •  {winnerPrefix}",
            GameOutcome.NoDealKeptCase => $"KEPT YOUR BARREL!  •  {winnerPrefix}",
            _ => winnerPrefix
        };

        FormattedFinalPayout = engine.FinalPayout.HasValue
            ? CurrencyFormatter.Format(engine.FinalPayout.Value, engine.CurrencySymbol)
            : CurrencyFormatter.Format(0m, engine.CurrencySymbol);

        if (engine.Outcome == GameOutcome.DealAccepted && engine.ContestantCase != null)
        {
            string caseValText = engine.ContestantCase.IsOpened
                ? $"Your Barrel #{engine.ContestantCase.CaseNumber} held {CurrencyFormatter.FormatWithLabel(engine.ContestantCase.Amount, engine.ContestantCase.CustomLabel, engine.CurrencySymbol)}"
                : $"Your Barrel #{engine.ContestantCase.CaseNumber} is still sealed!";
            if (engine.ContestantCase.IsOpened && engine.FinalPayout.HasValue)
            {
                decimal diff = engine.FinalPayout.Value - engine.ContestantCase.Amount;
                string verdict = diff > 0
                    ? $"YOU BEAT THE BANKER BY {CurrencyFormatter.Format(diff, engine.CurrencySymbol)}!"
                    : diff < 0
                        ? $"The Banker came out ahead by {CurrencyFormatter.Format(Math.Abs(diff), engine.CurrencySymbol)}."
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
            ResultSubtext = engine.SwappedFinalCase
                ? $"You swapped away Barrel #{engine.ContestantCase.CaseNumber} ({CurrencyFormatter.Format(engine.ContestantCase.Amount, engine.CurrencySymbol)})!"
                : $"You trusted Barrel #{engine.ContestantCase.CaseNumber} all the way to the end!";
        }
        else
        {
            ResultSubtext = string.Empty;
        }

        // Resolve Effective Scene
        EffectiveScene = sceneOverride != AudienceSceneMode.Auto
            ? sceneOverride
            : engine.Phase switch
            {
                GamePhase.Ready => settings.ShowPreGameBanner ? AudienceSceneMode.TitleScreen : AudienceSceneMode.GameBoard,
                GamePhase.BankerCalling => AudienceSceneMode.BankerCalling,
                GamePhase.BankerOffer => AudienceSceneMode.BankerOffer,
                GamePhase.ProveoutOffer => AudienceSceneMode.ProveoutOffer,
                GamePhase.GameOver => AudienceSceneMode.FinalResult,
                _ => AudienceSceneMode.GameBoard
            };

        IsTitleScreenVisible = EffectiveScene == AudienceSceneMode.TitleScreen;
        IsContestantDrawVisible = EffectiveScene == AudienceSceneMode.ContestantDraw;
        IsBankerCallingVisible = EffectiveScene == AudienceSceneMode.BankerCalling;
        IsBankerOfferVisible = EffectiveScene == AudienceSceneMode.BankerOffer;
        IsProveoutOfferVisible = EffectiveScene == AudienceSceneMode.ProveoutOffer;
        IsFinalTwoVisible = EffectiveScene == AudienceSceneMode.GameBoard && engine.Phase == GamePhase.FinalTwoDecision;
        IsFinalResultVisible = EffectiveScene == AudienceSceneMode.FinalResult;
        IsBlackoutVisible = EffectiveScene == AudienceSceneMode.Blackout;
        RefreshJoinQrVisibility();
    }

    public void UpdateJoinPortalState(bool showQr, string applyUrl, BitmapImage? qrImage, int eligibleCount, string qrDataUri = "")
    {
        DrawApplicantCount = eligibleCount;
        DrawEntriesBadgeText = eligibleCount == 1
            ? "🥃 1 PLAYER IN THE BARREL"
            : $"🥃 {eligibleCount} PLAYERS IN THE BARREL";
        JoinApplyUrl = showQr ? (applyUrl ?? string.Empty) : string.Empty;
        JoinQrImage = showQr ? qrImage : null;
        JoinQrDataUri = showQr ? (qrDataUri ?? string.Empty) : string.Empty;
        if (!IsDrawSpinning && !IsDrawWinnerSelected)
        {
            DrawStatusBadge = "🎟️ CONTESTANT DRAW";
            DrawPrevName = string.Empty;
            DrawCurrentName = eligibleCount > 0
                ? $"{eligibleCount} {(eligibleCount == 1 ? "PLAYER" : "PLAYERS")} IN THE BARREL"
                : "SCAN TO ENTER!";
            DrawNextName = string.Empty;
            DrawThinkingPhaseText = "BOURBON BARREL SELECTION COMPUTER  •  STANDBY";
            DrawTelemetryText = eligibleCount > 0 ? $"POOL READY: {eligibleCount} VERIFIED ENTRIES" : "WAITING FOR CONTESTANT ENTRIES";
            DrawProgressPercent = 0;
            DrawBarrelTiltAngle = 0;
            DrawAccentHex = "#F59E0B";
            DrawSubtitle = showQr && !string.IsNullOrWhiteSpace(applyUrl)
                ? $"Scan the QR code or visit {applyUrl} on your phone to enter!"
                : "Give your name to the host to drop your ticket in the Bourbon Barrel!";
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
            DrawStatusBadge = "🤖 COMPUTER ANALYZING & SHUFFLING BARREL...";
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

    public AudienceBroadcastPayload ToBroadcastPayload()
    {
        return new AudienceBroadcastPayload
        {
            EffectiveScene = EffectiveScene.ToString(),
            WelcomeTitle = WelcomeTitle,
            WelcomeSubtitle = WelcomeSubtitle,
            VenueName = VenueName,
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
                IsEliminated = s.IsEliminated
            }).ToList(),
            HighSlots = HighSlots.Select(s => new BroadcastSlotDto
            {
                DisplayText = s.DisplayText,
                IsEliminated = s.IsEliminated
            }).ToList(),
            Cases = Cases.Select(c => new BroadcastCaseDto
            {
                CaseNumber = c.CaseNumber,
                IsOpened = c.IsOpened,
                IsContestantCase = c.IsContestantCase,
                IsStaged = c.IsStagedForReveal,
                OpenedDisplay = c.IsOpened ? c.FormattedValue : string.Empty
            }).ToList()
        };
    }
}
