// Edited on Dec 1, 2026 @ 16:04:00 -> Use Barrel / Barrels wording in Banker quips and messages
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using DealOrNoDeal.Models;

namespace DealOrNoDeal.Services;

public record BankerCalculationResult(
    decimal SuggestedOffer,
    decimal ExpectedValue,
    decimal RootMeanSquare,
    decimal MinRemaining,
    decimal MaxRemaining,
    double RoundGenerosityFactor,
    string SuggestedMessage);

public static class BankerEngine
{
    public static BankerCalculationResult CalculateOffer(
        IReadOnlyList<decimal> remainingAmounts,
        int totalCases,
        int currentRound,
        BankerPersonality personality,
        decimal? lastOpenedAmount = null,
        decimal? boardTopPrize = null,
        double? wildcardMultiplier = null)
    {
        if (remainingAmounts == null || remainingAmounts.Count == 0)
        {
            return new BankerCalculationResult(0m, 0m, 0m, 0m, 0m, 0, "The board is clear.");
        }

        decimal min = remainingAmounts.Min();
        decimal max = remainingAmounts.Max();
        decimal ev = remainingAmounts.Average();

        // Root-mean-square weights the big prizes slightly higher early on, mimicking TV show psychology
        double meanSq = remainingAmounts.Average(a => (double)a * (double)a);
        decimal rms = (decimal)Math.Sqrt(meanSq);

        int remainingCount = remainingAmounts.Count;
        int totalToOpen = Math.Max(1, totalCases - 2);
        int openedSoFar = Math.Clamp(totalCases - remainingCount, 0, totalToOpen);
        double progress = (double)openedSoFar / totalToOpen; // 0.0 -> 1.0

        // Progressive generosity curve: ~28% in early rounds up to ~95% at final two
        double baseFactor = 0.26 + (0.68 * Math.Pow(progress, 1.35));

        double personalityMultiplier = personality switch
        {
            BankerPersonality.Stingy => 0.84,
            BankerPersonality.Classic => 1.00,
            BankerPersonality.Generous => 1.14,
            BankerPersonality.Wildcard => wildcardMultiplier ?? RollWildcardMultiplier(),
            _ => 1.00
        };

        // Blend EV (75%) and RMS (25%) early, converging to pure EV at the end
        double rmsWeight = 0.25 * (1.0 - progress);
        decimal blendedBase = (ev * (decimal)(1.0 - rmsWeight)) + (rms * (decimal)rmsWeight);

        double effectiveFactor = Math.Clamp(baseFactor * personalityMultiplier, 0.15, 1.05);
        decimal rawOffer = blendedBase * (decimal)effectiveFactor;

        // Clamp strictly within [min, max] when >1 case remains (except wild generosity capped at 99% of max)
        if (remainingCount > 1 && max > min)
        {
            decimal upper = Math.Max(min, max * 0.98m);
            rawOffer = Math.Clamp(rawOffer, min, upper);
        }

        decimal roundedOffer = RoundForShow(rawOffer, max);
        string message = BuildBankerMessage(remainingAmounts, max, boardTopPrize ?? max, lastOpenedAmount, currentRound, personality);

        return new BankerCalculationResult(
            SuggestedOffer: roundedOffer,
            ExpectedValue: Math.Round(ev, 2),
            RootMeanSquare: Math.Round(rms, 2),
            MinRemaining: min,
            MaxRemaining: max,
            RoundGenerosityFactor: Math.Round(effectiveFactor * 100.0, 1),
            SuggestedMessage: message);
    }

    /// <summary>Random Wildcard multiplier in 0.82 .. 1.18. Roll once per round and reuse so previews match the real offer.</summary>
    public static double RollWildcardMultiplier() => 0.82 + (RandomNumberGenerator.GetInt32(0, 37) / 100.0);

    public static decimal RoundForShow(decimal rawAmount, decimal scaleMax)
    {
        if (rawAmount <= 0m) return 0m;

        decimal step = scaleMax switch
        {
            >= 500000m when rawAmount >= 10000m => 1000m,
            >= 100000m when rawAmount >= 1000m => 500m,
            >= 10000m when rawAmount >= 500m => 100m,
            >= 1000m when rawAmount >= 100m => 25m,
            >= 200m when rawAmount >= 20m => 5m,
            >= 20m when rawAmount >= 5m => 1m,
            >= 2m => 0.50m,
            _ => 0.05m
        };

        decimal rounded = Math.Round(rawAmount / step, MidpointRounding.AwayFromZero) * step;
        return Math.Max(step == 0.05m ? 0.01m : Math.Min(rawAmount, step), rounded);
    }

    private static string BuildBankerMessage(
        IReadOnlyList<decimal> remaining,
        decimal maxRemaining,
        decimal boardTopPrize,
        decimal? lastOpenedAmount,
        int round,
        BankerPersonality personality)
    {
        if (lastOpenedAmount.HasValue && boardTopPrize > 0 && lastOpenedAmount.Value >= boardTopPrize)
        {
            return "Ouch! The top prize is gone. Take this lifeline while it's still on the table.";
        }

        if (remaining.Count == 2)
        {
            return "Two barrels left — fifty-fifty odds. Lock in guaranteed money or gamble it all!";
        }

        bool topStillAlive = maxRemaining >= boardTopPrize && boardTopPrize > 0;
        if (topStillAlive && round >= 4)
        {
            return "The grand prize is STILL on the board! I'm putting serious money up to buy your barrel.";
        }

        return personality switch
        {
            BankerPersonality.Stingy => "You'll have to earn every dollar tonight. Take it or keep opening barrels!",
            BankerPersonality.Generous => "I'm feeling generous tonight — walk away a guaranteed winner right now!",
            BankerPersonality.Wildcard => "Feeling lucky? Let's shake things up with a bold offer.",
            _ => topStillAlive
                ? "Strong board so far. Will you play it safe or risk it for the top prize?"
                : "The board is tightening up. Deal... or No Deal?"
        };
    }
}
