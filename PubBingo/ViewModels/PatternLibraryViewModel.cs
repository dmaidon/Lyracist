// Created on Dec 9, 2026 @ 12:23:00 -> Game Pattern Gallery & Interactive 5x5 Custom Pattern Designer ViewModel
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PubBingo.Models;
using PubBingo.Services;

namespace PubBingo.ViewModels;

public partial class EditablePatternCell : ObservableObject
{
    public required int Index { get; init; }
    public int Row => Index / 5;
    public int Column => Index % 5;
    public bool IsCenterFree => Row == 2 && Column == 2;
    public string HeaderLetter => ((BingoLetter)Column).ToString();
    public string DisplayText => IsCenterFree ? "FREE" : $"{HeaderLetter}{Row + 1}";

    [ObservableProperty] private bool _isSelected;
}

public partial class PatternLibraryViewModel : ObservableObject
{
    private readonly IPubBingoDatabaseService _db;
    private readonly Action<BingoPatternDefinition> _onActivatePattern;
    private readonly Action<string> _notify;

    public ObservableCollection<BingoPatternDefinition> Patterns { get; } = [];
    public ObservableCollection<PatternCellItem> SelectedPreviewCells { get; } = [];
    public ObservableCollection<EditablePatternCell> EditorCells { get; } = [];

    [ObservableProperty] private BingoPatternDefinition? _selectedPattern;
    [ObservableProperty] private bool _canDeleteSelected;
    [ObservableProperty] private string _patternsNavLabel = "🎯 Game Patterns (16)";

    // Custom Pattern Designer fields
    [ObservableProperty] private string _customName = string.Empty;
    [ObservableProperty] private string _customCategory = "Pub Specials";
    [ObservableProperty] private string _customShortRule = string.Empty;
    [ObservableProperty] private bool _customIncludeFreeSpace = true;

    public PatternLibraryViewModel(
        IPubBingoDatabaseService db,
        Action<BingoPatternDefinition> onActivatePattern,
        Action<string> notify)
    {
        _db = db;
        _onActivatePattern = onActivatePattern;
        _notify = notify;

        for (int i = 0; i < 25; i++)
        {
            SelectedPreviewCells.Add(new PatternCellItem { Row = i / 5, Column = i % 5 });
            EditorCells.Add(new EditablePatternCell { Index = i, IsSelected = i == 12 });
        }

        Refresh();
    }

    public void Refresh(string? selectKey = null)
    {
        string? desiredKey = selectKey ?? SelectedPattern?.Key;
        var all = _db.GetAllPatterns();
        Patterns.Clear();
        foreach (var p in all) Patterns.Add(p);

        PatternsNavLabel = $"🎯 Game Patterns ({Patterns.Count})";
        SelectedPattern = Patterns.FirstOrDefault(p => string.Equals(p.Key, desiredKey, StringComparison.OrdinalIgnoreCase))
            ?? Patterns.FirstOrDefault();
    }

    partial void OnSelectedPatternChanged(BingoPatternDefinition? value)
    {
        CanDeleteSelected = value is { IsBuiltIn: false };
        if (value == null) return;

        for (int i = 0; i < 25; i++)
        {
            SelectedPreviewCells[i].IsActive = i < value.Cells.Length && value.Cells[i];
            SelectedPreviewCells[i].IsFreeSpaceActive = SelectedPreviewCells[i].IsCenterFree && value.FreeSpaceIncluded;
        }
    }

    [RelayCommand]
    public void UseSelectedPattern()
    {
        if (SelectedPattern == null) return;
        _onActivatePattern(SelectedPattern);
    }

    [RelayCommand]
    public void ToggleEditorCell(EditablePatternCell? cell)
    {
        if (cell == null) return;
        cell.IsSelected = !cell.IsSelected;
    }

    [RelayCommand]
    public void ClearEditorGrid()
    {
        foreach (var c in EditorCells)
        {
            c.IsSelected = false;
        }
    }

    [RelayCommand]
    public void FillEditorGrid()
    {
        foreach (var c in EditorCells)
        {
            c.IsSelected = true;
        }
    }

    [RelayCommand]
    public void CloneSelectedToEditor()
    {
        if (SelectedPattern == null) return;
        CustomName = $"{SelectedPattern.Name} (Custom)";
        CustomCategory = "Custom";
        CustomShortRule = SelectedPattern.ShortRule;
        CustomIncludeFreeSpace = SelectedPattern.FreeSpaceIncluded;

        for (int i = 0; i < 25; i++)
        {
            EditorCells[i].IsSelected = i < SelectedPattern.Cells.Length && SelectedPattern.Cells[i];
        }
        _notify($"Loaded '{SelectedPattern.Name}' into the 5×5 Pattern Designer.");
    }

    [RelayCommand]
    public void SaveCustomPattern()
    {
        if (string.IsNullOrWhiteSpace(CustomName))
        {
            _notify("Enter a name for your custom Bingo pattern first.");
            return;
        }

        int count = EditorCells.Count(c => c.IsSelected);
        if (count == 0)
        {
            _notify("Click at least one square on the 5×5 designer card.");
            return;
        }

        var cells = EditorCells.Select(c => c.IsSelected).ToArray();
        string rule = string.IsNullOrWhiteSpace(CustomShortRule)
            ? $"Match all {count} highlighted squares on the 5×5 pattern card"
            : CustomShortRule.Trim();

        var pattern = new BingoPatternDefinition
        {
            Key = $"custom_{Guid.NewGuid():N}",
            Name = CustomName.Trim(),
            Category = string.IsNullOrWhiteSpace(CustomCategory) ? "Custom" : CustomCategory.Trim(),
            ShortRule = rule,
            Description = rule,
            Cells = cells,
            FreeSpaceIncluded = CustomIncludeFreeSpace,
            IsBuiltIn = false
        };

        _db.SaveCustomPattern(pattern);
        Refresh(pattern.Key);
        CustomName = string.Empty;
        CustomShortRule = string.Empty;
        _notify($"Saved custom pattern '{pattern.Name}'!");
    }

    [RelayCommand]
    public void DeleteSelectedCustomPattern()
    {
        if (SelectedPattern is not { IsBuiltIn: false } target) return;
        _db.DeleteCustomPattern(target.Key);
        Refresh();
        _notify($"Deleted custom pattern '{target.Name}'.");
    }
}
