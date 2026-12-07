// Edited on Dec 7, 2026 @ 14:00:00 -> Add offer rounding setting and save the Wildcard multiplier
using System.Collections.Generic;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using Lyracist.Shared;

namespace DealOrNoDeal.Models;

public class BankerOfferRecord
{
    public int RoundNumber { get; set; }
    public int CasesRemaining { get; set; }
    public decimal SuggestedAmount { get; set; }
    public decimal ActualAmount { get; set; }
    public decimal ExpectedValue { get; set; }
    public string BankerMessage { get; set; } = string.Empty;
    public string Decision { get; set; } = "Pending";
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    public string FormattedOffer => CurrencyFormatter.FormatOffer(ActualAmount);
    public string FormattedSuggested => CurrencyFormatter.FormatOffer(SuggestedAmount);
    public string FormattedEv => CurrencyFormatter.FormatOffer(ExpectedValue);
}

public class GameEventEntry
{
    public int RoundNumber { get; set; }
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public string EventType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal? Amount { get; set; }

    public string TimeDisplay => TimestampUtc.ToLocalTime().ToString("HH:mm:ss");
}

public class CaseSnapshot
{
    public int CaseNumber { get; set; }
    public decimal Amount { get; set; }
    public string CustomLabel { get; set; } = string.Empty;
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PrizeTier Tier { get; set; }
    public bool IsOpened { get; set; }
    public bool IsContestantCase { get; set; }
    public int? OpenedInRound { get; set; }
}

public class GameSnapshot
{
    public string TelemetrySessionId { get; set; } = string.Empty;
    public long? SavedGameId { get; set; }
    public long? PresetId { get; set; }
    public string PresetName { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = "$";
    public string ContestantName { get; set; } = string.Empty;
    public string HostName { get; set; } = "Guest DJ";
    public bool EnableVenueBranding { get; set; } = true;
    public string VenueName { get; set; } = string.Empty;
    public string VenueTagline { get; set; } = string.Empty;
    public string VenueLogoPath { get; set; } = string.Empty;
    public string VenueBrandColorHex { get; set; } = "#F59E0B";
    public string Notes { get; set; } = string.Empty;
    public BankerPersonality BankerPersonality { get; set; } = BankerPersonality.Classic;
    public bool DramaticProveoutOffers { get; set; } = true;
    public double WildcardMultiplier { get; set; }
    public GamePhase Phase { get; set; }
    public GameOutcome Outcome { get; set; }
    public int CurrentRound { get; set; }
    public int CasesRemainingToOpenThisRound { get; set; }
    public int? ContestantCaseNumber { get; set; }
    public int? StagedCaseNumber { get; set; }
    public decimal? CurrentBankerOffer { get; set; }
    public decimal? SuggestedBankerOffer { get; set; }
    public string CurrentBankerMessage { get; set; } = string.Empty;
    public decimal? AcceptedDealAmount { get; set; }
    public decimal? FinalPayout { get; set; }
    public bool SwappedFinalCase { get; set; }
    public List<int> RoundSchedule { get; set; } = [];
    public List<PrizeSlotDefinition> PrizeSlots { get; set; } = [];
    public List<CaseSnapshot> Cases { get; set; } = [];
    public List<BankerOfferRecord> OfferHistory { get; set; } = [];
    public List<GameEventEntry> EventLog { get; set; } = [];
    public DateTime StartedUtc { get; set; } = DateTime.UtcNow;
    public decimal? LastRevealedAmount { get; set; }
    public int? LastRevealedCaseNumber { get; set; }
}

public class SavedGameRecord
{
    public long Id { get; set; }
    public string SaveTitle { get; set; } = string.Empty;
    public string ContestantName { get; set; } = string.Empty;
    public string HostName { get; set; } = "Guest DJ";
    public bool EnableVenueBranding { get; set; } = true;
    public string VenueName { get; set; } = string.Empty;
    public string VenueTagline { get; set; } = string.Empty;
    public string VenueLogoPath { get; set; } = string.Empty;
    public string VenueBrandColorHex { get; set; } = "#F59E0B";
    public long? PresetId { get; set; }
    public string PresetName { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = "$";
    public int CaseCount { get; set; }
    public GameOutcome Outcome { get; set; }
    public GamePhase CurrentPhase { get; set; }
    public int? ContestantCaseNumber { get; set; }
    public decimal? ContestantCaseValue { get; set; }
    public decimal? FinalPayout { get; set; }
    public decimal? HighestBankerOffer { get; set; }
    public int RoundsPlayed { get; set; }
    public int CasesOpenedCount { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string SnapshotJson { get; set; } = string.Empty;
    public DateTime StartedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }

    public bool IsInProgress => Outcome == GameOutcome.InProgress;
    public bool IsCompleted => Outcome is GameOutcome.DealAccepted or GameOutcome.NoDealKeptCase or GameOutcome.NoDealSwappedCase;

    public string OutcomeLabel => Outcome switch
    {
        GameOutcome.InProgress => "In Progress (Saved)",
        GameOutcome.DealAccepted => "DEAL Accepted",
        GameOutcome.NoDealKeptCase => "NO DEAL — Kept Case",
        GameOutcome.NoDealSwappedCase => "NO DEAL — Swapped Case",
        GameOutcome.Abandoned => "Abandoned",
        _ => Outcome.ToString()
    };

    public string FinalPayoutFormatted => FinalPayout.HasValue
        ? (Outcome == GameOutcome.DealAccepted
            ? CurrencyFormatter.FormatOffer(FinalPayout.Value, CurrencySymbol)
            : CurrencyFormatter.Format(FinalPayout.Value, CurrencySymbol))
        : "—";

    public string ContestantCaseValueFormatted => ContestantCaseValue.HasValue
        ? CurrencyFormatter.Format(ContestantCaseValue.Value, CurrencySymbol)
        : "—";

    public string HighestOfferFormatted => HighestBankerOffer.HasValue
        ? CurrencyFormatter.FormatOffer(HighestBankerOffer.Value, CurrencySymbol)
        : "—";

    public string BeatTheBankerLabel
    {
        get
        {
            if (!IsCompleted || !FinalPayout.HasValue || !ContestantCaseValue.HasValue)
            {
                return "—";
            }

            if (Outcome == GameOutcome.DealAccepted)
            {
                decimal diff = FinalPayout.Value - ContestantCaseValue.Value;
                if (diff > 0) return $"Beat Banker (+{CurrencyFormatter.Format(diff, CurrencySymbol)})";
                if (diff < 0) return $"Left {CurrencyFormatter.Format(Math.Abs(diff), CurrencySymbol)} on table";
                return "Even Break";
            }

            if (HighestBankerOffer.HasValue)
            {
                decimal diff = FinalPayout.Value - HighestBankerOffer.Value;
                if (diff > 0) return $"Beat Top Offer (+{CurrencyFormatter.Format(diff, CurrencySymbol)})";
                if (diff < 0) return $"Below Top Offer ({CurrencyFormatter.Format(diff, CurrencySymbol)})";
                return "Matched Top Offer";
            }

            return "Played to End";
        }
    }

    public string DateDisplay => UpdatedUtc.ToLocalTime().ToString("MMM d, yyyy  h:mm tt");
}

public class GameHistoryStats
{
    public int TotalCompletedGames { get; set; }
    public int InProgressSaves { get; set; }
    public int DealsTaken { get; set; }
    public int PlayedToEnd { get; set; }
    public decimal BiggestPayout { get; set; }
    public decimal TotalPayouts { get; set; }
    public decimal AveragePayout { get; set; }
    public string TopWinnerName { get; set; } = "—";
}

public class DealSettings
{
    public long ActivePresetId { get; set; }
    public string HostName { get; set; } = "Guest DJ";
    public bool EnableVenueBranding { get; set; } = true;
    public string VenueName { get; set; } = string.Empty;
    public string VenueTagline { get; set; } = string.Empty;
    public string VenueLogoPath { get; set; } = string.Empty;
    public string VenueBrandColorHex { get; set; } = "#F59E0B";
    public string WelcomeTitle { get; set; } = "DEAL OR NO DEAL";
    public string WelcomeSubtitle { get; set; } = "Pick Your Case • Beat The Banker";
    public bool ShowPreGameBanner { get; set; } = true;
    public string PreGameEditionBadge { get; set; } = "💼 LIVE GAME SHOW EDITION";
    public string PreGameTopPrizeLabel { get; set; } = "TOP PRIZE";
    public string PreGamePromoMessage { get; set; } = "Sign up with your host for a chance to open a Case & Beat The Banker!";
    public bool ShowPreGameTopPrize { get; set; } = true;
    public bool ShowPreGameHosts { get; set; } = true;
    public bool ShowPreGameVenue { get; set; } = true;
    public bool AllowPhoneSignIn { get; set; } = true;
    public CaseVisualStyle CaseVisualStyle { get; set; } = CaseVisualStyle.ClassicBriefcase;
    public BankerPersonality BankerPersonality { get; set; } = BankerPersonality.Classic;
    public bool SuspenseRevealMode { get; set; } = false;
    public BadgeRemovalMode BadgeRemovalMode { get; set; } = BadgeRemovalMode.Automatic;
    public double BadgeAutoRemoveSeconds { get; set; } = 2.5;
    public bool AllowSwapAtFinalTwo { get; set; } = true;
    public bool DramaticProveoutOffers { get; set; } = true;
    /// <summary>Banker offers round to this step (1, 5 or 10). 0 keeps dollars and cents.</summary>
    public int OfferRoundingStep { get; set; }
    public bool AutoSaveInProgress { get; set; } = true;
    public bool EnableSoundEffects { get; set; } = true;
    public bool EnableBackgroundMusic { get; set; } = true;
    public double SoundVolume { get; set; } = 0.85;
    public double RevealBackdropOpacity { get; set; } = 0.55;
    public bool ShowExpectedValueToHost { get; set; } = true;
    public bool ShowCaseValuesOnProveout { get; set; } = true;
    public List<string> SelectedMonitorDeviceNames { get; set; } = [];
    public DisplayTarget PreferredCastTarget { get; set; } = DisplayTarget.Monitor;
    public int WebCastPort { get; set; } = 8088;
    public bool AutoOpenAudienceDisplay { get; set; }
    public bool AutoCheckForUpdates { get; set; } = true;
    public string SkippedUpdateVersion { get; set; } = string.Empty;
    public string UpdateManifestUrl { get; set; } = AppUpdateService.DefaultDealOrNoDealManifestUrl;
}

public partial class DisplayMonitorItem : ObservableObject
{
    public int Index { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int X { get; set; }
    public int Y { get; set; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isProjecting;

    public string DisplayLabel =>
        $"Monitor {Index + 1}{(IsPrimary ? " (Primary)" : "")} — {Width}×{Height}  [{DeviceName}]";
}

public class HelpTopic
{
    public string Title { get; set; } = string.Empty;
    public string AccentColor { get; set; } = "#F59E0B";
    public string Summary { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public partial class ContestantApplicant : ObservableObject
{
    public long Id { get; set; }

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SourceBadge))]
    private string _source = "Host";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusBadge))]
    private bool _isEligible = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusBadge))]
    private bool _hasWon;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public string SourceBadge => string.Equals(Source, "Phone", StringComparison.OrdinalIgnoreCase)
        ? "📱 Phone"
        : "🎙️ Host";

    public string StatusBadge => HasWon
        ? "🏆 Drawn"
        : (IsEligible ? "✅ In Pool" : "⏸ Paused");

    public string TimeDisplay => CreatedUtc.ToLocalTime().ToString("h:mm tt");
}

public sealed class ApplicantPortalInfo
{
    public bool IsOpen { get; set; } = true;
    public string VenueName { get; set; } = string.Empty;
    public string VenueTagline { get; set; } = string.Empty;
    public string VenueLogoDataUri { get; set; } = string.Empty;
    public string VenueBrandColorHex { get; set; } = "#F59E0B";
    public string HostName { get; set; } = string.Empty;
    public string EditionBadge { get; set; } = "💼 LIVE GAME SHOW EDITION";
    public string TopPrize { get; set; } = "$1,000,000";
    public int ApplicantCount { get; set; }
}

public sealed class ApplicantSubmitResult
{
    public bool Ok { get; set; }
    public bool AlreadyEntered { get; set; }
    public string FormattedName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int ApplicantCount { get; set; }
}

public sealed class AudienceOfferBadge
{
    public int RoundNumber { get; set; }
    public string RoundLabel { get; set; } = string.Empty;
    public string FormattedAmount { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public bool IsDealAccepted { get; set; }
    public bool IsWhatIf { get; set; }
    public bool IsHighestOffer { get; set; }
}
