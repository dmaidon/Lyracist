// Created on Dec 7, 2026 @ 14:00:00 -> Summarize host overrides and Deal decisions by round from saved games
using System.Collections.Generic;
using System.Linq;
using System.Text;
using DealOrNoDeal.Models;

namespace DealOrNoDeal.Services;

public static class BankerReport
{
    public static string Build(IReadOnlyList<GameSnapshot> games)
    {
        var offers = games.SelectMany(g => g.OfferHistory)
            .Where(o => o.Decision is "DEAL" or "NO DEAL")
            .ToList();
        if (offers.Count == 0) return "No finished games with Banker offers yet.";

        var sb = new StringBuilder();
        sb.AppendLine($"{games.Count} finished game{(games.Count == 1 ? "" : "s")}, {offers.Count} real offers (Proveout excluded)");
        sb.AppendLine();
        foreach (var round in offers.GroupBy(o => o.RoundNumber).OrderBy(g => g.Key))
        {
            var overridden = round.Where(o => o.ActualAmount != o.SuggestedAmount).ToList();
            var priced = round.Where(o => o.ExpectedValue > 0m).ToList();
            decimal pct = priced.Count > 0 ? priced.Average(o => o.ActualAmount / o.ExpectedValue) * 100m : 0m;
            decimal change = overridden.Count > 0 ? overridden.Average(o => o.ActualAmount - o.SuggestedAmount) : 0m;
            sb.AppendLine($"Round {round.Key}: {round.Count()} offers, {pct:0}% of average, " +
                $"{round.Count(o => o.Decision == "DEAL")} took the deal, {overridden.Count} overridden (avg {change:+0.00;-0.00;0})");
        }
        return sb.ToString().TrimEnd();
    }
}
