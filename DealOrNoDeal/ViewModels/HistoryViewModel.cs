// Edited on Dec 7, 2026 @ 14:00:00 -> Add Banker Report command
using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using Microsoft.Win32;

namespace DealOrNoDeal.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private readonly IDealDatabaseService _db;
    private readonly Action<SavedGameRecord> _onResumeGame;
    private readonly Action<string> _notify;

    public ObservableCollection<SavedGameRecord> Games { get; } = [];
    public ObservableCollection<BankerOfferRecord> SelectedGameOffers { get; } = [];
    public ObservableCollection<GameEventEntry> SelectedGameEvents { get; } = [];

    [ObservableProperty]
    private SavedGameRecord? _selectedGame;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private int _filterIndex; // 0 = All, 1 = In Progress Saves, 2 = Completed Games

    [ObservableProperty]
    private string _selectedNotes = string.Empty;

    [ObservableProperty]
    private int _totalCompletedGames;

    [ObservableProperty]
    private int _inProgressSaves;

    [ObservableProperty]
    private string _biggestPayoutText = "$0";

    [ObservableProperty]
    private string _totalPayoutsText = "$0";

    [ObservableProperty]
    private string _topWinnerName = "—";

    [ObservableProperty]
    private string _dealsRatioText = "0 Deals / 0 To End";

    public HistoryViewModel(
        IDealDatabaseService db,
        Action<SavedGameRecord> onResumeGame,
        Action<string> notify)
    {
        _db = db;
        _onResumeGame = onResumeGame;
        _notify = notify;
        Refresh();
    }

    partial void OnSearchQueryChanged(string value) => Refresh();
    partial void OnFilterIndexChanged(int value) => Refresh();

    partial void OnSelectedGameChanged(SavedGameRecord? value)
    {
        SelectedGameOffers.Clear();
        SelectedGameEvents.Clear();
        SelectedNotes = value?.Notes ?? string.Empty;

        if (value == null) return;
        var full = _db.GetSavedGameById(value.Id);
        if (full == null) return;
        var snap = DealGameEngine.DeserializeSnapshot(full.SnapshotJson);
        if (snap == null) return;

        foreach (var o in snap.OfferHistory) SelectedGameOffers.Add(o);
        foreach (var e in snap.EventLog) SelectedGameEvents.Add(e);
    }

    [RelayCommand]
    public void Refresh()
    {
        long? prevId = SelectedGame?.Id;
        bool? completedOnly = FilterIndex switch
        {
            1 => false,
            2 => true,
            _ => null
        };

        var records = _db.GetSavedGames(SearchQuery, completedOnly);
        Games.Clear();
        foreach (var r in records) Games.Add(r);

        var stats = _db.GetHistoryStats();
        TotalCompletedGames = stats.TotalCompletedGames;
        InProgressSaves = stats.InProgressSaves;
        BiggestPayoutText = CurrencyFormatter.Format(stats.BiggestPayout);
        TotalPayoutsText = CurrencyFormatter.Format(stats.TotalPayouts);
        TopWinnerName = stats.TopWinnerName;
        DealsRatioText = $"{stats.DealsTaken} Deals • {stats.PlayedToEnd} Played Out";

        if (prevId.HasValue)
        {
            SelectedGame = Games.FirstOrDefault(g => g.Id == prevId.Value) ?? Games.FirstOrDefault();
        }
        else
        {
            SelectedGame = Games.FirstOrDefault();
        }
    }

    [RelayCommand]
    private void ResumeOrLoadSelected()
    {
        if (SelectedGame == null) return;
        var full = _db.GetSavedGameById(SelectedGame.Id);
        if (full == null)
        {
            _notify("That saved game no longer exists.");
            return;
        }
        _onResumeGame(full);
    }

    [RelayCommand]
    private void SaveSelectedNotes()
    {
        if (SelectedGame == null) return;
        // List rows carry no snapshot; re-read the full record so saving never blanks it.
        var full = _db.GetSavedGameById(SelectedGame.Id);
        if (full == null) return;
        full.Notes = SelectedNotes;
        _db.SaveGame(full);
        SelectedGame.Notes = SelectedNotes;
        _notify("Updated game notes in database.");
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        if (SelectedGame == null) return;
        string title = SelectedGame.SaveTitle;
        if (MessageBox.Show($"Delete saved game '{title}'? This cannot be undone.",
                "Deal or No Deal", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Warning) != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }
        if (_db.DeleteSavedGame(SelectedGame.Id))
        {
            Refresh();
            _notify($"Deleted saved game '{title}'.");
        }
    }

    [RelayCommand]
    private void ShowBankerReport()
    {
        var snapshots = _db.GetSavedGames(null, true)
            .Select(g => _db.GetSavedGameById(g.Id))
            .Select(g => g == null ? null : DealGameEngine.DeserializeSnapshot(g.SnapshotJson))
            .OfType<GameSnapshot>()
            .ToList();
        string report = BankerReport.Build(snapshots);
        try { Clipboard.SetText(report); } catch { }
        MessageBox.Show(report + "\n\n(Copied to clipboard.)", "Banker Report");
    }

    [RelayCommand]
    private void ExportCsv()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Export Deal or No Deal Game History",
            Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*",
            FileName = $"DealOrNoDeal_History_{DateTime.Now:yyyyMMdd}.csv"
        };

        if (dlg.ShowDialog() == true)
        {
            try
            {
                string csv = _db.ExportHistoryToCsv(Games);
                File.WriteAllText(dlg.FileName, csv);
                _notify($"Exported {Games.Count} game records to {Path.GetFileName(dlg.FileName)}.");
            }
            catch (Exception ex)
            {
                _notify($"Export failed: {ex.Message}");
            }
        }
    }
}
