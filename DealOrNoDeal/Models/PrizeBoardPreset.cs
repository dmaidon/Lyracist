// Edited on Dec 4, 2026 @ 23:32:00 -> Rename preset to "Mulligan's Game - 26 cases ($1 - $1000)"
using System.Collections.Generic;
using System.Linq;

namespace DealOrNoDeal.Models;

public class PrizeBoardPreset
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = "$";
    public bool IsDefault { get; set; }
    public bool IsBuiltIn { get; set; }
    public List<PrizeSlotDefinition> Slots { get; set; } = [];
    public List<int> RoundSchedule { get; set; } = [];
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    public int CaseCount => Slots.Count;

    public decimal TopPrize => Slots.Count > 0 ? Slots.Max(s => s.Amount) : 0m;

    public string SummaryLabel =>
        $"{CaseCount} Cases • Top Prize {CurrencyFormatter.Format(TopPrize, CurrencySymbol)}";

    /// <summary>
    /// Generates a Deal or No Deal round-opening schedule that always ends with 2 cases left
    /// (Contestant's Case + 1 remaining board case) for any case count >= 4.
    /// </summary>
    public static List<int> BuildDefaultRoundSchedule(int caseCount)
    {
        if (caseCount == 26)
        {
            return [6, 5, 4, 3, 2, 1, 1, 1, 1]; // sum = 24, leaving 2 cases
        }

        if (caseCount == 20)
        {
            return [5, 4, 3, 2, 1, 1, 1, 1]; // sum = 18, leaving 2 cases
        }

        if (caseCount == 16)
        {
            return [4, 3, 2, 2, 1, 1, 1]; // sum = 14, leaving 2 cases
        }

        if (caseCount == 12)
        {
            return [3, 2, 2, 1, 1, 1]; // sum = 10, leaving 2 cases
        }

        int toOpen = Math.Max(1, caseCount - 2);
        var schedule = new List<int>();
        int remaining = toOpen;
        int startPick = Math.Clamp(caseCount / 4, 1, 6);
        int currentPick = startPick;

        while (remaining > 0)
        {
            int pick = Math.Min(currentPick, remaining);
            // Never open the last 2 cases in a single round if we can leave 1-per-round tension
            if (remaining > 1 && pick == remaining)
            {
                pick = Math.Max(1, remaining - 1);
            }
            schedule.Add(pick);
            remaining -= pick;
            if (currentPick > 1)
            {
                currentPick--;
            }
        }

        return schedule;
    }

    public static List<PrizeBoardPreset> CreateBuiltInPresets()
    {
        var now = DateTime.UtcNow;
        return
        [
            new PrizeBoardPreset
            {
                Name = "Classic 26-Case TV Show ($0.01 – $1,000,000)",
                Description = "Authentic US television 26-case board with classic 6-5-4-3-2-1-1-1-1 round schedule.",
                CurrencySymbol = "$",
                IsDefault = true,
                IsBuiltIn = true,
                Slots = BuildSlots([
                    0.01m, 1m, 5m, 10m, 25m, 50m, 75m, 100m, 200m, 300m, 400m, 500m, 750m,
                    1000m, 5000m, 10000m, 25000m, 50000m, 75000m, 100000m, 200000m, 300000m, 400000m, 500000m, 750000m, 1000000m
                ]),
                RoundSchedule = BuildDefaultRoundSchedule(26),
                CreatedUtc = now,
                UpdatedUtc = now
            },
            new PrizeBoardPreset
            {
                Name = "Bar & Pub Night — 26 Cases ($0.01 – $100)",
                Description = "Practical live-venue cash or bar-tab board scaled from 1¢ to $100 for DJ trivia & karaoke nights.",
                CurrencySymbol = "$",
                IsDefault = false,
                IsBuiltIn = true,
                Slots = BuildSlots([
                    0.01m, 0.25m, 0.50m, 1m, 2m, 3m, 4m, 5m, 6m, 7m, 8m, 9m, 10m,
                    12m, 15m, 18m, 20m, 25m, 30m, 35m, 40m, 50m, 60m, 75m, 85m, 100m
                ]),
                RoundSchedule = BuildDefaultRoundSchedule(26),
                CreatedUtc = now,
                UpdatedUtc = now
            },
            new PrizeBoardPreset
            {
                Name = "Quick Pub Blitz — 16 Cases ($1 – $500)",
                Description = "Fast-paced 16-case board built for quick 10-minute venue rounds between karaoke sets.",
                CurrencySymbol = "$",
                IsDefault = false,
                IsBuiltIn = true,
                Slots = BuildSlots([
                    1m, 2m, 5m, 10m, 15m, 20m, 25m, 35m,
                    50m, 75m, 100m, 150m, 200m, 300m, 400m, 500m
                ]),
                RoundSchedule = BuildDefaultRoundSchedule(16),
                CreatedUtc = now,
                UpdatedUtc = now
            },
            new PrizeBoardPreset
            {
                Name = "Mulligan's Game - 26 cases ($1 - $1000)",
                Description = "Mulligan's 26-case venue game board ($1 – $1,000 top prize).",
                CurrencySymbol = "$",
                IsDefault = false,
                IsBuiltIn = true,
                Slots = BuildSlots([
                    1m, 3m, 5m, 10m, 15m, 20m, 25m, 30m, 35m, 40m, 45m, 50m, 60m,
                    70m, 80m, 90m, 100m, 125m, 150m, 175m, 200m, 300m, 400m, 500m, 750m, 1000m
                ]),
                RoundSchedule = BuildDefaultRoundSchedule(26),
                CreatedUtc = now,
                UpdatedUtc = now
            },
            new PrizeBoardPreset
            {
                Name = "Venue Jackpot — 26 Cases ($0.01 – $1,000)",
                Description = "Full 26-case special-night board scaling from 1¢ up to a $1,000 top prize.",
                CurrencySymbol = "$",
                IsDefault = false,
                IsBuiltIn = true,
                Slots = BuildSlots([
                    0.01m, 0.50m, 1m, 2m, 5m, 10m, 15m, 20m, 25m, 35m, 50m, 65m, 75m,
                    100m, 125m, 150m, 175m, 200m, 250m, 300m, 400m, 500m, 600m, 750m, 850m, 1000m
                ]),
                RoundSchedule = BuildDefaultRoundSchedule(26),
                CreatedUtc = now,
                UpdatedUtc = now
            },
            new PrizeBoardPreset
            {
                Name = "High-Roller Event — 26 Cases ($1 – $10,000)",
                Description = "Special event / charity night / corporate party board scaling up to a $10,000 grand prize.",
                CurrencySymbol = "$",
                IsDefault = false,
                IsBuiltIn = true,
                Slots = BuildSlots([
                    1m, 5m, 10m, 15m, 25m, 40m, 50m, 75m, 100m, 150m, 200m, 250m, 350m,
                    500m, 750m, 1000m, 1500m, 2000m, 2500m, 3000m, 4000m, 5000m, 6000m, 7500m, 8500m, 10000m
                ]),
                RoundSchedule = BuildDefaultRoundSchedule(26),
                CreatedUtc = now,
                UpdatedUtc = now
            }
        ];
    }

    private static List<PrizeSlotDefinition> BuildSlots(decimal[] values)
    {
        return values.Select((v, idx) => new PrizeSlotDefinition
        {
            SortOrder = idx,
            Amount = v,
            CustomLabel = string.Empty
        }).ToList();
    }
}
