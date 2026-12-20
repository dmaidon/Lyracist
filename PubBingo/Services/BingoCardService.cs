// Created on Dec 20, 2026 @ 11:03:00 -> Cryptographic 5x5 Bingo card generator and pattern win verifier for mobile players
using System.Security.Cryptography;
using PubBingo.Models;

namespace PubBingo.Services;

public sealed class BingoCardCheckResult
{
    public bool IsWinner { get; init; }
    public int[] MatchedIndices { get; init; } = [];
    public int[] WinningLineIndices { get; init; } = [];
    public string Reason { get; init; } = string.Empty;

    /// <summary>Fewest squares still needed to win (0 = winner, 99 = unknown/invalid).</summary>
    public int SquaresAway { get; init; } = BingoCardService.UnknownAway;
}

public static class BingoCardService
{
    public const int UnknownAway = 99;

    private static readonly int[][] StandardLines =
    [
        // Rows
        [0, 1, 2, 3, 4],
        [5, 6, 7, 8, 9],
        [10, 11, 12, 13, 14],
        [15, 16, 17, 18, 19],
        [20, 21, 22, 23, 24],
        // Columns
        [0, 5, 10, 15, 20],
        [1, 6, 11, 16, 21],
        [2, 7, 12, 17, 22],
        [3, 8, 13, 18, 23],
        [4, 9, 14, 19, 24],
        // Diagonals
        [0, 6, 12, 18, 24],
        [4, 8, 12, 16, 20]
    ];

    /// <summary>
    /// Generates a valid 25-element row-major 5x5 Bingo card (index 12 = 0 for FREE space).
    /// B: 1-15, I: 16-30, N: 31-45, G: 46-60, O: 61-75.
    /// </summary>
    public static int[] GenerateCardNumbers()
    {
        int[] card = new int[25];
        for (int col = 0; col < 5; col++)
        {
            var letter = (BingoLetter)col;
            var (min, max) = BingoBallHelper.GetRange(letter);
            var pool = Enumerable.Range(min, max - min + 1).ToArray();
            Shuffle(pool);

            for (int row = 0; row < 5; row++)
            {
                int idx = row * 5 + col;
                card[idx] = (row == 2 && col == 2) ? 0 : pool[row];
            }
        }
        return card;
    }

    public static string GetCardSignature(int[] numbers) => string.Join(",", numbers);

    public static int[] GenerateUniqueCard(HashSet<string> existingSignatures)
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            var card = GenerateCardNumbers();
            var sig = GetCardSignature(card);
            if (existingSignatures.Add(sig))
                return card;
        }
        var fallback = GenerateCardNumbers();
        existingSignatures.Add(GetCardSignature(fallback));
        return fallback;
    }

    /// <summary>
    /// Evaluates a player's 5x5 card against the currently called numbers and active winning pattern.
    /// </summary>
    public static BingoCardCheckResult EvaluateCard(
        int[] cardNumbers,
        IReadOnlyCollection<int> calledNumbers,
        BingoPatternDefinition pattern,
        bool freeSpaceWild = true)
    {
        if (cardNumbers == null || cardNumbers.Length != 25)
        {
            return new BingoCardCheckResult { IsWinner = false, Reason = "Invalid card." };
        }

        var calledSet = calledNumbers is HashSet<int> hs ? hs : [.. calledNumbers];
        var matched = new List<int>(25);

        bool IsCellSatisfied(int index)
        {
            if (index == 12)
                return freeSpaceWild;
            return calledSet.Contains(cardNumbers[index]);
        }

        for (int i = 0; i < 25; i++)
        {
            if (IsCellSatisfied(i))
                matched.Add(i);
        }

        bool isDouble = string.Equals(pattern.Key, "double", StringComparison.OrdinalIgnoreCase);
        bool isAnyLine = pattern.IsAnyLinePattern || string.Equals(pattern.Key, "standard", StringComparison.OrdinalIgnoreCase);

        if (isAnyLine || isDouble)
        {
            var completedLines = new List<int[]>();
            foreach (var line in StandardLines)
            {
                if (line.All(IsCellSatisfied))
                {
                    completedLines.Add(line);
                }
            }

            var lineMasks = StandardLines
                .Select(l => l.Where(i => !IsCellSatisfied(i)).Aggregate(0, (m, i) => m | (1 << i)))
                .ToArray();
            int away = isDouble ? MinUnionMissing(lineMasks) : lineMasks.Min(m => System.Numerics.BitOperations.PopCount((uint)m));

            int requiredLines = isDouble ? 2 : 1;
            if (completedLines.Count >= requiredLines)
            {
                var winIndices = completedLines
                    .Take(requiredLines)
                    .SelectMany(l => l)
                    .Distinct()
                    .OrderBy(i => i)
                    .ToArray();

                return new BingoCardCheckResult
                {
                    IsWinner = true,
                    MatchedIndices = [.. matched],
                    WinningLineIndices = winIndices,
                    SquaresAway = 0,
                    Reason = isDouble ? "Double Bingo verified!" : "Standard Bingo line verified!"
                };
            }

            return new BingoCardCheckResult
            {
                IsWinner = false,
                MatchedIndices = [.. matched],
                SquaresAway = away,
                Reason = isDouble
                    ? $"Needs {requiredLines - completedLines.Count} more complete line(s)."
                    : "No complete 5-in-a-row line yet."
            };
        }

        // Fixed-mask pattern (4-Corners, Z-Diagonal, Letter X, Blackout, custom, etc.)
        var requiredIndices = new List<int>();
        for (int i = 0; i < 25 && i < pattern.Cells.Length; i++)
        {
            if (pattern.Cells[i])
                requiredIndices.Add(i);
        }

        if (requiredIndices.Count == 0)
        {
            return new BingoCardCheckResult
            {
                IsWinner = false,
                MatchedIndices = [.. matched],
                Reason = "Pattern has no required squares."
            };
        }

        var missing = requiredIndices.Where(i => !IsCellSatisfied(i)).ToArray();
        if (missing.Length == 0)
        {
            return new BingoCardCheckResult
            {
                IsWinner = true,
                MatchedIndices = [.. matched],
                WinningLineIndices = [.. requiredIndices],
                SquaresAway = 0,
                Reason = $"{pattern.Name} verified!"
            };
        }

        return new BingoCardCheckResult
        {
            IsWinner = false,
            MatchedIndices = [.. matched],
            SquaresAway = missing.Length,
            Reason = $"{missing.Length} pattern square(s) not called yet."
        };
    }

    // Fewest distinct squares missing to complete any two lines (shared squares count once).
    private static int MinUnionMissing(int[] lineMasks)
    {
        int best = int.MaxValue;
        for (int i = 0; i < lineMasks.Length; i++)
            for (int j = i + 1; j < lineMasks.Length; j++)
                best = Math.Min(best, System.Numerics.BitOperations.PopCount((uint)(lineMasks[i] | lineMasks[j])));
        return best;
    }

    private static void Shuffle(int[] values)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
