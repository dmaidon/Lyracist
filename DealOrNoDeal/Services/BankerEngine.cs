// Edited on Dec 7, 2026 @ 14:00:00 -> Add optional offer rounding step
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
    private static readonly double[] MulliganKnotsP =
    [
        0.0,
        6.0 / 24.0,   // Round 1 (20 left on 26-case board)
        11.0 / 24.0,  // Round 2 (15 left)
        15.0 / 24.0,  // Round 3 (11 left)
        18.0 / 24.0,  // Round 4 (8 left)
        20.0 / 24.0,  // Round 5 (6 left)
        21.0 / 24.0,  // Round 6 (5 left)
        22.0 / 24.0,  // Round 7 (4 left)
        23.0 / 24.0,  // Round 8 (3 left)
        1.0           // Round 9 (Final 2 cases)
    ];

    // Empirical EV generosity curve measured across 2,174 live offers in Mulligan's PowerPoint
    // (15.4% -> 17.7% -> 26.5% -> 35.2% -> 48.1% -> smooth 60.0%..67.5% late-round progression,
    // matching Mulligan's ~63% late-round EV budget without PowerPoint's RNG whiplash or <MinRemaining bug).
    private static readonly double[] MulliganKnotsF =
    [
        0.1200, // Pre-Round 1 preview (26 cases)
        0.1543, // Round 1 (20 left — PPT mean 15.43%, range 9.4%–19.2%)
        0.1773, // Round 2 (15 left — PPT mean 17.73%, range 10.9%–22.4%)
        0.2650, // Round 3 (11 left — PPT mean 26.30%, range 16.4%–33.6%)
        0.3520, // Round 4 (8 left  — PPT mean 35.17%, range 21.8%–45.0%)
        0.4810, // Round 5 (6 left  — PPT mean 48.09%, range 30.0%–61.1%)
        0.6000, // Round 6 (5 left  — PPT late band 38.4%–79.5%, mean ~62.8%)
        0.6300, // Round 7 (4 left)
        0.6550, // Round 8 (3 left)
        0.6750  // Round 9 (Final 2 left)
    ];

    public static bool IsMulliganPreset(string? presetName) =>
        !string.IsNullOrWhiteSpace(presetName) &&
        presetName.Contains("Mulligan", StringComparison.OrdinalIgnoreCase);

    public static BankerCalculationResult CalculateOffer(
        IReadOnlyList<decimal> remainingAmounts,
        int totalCases,
        int currentRound,
        BankerPersonality personality,
        decimal? lastOpenedAmount = null,
        decimal? boardTopPrize = null,
        double? wildcardMultiplier = null,
        decimal? previousRoundExpectedValue = null,
        bool applyDramaticProveoutBoost = false)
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

        if (personality == BankerPersonality.Mulligan)
        {
            decimal effectiveTop = boardTopPrize ?? max;
            decimal mulliganRaw = CalculateMulliganRawOffer(remainingAmounts, progress, min, max, ev, previousRoundExpectedValue);
            decimal mulliganRounded = Math.Max(min, RoundForShow(mulliganRaw, max));
            if (applyDramaticProveoutBoost)
            {
                mulliganRounded = ApplyDramaticProveoutBoost(mulliganRounded, remainingAmounts, effectiveTop);
            }
            double mulliganPct = ev > 0m ? (double)(mulliganRounded / ev) * 100.0 : 0.0;
            string mulliganMsg = BuildBankerMessage(remainingAmounts, max, effectiveTop, lastOpenedAmount, currentRound, personality);

            return new BankerCalculationResult(
                SuggestedOffer: mulliganRounded,
                ExpectedValue: Math.Round(ev, 2),
                RootMeanSquare: Math.Round(rms, 2),
                MinRemaining: min,
                MaxRemaining: max,
                RoundGenerosityFactor: Math.Round(mulliganPct, 1),
                SuggestedMessage: mulliganMsg);
        }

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

        // Never offer below the minimum remaining case on the board (and cap below max when >1 distinct amount remains)
        if (remainingCount > 1 && max > min)
        {
            decimal upper = Math.Max(min, max * 0.98m);
            rawOffer = Math.Clamp(rawOffer, min, upper);
        }
        else
        {
            rawOffer = Math.Max(min, rawOffer);
        }

        decimal effectiveTopPrize = boardTopPrize ?? max;
        decimal roundedOffer = Math.Max(min, RoundForShow(rawOffer, max));
        if (applyDramaticProveoutBoost)
        {
            roundedOffer = ApplyDramaticProveoutBoost(roundedOffer, remainingAmounts, effectiveTopPrize);
        }
        double reportedPct = ev > 0m ? (double)(roundedOffer / ev) * 100.0 : effectiveFactor * 100.0;
        string message = BuildBankerMessage(remainingAmounts, max, effectiveTopPrize, lastOpenedAmount, currentRound, personality);

        return new BankerCalculationResult(
            SuggestedOffer: roundedOffer,
            ExpectedValue: Math.Round(ev, 2),
            RootMeanSquare: Math.Round(rms, 2),
            MinRemaining: min,
            MaxRemaining: max,
            RoundGenerosityFactor: Math.Round(reportedPct, 1),
            SuggestedMessage: message);
    }

    /// <summary>
    /// Boosts post-Deal Proveout ("What If?") offers by 18%–25% (capped at 90% of Expected Value and 95% of Max Remaining)
    /// ONLY when at least one major prize (&gt;= 50% of <paramref name="boardTopPrize"/>) is still unopened on the board.
    /// Leaves Proveout offers untouched when top prizes have already been eliminated.
    /// </summary>
    public static decimal ApplyDramaticProveoutBoost(
        decimal baseOffer,
        IReadOnlyList<decimal> remainingAmounts,
        decimal boardTopPrize)
    {
        if (remainingAmounts == null || remainingAmounts.Count < 2 || boardTopPrize <= 0m)
        {
            return baseOffer;
        }

        decimal min = remainingAmounts.Min();
        decimal max = remainingAmounts.Max();
        if (max <= min || max < boardTopPrize * 0.50m)
        {
            return Math.Max(min, baseOffer);
        }

        decimal ev = remainingAmounts.Average();
        double topRatio = Math.Clamp((double)(max / boardTopPrize), 0.50, 1.0);
        double t = (topRatio - 0.50) / 0.50; // 0.0 at 50% of Top Prize -> 1.0 at 100% Top Prize
        decimal boostMultiplier = 1.18m + (0.07m * (decimal)t); // +18% up to +25%

        decimal ceiling = Math.Max(baseOffer, Math.Min(ev * 0.90m, max * 0.95m));
        decimal boosted = Math.Min(baseOffer * boostMultiplier, ceiling);
        return Math.Max(min, RoundForShow(boosted, max));
    }

    private static decimal CalculateMulliganRawOffer(
        IReadOnlyList<decimal> remainingAmounts,
        double progress,
        decimal min,
        decimal max,
        decimal ev,
        decimal? previousRoundExpectedValue)
    {
        int n = remainingAmounts.Count;
        double p = Math.Clamp(progress, 0.0, 1.0);
        double factor = MulliganKnotsF[^1];
        for (int i = 0; i < MulliganKnotsP.Length - 1; i++)
        {
            if (p <= MulliganKnotsP[i + 1])
            {
                double span = MulliganKnotsP[i + 1] - MulliganKnotsP[i];
                double t = span > 0 ? (p - MulliganKnotsP[i]) / span : 0.0;
                factor = MulliganKnotsF[i] + (t * (MulliganKnotsF[i + 1] - MulliganKnotsF[i]));
                break;
            }
        }

        // Gentle round-over-round EV momentum so knocking out low cases always nudges offers up and losing $750/$1,000 pulls back cleanly
        double evRatio = previousRoundExpectedValue is > 0m && ev > 0m
            ? Math.Clamp((double)(ev / previousRoundExpectedValue.Value), 0.50, 1.60)
            : 1.0;
        double momentum = Math.Pow(evRatio, 0.18);

        decimal offer = ev * (decimal)(factor * momentum);
        if (n > 1 && max > min)
        {
            // Match Mulligan's ~79.5% EV ceiling while strictly preventing offers below the lowest remaining case on the board
            decimal upperCap = Math.Max(min, Math.Min(ev * 0.80m, max * 0.95m));
            offer = Math.Clamp(offer, min, upperCap);
        }
        else
        {
            offer = Math.Max(min, offer);
        }

        return offer;
    }

    /// <summary>Random Wildcard multiplier in 0.82 .. 1.18. Roll once per round and reuse so previews match the real offer.</summary>
    public static double RollWildcardMultiplier() => 0.82 + (RandomNumberGenerator.GetInt32(0, 37) / 100.0);

    /// <summary>Rounds an offer to the venue's step, never below the lowest case and never above the highest.</summary>
    public static decimal RoundToStep(decimal amount, int step, decimal min, decimal max)
    {
        if (step <= 0 || amount <= 0m) return amount;

        decimal rounded = Math.Round(amount / step, MidpointRounding.AwayFromZero) * step;
        if (rounded < min || rounded <= 0m) rounded = Math.Max(1m, Math.Ceiling(min / step)) * step;

        // Boards with amounts smaller than the step keep the exact offer
        return rounded > max ? amount : rounded;
    }

    public static decimal RoundForShow(decimal rawAmount, decimal scaleMax = 0m)
    {
        _ = scaleMax;
        if (rawAmount <= 0m) return 0m;

        decimal rounded = Math.Round(rawAmount, 2, MidpointRounding.AwayFromZero);
        return Math.Max(0.01m, rounded);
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
            return "Two cases left — fifty-fifty odds. Lock in guaranteed money or gamble it all!";
        }

        bool topStillAlive = maxRemaining >= boardTopPrize && boardTopPrize > 0;
        if (topStillAlive && round >= 4)
        {
            return "The grand prize is STILL on the board! I'm putting serious money up to buy your case.";
        }

        return personality switch
        {
            BankerPersonality.Stingy => "You'll have to earn every dollar tonight. Take it or keep opening cases!",
            BankerPersonality.Generous => "I'm feeling generous tonight — walk away a guaranteed winner right now!",
            BankerPersonality.Wildcard => "Feeling lucky? Let's shake things up with a bold offer.",
            BankerPersonality.Mulligan => topStillAlive
                ? "The big money is still hiding out there — take the guaranteed cash or press your luck?"
                : "Every case changes the odds. Will you take the money or play on?",
            _ => topStillAlive
                ? "Strong board so far. Will you play it safe or risk it for the top prize?"
                : "The board is tightening up. Deal... or No Deal?"
        };
    }
}
