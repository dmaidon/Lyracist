// Edited on Dec 1, 2026 @ 16:06:00 -> Replace Cases wording with Barrels across PrizeBoardEditorViewModel
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;

namespace DealOrNoDeal.ViewModels;

public partial class EditablePrizeRow : ObservableObject
{
    [ObservableProperty]
    private int _slotNumber;

    [ObservableProperty]
    private string _tierLabel = "LOW";

    [ObservableProperty]
    private decimal _amount;

    [ObservableProperty]
    private string _customLabel = string.Empty;
}

public partial class PrizeBoardEditorViewModel : ObservableObject
{
    private readonly IDealDatabaseService _db;
    private readonly Action<string> _notify;
    private readonly Action<long> _onPresetsChanged;
    private readonly Action<PrizeBoardPreset> _onLaunchPreset;

    public ObservableCollection<PrizeBoardPreset> Presets { get; } = [];
    public ObservableCollection<EditablePrizeRow> EditableSlots { get; } = [];

    [ObservableProperty]
    private PrizeBoardPreset? _selectedPreset;

    [ObservableProperty]
    private string _editName = string.Empty;

    [ObservableProperty]
    private string _editDescription = string.Empty;

    [ObservableProperty]
    private string _editCurrencySymbol = "$";

    [ObservableProperty]
    private string _editRoundScheduleText = "6, 5, 4, 3, 2, 1, 1, 1, 1";

    [ObservableProperty]
    private bool _editIsDefault;

    [ObservableProperty]
    private string _scaleTopPrizeInput = "1000";

    [ObservableProperty]
    private string _slotCountSummary = "26 Barrels";

    public PrizeBoardEditorViewModel(
        IDealDatabaseService db,
        Action<string> notify,
        Action<long> onPresetsChanged,
        Action<PrizeBoardPreset> onLaunchPreset)
    {
        _db = db;
        _notify = notify;
        _onPresetsChanged = onPresetsChanged;
        _onLaunchPreset = onLaunchPreset;

        LoadPresets();
    }

    public void LoadPresets(long? selectId = null)
    {
        long target = selectId ?? SelectedPreset?.Id ?? 0;
        var list = _db.GetAllPresets();
        Presets.Clear();
        foreach (var p in list) Presets.Add(p);

        SelectedPreset = Presets.FirstOrDefault(p => p.Id == target)
            ?? Presets.FirstOrDefault(p => p.IsDefault)
            ?? Presets.FirstOrDefault();
    }

    partial void OnSelectedPresetChanged(PrizeBoardPreset? value)
    {
        if (value == null) return;
        EditName = value.Name;
        EditDescription = value.Description;
        EditCurrencySymbol = value.CurrencySymbol;
        EditIsDefault = value.IsDefault;
        EditRoundScheduleText = string.Join(", ", value.RoundSchedule);
        ScaleTopPrizeInput = value.TopPrize.ToString(CultureInfo.InvariantCulture);

        EditableSlots.Clear();
        int half = value.Slots.Count / 2;
        for (int i = 0; i < value.Slots.Count; i++)
        {
            var s = value.Slots[i];
            EditableSlots.Add(new EditablePrizeRow
            {
                SlotNumber = i + 1,
                TierLabel = i < half ? "LOW (Left)" : "HIGH (Right)",
                Amount = s.Amount,
                CustomLabel = s.CustomLabel
            });
        }
        UpdateSlotSummary();
    }

    [RelayCommand]
    private void CreateNewPreset()
    {
        var fresh = new PrizeBoardPreset
        {
            Name = $"Custom Board ({DateTime.Now:MMM d})",
            Description = "Custom DJ prize board saved in SQLite.",
            CurrencySymbol = "$",
            IsDefault = false,
            IsBuiltIn = false,
            Slots = PrizeBoardPreset.CreateBuiltInPresets()[1].Slots
                .Select(s => new PrizeSlotDefinition { SortOrder = s.SortOrder, Amount = s.Amount, CustomLabel = s.CustomLabel })
                .ToList(),
            RoundSchedule = PrizeBoardPreset.BuildDefaultRoundSchedule(26)
        };
        long id = _db.SavePreset(fresh);
        LoadPresets(id);
        _onPresetsChanged(id);
        _notify($"Created new prize board '{fresh.Name}'. Customize amounts and save!");
    }

    [RelayCommand]
    private void DuplicateSelectedPreset()
    {
        if (SelectedPreset == null) return;
        var copy = BuildPresetFromEditor(asNewCopy: true);
        copy.Name = $"{copy.Name} (Copy)";
        copy.IsDefault = false;
        copy.IsBuiltIn = false;
        long id = _db.SavePreset(copy);
        LoadPresets(id);
        _onPresetsChanged(id);
        _notify($"Duplicated preset as '{copy.Name}'.");
    }

    [RelayCommand]
    private void DeleteSelectedPreset()
    {
        if (SelectedPreset == null) return;
        string name = SelectedPreset.Name;
        if (MessageBox.Show($"Delete prize board '{name}'? This cannot be undone.",
                "Deal or No Deal", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }
        if (_db.DeletePreset(SelectedPreset.Id))
        {
            LoadPresets();
            _onPresetsChanged(SelectedPreset?.Id ?? 0);
            _notify($"Deleted prize board '{name}'.");
        }
        else
        {
            _notify("Cannot delete the last remaining prize board preset.");
        }
    }

    [RelayCommand]
    private void SetAsDefault()
    {
        if (SelectedPreset == null) return;
        _db.SetDefaultPreset(SelectedPreset.Id);
        LoadPresets(SelectedPreset.Id);
        _onPresetsChanged(SelectedPreset.Id);
        _notify($"'{SelectedPreset.Name}' is now the default board for new games!");
    }

    [RelayCommand]
    private void AddTwoSlots()
    {
        if (EditableSlots.Count >= 26)
        {
            _notify("Maximum supported board size is 26 barrels.");
            return;
        }

        decimal maxVal = EditableSlots.Count > 0 ? EditableSlots.Max(r => r.Amount) : 100m;
        EditableSlots.Add(new EditablePrizeRow { Amount = Math.Round(maxVal * 1.25m, 2) });
        EditableSlots.Add(new EditablePrizeRow { Amount = Math.Round(maxVal * 1.50m, 2) });
        ReindexAndSortSlots();
        EditRoundScheduleText = string.Join(", ", PrizeBoardPreset.BuildDefaultRoundSchedule(EditableSlots.Count));
    }

    [RelayCommand]
    private void RemoveTwoSlots()
    {
        if (EditableSlots.Count <= 6)
        {
            _notify("Minimum supported board size is 6 barrels.");
            return;
        }

        EditableSlots.RemoveAt(EditableSlots.Count - 1);
        EditableSlots.RemoveAt(EditableSlots.Count - 1);
        ReindexAndSortSlots();
        EditRoundScheduleText = string.Join(", ", PrizeBoardPreset.BuildDefaultRoundSchedule(EditableSlots.Count));
    }

    [RelayCommand]
    private void SortAscending()
    {
        ReindexAndSortSlots();
        _notify("Sorted prize slots from lowest to highest.");
    }

    [RelayCommand]
    private void ScaleBoardToTopPrize()
    {
        string clean = (ScaleTopPrizeInput ?? "").Replace("$", "").Replace(",", "").Trim();
        if (!decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal targetTop) || targetTop <= 0m)
        {
            _notify("Enter a valid positive top prize amount to scale.");
            return;
        }

        decimal currentTop = EditableSlots.Count > 0 ? EditableSlots.Max(r => r.Amount) : 0m;
        if (currentTop <= 0m) return;

        decimal ratio = targetTop / currentTop;
        foreach (var row in EditableSlots)
        {
            decimal scaled = row.Amount * ratio;
            if (targetTop >= 1000m && scaled >= 10m)
            {
                row.Amount = Math.Round(scaled, 0);
            }
            else if (scaled >= 1m)
            {
                row.Amount = Math.Round(scaled, 2);
            }
            else
            {
                row.Amount = Math.Max(0.01m, Math.Round(scaled, 2));
            }
        }
        ReindexAndSortSlots();
        _notify($"Scaled all {EditableSlots.Count} slots proportionally to top prize {CurrencyFormatter.Format(targetTop, EditCurrencySymbol)}.");
    }

    [RelayCommand]
    private void ResetRoundSchedule()
    {
        EditRoundScheduleText = string.Join(", ", PrizeBoardPreset.BuildDefaultRoundSchedule(EditableSlots.Count));
    }

    [RelayCommand]
    private void SavePreset()
    {
        if (EditableSlots.Count < 4)
        {
            _notify("A prize board needs at least 4 slots.");
            return;
        }

        var preset = BuildPresetFromEditor(asNewCopy: false);
        long id = _db.SavePreset(preset);
        LoadPresets(id);
        _onPresetsChanged(id);
        _notify($"Saved prize board '{preset.Name}' ({preset.CaseCount} barrels) to database.");
    }

    [RelayCommand]
    private void SaveAndLaunchGame()
    {
        if (EditableSlots.Count < 4) return;
        var preset = BuildPresetFromEditor(asNewCopy: false);
        long id = _db.SavePreset(preset);
        LoadPresets(id);
        _onPresetsChanged(id);
        var saved = _db.GetPresetById(id) ?? preset;
        _onLaunchPreset(saved);
    }

    private PrizeBoardPreset BuildPresetFromEditor(bool asNewCopy)
    {
        var sortedSlots = EditableSlots
            .OrderBy(r => r.Amount)
            .Select((r, i) => new PrizeSlotDefinition
            {
                SortOrder = i,
                Amount = Math.Max(0m, r.Amount),
                CustomLabel = r.CustomLabel?.Trim() ?? string.Empty
            })
            .ToList();

        var parsedSchedule = ParseSchedule(EditRoundScheduleText, sortedSlots.Count);

        return new PrizeBoardPreset
        {
            Id = asNewCopy ? 0 : (SelectedPreset?.Id ?? 0),
            Name = string.IsNullOrWhiteSpace(EditName) ? "Custom Board" : EditName.Trim(),
            Description = EditDescription?.Trim() ?? string.Empty,
            CurrencySymbol = string.IsNullOrWhiteSpace(EditCurrencySymbol) ? "$" : EditCurrencySymbol.Trim(),
            IsDefault = !asNewCopy && EditIsDefault,
            IsBuiltIn = !asNewCopy && (SelectedPreset?.IsBuiltIn ?? false),
            Slots = sortedSlots,
            RoundSchedule = parsedSchedule
        };
    }

    private static List<int> ParseSchedule(string? text, int caseCount)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return PrizeBoardPreset.BuildDefaultRoundSchedule(caseCount);
        }

        var parsed = text
            .Split([',', ' ', ';', '-'], StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.TryParse(s.Trim(), out int n) && n > 0 ? n : 0)
            .Where(n => n > 0)
            .ToList();

        return parsed.Count > 0 ? parsed : PrizeBoardPreset.BuildDefaultRoundSchedule(caseCount);
    }

    private void ReindexAndSortSlots()
    {
        var ordered = EditableSlots.OrderBy(r => r.Amount).ToList();
        EditableSlots.Clear();
        int half = ordered.Count / 2;
        for (int i = 0; i < ordered.Count; i++)
        {
            ordered[i].SlotNumber = i + 1;
            ordered[i].TierLabel = i < half ? "LOW (Left)" : "HIGH (Right)";
            EditableSlots.Add(ordered[i]);
        }
        UpdateSlotSummary();
    }

    private void UpdateSlotSummary()
    {
        decimal max = EditableSlots.Count > 0 ? EditableSlots.Max(r => r.Amount) : 0m;
        SlotCountSummary = $"{EditableSlots.Count} Barrels • Top Prize {CurrencyFormatter.Format(max, EditCurrencySymbol)}";
    }
}
