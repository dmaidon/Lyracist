// Edited on Dec 4, 2026 @ 23:32:00 -> Add CurrencyFormatter.FormatOffer for $00.00 cents formatting on Banker offers and EV
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DealOrNoDeal.Models;

public static class CurrencyFormatter
{
    public static string Format(decimal amount, string currencySymbol = "$")
    {
        string symbol = string.IsNullOrWhiteSpace(currencySymbol) ? "$" : currencySymbol.Trim();
        if (amount == Math.Truncate(amount))
        {
            return $"{symbol}{amount.ToString("N0", CultureInfo.InvariantCulture)}";
        }
        return $"{symbol}{amount.ToString("N2", CultureInfo.InvariantCulture)}";
    }

    public static string FormatOffer(decimal amount, string currencySymbol = "$")
    {
        string symbol = string.IsNullOrWhiteSpace(currencySymbol) ? "$" : currencySymbol.Trim();
        return $"{symbol}{amount.ToString("N2", CultureInfo.InvariantCulture)}";
    }

    public static string FormatWithLabel(decimal amount, string? customLabel, string currencySymbol = "$")
    {
        string formatted = Format(amount, currencySymbol);
        if (string.IsNullOrWhiteSpace(customLabel))
        {
            return formatted;
        }
        return amount > 0m ? $"{formatted} ({customLabel.Trim()})" : customLabel.Trim();
    }
}

public class PrizeSlotDefinition
{
    public int SortOrder { get; set; }
    public decimal Amount { get; set; }
    public string CustomLabel { get; set; } = string.Empty;
}

public partial class PrizeSlot : ObservableObject
{
    [ObservableProperty]
    private int _sortOrder;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedAmount))]
    [NotifyPropertyChangedFor(nameof(DisplayText))]
    private decimal _amount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayText))]
    [NotifyPropertyChangedFor(nameof(HasCustomLabel))]
    private string _customLabel = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedAmount))]
    [NotifyPropertyChangedFor(nameof(DisplayText))]
    private string _currencySymbol = "$";

    [ObservableProperty]
    private PrizeTier _tier;

    [ObservableProperty]
    private bool _isEliminated;

    [ObservableProperty]
    private bool _isPendingElimination;

    [ObservableProperty]
    private bool _isJustRevealed;

    public bool HasCustomLabel => !string.IsNullOrWhiteSpace(CustomLabel);

    public string FormattedAmount => CurrencyFormatter.Format(Amount, CurrencySymbol);

    public string DisplayText => CurrencyFormatter.FormatWithLabel(Amount, CustomLabel, CurrencySymbol);
}

public partial class BriefcaseItem : ObservableObject
{
    [ObservableProperty]
    private int _caseNumber;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedValue))]
    [NotifyPropertyChangedFor(nameof(FullDisplayValue))]
    private decimal _amount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullDisplayValue))]
    private string _customLabel = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormattedValue))]
    [NotifyPropertyChangedFor(nameof(FullDisplayValue))]
    private string _currencySymbol = "$";

    [ObservableProperty]
    private PrizeTier _tier;

    [ObservableProperty]
    private bool _isOpened;

    [ObservableProperty]
    private bool _isContestantCase;

    [ObservableProperty]
    private bool _isStagedForReveal;

    [ObservableProperty]
    private bool _isFinalOtherCase;

    [ObservableProperty]
    private int? _openedInRound;

    public string FormattedValue => CurrencyFormatter.Format(Amount, CurrencySymbol);

    public string FullDisplayValue => CurrencyFormatter.FormatWithLabel(Amount, CustomLabel, CurrencySymbol);
}
