// Created on Nov 30, 2026 @ 22:50:00 -> Shared observable ViewModel driving all physical AudienceWindow displays and the WebCast broadcast payload
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;

namespace DealOrNoDeal.ViewModels;

public partial class AudienceDisplayViewModel : ObservableObject
{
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
    private string _welcomeSubtitle = "Pick Your Briefcase • Beat The Banker";

    [ObservableProperty]
    private string _venueName = string.Empty;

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
    private bool _isFinalTwoVisible;

    [ObservableProperty]
    private bool _isFinalResultVisible;

    [ObservableProperty]
    private bool _isBlackoutVisible;

    [ObservableProperty]
    private bool _isStagedBannerVisible;

    [ObservableProperty]
    private string _stagedBannerText = string.Empty;

    [ObservableProperty]
    private int _caseGridColumns = 6;

    public void SyncFromEngine(DealGameEngine engine, DealSettings settings, AudienceSceneMode sceneOverride)
    {
        SceneOverride = sceneOverride;
        WelcomeTitle = string.IsNullOrWhiteSpace(settings.WelcomeTitle) ? "DEAL OR NO DEAL" : settings.WelcomeTitle;
        WelcomeSubtitle = string.IsNullOrWhiteSpace(settings.WelcomeSubtitle) ? "Pick Your Briefcase • Beat The Banker" : settings.WelcomeSubtitle;
        VenueName = string.IsNullOrWhiteSpace(engine.VenueName) ? settings.VenueName : engine.VenueName;
        ContestantName = engine.ContestantName;
        ContestantCaseNumber = engine.ContestantCaseNumber;
        StagedCaseNumber = engine.StagedCaseNumber;
        FinalOtherCaseNumber = engine.FinalOtherCase?.CaseNumber;

        // Compute nice grid columns for case count
        int total = engine.Cases.Count;
        CaseGridColumns = total switch
        {
            <= 12 => 4,
            <= 20 => 5,
            _ => 6
        };

        // Sync prize slots (split low / high)
        LowSlots.Clear();
        HighSlots.Clear();
        int half = engine.PrizeSlotDefinitions.Count / 2;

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

            var slot = new PrizeSlot
            {
                SortOrder = def.SortOrder,
                Amount = def.Amount,
                CustomLabel = def.CustomLabel,
                CurrencySymbol = engine.CurrencySymbol,
                Tier = i < half ? PrizeTier.Low : PrizeTier.High,
                IsEliminated = eliminated,
                IsJustRevealed = eliminated && engine.LastRevealedAmount.HasValue && engine.LastRevealedAmount.Value == def.Amount
            };

            if (i < half) LowSlots.Add(slot);
            else HighSlots.Add(slot);
        }

        // Sync cases
        Cases.Clear();
        foreach (var c in engine.Cases)
        {
            Cases.Add(new BriefcaseItem
            {
                CaseNumber = c.CaseNumber,
                Amount = c.Amount,
                CustomLabel = c.CustomLabel,
                CurrencySymbol = engine.CurrencySymbol,
                Tier = c.Tier,
                IsOpened = c.IsOpened,
                IsContestantCase = c.IsContestantCase,
                IsStagedForReveal = engine.StagedCaseNumber == c.CaseNumber,
                IsFinalOtherCase = engine.Phase == GamePhase.FinalTwoDecision && !c.IsOpened && !c.IsContestantCase,
                OpenedInRound = c.OpenedInRound
            });
        }

        // Status banner
        StatusBanner = engine.Phase switch
        {
            GamePhase.Ready => "READY TO PLAY",
            GamePhase.SelectContestantCase => "PICK YOUR PERSONAL CASE",
            GamePhase.OpenCases => $"ROUND {engine.CurrentRound}  •  OPEN {engine.CasesRemainingToOpenThisRound} {(engine.CasesRemainingToOpenThisRound == 1 ? "CASE" : "CASES")}",
            GamePhase.CaseStaged => $"OPENING CASE #{engine.StagedCaseNumber}...",
            GamePhase.BankerCalling => "INCOMING CALL FROM THE BANKER",
            GamePhase.BankerOffer => $"ROUND {engine.CurrentRound}  •  BANKER OFFER",
            GamePhase.FinalTwoDecision => "FINAL TWO  •  KEEP OR SWAP?",
            GamePhase.Proveout => "PROVEOUT MODE  •  WHAT IF?",
            GamePhase.GameOver => "GAME COMPLETE",
            _ => "DEAL OR NO DEAL"
        };

        LastRevealBanner = engine.LastRevealedCaseNumber.HasValue && engine.LastRevealedAmount.HasValue
            ? $"LAST OPENED: CASE #{engine.LastRevealedCaseNumber} → {CurrencyFormatter.Format(engine.LastRevealedAmount.Value, engine.CurrencySymbol)}"
            : string.Empty;

        FormattedBankerOffer = engine.CurrentBankerOffer.HasValue
            ? CurrencyFormatter.Format(engine.CurrentBankerOffer.Value, engine.CurrencySymbol)
            : CurrencyFormatter.Format(0m, engine.CurrencySymbol);
        BankerMessage = engine.CurrentBankerMessage;

        IsStagedBannerVisible = engine.Phase == GamePhase.CaseStaged && engine.StagedCaseNumber.HasValue;
        StagedBannerText = engine.StagedCaseNumber.HasValue
            ? $"OPENING CASE #{engine.StagedCaseNumber}..."
            : string.Empty;

        // Result text
        string winnerPrefix = string.IsNullOrWhiteSpace(engine.ContestantName)
            ? "CONGRATULATIONS!"
            : $"CONGRATULATIONS, {engine.ContestantName.ToUpperInvariant()}!";

        ResultHeadline = engine.Outcome switch
        {
            GameOutcome.DealAccepted => $"DEAL ACCEPTED!  •  {winnerPrefix}",
            GameOutcome.NoDealSwappedCase => $"SWAPPED CASE!  •  {winnerPrefix}",
            GameOutcome.NoDealKeptCase => $"KEPT YOUR CASE!  •  {winnerPrefix}",
            _ => winnerPrefix
        };

        FormattedFinalPayout = engine.FinalPayout.HasValue
            ? CurrencyFormatter.Format(engine.FinalPayout.Value, engine.CurrencySymbol)
            : CurrencyFormatter.Format(0m, engine.CurrencySymbol);

        if (engine.Outcome == GameOutcome.DealAccepted && engine.ContestantCase != null)
        {
            string caseValText = engine.ContestantCase.IsOpened
                ? $"Your Case #{engine.ContestantCase.CaseNumber} held {CurrencyFormatter.FormatWithLabel(engine.ContestantCase.Amount, engine.ContestantCase.CustomLabel, engine.CurrencySymbol)}"
                : $"Your Case #{engine.ContestantCase.CaseNumber} is still sealed!";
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
                ? $"You swapped away Case #{engine.ContestantCase.CaseNumber} ({CurrencyFormatter.Format(engine.ContestantCase.Amount, engine.CurrencySymbol)})!"
                : $"You trusted Case #{engine.ContestantCase.CaseNumber} all the way to the end!";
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
                GamePhase.Ready => AudienceSceneMode.TitleScreen,
                GamePhase.BankerCalling => AudienceSceneMode.BankerCalling,
                GamePhase.BankerOffer => AudienceSceneMode.BankerOffer,
                GamePhase.GameOver => AudienceSceneMode.FinalResult,
                _ => AudienceSceneMode.GameBoard
            };

        IsTitleScreenVisible = EffectiveScene == AudienceSceneMode.TitleScreen;
        IsBankerCallingVisible = EffectiveScene == AudienceSceneMode.BankerCalling;
        IsBankerOfferVisible = EffectiveScene == AudienceSceneMode.BankerOffer;
        IsFinalTwoVisible = EffectiveScene == AudienceSceneMode.GameBoard && engine.Phase == GamePhase.FinalTwoDecision;
        IsFinalResultVisible = EffectiveScene == AudienceSceneMode.FinalResult;
        IsBlackoutVisible = EffectiveScene == AudienceSceneMode.Blackout;
    }

    public AudienceBroadcastPayload ToBroadcastPayload()
    {
        return new AudienceBroadcastPayload
        {
            EffectiveScene = EffectiveScene.ToString(),
            WelcomeTitle = WelcomeTitle,
            WelcomeSubtitle = WelcomeSubtitle,
            VenueName = VenueName,
            ContestantName = ContestantName,
            StatusBanner = StatusBanner,
            LastRevealBanner = LastRevealBanner,
            ContestantCaseNumber = ContestantCaseNumber,
            FormattedBankerOffer = FormattedBankerOffer,
            BankerMessage = BankerMessage,
            ResultHeadline = ResultHeadline,
            FormattedFinalPayout = FormattedFinalPayout,
            ResultSubtext = ResultSubtext,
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
