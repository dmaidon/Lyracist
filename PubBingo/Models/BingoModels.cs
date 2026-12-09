// Created on Dec 9, 2026 @ 12:14:00 -> Core domain models, 1-75 ball helpers, patterns, settings, and game records for Pub Bingo
using CommunityToolkit.Mvvm.ComponentModel;

namespace PubBingo.Models;

public enum BingoLetter
{
    B = 0,
    I = 1,
    N = 2,
    G = 3,
    O = 4
}

public static class BingoBallHelper
{
    public const int MinBall = 1;
    public const int MaxBall = 75;

    public static BingoLetter GetLetter(int number)
    {
        if (number is < MinBall or > MaxBall)
            throw new ArgumentOutOfRangeException(nameof(number), "Bingo ball number must be between 1 and 75.");

        return ((number - 1) / 15) switch
        {
            0 => BingoLetter.B,
            1 => BingoLetter.I,
            2 => BingoLetter.N,
            3 => BingoLetter.G,
            _ => BingoLetter.O
        };
    }

    public static string GetLetterString(int number) => GetLetter(number).ToString();

    public static string FormatCall(int number) => $"{GetLetterString(number)}-{number}";

    public static string GetColumnAccentHex(BingoLetter letter) => letter switch
    {
        BingoLetter.B => "#3B82F6", // Electric Blue
        BingoLetter.I => "#EF4444", // Ruby Red
        BingoLetter.N => "#F59E0B", // Gold Amber
        BingoLetter.G => "#10B981", // Pub Emerald
        _ => "#A855F7"              // Neon Purple
    };

    public static string GetColumnAccentHex(int number) => GetColumnAccentHex(GetLetter(number));

    public static (int Min, int Max) GetRange(BingoLetter letter) => letter switch
    {
        BingoLetter.B => (1, 15),
        BingoLetter.I => (16, 30),
        BingoLetter.N => (31, 45),
        BingoLetter.G => (46, 60),
        _ => (61, 75)
    };
}

public sealed class BingoPatternDefinition
{
    public long Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Classic";
    public string ShortRule { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 25-element row-major boolean mask (5 rows x 5 columns; index = row * 5 + col; center FREE space is index 12).
    /// True indicates cells highlighted on the 5x5 pattern indicator card.
    /// </summary>
    public bool[] Cells { get; set; } = new bool[25];

    /// <summary>
    /// True for multi-line options (e.g. Standard Bingo or Double Bingo) where the cells show a representative or full guide
    /// and any qualifying line combination wins.
    /// </summary>
    public bool IsAnyLinePattern { get; set; }

    public bool FreeSpaceIncluded { get; set; } = true;
    public bool IsBuiltIn { get; set; } = true;

    public int RequiredMarkedSquares => Cells.Count(c => c);
}

public partial class PatternCellItem : ObservableObject
{
    public int Row { get; init; }
    public int Column { get; init; }
    public bool IsCenterFree => Row == 2 && Column == 2;
    public string Label => IsCenterFree ? "★" : string.Empty;
    public string HostLabel => IsCenterFree ? "FREE" : string.Empty;

    [ObservableProperty] private bool _isActive;
    [ObservableProperty] private bool _isFreeSpaceActive;
}

public partial class MasterBoardBallItem : ObservableObject
{
    public required int Number { get; init; }
    public BingoLetter Letter => BingoBallHelper.GetLetter(Number);
    public string LetterText => Letter.ToString();
    public string CallCode => BingoBallHelper.FormatCall(Number);
    public string ColumnAccentHex => BingoBallHelper.GetColumnAccentHex(Letter);

    [ObservableProperty] private bool _isCalled;
    [ObservableProperty] private bool _isCurrentCall;
    [ObservableProperty] private int _callOrder;
}

public sealed class RecentCallChip
{
    public required int Number { get; init; }
    public required int CallOrder { get; init; }
    public string LetterText => BingoBallHelper.GetLetterString(Number);
    public string CallCode => BingoBallHelper.FormatCall(Number);
    public string AccentHex => BingoBallHelper.GetColumnAccentHex(Number);
}

public sealed class BingoSettings
{
    public string HostName { get; set; } = "DJ Host";
    public string VenueName { get; set; } = "Live Pub Bingo Night";
    public string DefaultPrizeText { get; set; } = "$25 Bar Tab";
    public string LastPatternKey { get; set; } = "standard";
    public bool FreeSpaceWild { get; set; } = true;
    public bool EnableSoundEffects { get; set; } = true;
    public double SoundVolume { get; set; } = 0.85;
    public bool AnimateBallRoll { get; set; } = true;
    public int AutoCallIntervalSeconds { get; set; } = 6;
    public bool AutoOpenAudienceDisplay { get; set; }
    public List<string> SelectedMonitorDeviceNames { get; set; } = [];
}

public sealed class BingoGameRecord
{
    public long Id { get; set; }
    public DateTime PlayedUtc { get; set; } = DateTime.UtcNow;
    public int GameNumber { get; set; } = 1;
    public string PatternName { get; set; } = string.Empty;
    public string WinnerName { get; set; } = string.Empty;
    public string PrizeText { get; set; } = string.Empty;
    public int BallsCalledCount { get; set; }
    public string WinningBallCall { get; set; } = string.Empty;
    public string CalledNumbersCsv { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;

    public string PlayedDateDisplay => PlayedUtc.ToLocalTime().ToString("MMM d, yyyy h:mm tt");
    public string SummaryDisplay => $"{PatternName} • {BallsCalledCount} balls (Last: {WinningBallCall})";
}

public sealed class HelpTopic
{
    public string Title { get; set; } = string.Empty;
    public string AccentColor { get; set; } = "#F59E0B";
    public string Summary { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
