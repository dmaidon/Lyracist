// Edited on Dec 15, 2026 @ 07:45:00 -> Extract nested ternaries, add PendingDecision constant, and refactor StartNewGame/InteractWithCase/OpenCaseImmediate to reduce cognitive complexity
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DealOrNoDeal.Models;
using Lyracist.Shared;

namespace DealOrNoDeal.Services;

public sealed record CaseRevealEventArgs(
    int CaseNumber,
    decimal Amount,
    string CustomLabel,
    string CurrencySymbol,
    PrizeTier Tier,
    bool IsTopPrize,
    bool IsContestantCase,
    bool TriggeredBankerCall,
    bool TriggeredProveoutOffer = false);

public sealed class DealGameEngine
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private const int MaxUndoDepth = 50;
    private const string PendingDecision = "Pending";
    private readonly Stack<string> _undoStack = new();
    private readonly IDealSoundService? _sound;

    public event EventHandler? StateChanged;
    public event EventHandler<CaseRevealEventArgs>? CaseOpened;

    public long? SavedGameId { get; set; }
    public string TelemetrySessionId { get; private set; } = string.Empty;
    public long? PresetId { get; private set; }
    public string PresetName { get; private set; } = string.Empty;
    public string CurrencySymbol { get; private set; } = "$";
    public string ContestantName { get; set; } = string.Empty;
    public string HostName { get; set; } = "Guest DJ";
    public string VenueName { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public bool DramaticProveoutOffers { get; set; } = true;
    public int OfferRoundingStep { get; set; }
    private BankerPersonality _bankerPersonality = BankerPersonality.Classic;

    public bool IsMulliganAlgorithmLocked => BankerEngine.IsMulliganPreset(PresetName);

    public BankerPersonality BankerPersonality
    {
        get => IsMulliganAlgorithmLocked ? BankerPersonality.Mulligan : _bankerPersonality;
        set
        {
            if (IsMulliganAlgorithmLocked)
            {
                _bankerPersonality = BankerPersonality.Mulligan;
            }
            else
            {
                _bankerPersonality = value == BankerPersonality.Mulligan ? BankerPersonality.Classic : value;
            }
        }
    }

    public GamePhase Phase { get; private set; } = GamePhase.Ready;
    public GameOutcome Outcome { get; private set; } = GameOutcome.InProgress;
    public int CurrentRound { get; private set; }
    public int CasesRemainingToOpenThisRound { get; private set; }
    public int? ContestantCaseNumber { get; private set; }
    public int? StagedCaseNumber { get; private set; }
    public decimal? CurrentBankerOffer { get; private set; }
    public decimal? SuggestedBankerOffer { get; private set; }
    public decimal CurrentExpectedValue { get; private set; }
    public string CurrentBankerMessage { get; private set; } = string.Empty;
    public decimal? AcceptedDealAmount { get; private set; }
    public decimal? FinalPayout { get; private set; }
    public bool SwappedFinalCase { get; private set; }
    public decimal? LastRevealedAmount { get; private set; }
    public int? LastRevealedCaseNumber { get; private set; }
    public DateTime StartedUtc { get; private set; } = DateTime.UtcNow;

    /// <summary>Wildcard banker multiplier, re-rolled each time a case opens so host preview and actual offer always agree.</summary>
    public double WildcardMultiplier { get; private set; } = BankerEngine.RollWildcardMultiplier();

    public List<int> RoundSchedule { get; private set; } = [];
    public List<PrizeSlotDefinition> PrizeSlotDefinitions { get; private set; } = [];
    public List<CaseSnapshot> Cases { get; private set; } = [];
    public List<BankerOfferRecord> OfferHistory { get; private set; } = [];
    public List<GameEventEntry> EventLog { get; private set; } = [];

    public bool CanUndo => _undoStack.Count > 0;
    public int UnopenedCasesCount => Cases.Count(c => !c.IsOpened);
    public int OpenedCasesCount => Cases.Count(c => c.IsOpened);
    public CaseSnapshot? ContestantCase => ContestantCaseNumber.HasValue
        ? Cases.FirstOrDefault(c => c.CaseNumber == ContestantCaseNumber.Value)
        : null;
    public CaseSnapshot? StagedCase => StagedCaseNumber.HasValue
        ? Cases.FirstOrDefault(c => c.CaseNumber == StagedCaseNumber.Value)
        : null;
    public CaseSnapshot? FinalOtherCase => Cases.FirstOrDefault(c => !c.IsOpened && !c.IsContestantCase);
    public decimal BoardTopPrize => PrizeSlotDefinitions.Count > 0 ? PrizeSlotDefinitions.Max(s => s.Amount) : 0m;
    public decimal MinRemainingAmount => Cases.Where(c => !c.IsOpened).Select(c => c.Amount).DefaultIfEmpty(0m).Min();

    /// <summary>Exact unrounded Expected Value of the board at the start of <see cref="CurrentRound"/> (before any cases in the current round were opened).</summary>
    public decimal RoundStartExpectedValue
    {
        get
        {
            int round = Math.Max(1, CurrentRound);
            var roundStartAmounts = Cases
                .Where(c => !c.IsOpened || (c.OpenedInRound ?? round) >= round)
                .Select(c => c.Amount)
                .ToList();
            return roundStartAmounts.Count > 0 ? roundStartAmounts.Average() : CurrentExpectedValue;
        }
    }

    public DealGameEngine(IDealSoundService? sound = null)
    {
        _sound = sound;
    }

    public void StartNewGame(
        PrizeBoardPreset preset,
        string contestantName,
        string hostName,
        string venueName,
        BankerPersonality personality = BankerPersonality.Classic,
        Dictionary<int, decimal>? manualCaseAmounts = null)
    {
        ArgumentNullException.ThrowIfNull(preset);
        if (preset.Slots.Count < 4)
        {
            throw new ArgumentException("A Deal or No Deal board requires at least 4 prize slots.", nameof(preset));
        }

        InitializeNewSessionMetadata(preset, contestantName, hostName, venueName, personality);
        BuildPrizeSlotsAndRoundSchedule(preset);
        Cases = BuildInitialCaseAssignments(manualCaseAmounts);
        ResetLiveRoundState();

        RecalculateExpectedValue();
        string displayContestant = string.IsNullOrWhiteSpace(ContestantName) ? "Contestant" : ContestantName;
        AddEvent("GAME_START", $"New {Cases.Count}-case game started ({PresetName}) for {displayContestant}.");
        OnStateChanged();
    }

    private void InitializeNewSessionMetadata(
        PrizeBoardPreset preset,
        string? contestantName,
        string? hostName,
        string? venueName,
        BankerPersonality personality)
    {
        _undoStack.Clear();
        SavedGameId = null;
        TelemetrySessionId = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..8]}";
        PresetId = preset.Id > 0 ? preset.Id : null;
        PresetName = preset.Name;
        CurrencySymbol = string.IsNullOrWhiteSpace(preset.CurrencySymbol) ? "$" : preset.CurrencySymbol.Trim();
        ContestantName = NameFormatting.ProperCase(contestantName?.Trim() ?? string.Empty);
        HostName = string.IsNullOrWhiteSpace(hostName) ? "Guest DJ" : hostName.Trim();
        VenueName = venueName?.Trim() ?? string.Empty;
        Notes = string.Empty;
        BankerPersonality = personality;
    }

    private void BuildPrizeSlotsAndRoundSchedule(PrizeBoardPreset preset)
    {
        PrizeSlotDefinitions = preset.Slots
            .OrderBy(s => s.Amount)
            .Select((s, idx) => new PrizeSlotDefinition
            {
                SortOrder = idx,
                Amount = s.Amount,
                CustomLabel = s.CustomLabel
            })
            .ToList();

        RoundSchedule = preset.RoundSchedule is { Count: > 0 }
            ? [.. preset.RoundSchedule]
            : PrizeBoardPreset.BuildDefaultRoundSchedule(PrizeSlotDefinitions.Count);
    }

    private List<CaseSnapshot> BuildInitialCaseAssignments(Dictionary<int, decimal>? manualCaseAmounts)
    {
        int half = PrizeSlotDefinitions.Count / 2;
        var assignedSlots = new List<(PrizeSlotDefinition Slot, PrizeTier Tier)>(PrizeSlotDefinitions.Count);
        for (int i = 0; i < PrizeSlotDefinitions.Count; i++)
        {
            assignedSlots.Add((PrizeSlotDefinitions[i], i < half ? PrizeTier.Low : PrizeTier.High));
        }

        if (manualCaseAmounts != null && manualCaseAmounts.Count == PrizeSlotDefinitions.Count)
        {
            return BuildManualCaseAssignments(assignedSlots, manualCaseAmounts);
        }

        for (int i = assignedSlots.Count - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (assignedSlots[i], assignedSlots[j]) = (assignedSlots[j], assignedSlots[i]);
        }

        return assignedSlots.Select((entry, idx) => new CaseSnapshot
        {
            CaseNumber = idx + 1,
            Amount = entry.Slot.Amount,
            CustomLabel = entry.Slot.CustomLabel,
            Tier = entry.Tier
        }).ToList();
    }

    private static List<CaseSnapshot> BuildManualCaseAssignments(
        List<(PrizeSlotDefinition Slot, PrizeTier Tier)> assignedSlots,
        Dictionary<int, decimal> manualCaseAmounts)
    {
        var remainingPool = new List<(PrizeSlotDefinition Slot, PrizeTier Tier)>(assignedSlots);
        var manualCases = new List<CaseSnapshot>(assignedSlots.Count);
        for (int num = 1; num <= assignedSlots.Count; num++)
        {
            decimal desired = manualCaseAmounts.TryGetValue(num, out var val) ? val : remainingPool[0].Slot.Amount;
            int matchIdx = remainingPool.FindIndex(x => x.Slot.Amount == desired);
            if (matchIdx < 0) matchIdx = 0;
            var picked = remainingPool[matchIdx];
            remainingPool.RemoveAt(matchIdx);
            manualCases.Add(new CaseSnapshot
            {
                CaseNumber = num,
                Amount = picked.Slot.Amount,
                CustomLabel = picked.Slot.CustomLabel,
                Tier = picked.Tier
            });
        }
        return manualCases;
    }

    private void ResetLiveRoundState()
    {
        Phase = GamePhase.SelectContestantCase;
        Outcome = GameOutcome.InProgress;
        CurrentRound = 1;
        CasesRemainingToOpenThisRound = RoundSchedule.Count > 0 ? RoundSchedule[0] : 1;
        ContestantCaseNumber = null;
        StagedCaseNumber = null;
        CurrentBankerOffer = null;
        SuggestedBankerOffer = null;
        CurrentBankerMessage = string.Empty;
        AcceptedDealAmount = null;
        FinalPayout = null;
        SwappedFinalCase = false;
        LastRevealedAmount = null;
        LastRevealedCaseNumber = null;
        StartedUtc = DateTime.UtcNow;
        OfferHistory = [];
        EventLog = [];
    }

    public bool SwapCaseAssignmentsBeforeStart(int caseNumberA, int caseNumberB)
    {
        if (Phase != GamePhase.SelectContestantCase || OpenedCasesCount > 0) return false;
        var a = Cases.FirstOrDefault(c => c.CaseNumber == caseNumberA);
        var b = Cases.FirstOrDefault(c => c.CaseNumber == caseNumberB);
        if (a == null || b == null || a.CaseNumber == b.CaseNumber) return false;

        PushUndo();
        (a.Amount, b.Amount) = (b.Amount, a.Amount);
        (a.CustomLabel, b.CustomLabel) = (b.CustomLabel, a.CustomLabel);
        (a.Tier, b.Tier) = (b.Tier, a.Tier);
        AddEvent("MANUAL_SWAP", $"Host swapped values between Case #{caseNumberA} and Case #{caseNumberB}.");
        OnStateChanged();
        return true;
    }

    public bool SelectContestantCase(int caseNumber)
    {
        if (Phase != GamePhase.SelectContestantCase) return false;
        var picked = Cases.FirstOrDefault(c => c.CaseNumber == caseNumber && !c.IsOpened);
        if (picked == null) return false;

        PushUndo();
        foreach (var c in Cases) c.IsContestantCase = false;
        picked.IsContestantCase = true;
        ContestantCaseNumber = caseNumber;
        Phase = GamePhase.OpenCases;
        CurrentRound = 1;
        CasesRemainingToOpenThisRound = GetPicksForRound(1);

        _sound?.PlayCaseSelect();
        AddEvent("CONTESTANT_CASE", $"Contestant selected Case #{caseNumber} as their personal case.");
        OnStateChanged();
        return true;
    }

    public bool InteractWithCase(int caseNumber, bool suspenseMode)
    {
        if (Phase == GamePhase.SelectContestantCase)
        {
            return SelectContestantCase(caseNumber);
        }

        if (Phase == GamePhase.CaseStaged)
        {
            return InteractWhileCaseStaged(caseNumber, suspenseMode);
        }

        if (Phase == GamePhase.ProveoutOffer && !TryAdvanceFromProveoutOfferForCase(caseNumber))
        {
            return false;
        }

        if (Phase is not (GamePhase.OpenCases or GamePhase.Proveout))
        {
            return false;
        }

        var target = Cases.FirstOrDefault(c => c.CaseNumber == caseNumber);
        if (target?.IsOpened != false) return false;

        if (target.IsContestantCase)
        {
            return Phase == GamePhase.Proveout && UnopenedCasesCount == 1 && OpenCaseImmediate(target);
        }

        if (suspenseMode && Phase == GamePhase.OpenCases)
        {
            return StageCaseForSuspense(caseNumber, enterStagedPhase: true);
        }

        return OpenCaseImmediate(target);
    }

    private bool InteractWhileCaseStaged(int caseNumber, bool suspenseMode)
    {
        if (StagedCaseNumber == caseNumber)
        {
            return RevealStagedCase();
        }

        var otherTarget = Cases.FirstOrDefault(c => c.CaseNumber == caseNumber);
        if (otherTarget == null || otherTarget.IsOpened || otherTarget.IsContestantCase)
        {
            return false;
        }

        return suspenseMode
            ? StageCaseForSuspense(caseNumber, enterStagedPhase: false)
            : OpenCaseImmediate(otherTarget);
    }

    private bool TryAdvanceFromProveoutOfferForCase(int caseNumber)
    {
        // Allow host to seamlessly click the next briefcase without having to click Continue first.
        var next = Cases.FirstOrDefault(c => c.CaseNumber == caseNumber);
        if (next == null || next.IsOpened || next.IsContestantCase)
        {
            return false;
        }
        ContinueProveout();
        return true;
    }

    private bool StageCaseForSuspense(int caseNumber, bool enterStagedPhase)
    {
        PushUndo();
        StagedCaseNumber = caseNumber;
        if (enterStagedPhase)
        {
            Phase = GamePhase.CaseStaged;
        }
        _sound?.PlaySuspenseDrumroll();
        OnStateChanged();
        return true;
    }

    public bool RevealStagedCase()
    {
        if (Phase != GamePhase.CaseStaged || !StagedCaseNumber.HasValue) return false;
        var target = Cases.FirstOrDefault(c => c.CaseNumber == StagedCaseNumber.Value && !c.IsOpened);
        if (target == null) return false;

        return OpenCaseImmediate(target);
    }

    public bool CancelStagedCase()
    {
        if (Phase != GamePhase.CaseStaged) return false;
        StagedCaseNumber = null;
        Phase = GamePhase.OpenCases;
        OnStateChanged();
        return true;
    }

    private bool OpenCaseImmediate(CaseSnapshot target)
    {
        PushUndo();
        target.IsOpened = true;
        target.OpenedInRound = CurrentRound;
        StagedCaseNumber = null;
        LastRevealedCaseNumber = target.CaseNumber;
        LastRevealedAmount = target.Amount;
        WildcardMultiplier = BankerEngine.RollWildcardMultiplier();

        RecalculateExpectedValue();

        bool isTopPrize = target.Amount >= BoardTopPrize && BoardTopPrize > 0;
        bool deferSoundsToAnimator = CaseOpened != null;
        if (!deferSoundsToAnimator)
        {
            PlayImmediateCaseRevealSound(target, isTopPrize);
        }

        string formatted = CurrencyFormatter.FormatWithLabel(target.Amount, target.CustomLabel, CurrencySymbol);
        string tag = Phase == GamePhase.Proveout ? "PROVEOUT_OPEN" : "CASE_OPEN";
        AddEvent(tag, $"Opened Case #{target.CaseNumber} → {formatted}", target.Amount);

        if (Phase == GamePhase.Proveout)
        {
            bool triggeredProveoutOffer = AdvanceProveoutAfterCaseOpen(deferSoundsToAnimator);
            CaseOpened?.Invoke(this, new CaseRevealEventArgs(
                target.CaseNumber, target.Amount, target.CustomLabel, CurrencySymbol,
                target.Tier, isTopPrize, target.IsContestantCase,
                TriggeredBankerCall: false,
                TriggeredProveoutOffer: triggeredProveoutOffer));
            OnStateChanged();
            return true;
        }

        bool triggeredBanker = AdvanceStandardPlayAfterCaseOpen(deferSoundsToAnimator);
        CaseOpened?.Invoke(this, new CaseRevealEventArgs(
            target.CaseNumber, target.Amount, target.CustomLabel, CurrencySymbol,
            target.Tier, isTopPrize, target.IsContestantCase, triggeredBanker));
        OnStateChanged();
        return true;
    }

    private void PlayImmediateCaseRevealSound(CaseSnapshot target, bool isTopPrize)
    {
        if (isTopPrize)
        {
            _sound?.PlayTopPrizeEliminated();
        }
        else if (target.Tier == PrizeTier.High)
        {
            _sound?.PlayHighReveal();
        }
        else
        {
            _sound?.PlayLowReveal();
        }
    }

    private bool AdvanceProveoutAfterCaseOpen(bool deferSoundsToAnimator)
    {
        CasesRemainingToOpenThisRound = Math.Max(0, CasesRemainingToOpenThisRound - 1);

        if (UnopenedCasesCount == 0)
        {
            Phase = GamePhase.GameOver;
            AddEvent("PROVEOUT_COMPLETE", "All remaining cases revealed in Proveout mode.");
            return false;
        }

        if (UnopenedCasesCount == 1)
        {
            CasesRemainingToOpenThisRound = 1;
            return false;
        }

        if (CasesRemainingToOpenThisRound != 0 && UnopenedCasesCount != 2)
        {
            return false;
        }

        PrepareBankerOfferCalculation();
        decimal whatIfOffer = CurrentBankerOffer ?? 0m;
        Phase = GamePhase.ProveoutOffer;

        OfferHistory.Add(new BankerOfferRecord
        {
            RoundNumber = CurrentRound,
            CasesRemaining = UnopenedCasesCount,
            SuggestedAmount = SuggestedBankerOffer ?? whatIfOffer,
            ActualAmount = whatIfOffer,
            ExpectedValue = CurrentExpectedValue,
            BankerMessage = CurrentBankerMessage,
            Decision = "WHAT IF",
            TimestampUtc = DateTime.UtcNow
        });

        if (!deferSoundsToAnimator) _sound?.PlayOfferReveal();
        AddEvent("PROVEOUT_OFFER", $"Proveout Round {CurrentRound}: If you had said 'No Deal', your offer would have been {CurrencyFormatter.FormatOffer(whatIfOffer, CurrencySymbol)}.", whatIfOffer);
        return true;
    }

    private bool AdvanceStandardPlayAfterCaseOpen(bool deferSoundsToAnimator)
    {
        CasesRemainingToOpenThisRound = Math.Max(0, CasesRemainingToOpenThisRound - 1);

        if (UnopenedCasesCount <= 2)
        {
            PrepareBankerOfferCalculation();
            Phase = GamePhase.BankerCalling;
            if (!deferSoundsToAnimator) _sound?.PlayBankerRing();
            AddEvent("BANKER_RING", "Final 2 cases remain — The Banker is calling with a final offer!");
            return true;
        }

        if (CasesRemainingToOpenThisRound == 0)
        {
            PrepareBankerOfferCalculation();
            Phase = GamePhase.BankerCalling;
            if (!deferSoundsToAnimator) _sound?.PlayBankerRing();
            AddEvent("BANKER_RING", $"End of Round {CurrentRound} — The Banker is calling!");
            return true;
        }

        Phase = GamePhase.OpenCases;
        return false;
    }

    public bool TriggerBankerCallNow()
    {
        if (Phase is not (GamePhase.OpenCases or GamePhase.CaseStaged or GamePhase.FinalTwoDecision))
        {
            return false;
        }

        PushUndo();
        StagedCaseNumber = null;
        PrepareBankerOfferCalculation();
        Phase = GamePhase.BankerCalling;
        _sound?.PlayBankerRing();
        AddEvent("BANKER_RING_MANUAL", $"Host triggered an immediate Banker Call ({UnopenedCasesCount} cases left).");
        OnStateChanged();
        return true;
    }

    public bool PresentBankerOffer(decimal? customOfferAmount = null, string? customMessage = null)
    {
        if (Phase is not (GamePhase.BankerCalling or GamePhase.BankerOffer)) return false;

        PushUndo();
        if (!SuggestedBankerOffer.HasValue)
        {
            PrepareBankerOfferCalculation();
        }

        decimal minFloor = Math.Max(0m, MinRemainingAmount);
        decimal actualOffer = customOfferAmount.HasValue
            ? Math.Max(minFloor, customOfferAmount.Value)
            : Math.Max(minFloor, SuggestedBankerOffer ?? 0m);

        string message = !string.IsNullOrWhiteSpace(customMessage)
            ? customMessage.Trim()
            : CurrentBankerMessage;

        CurrentBankerOffer = actualOffer;
        CurrentBankerMessage = message;
        Phase = GamePhase.BankerOffer;

        // Replace pending offer for same round if DJ adjusts live, otherwise append
        var existingPending = OfferHistory.LastOrDefault(o => o.Decision == PendingDecision && o.RoundNumber == CurrentRound);
        if (existingPending != null)
        {
            existingPending.ActualAmount = actualOffer;
            existingPending.BankerMessage = message;
            existingPending.TimestampUtc = DateTime.UtcNow;
        }
        else
        {
            OfferHistory.Add(new BankerOfferRecord
            {
                RoundNumber = CurrentRound,
                CasesRemaining = UnopenedCasesCount,
                SuggestedAmount = SuggestedBankerOffer ?? actualOffer,
                ActualAmount = actualOffer,
                ExpectedValue = CurrentExpectedValue,
                BankerMessage = message,
                Decision = PendingDecision,
                TimestampUtc = DateTime.UtcNow
            });
        }

        _sound?.PlayOfferReveal();
        AddEvent("BANKER_OFFER", $"Banker offered {CurrencyFormatter.FormatOffer(actualOffer, CurrencySymbol)} (EV: {CurrencyFormatter.FormatOffer(CurrentExpectedValue, CurrencySymbol)}).", actualOffer);
        OnStateChanged();
        return true;
    }

    public bool AcceptDeal()
    {
        if (Phase != GamePhase.BankerOffer || !CurrentBankerOffer.HasValue) return false;

        PushUndo();
        decimal dealAmount = CurrentBankerOffer.Value;
        AcceptedDealAmount = dealAmount;
        FinalPayout = dealAmount;
        Outcome = GameOutcome.DealAccepted;
        Phase = GamePhase.GameOver;

        var pending = OfferHistory.LastOrDefault(o => o.Decision == PendingDecision);
        if (pending != null) pending.Decision = "DEAL";

        _sound?.PlayDealAccepted();
        AddEvent("DEAL", $"DEAL ACCEPTED for {CurrencyFormatter.Format(dealAmount, CurrencySymbol)}!", dealAmount);
        OnStateChanged();
        return true;
    }

    public bool RejectDeal(bool allowSwapAtFinalTwo = true)
    {
        if (Phase != GamePhase.BankerOffer) return false;

        PushUndo();
        var pending = OfferHistory.LastOrDefault(o => o.Decision == PendingDecision);
        if (pending != null) pending.Decision = "NO DEAL";

        _sound?.PlayNoDeal();
        AddEvent("NO_DEAL", $"NO DEAL! Turned down {CurrencyFormatter.Format(CurrentBankerOffer ?? 0m, CurrencySymbol)}.");

        if (UnopenedCasesCount <= 2)
        {
            if (allowSwapAtFinalTwo)
            {
                Phase = GamePhase.FinalTwoDecision;
                AddEvent("FINAL_TWO", "Final Two Decision: Keep personal case or swap with the last remaining case?");
            }
            else
            {
                ResolveFinalTwoInternal(swapCase: false);
            }
        }
        else
        {
            // An early Banker call leaves picks owed, so the same round resumes
            if (CasesRemainingToOpenThisRound == 0)
            {
                CurrentRound++;
                CasesRemainingToOpenThisRound = GetPicksForRound(CurrentRound);
            }
            Phase = GamePhase.OpenCases;
        }

        OnStateChanged();
        return true;
    }

    public bool ResolveFinalTwo(bool swapCase)
    {
        if (Phase != GamePhase.FinalTwoDecision) return false;

        PushUndo();
        ResolveFinalTwoInternal(swapCase);
        OnStateChanged();
        return true;
    }

    public bool InteractWithCaseAtGameOver(int caseNumber)
    {
        if (Phase != GamePhase.GameOver || Outcome is not (GameOutcome.NoDealKeptCase or GameOutcome.NoDealSwappedCase))
        {
            return false;
        }

        var remaining = Cases.FirstOrDefault(c => !c.IsOpened && c.CaseNumber == caseNumber);
        if (remaining == null) return false;
        return RevealRemainingFinalCase();
    }

    private void ResolveFinalTwoInternal(bool swapCase)
    {
        var myCase = ContestantCase;
        var otherCase = FinalOtherCase;
        if (myCase == null) return;

        SwappedFinalCase = swapCase;
        var winningCase = (swapCase && otherCase != null) ? otherCase : myCase;
        var leftoverCase = (swapCase && otherCase != null) ? myCase : otherCase;

        winningCase.IsOpened = true;
        winningCase.OpenedInRound = CurrentRound;
        LastRevealedCaseNumber = winningCase.CaseNumber;
        LastRevealedAmount = winningCase.Amount;
        WildcardMultiplier = BankerEngine.RollWildcardMultiplier();
        RecalculateExpectedValue();

        FinalPayout = winningCase.Amount;
        Outcome = swapCase ? GameOutcome.NoDealSwappedCase : GameOutcome.NoDealKeptCase;
        Phase = GamePhase.GameOver;

        bool isTopPrize = winningCase.Amount >= BoardTopPrize && BoardTopPrize > 0;
        if (CaseOpened == null)
        {
            _sound?.PlayGrandWinner();
        }
        string actionText = swapCase && otherCase != null
            ? $"SWAPPED Case #{myCase.CaseNumber} for Case #{otherCase.CaseNumber}"
            : $"KEPT Case #{myCase.CaseNumber}";
        string leftoverNote = leftoverCase is { IsOpened: false }
            ? $" (Case #{leftoverCase.CaseNumber} still sealed — ready to open)"
            : string.Empty;
        AddEvent("FINAL_REVEAL", $"{actionText} and WON {CurrencyFormatter.FormatWithLabel(winningCase.Amount, winningCase.CustomLabel, CurrencySymbol)}!{leftoverNote}", winningCase.Amount);

        CaseOpened?.Invoke(this, new CaseRevealEventArgs(
            winningCase.CaseNumber, winningCase.Amount, winningCase.CustomLabel, CurrencySymbol,
            winningCase.Tier, isTopPrize, IsContestantCase: true, TriggeredBankerCall: false));
    }

    public bool RevealRemainingFinalCase()
    {
        if (Phase != GamePhase.GameOver || Outcome is not (GameOutcome.NoDealKeptCase or GameOutcome.NoDealSwappedCase))
        {
            return false;
        }

        var leftover = Cases.FirstOrDefault(c => !c.IsOpened);
        if (leftover == null) return false;

        PushUndo();
        leftover.IsOpened = true;
        leftover.OpenedInRound = CurrentRound;
        LastRevealedCaseNumber = leftover.CaseNumber;
        LastRevealedAmount = leftover.Amount;
        RecalculateExpectedValue();

        bool isTopPrize = leftover.Amount >= BoardTopPrize && BoardTopPrize > 0;
        if (CaseOpened == null)
        {
            if (isTopPrize)
            {
                _sound?.PlayTopPrizeEliminated();
            }
            else if (leftover.Tier == PrizeTier.High)
            {
                _sound?.PlayHighReveal();
            }
            else
            {
                _sound?.PlayLowReveal();
            }
        }

        string formatted = CurrencyFormatter.FormatWithLabel(leftover.Amount, leftover.CustomLabel, CurrencySymbol);
        AddEvent("LEFTOVER_CASE_REVEAL", $"Opened last remaining Case #{leftover.CaseNumber} → {formatted} left over!", leftover.Amount);

        CaseOpened?.Invoke(this, new CaseRevealEventArgs(
            leftover.CaseNumber, leftover.Amount, leftover.CustomLabel, CurrencySymbol,
            leftover.Tier, isTopPrize, IsContestantCase: false, TriggeredBankerCall: false));
        OnStateChanged();
        return true;
    }

    public bool StartProveout()
    {
        if (Phase != GamePhase.GameOver || Outcome != GameOutcome.DealAccepted || UnopenedCasesCount == 0)
        {
            return false;
        }

        PushUndo();
        CurrentRound++;
        CasesRemainingToOpenThisRound = UnopenedCasesCount <= 2 ? 1 : GetPicksForRound(CurrentRound);
        Phase = GamePhase.Proveout;
        PrepareBankerOfferCalculation();
        AddEvent("PROVEOUT_START", "Started Proveout mode — opening remaining cases to see what your offers would have been.");
        OnStateChanged();
        return true;
    }

    public bool ShowProveoutOfferNow(decimal? customOfferAmount = null, string? customMessage = null)
    {
        if (Phase is not (GamePhase.Proveout or GamePhase.ProveoutOffer) || UnopenedCasesCount < 2)
        {
            return false;
        }

        PushUndo();
        PrepareBankerOfferCalculation();

        decimal minFloor = Math.Max(0m, MinRemainingAmount);
        decimal actualOffer = customOfferAmount.HasValue
            ? Math.Max(minFloor, customOfferAmount.Value)
            : Math.Max(minFloor, SuggestedBankerOffer ?? 0m);

        string message = !string.IsNullOrWhiteSpace(customMessage)
            ? customMessage.Trim()
            : CurrentBankerMessage;

        CurrentBankerOffer = actualOffer;
        CurrentBankerMessage = message;
        Phase = GamePhase.ProveoutOffer;

        var existingRoundWhatIf = OfferHistory.LastOrDefault(o => o.Decision == "WHAT IF" && o.RoundNumber == CurrentRound && o.CasesRemaining == UnopenedCasesCount);
        if (existingRoundWhatIf != null)
        {
            existingRoundWhatIf.ActualAmount = actualOffer;
            existingRoundWhatIf.BankerMessage = message;
            existingRoundWhatIf.TimestampUtc = DateTime.UtcNow;
        }
        else
        {
            OfferHistory.Add(new BankerOfferRecord
            {
                RoundNumber = CurrentRound,
                CasesRemaining = UnopenedCasesCount,
                SuggestedAmount = SuggestedBankerOffer ?? actualOffer,
                ActualAmount = actualOffer,
                ExpectedValue = CurrentExpectedValue,
                BankerMessage = message,
                Decision = "WHAT IF",
                TimestampUtc = DateTime.UtcNow
            });
        }

        _sound?.PlayOfferReveal();
        AddEvent("PROVEOUT_OFFER", $"Proveout: Banker WOULD HAVE offered {CurrencyFormatter.Format(actualOffer, CurrencySymbol)}.", actualOffer);
        OnStateChanged();
        return true;
    }

    public bool ContinueProveout()
    {
        if (Phase != GamePhase.ProveoutOffer) return false;

        PushUndo();
        if (UnopenedCasesCount <= 2)
        {
            // Open the last remaining board case (or contestant case) to finish the proveout
            CasesRemainingToOpenThisRound = 1;
        }
        else
        {
            CurrentRound++;
            CasesRemainingToOpenThisRound = GetPicksForRound(CurrentRound);
        }
        Phase = GamePhase.Proveout;
        OnStateChanged();
        return true;
    }

    public bool RevealContestantCaseNow()
    {
        var myCase = ContestantCase;
        if (myCase == null || myCase.IsOpened) return false;
        if (Phase is not (GamePhase.GameOver or GamePhase.Proveout or GamePhase.ProveoutOffer)) return false;
        if (Phase == GamePhase.GameOver && Outcome is GameOutcome.NoDealKeptCase or GameOutcome.NoDealSwappedCase)
        {
            return false;
        }

        PushUndo();
        myCase.IsOpened = true;
        LastRevealedCaseNumber = myCase.CaseNumber;
        LastRevealedAmount = myCase.Amount;
        if (UnopenedCasesCount == 0 || Phase == GamePhase.ProveoutOffer)
        {
            Phase = GamePhase.GameOver;
        }
        if (CaseOpened == null)
        {
            _sound?.PlayGrandWinner();
        }
        AddEvent("CONTESTANT_CASE_REVEAL", $"Contestant's Case #{myCase.CaseNumber} held {CurrencyFormatter.FormatWithLabel(myCase.Amount, myCase.CustomLabel, CurrencySymbol)}!", myCase.Amount);
        CaseOpened?.Invoke(this, new CaseRevealEventArgs(
            myCase.CaseNumber, myCase.Amount, myCase.CustomLabel, CurrencySymbol,
            myCase.Tier, IsTopPrize: false, IsContestantCase: true, TriggeredBankerCall: false));
        OnStateChanged();
        return true;
    }

    public bool Undo()
    {
        if (_undoStack.Count == 0) return false;
        string json = _undoStack.Pop();
        var snap = JsonSerializer.Deserialize<GameSnapshot>(json, JsonOptions);
        if (snap == null) return false;

        ApplySnapshot(snap);
        OnStateChanged();
        return true;
    }

    /// <summary>The offer the Banker would make right now, without changing game state.</summary>
    public BankerCalculationResult PreviewBankerOffer()
    {
        var remaining = Cases.Where(c => !c.IsOpened).Select(c => c.Amount).ToList();
        bool boostProveout = DramaticProveoutOffers
            && Outcome == GameOutcome.DealAccepted
            && Phase is GamePhase.Proveout or GamePhase.ProveoutOffer;

        var calc = BankerEngine.CalculateOffer(
            remaining,
            Cases.Count,
            Math.Max(1, CurrentRound),
            BankerPersonality,
            LastRevealedAmount,
            BoardTopPrize,
            WildcardMultiplier,
            RoundStartExpectedValue,
            applyDramaticProveoutBoost: boostProveout);

        return calc with
        {
            SuggestedOffer = BankerEngine.RoundToStep(calc.SuggestedOffer, OfferRoundingStep, calc.MinRemaining, calc.MaxRemaining)
        };
    }

    public BankerCalculationResult PrepareBankerOfferCalculation()
    {
        var calc = PreviewBankerOffer();
        SuggestedBankerOffer = calc.SuggestedOffer;
        CurrentBankerOffer = calc.SuggestedOffer;
        CurrentExpectedValue = calc.ExpectedValue;
        CurrentBankerMessage = calc.SuggestedMessage;
        return calc;
    }

    public GameSnapshot CreateSnapshot()
    {
        return new GameSnapshot
        {
            TelemetrySessionId = TelemetrySessionId,
            SavedGameId = SavedGameId,
            PresetId = PresetId,
            PresetName = PresetName,
            CurrencySymbol = CurrencySymbol,
            ContestantName = ContestantName,
            HostName = HostName,
            VenueName = VenueName,
            Notes = Notes,
            BankerPersonality = BankerPersonality,
            DramaticProveoutOffers = DramaticProveoutOffers,
            WildcardMultiplier = WildcardMultiplier,
            Phase = Phase,
            Outcome = Outcome,
            CurrentRound = CurrentRound,
            CasesRemainingToOpenThisRound = CasesRemainingToOpenThisRound,
            ContestantCaseNumber = ContestantCaseNumber,
            StagedCaseNumber = StagedCaseNumber,
            CurrentBankerOffer = CurrentBankerOffer,
            SuggestedBankerOffer = SuggestedBankerOffer,
            CurrentBankerMessage = CurrentBankerMessage,
            AcceptedDealAmount = AcceptedDealAmount,
            FinalPayout = FinalPayout,
            SwappedFinalCase = SwappedFinalCase,
            RoundSchedule = [.. RoundSchedule],
            PrizeSlots = PrizeSlotDefinitions.Select(s => new PrizeSlotDefinition
            {
                SortOrder = s.SortOrder,
                Amount = s.Amount,
                CustomLabel = s.CustomLabel
            }).ToList(),
            Cases = Cases.Select(c => new CaseSnapshot
            {
                CaseNumber = c.CaseNumber,
                Amount = c.Amount,
                CustomLabel = c.CustomLabel,
                Tier = c.Tier,
                IsOpened = c.IsOpened,
                IsContestantCase = c.IsContestantCase,
                OpenedInRound = c.OpenedInRound
            }).ToList(),
            OfferHistory = OfferHistory.Select(o => new BankerOfferRecord
            {
                RoundNumber = o.RoundNumber,
                CasesRemaining = o.CasesRemaining,
                SuggestedAmount = o.SuggestedAmount,
                ActualAmount = o.ActualAmount,
                ExpectedValue = o.ExpectedValue,
                BankerMessage = o.BankerMessage,
                Decision = o.Decision,
                TimestampUtc = o.TimestampUtc
            }).ToList(),
            EventLog = EventLog.Select(e => new GameEventEntry
            {
                RoundNumber = e.RoundNumber,
                TimestampUtc = e.TimestampUtc,
                EventType = e.EventType,
                Description = e.Description,
                Amount = e.Amount
            }).ToList(),
            StartedUtc = StartedUtc,
            LastRevealedAmount = LastRevealedAmount,
            LastRevealedCaseNumber = LastRevealedCaseNumber
        };
    }

    public void RestoreFromSnapshot(GameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _undoStack.Clear();
        ApplySnapshot(snapshot);
        OnStateChanged();
    }

    public SavedGameRecord BuildSavedGameRecord(string? customTitle = null)
    {
        ContestantName = NameFormatting.ProperCase(ContestantName?.Trim() ?? string.Empty);
        var snap = CreateSnapshot();
        string snapJson = JsonSerializer.Serialize(snap, JsonOptions);
        string contestant = string.IsNullOrWhiteSpace(ContestantName) ? "Contestant" : ContestantName.Trim();
        string title = !string.IsNullOrWhiteSpace(customTitle)
            ? customTitle.Trim()
            : $"{contestant} — {DateTime.Now:MMM d, h:mm tt}";

        decimal? highestOffer = OfferHistory.Count > 0 ? OfferHistory.Max(o => o.ActualAmount) : CurrentBankerOffer;

        return new SavedGameRecord
        {
            Id = SavedGameId ?? 0,
            SaveTitle = title,
            ContestantName = ContestantName,
            HostName = HostName,
            VenueName = VenueName,
            PresetId = PresetId,
            PresetName = PresetName,
            CurrencySymbol = CurrencySymbol,
            CaseCount = Cases.Count,
            Outcome = Outcome,
            CurrentPhase = Phase,
            ContestantCaseNumber = ContestantCaseNumber,
            ContestantCaseValue = ContestantCase?.Amount,
            FinalPayout = FinalPayout,
            HighestBankerOffer = highestOffer,
            RoundsPlayed = CurrentRound,
            CasesOpenedCount = OpenedCasesCount,
            Notes = Notes,
            SnapshotJson = snapJson,
            StartedUtc = StartedUtc,
            UpdatedUtc = DateTime.UtcNow,
            CompletedUtc = Outcome is GameOutcome.DealAccepted or GameOutcome.NoDealKeptCase or GameOutcome.NoDealSwappedCase
                ? DateTime.UtcNow
                : null
        };
    }

    public static GameSnapshot? DeserializeSnapshot(string snapshotJson)
    {
        if (string.IsNullOrWhiteSpace(snapshotJson)) return null;
        return JsonSerializer.Deserialize<GameSnapshot>(snapshotJson, JsonOptions);
    }

    public string GenerateCaseCheatSheet()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"DEAL OR NO DEAL — HOST CASE PACKING SHEET ({PresetName})");
        sb.AppendLine($"Contestant: {(string.IsNullOrWhiteSpace(ContestantName) ? "TBD" : ContestantName)} | Generated: {DateTime.Now:g}");
        sb.AppendLine(new string('-', 56));
        foreach (var c in Cases.OrderBy(x => x.CaseNumber))
        {
            string val = CurrencyFormatter.FormatWithLabel(c.Amount, c.CustomLabel, CurrencySymbol);
            string marker = GetCheatSheetCaseMarker(c);
            sb.AppendLine($"Case #{c.CaseNumber,2}:  {val,-24}{marker}");
        }
        return sb.ToString();
    }

    private static string GetCheatSheetCaseMarker(CaseSnapshot c)
    {
        if (c.IsContestantCase) return " [CONTESTANT CASE]";
        if (c.IsOpened) return " [OPENED]";
        return string.Empty;
    }

    private int GetPicksForRound(int roundNumber)
    {
        int unopenedBoardCases = Cases.Count(c => !c.IsOpened && !c.IsContestantCase);
        if (unopenedBoardCases <= 1) return 0;

        int scheduled = (roundNumber - 1) < RoundSchedule.Count
            ? RoundSchedule[roundNumber - 1]
            : 1;

        // Never allow a single round to open past the final 2 cases
        int maxAllowed = Math.Max(1, unopenedBoardCases - 1);
        return Math.Clamp(scheduled, 1, maxAllowed);
    }

    private void RecalculateExpectedValue()
    {
        var remaining = Cases.Where(c => !c.IsOpened).Select(c => c.Amount).ToList();
        CurrentExpectedValue = remaining.Count > 0 ? Math.Round(remaining.Average(), 2) : 0m;
    }

    private void ApplySnapshot(GameSnapshot snap)
    {
        SavedGameId = snap.SavedGameId;
        TelemetrySessionId = !string.IsNullOrWhiteSpace(snap.TelemetrySessionId)
            ? snap.TelemetrySessionId
            : $"legacy_{snap.StartedUtc:yyyyMMdd_HHmmss}_{snap.SavedGameId ?? 0}";
        PresetId = snap.PresetId;
        PresetName = snap.PresetName;
        CurrencySymbol = string.IsNullOrWhiteSpace(snap.CurrencySymbol) ? "$" : snap.CurrencySymbol;
        ContestantName = snap.ContestantName;
        HostName = snap.HostName;
        VenueName = snap.VenueName;
        Notes = snap.Notes;
        BankerPersonality = snap.BankerPersonality;
        if (snap.WildcardMultiplier > 0) WildcardMultiplier = snap.WildcardMultiplier;
        Phase = snap.Phase;
        Outcome = snap.Outcome;
        CurrentRound = snap.CurrentRound;
        CasesRemainingToOpenThisRound = snap.CasesRemainingToOpenThisRound;
        ContestantCaseNumber = snap.ContestantCaseNumber;
        StagedCaseNumber = snap.StagedCaseNumber;
        CurrentBankerOffer = snap.CurrentBankerOffer;
        SuggestedBankerOffer = snap.SuggestedBankerOffer;
        CurrentBankerMessage = snap.CurrentBankerMessage;
        AcceptedDealAmount = snap.AcceptedDealAmount;
        FinalPayout = snap.FinalPayout;
        SwappedFinalCase = snap.SwappedFinalCase;
        StartedUtc = snap.StartedUtc;
        LastRevealedAmount = snap.LastRevealedAmount;
        LastRevealedCaseNumber = snap.LastRevealedCaseNumber;
        RoundSchedule = [.. snap.RoundSchedule];
        PrizeSlotDefinitions = [.. snap.PrizeSlots];
        Cases = [.. snap.Cases];
        OfferHistory = [.. snap.OfferHistory];
        EventLog = [.. snap.EventLog];
        RecalculateExpectedValue();
    }

    private void PushUndo()
    {
        string json = JsonSerializer.Serialize(CreateSnapshot(), JsonOptions);
        _undoStack.Push(json);
        if (_undoStack.Count > MaxUndoDepth)
        {
            // Stack enumerates newest-first; keep the newest MaxUndoDepth entries
            var keep = _undoStack.Take(MaxUndoDepth).Reverse().ToList();
            _undoStack.Clear();
            foreach (var s in keep) _undoStack.Push(s);
        }
    }

    private void AddEvent(string type, string description, decimal? amount = null)
    {
        EventLog.Insert(0, new GameEventEntry
        {
            RoundNumber = CurrentRound,
            TimestampUtc = DateTime.UtcNow,
            EventType = type,
            Description = description,
            Amount = amount
        });
    }

    private void OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}
