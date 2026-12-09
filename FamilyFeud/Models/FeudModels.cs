// Edited on Dec 8, 2026 @ 15:12:00 -> Add IsSuddenDeath flag for single-answer tie-breaker surveys
using CommunityToolkit.Mvvm.ComponentModel;

namespace FamilyFeud.Models;

public enum FeudGamePhase
{
    Ready,
    FaceOff,
    PlayingRound,
    StealAttempt,
    RoundComplete,
    GameOver
}

/// <summary>Round multiplier schedule. The 3x round is always last; Sudden Death follows it if nobody has 300.</summary>
public enum FeudGameFormat
{
    /// <summary>1x, 1x, 1x, 2x, 3x (five rounds).</summary>
    ThreeOneX = 0,
    /// <summary>1x, 1x, 2x, 3x (four rounds).</summary>
    TwoOneX = 1
}

public sealed record FeudFormatOption(FeudGameFormat Value, string Label);

public partial class SurveyAnswer : ObservableObject
{
    public long Id { get; set; }
    public long SurveyId { get; set; }
    public int Rank { get; set; }
    public string AnswerText { get; set; } = string.Empty;
    public int Points { get; set; }
    public string Synonyms { get; set; } = string.Empty;

    [ObservableProperty]
    private bool _isRevealed;

    public string RankLabel => Rank.ToString();
    public string PointsLabel => Points.ToString();
}

public sealed class FeudSurvey
{
    public long Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Question { get; set; } = string.Empty;
    public bool IsAdultOnly { get; set; }
    public bool IsSuddenDeath { get; set; }
    public bool IsBuiltIn { get; set; } = true;
    public int TimesPlayed { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<SurveyAnswer> Answers { get; set; } = [];

    public string CategoryBadge => IsSuddenDeath
        ? (IsAdultOnly ? "🔞 ⚡ Sudden Death (Tie-Breaker)" : "⚡ Sudden Death (Tie-Breaker)")
        : (IsAdultOnly ? $"🔞 {Category}" : Category);
    public int TotalPoints => Answers.Sum(a => a.Points);
    public string SummaryLabel => $"{Answers.Count} answers • {TotalPoints} pts";
}

public sealed class FeudSettings
{
    public string HostName { get; set; } = "DJ Host";
    public string VenueName { get; set; } = "Live Game Night";
    public bool AllowAdultCategory { get; set; } = true;
    public bool EnableSoundEffects { get; set; } = true;
    public double SoundVolume { get; set; } = 0.85;
    public bool AutoOpenAudienceDisplay { get; set; }
    public List<string> SelectedMonitorDeviceNames { get; set; } = [];
    public int AnswerTimerSeconds { get; set; } = 5;
    public FeudGameFormat GameFormat { get; set; } = FeudGameFormat.ThreeOneX;
}

public sealed class FeudGameRecord
{
    public long Id { get; set; }
    public DateTime PlayedUtc { get; set; } = DateTime.UtcNow;
    public string Team1Name { get; set; } = "Family 1";
    public string Team2Name { get; set; } = "Family 2";
    public int Team1Score { get; set; }
    public int Team2Score { get; set; }
    public string WinnerName { get; set; } = string.Empty;
    public string CategoryFilter { get; set; } = "All Categories";
    public int RoundsPlayed { get; set; }
    public string Notes { get; set; } = string.Empty;

    public string PlayedDateDisplay => PlayedUtc.ToLocalTime().ToString("MMM d, yyyy h:mm tt");
    public string ScoreSummary => $"{Team1Name} {Team1Score} — {Team2Score} {Team2Name}";
}

public sealed class HelpTopic
{
    public string Title { get; set; } = string.Empty;
    public string AccentColor { get; set; } = "#F59E0B";
    public string Summary { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
