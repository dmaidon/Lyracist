// Edited on Nov 29, 2026 @ 07:25:00 -> Add OpenThirdPartyKjMigrationCommand to LyracistDbEditor MainViewModel
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyracist.Data;
using Lyracist.Data.Models;
using Lyracist.Data.Services;
using Lyracist.Shared;
using Microsoft.EntityFrameworkCore;

namespace LyracistDbEditor;

public sealed class RenameHistoryItem
{
    public string OldPath { get; set; } = string.Empty;
    public string NewPath { get; set; } = string.Empty;
    public string? OldCdgPath { get; set; }
    public string? NewCdgPath { get; set; }
}

public sealed class RenameHistoryBatch
{
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public string FolderPath { get; set; } = string.Empty;
    public string PatternUsed { get; set; } = string.Empty;
    public List<RenameHistoryItem> Items { get; set; } = [];
}

public partial class MainViewModel : ObservableObject
{
    private static readonly Lock _lock = new();

    [ObservableProperty]
    private int _totalSongCount;

    [ObservableProperty]
    private int _missingArtistCount;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public ObservableCollection<Song> SearchResults { get; } = [];

    [ObservableProperty]
    private Song? _selectedSong;

    [ObservableProperty]
    private string _editTitle = string.Empty;

    [ObservableProperty]
    private string _editArtist = string.Empty;

    [ObservableProperty]
    private string _editGenre = string.Empty;

    [ObservableProperty]
    private bool _onlyShowMissingArtist;

    partial void OnSelectedSongChanged(Song? value)
    {
        if (value != null)
        {
            EditTitle = value.Title ?? string.Empty;
            EditArtist = value.Artist ?? string.Empty;
            EditGenre = value.Genre ?? string.Empty;
        }
        else
        {
            EditTitle = string.Empty;
            EditArtist = string.Empty;
            EditGenre = string.Empty;
        }
    }

    partial void OnOnlyShowMissingArtistChanged(bool value)
    {
        _resultLimit = PageSize;
        Search();
    }

    partial void OnSearchTextChanged(string value)
    {
        _resultLimit = PageSize;
    }

    // Browse mode (no search text) shows PageSize rows at a time; Load More grows the window.
    private const int PageSize = 100;
    private const int FtsResultCap = 150; // SearchService.Search/SearchSync's internal limit
    private int _resultLimit = PageSize;

    [ObservableProperty]
    private bool _hasMoreResults;

    [ObservableProperty]
    private string _resultSummaryText = string.Empty;

    [RelayCommand]
    private void LoadMoreResults()
    {
        _resultLimit += PageSize;
        Search();
    }

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private double _scanProgressPercent;

    [ObservableProperty]
    private string _scanProgressText = string.Empty;

    public ObservableCollection<string> ScanLog { get; } = [];

    private CancellationTokenSource? _scanCts;

    // Library Folder Scanner properties
    public ObservableCollection<string> LibraryDirectories { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRemoveDirectory))]
    [NotifyPropertyChangedFor(nameof(CanRescanDirectory))]
    private string? _selectedLibraryDirectory;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRemoveDirectory))]
    [NotifyPropertyChangedFor(nameof(CanRescanDirectory))]
    private bool _isLibraryScanning;

    [ObservableProperty]
    private double _libraryScanProgressPercent;

    [ObservableProperty]
    private string _libraryScanStatusText = "Idle";

    [ObservableProperty]
    private int _exportCatalogIndex = 0; // 0 = Karaoke Only, 1 = All Songs

    [ObservableProperty]
    private int _exportFormatIndex = 0; // 0 = PDF, 1 = TXT, 2 = Word DOCX

    public bool CanRemoveDirectory => !string.IsNullOrWhiteSpace(SelectedLibraryDirectory) && !IsLibraryScanning;
    public bool CanRescanDirectory => !string.IsNullOrWhiteSpace(SelectedLibraryDirectory) && !IsLibraryScanning;

    public ObservableCollection<string> SubfolderCrates { get; } = [CrateList.AllCrates];

    [ObservableProperty]
    private string _selectedSubfolderCrate = "All Crates";

    partial void OnSelectedSubfolderCrateChanged(string value)
    {
        _resultLimit = PageSize;
        Search();
    }

    public async void RefreshSubfolderCrates()
    {
        try
        {
            // Reads every song path, so it runs off the UI thread.
            var crates = await Task.Run(() =>
            {
                using var context = new LyracistDbContext();
                return new SearchService(context).GetDistinctSubfolderCrates();
            });
            CrateList.Sync(SubfolderCrates, crates);
            if (!SubfolderCrates.Contains(SelectedSubfolderCrate))
            {
                SelectedSubfolderCrate = CrateList.AllCrates;
            }
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError("Lyracist", "LyracistDbEditor: Failed to load folder list", ex);
        }
    }

    public MainViewModel()
    {
        // Load library directories on startup
        var dirs = LibraryDirectoryStore.Load();
        foreach (var dir in dirs)
        {
            LibraryDirectories.Add(dir);
        }
        if (LibraryDirectories.Count > 0)
        {
            SyncSourceFolderPath = LibraryDirectories[0];
        }

        RefreshStats();
        RefreshSubfolderCrates();
        LoadRenameUndoHistory();
        Search();
        RefreshReadinessCounts();
    }

    // Marshals to the UI thread, but quietly does nothing once the app is shutting down
    // (Application.Current can be null or the dispatcher can throw TaskCanceledException).
    private static void RunOnUi(Action action)
    {
        try
        {
            if (System.Windows.Application.Current?.Dispatcher is { HasShutdownStarted: false } disp)
            {
                disp.Invoke(action);
            }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>Cancels every cancellable background operation; called when the window closes.</summary>
    public void CancelAllOperations()
    {
        try { _scanCts?.Cancel(); } catch (ObjectDisposedException) { }
        try { _renameCts?.Cancel(); } catch (ObjectDisposedException) { }
        try { _libraryScanCts?.Cancel(); } catch (ObjectDisposedException) { }
        try { _readinessCts?.Cancel(); } catch (ObjectDisposedException) { }
        try { _driveSyncCts?.Cancel(); } catch (ObjectDisposedException) { }
        try { _auditionPlayer.Dispose(); } catch { }
    }

    // Extracts tags via FFprobe; for a .zip, the first mp3/wav inside is extracted to a temp file
    // that is always cleaned up, even if the probe throws.
    private static async Task<(string Artist, string Title, string Genre)> ProbeTagsAsync(string filePath)
    {
        if (!string.Equals(Path.GetExtension(filePath), ".zip", StringComparison.OrdinalIgnoreCase))
        {
            var direct = await FFprobeRunner.ProbeFile(filePath);
            return (direct.ArtistTag, direct.TitleTag, direct.GenreTag);
        }

        using var archive = ZipFile.OpenRead(filePath);
        var audioEntry = archive.Entries.FirstOrDefault(e =>
            e.FullName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ||
            e.FullName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase));
        if (audioEntry == null) return (string.Empty, string.Empty, string.Empty);

        string tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + Path.GetExtension(audioEntry.FullName));
        try
        {
            audioEntry.ExtractToFile(tempFile, overwrite: true);
            var probe = await FFprobeRunner.ProbeFile(tempFile);
            return (probe.ArtistTag, probe.TitleTag, probe.GenreTag);
        }
        finally
        {
            try { File.Delete(tempFile); } catch { }
        }
    }

    [RelayCommand]
    private void Search()
    {
        try
        {
            string? crate = string.Equals(SelectedSubfolderCrate, "All Crates", StringComparison.OrdinalIgnoreCase)
                ? null
                : SelectedSubfolderCrate;

            using var context = new LyracistDbContext();
            List<Song> songs;
            if (string.IsNullOrWhiteSpace(SearchText) && crate == null)
            {
                IQueryable<Song> query = context.Songs;
                if (OnlyShowMissingArtist)
                {
                    query = query.Where(s => s.NeedsRepair || s.Artist == "Unknown Artist" || s.Artist == "" || s.Artist == null);
                }
                int total = query.Count();
                songs = query.OrderBy(s => s.Artist).ThenBy(s => s.Title).Take(_resultLimit).ToList();
                HasMoreResults = total > songs.Count;
                ResultSummaryText = total == 0 ? "No songs." : $"Showing {songs.Count:N0} of {total:N0}";
            }
            else
            {
                var searchService = new SearchService(context);
                songs = searchService.SearchSync(SearchText, subfolderCrate: crate);
                if (OnlyShowMissingArtist)
                {
                    songs = songs.Where(s => s.NeedsRepair || s.Artist == "Unknown Artist" || string.IsNullOrEmpty(s.Artist)).ToList();
                }

                // Text search comes from the FTS index, which caps its own result set, so it can't be paged.
                HasMoreResults = false;
                ResultSummaryText = songs.Count == 0
                    ? "No matches."
                    : songs.Count >= FtsResultCap
                        ? $"Showing the first {songs.Count:N0} matches - refine your search to narrow them."
                        : $"{songs.Count:N0} match(es)";
            }

            SearchResults.Clear();
            foreach (var s in songs)
            {
                SearchResults.Add(s);
            }
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError("Lyracist", "LyracistDbEditor: Search failed", ex);
        }
    }

    private const string ScanSlotName = "Metadata scan";
    private readonly OperationState _operation = new();

    // Non-blocking feedback shown under the editor (replaces success pop-ups that blocked every edit).
    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _applyProperCase = true;

    private string RecaseIfChanged(string edited, string? stored)
    {
        if (string.Equals(edited, (stored ?? string.Empty).Trim(), StringComparison.Ordinal))
        {
            return stored ?? edited;
        }
        return ApplyProperCase ? NameFormatting.ProperCase(edited) : edited;
    }

    [RelayCommand]
    private async Task SaveSong()
    {
        if (SelectedSong == null) return;

        string newTitle = (EditTitle ?? string.Empty).Trim();
        string newArtist = (EditArtist ?? string.Empty).Trim();

        if (newTitle.Length == 0)
        {
            System.Windows.MessageBox.Show("The title can't be empty.", "Title Required", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        if (newArtist.Length == 0)
        {
            newArtist = "Unknown Artist";
        }

        try
        {
            using var context = new LyracistDbContext();
            var dbSong = await context.Songs.FirstOrDefaultAsync(s => s.SongId == SelectedSong.SongId);
            if (dbSong != null)
            {
                // Only re-case a field the user actually changed (and only if they haven't turned
                // re-casing off), so titles like "AC/DC" or "(I Can't Get No) Satisfaction" that are
                // saved untouched - or typed deliberately - aren't mangled by ProperCase.
                int targetId = SelectedSong.SongId;
                dbSong.Artist = RecaseIfChanged(newArtist, dbSong.Artist);
                dbSong.Title = RecaseIfChanged(newTitle, dbSong.Title);
                dbSong.Genre = (EditGenre ?? string.Empty).Trim();
                dbSong.Tags = SelectedSong.Tags;
                dbSong.Duration = SelectedSong.Duration;
                dbSong.IsKaraoke = SelectedSong.IsKaraoke;
                dbSong.KaraokeType = SelectedSong.KaraokeType;

                if (!string.IsNullOrEmpty(dbSong.Artist) && dbSong.Artist != "Unknown Artist")
                {
                    dbSong.NeedsRepair = false;
                    await NoArtistStore.RemoveAsync(dbSong.FilePath);
                }
                else
                {
                    dbSong.NeedsRepair = true;
                    await NoArtistStore.UpsertAsync(new UnresolvedTrack
                    {
                        FilePath = dbSong.FilePath,
                        Title = dbSong.Title,
                        Duration = dbSong.Duration,
                        KaraokeType = dbSong.KaraokeType,
                        IsKaraoke = dbSong.IsKaraoke,
                        DateFlagged = DateTime.UtcNow
                    });
                }

                await context.SaveChangesAsync();

                // Update the FTS search index
                var searchService = new SearchService(context);
                await searchService.IndexSong(dbSong);

                RefreshStats();
                Search();
                SelectedSong = SearchResults.FirstOrDefault(s => s.SongId == targetId);

                StatusMessage = $"Saved '{dbSong.Title}' by {dbSong.Artist}.";
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Failed to save changes: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task DeleteSong(Song? song)
    {
        song ??= SelectedSong;
        if (song == null) return;

        var confirm = System.Windows.MessageBox.Show(
            $"Are you sure you want to delete '{song.Title}' by '{song.Artist}' from the database?\nThis will not delete the physical file.",
            "Confirm Delete",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes) return;

        try
        {
            using var context = new LyracistDbContext();
            var dbSong = await context.Songs.FirstOrDefaultAsync(s => s.SongId == song.SongId);
            if (dbSong != null)
            {
                var searchService = new SearchService(context);
                context.Songs.Remove(dbSong);
                await context.SaveChangesAsync();

                await searchService.RemoveSongFromIndex(dbSong.SongId);
                await NoArtistStore.RemoveAsync(dbSong.FilePath);

                if (SelectedSong?.SongId == song.SongId)
                {
                    SelectedSong = null;
                }
                RefreshStats();
                Search();

                StatusMessage = "Song deleted from the database.";
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Failed to delete song: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void OpenFileLocation(Song? song)
    {
        song ??= SelectedSong;
        if (song == null || string.IsNullOrWhiteSpace(song.FilePath)) return;

        try
        {
            if (File.Exists(song.FilePath))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{song.FilePath}\"")
                {
                    UseShellExecute = true
                });
            }
            else
            {
                string? dir = Path.GetDirectoryName(song.FilePath);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"")
                    {
                        UseShellExecute = true
                    });
                }
                else
                {
                    System.Windows.MessageBox.Show("The file and its parent folder do not exist on disk.", "File Not Found", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                }
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Failed to open file location: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task CreateManualBackup()
    {
        try
        {
            StatusMessage = "Creating database snapshot backup...";
            string backupPath = await DatabaseBackup.CreateAsync("Manual");
            StatusMessage = $"Backup created: {Path.GetFileName(backupPath)}";
            AppendLog($"Database backup created: {backupPath}");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Backup failed: {ex.Message}";
            System.Windows.MessageBox.Show($"Failed to create database backup: {ex.Message}", "Backup Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task ScanSongMetadata(Song? song)
    {
        song ??= SelectedSong;
        if (song == null) return;

        try
        {
            if (!File.Exists(song.FilePath))
            {
                System.Windows.MessageBox.Show("The physical file does not exist on disk.", "File Not Found", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            // Work on local copies so the bound list item isn't left showing values that were
            // never saved when no artist can be resolved.
            string artist = song.Artist ?? string.Empty;
            string title = song.Title ?? string.Empty;
            string genre = song.Genre ?? string.Empty;
            string? tags = song.Tags;

            var (resolvedArtist, resolvedTitle, resolvedGenre) = await ProbeTagsAsync(song.FilePath);

            // Update using local file tag resolution if resolved
            if (!string.IsNullOrWhiteSpace(resolvedArtist) && resolvedArtist.Trim() != "Unknown Artist")
            {
                artist = resolvedArtist.Trim();
                if (!string.IsNullOrWhiteSpace(resolvedTitle))
                {
                    title = resolvedTitle.Trim();
                }
                genre = resolvedGenre;
            }

            // Query online service for missing artist and tags
            try
            {
                var onlineMeta = await MetadataFetchService.FetchMetadataAsync(title, artist, CancellationToken.None);
                if (onlineMeta != null)
                {
                    if ((artist == "Unknown Artist" || string.IsNullOrEmpty(artist)) && !string.IsNullOrEmpty(onlineMeta.Artist))
                    {
                        artist = onlineMeta.Artist;
                        if (!string.IsNullOrEmpty(onlineMeta.Title))
                        {
                            title = onlineMeta.Title;
                        }
                    }

                    tags = onlineMeta.Tags.Count > 0 ? string.Join(", ", onlineMeta.Tags) : "none";
                }
                else
                {
                    tags = "none";
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Preserve empty tags to try again later
            }

            // If tags or artist resolved successfully, update the DB record
            if (!string.IsNullOrWhiteSpace(artist) && artist != "Unknown Artist")
            {
                int targetId = song.SongId;
                using var context = new LyracistDbContext();
                var dbSong = await context.Songs.FirstOrDefaultAsync(s => s.SongId == song.SongId);
                if (dbSong != null)
                {
                    dbSong.Artist = artist;
                    dbSong.Title = title;
                    dbSong.Genre = genre;
                    dbSong.Tags = tags;
                    dbSong.NeedsRepair = false;

                    await context.SaveChangesAsync();
                    await NoArtistStore.RemoveAsync(dbSong.FilePath);

                    // Sync FTS Search
                    var searchService = new SearchService(context);
                    await searchService.IndexSong(dbSong);

                    RefreshStats();
                    Search();
                    SelectedSong = SearchResults.FirstOrDefault(s => s.SongId == targetId);

                    StatusMessage = $"Metadata updated: {dbSong.Artist} - {dbSong.Title}";
                }
            }
            else
            {
                StatusMessage = "No artist metadata could be found for this file.";
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error scanning metadata: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void StartScan()
    {
        if (IsScanning) return;

        // Shares the log/progress display and the database with rename and the readiness audit.
        if (!_operation.TryBegin(ScanSlotName))
        {
            StatusMessage = $"Can't start: {_operation.Current} is already running.";
            return;
        }

        IsScanning = true;
        var cts = new CancellationTokenSource();
        _scanCts = cts;
        ScanLog.Clear();
        ScanProgressPercent = 0;
        ScanProgressText = "Initializing background scan...";

        _ = Task.Run(async () =>
        {
            try
            {
                await RunSlowScanAsync(cts.Token);
            }
            finally
            {
                // IsScanning stays true until the task has really finished, so a new scan can't
                // start while the old one is still winding down.
                RunOnUi(() => IsScanning = false);
                _operation.End(ScanSlotName);
                if (ReferenceEquals(_scanCts, cts)) _scanCts = null;
                cts.Dispose();
            }
        });
    }

    [RelayCommand]
    private void StopScan()
    {
        if (!IsScanning) return;

        _scanCts?.Cancel();
        ScanProgressText = "Stopping scan...";
    }

    private async Task RunSlowScanAsync(CancellationToken token)
    {
        var failedFiles = new List<string>();

        void ExportFailedFiles()
        {
            if (failedFiles.Count > 0)
            {
                try
                {
                    string reportsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reports");
                    Directory.CreateDirectory(reportsDir);
                    string fileName = $"Failed_Artist_Updates_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                    string filePath = Path.Combine(reportsDir, fileName);
                    File.WriteAllLines(filePath, failedFiles);
                    
                    string logMsg = $"[{DateTime.Now:HH:mm:ss}] Exported {failedFiles.Count} unresolved tracks to: {filePath}";
                    RunOnUi(() =>
                    {
                        ScanLog.Insert(0, logMsg);
                        if (ScanLog.Count > 100) ScanLog.RemoveAt(ScanLog.Count - 1);
                    });
                }
                catch (Exception ex)
                {
                    Lyracist.Shared.Globals.LogError("Lyracist", "LyracistDbEditor: Failed to write unresolved artist list", ex);
                }
            }
        }

        try
        {
            using var context = new LyracistDbContext();
            var searchService = new SearchService(context);

            var targetSongs = await context.Songs
                .Where(s => s.NeedsRepair || s.Artist == "Unknown Artist" || s.Artist == "" || s.Artist == null)
                .ToListAsync(token);

            int total = targetSongs.Count;
            if (total == 0)
            {
                RunOnUi(() =>
                {
                    ScanProgressText = "No songs with missing artists found.";
                    IsScanning = false;
                });
                return;
            }

            int processed = 0;
            int updatedCount = 0;

            foreach (var song in targetSongs)
            {
                if (token.IsCancellationRequested) break;

                processed++;
                double percentage = (double)processed / total * 100;
                string currentFile = Path.GetFileName(song.FilePath);

                RunOnUi(() =>
                {
                    ScanProgressPercent = percentage;
                    ScanProgressText = $"Processing {processed}/{total}: {currentFile}";
                });

                await Task.Delay(60, token);

                if (!File.Exists(song.FilePath))
                {
                    failedFiles.Add(song.FilePath);
                    continue;
                }

                string resolvedArtist = string.Empty;
                string resolvedTitle = string.Empty;
                string resolvedGenre = string.Empty;

                try
                {
                    (resolvedArtist, resolvedTitle, resolvedGenre) = await ProbeTagsAsync(song.FilePath);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Lyracist.Shared.Globals.LogError("Lyracist", "LyracistDbEditor: Failed to read tags for " + song.FilePath, ex);
                }

                // Update using local file tag resolution if resolved
                if (!string.IsNullOrWhiteSpace(resolvedArtist) && resolvedArtist.Trim() != "Unknown Artist")
                {
                    song.Artist = resolvedArtist.Trim();
                    if (!string.IsNullOrWhiteSpace(resolvedTitle))
                    {
                        song.Title = resolvedTitle.Trim();
                    }
                    song.Genre = resolvedGenre;
                }

                // Query online service for missing artist and tags (only for karaoke files to keep scans fast)
                if (song.IsKaraoke)
                {
                    try
                    {
                        var onlineMeta = await MetadataFetchService.FetchMetadataAsync(song.Title, song.Artist, token);
                        if (onlineMeta != null)
                        {
                            if ((song.Artist == "Unknown Artist" || string.IsNullOrEmpty(song.Artist)) && !string.IsNullOrEmpty(onlineMeta.Artist))
                            {
                                song.Artist = onlineMeta.Artist;
                                if (!string.IsNullOrEmpty(onlineMeta.Title))
                                {
                                    song.Title = onlineMeta.Title;
                                }
                            }

                            if (onlineMeta.Tags.Count > 0)
                            {
                                song.Tags = string.Join(", ", onlineMeta.Tags);
                            }
                            else
                            {
                                song.Tags = "none";
                            }
                        }
                        else
                        {
                            song.Tags = "none";
                        }
                    }
                    catch (Exception) when (!token.IsCancellationRequested)
                    {
                        // Preserve empty tags to try again later
                    }
                }
                else
                {
                    // Non-karaoke standard music track: Fall back to local file genre, avoiding network rate-limit delay
                    if (song.Tags == null || song.Tags == "")
                    {
                        song.Tags = !string.IsNullOrWhiteSpace(song.Genre) ? song.Genre : "none";
                    }
                }

                // If tags or artist resolved successfully, update the DB record
                if (!string.IsNullOrWhiteSpace(song.Artist) && song.Artist != "Unknown Artist")
                {
                    song.NeedsRepair = false;
                    await NoArtistStore.RemoveAsync(song.FilePath, token);

                    // Save immediately in small transactions
                    await context.SaveChangesAsync(token);

                    // Sync FTS Search
                    await searchService.IndexSong(song);

                    updatedCount++;

                    string logMsg = $"[{DateTime.Now:HH:mm:ss}] Updated: {currentFile} -> Artist: {song.Artist}";
                    RunOnUi(() =>
                    {
                        ScanLog.Insert(0, logMsg);
                        if (ScanLog.Count > 100) ScanLog.RemoveAt(ScanLog.Count - 1);
                    });
                }
                else
                {
                    song.NeedsRepair = true;
                    await NoArtistStore.UpsertAsync(new UnresolvedTrack
                    {
                        FilePath = song.FilePath,
                        Title = song.Title,
                        Duration = song.Duration,
                        KaraokeType = song.KaraokeType,
                        IsKaraoke = song.IsKaraoke,
                        DateFlagged = DateTime.UtcNow
                    }, token);

                    // Even if artist is not found, save the "none" tags update if set
                    await context.SaveChangesAsync(token);
                    failedFiles.Add(song.FilePath);
                }
            }

            ExportFailedFiles();

            RunOnUi(() =>
            {
                ScanProgressText = token.IsCancellationRequested
                    ? $"Scan stopped. Updated {updatedCount} tracks."
                    : $"Scan finished. Updated {updatedCount} tracks.";
                IsScanning = false;
                RefreshStats();
                Search(); // Sync updates list
            });
        }
        catch (OperationCanceledException)
        {
            ExportFailedFiles();
            RunOnUi(() =>
            {
                ScanProgressText = "Scan canceled.";
                IsScanning = false;
            });
        }
        catch (Exception ex)
        {
            ExportFailedFiles();
            RunOnUi(() =>
            {
                ScanProgressText = $"Error: {ex.Message}";
                IsScanning = false;
            });
        }
    }

    private void RefreshStats()
    {
        try
        {
            using var context = new LyracistDbContext();
            TotalSongCount = context.Songs.Count();
            MissingArtistCount = context.Songs.Count(s => s.NeedsRepair || s.Artist == "Unknown Artist" || s.Artist == "" || s.Artist == null);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError("Lyracist", "LyracistDbEditor: Failed to query database stats", ex);
        }
    }

    // ==========================================
    // LIBRARY DIRECTORY SCANNER
    // ==========================================
    // Uses the same ScanningService engine as Lyracist itself: an initial fast pass that
    // walks the folder(s) and inserts/updates songs, followed by a separate low-priority
    // background pass that fills in duration/genre via FFprobe. See ScanningService.cs.

    private void AppendLog(string message)
    {
        ScanLog.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
        if (ScanLog.Count > 100) ScanLog.RemoveAt(ScanLog.Count - 1);
    }

    [RelayCommand]
    private void AddLibraryDirectory()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Select Music/Karaoke Folder or Drive to Scan"
        };
        if (dialog.ShowDialog() != true) return;

        string path = dialog.FolderName;
        if (!LibraryDirectories.Contains(path, StringComparer.OrdinalIgnoreCase))
        {
            LibraryDirectories.Add(path);
            LibraryDirectoryStore.Save(LibraryDirectories.ToList());
        }

        // Only adds to the list — scanning starts when the user clicks Rescan/Scan All,
        // so adding multiple directories in a row doesn't get blocked by an in-progress scan.
    }

    [RelayCommand]
    private async Task RemoveLibraryDirectory()
    {
        if (string.IsNullOrWhiteSpace(SelectedLibraryDirectory)) return;
        if (IsLibraryScanning) return; // the scanner would be re-inserting rows while we delete them
        string path = SelectedLibraryDirectory;

        try
        {
            // Shared with Lyracist itself (Lyracist.Data), so both apps pick the same songs:
            // songs also owned by another registered directory are kept.
            using var context = new LyracistDbContext();
            var maintenance = new LibraryMaintenanceService(context);
            var ids = await maintenance.FindSongIdsUnderDirectoryAsync(path, LibraryDirectories);

            var confirm = System.Windows.MessageBox.Show(
                $"Remove '{path}' from the scan list?\n\n{ids.Count:N0} indexed song(s) from this folder will also be removed from the database. A backup is made first.",
                "Confirm Remove Directory",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);

            if (confirm != System.Windows.MessageBoxResult.Yes) return;

            if (ids.Count > 0 && !await DatabaseBackup.EnsureBackupAsync("RemoveDirectory")) return;

            int removedCount = await maintenance.RemoveSongsAsync(ids);

            LibraryDirectories.Remove(path);
            LibraryDirectoryStore.Save(LibraryDirectories.ToList());
            SelectedLibraryDirectory = null;

            RefreshStats();
            Search();

            AppendLog($"Removed directory '{path}' and {removedCount} associated song(s).");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Failed to remove directory: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void RescanSelectedDirectory()
    {
        if (string.IsNullOrWhiteSpace(SelectedLibraryDirectory)) return;
        RunLibraryScan([SelectedLibraryDirectory]);
    }

    [RelayCommand]
    private void RescanAllLibraryDirectories()
    {
        if (LibraryDirectories.Count == 0) return;
        RunLibraryScan(LibraryDirectories.ToList());
    }

    private CancellationTokenSource? _libraryScanCts;

    private void RunLibraryScan(IEnumerable<string> dirs)
    {
        if (IsLibraryScanning) return;

        var dirList = dirs.ToList();
        var scanCts = new CancellationTokenSource();
        _libraryScanCts = scanCts;
        var token = scanCts.Token;
        IsLibraryScanning = true;
        LibraryScanProgressPercent = 0;
        LibraryScanStatusText = "Scanning folders...";
        AppendLog($"Starting scan of {dirList.Count} folder(s)...");

        Task.Run(async () =>
        {
            using var context = new LyracistDbContext();
            var scanner = new ScanningService(context);

            try
            {
                var scanProgress = new Progress<ScanProgress>(p =>
                {
                    RunOnUi(() =>
                    {
                        LibraryScanProgressPercent = p.Percentage;
                        LibraryScanStatusText = $"Scanning… {p.FilesProcessed:N0} / {p.TotalFilesFound:N0} files";
                    });
                });

                await scanner.ScanDirectories(dirList, scanProgress, token);
            }
            catch (OperationCanceledException)
            {
                // Window closing - nothing left to report to.
                RunOnUi(() => IsLibraryScanning = false);
                FinishLibraryScan(scanCts);
                return;
            }
            catch (Exception ex)
            {
                Lyracist.Shared.Globals.LogError("Lyracist", "LyracistDbEditor library scan failed", ex);
                RunOnUi(() =>
                {
                    LibraryScanStatusText = $"Scan failed: {ex.Message}";
                    IsLibraryScanning = false;
                    AppendLog($"Scan failed: {ex.Message}");
                });
                FinishLibraryScan(scanCts);
                return;
            }

            // IsLibraryScanning stays true through the metadata fill-in below so a second scan (or a
            // Remove Directory) can't overlap it; it's cleared once that phase has ended.
            RunOnUi(() =>
            {
                LibraryScanStatusText = "Scan complete. Filling in song details in the background...";
                RefreshStats();
                Search();
                AppendLog("Folder scan complete.");
            });

            // Duration/genre fill-in runs afterward, separately, so a large drive doesn't hold
            // up the scan itself — mirrors Lyracist's own approach (see ScanningService.cs).
            try
            {
                var probeProgress = new Progress<ScanProgress>(p =>
                {
                    try
                    {
                        if (System.Windows.Application.Current?.Dispatcher is { HasShutdownStarted: false } disp)
                        {
                            disp.Invoke(() =>
                            {
                                LibraryScanProgressPercent = p.Percentage;
                                LibraryScanStatusText = $"Filling in song details… {p.FilesProcessed:N0} / {p.TotalFilesFound:N0}";
                            });
                        }
                    }
                    catch (OperationCanceledException) { }
                });

                await scanner.ProbeMissingMetadataAsync(probeProgress, token);

                try
                {
                    if (System.Windows.Application.Current?.Dispatcher is { HasShutdownStarted: false } disp)
                    {
                        disp.Invoke(() =>
                        {
                            LibraryScanStatusText = "Metadata fill-in complete.";
                            RefreshStats();
                            Search();
                            AppendLog("Metadata fill-in complete.");

                            // Chain into the Slow Metadata Extractor automatically now that the folder
                            // scan and duration/genre fill-in are both done — but only if the app is
                            // actually idle (not already scanning or mid-rename), so this never steals
                            // a run the user started themselves.
                            if (!token.IsCancellationRequested && !IsScanning && _operation.Current == null)
                            {
                                AppendLog("Starting slow metadata scan for songs with an unknown artist...");
                                StartScan();
                            }
                        });
                    }
                }
                catch (OperationCanceledException) { }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Lyracist.Shared.Globals.LogError("Lyracist", "LyracistDbEditor metadata probe failed", ex);
                try
                {
                    if (System.Windows.Application.Current?.Dispatcher is { HasShutdownStarted: false } disp)
                    {
                        disp.Invoke(() =>
                        {
                            LibraryScanStatusText = $"Metadata fill-in error: {ex.Message}";
                            AppendLog($"Metadata fill-in error: {ex.Message}");
                        });
                    }
                }
                catch (OperationCanceledException) { }
            }

            RunOnUi(() => IsLibraryScanning = false);
            FinishLibraryScan(scanCts);
        });
    }

    private void FinishLibraryScan(CancellationTokenSource cts)
    {
        if (ReferenceEquals(_libraryScanCts, cts)) _libraryScanCts = null;
        cts.Dispose();
    }

    // ==========================================
    // METADATA FILE RENAMER PROPERTIES & LOGIC (WITH CUSTOM PATTERNS & UNDO HISTORY)
    // ==========================================

    public IReadOnlyList<string> RenamePatternTemplates { get; } =
    [
        "{Artist} - {Title}",
        "{Title} - {Artist}",
        "{Title}",
        "{Artist} - {Title} ({Genre})",
        "{Brand} - {Artist} - {Title}",
        "[{Genre}] {Artist} - {Title}"
    ];

    /// <summary>
    /// The disc/brand ID from a "BRAND - Artist - Title" file name (e.g. "SC8123-04"). Songs carry no
    /// brand tag, so a leading part only counts when it is one of three or more and contains a digit
    /// or is all capitals.
    /// </summary>
    private static string ExtractBrand(string filePath)
    {
        string[] parts = Path.GetFileNameWithoutExtension(filePath).Split(" - ", StringSplitOptions.TrimEntries);
        if (parts.Length < 3) return string.Empty;
        string first = parts[0];
        return first.Any(char.IsDigit) || !first.Any(char.IsLower) ? first : string.Empty;
    }

    [ObservableProperty]
    private string _selectedRenamePattern = "{Artist} - {Title}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRename))]
    private string _renameFolderPath = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRename))]
    [NotifyPropertyChangedFor(nameof(CanUndoLastRename))]
    private bool _isRenaming = false;

    public bool CanRename => !string.IsNullOrWhiteSpace(RenameFolderPath) && !IsRenaming;

    private readonly List<RenameHistoryBatch> _renameHistoryBatches = [];

    public bool CanUndoLastRename => !IsRenaming && _renameHistoryBatches.Count > 0;

    public string LastRenameUndoSummary => _renameHistoryBatches.Count == 0
        ? "No batch renames in undo history."
        : $"Undo available: {_renameHistoryBatches[^1].Items.Count} file(s) from {_renameHistoryBatches[^1].TimestampUtc.ToLocalTime():MMM d, h:mm tt}";

    private static string RenameHistoryFilePath => Path.Combine(Globals.DataDir, "rename_history.json");

    private void LoadRenameUndoHistory()
    {
        try
        {
            if (File.Exists(RenameHistoryFilePath))
            {
                string json = File.ReadAllText(RenameHistoryFilePath);
                var loaded = JsonSerializer.Deserialize<List<RenameHistoryBatch>>(json);
                _renameHistoryBatches.Clear();
                if (loaded != null)
                {
                    _renameHistoryBatches.AddRange(loaded.Where(b => b.Items?.Count > 0));
                }
            }
        }
        catch { }
        OnPropertyChanged(nameof(CanUndoLastRename));
        OnPropertyChanged(nameof(LastRenameUndoSummary));
    }

    private void SaveRenameUndoHistory()
    {
        try
        {
            Directory.CreateDirectory(Globals.DataDir);
            while (_renameHistoryBatches.Count > 15)
            {
                _renameHistoryBatches.RemoveAt(0);
            }
            string json = JsonSerializer.Serialize(_renameHistoryBatches, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(RenameHistoryFilePath, json);
        }
        catch { }
        RunOnUi(() =>
        {
            OnPropertyChanged(nameof(CanUndoLastRename));
            OnPropertyChanged(nameof(LastRenameUndoSummary));
        });
    }

    [RelayCommand]
    private async Task UndoLastRename()
    {
        if (IsRenaming || _renameHistoryBatches.Count == 0) return;

        var batch = _renameHistoryBatches[^1];
        var confirm = System.Windows.MessageBox.Show(
            $"Undo the batch rename of {batch.Items.Count} file(s) in '{batch.FolderPath}' ({batch.TimestampUtc.ToLocalTime():g})?\n\nThis restores both the disk filenames (including companion .cdg files) and database paths.",
            "Confirm Undo Batch Rename",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question);
        if (confirm != System.Windows.MessageBoxResult.Yes) return;

        IsRenaming = true;
        ScanLog.Clear();
        ScanLog.Add($"[UNDO START] Rolling back {batch.Items.Count} renamed file(s)...");

        try
        {
            int restoredCount = 0;
            var failedItems = new List<RenameHistoryItem>();
            await Task.Run(async () =>
            {
                for (int i = batch.Items.Count - 1; i >= 0; i--)
                {
                    var item = batch.Items[i];
                    try
                    {
                        if (!string.IsNullOrEmpty(item.NewCdgPath) && !string.IsNullOrEmpty(item.OldCdgPath) && File.Exists(item.NewCdgPath) && !File.Exists(item.OldCdgPath))
                        {
                            File.Move(item.NewCdgPath, item.OldCdgPath);
                        }

                        if (File.Exists(item.NewPath) && !File.Exists(item.OldPath))
                        {
                            File.Move(item.NewPath, item.OldPath);
                            await UpdateRenamedSongPathAsync(item.NewPath, item.OldPath);
                            restoredCount++;
                            string msg = $"Restored: {Path.GetFileName(item.NewPath)} -> {Path.GetFileName(item.OldPath)}";
                            RunOnUi(() => ScanLog.Add(msg));
                        }
                        else if (File.Exists(item.NewPath))
                        {
                            failedItems.Insert(0, item);
                            string msg = $"Not restored (original name is in use): {Path.GetFileName(item.NewPath)}";
                            RunOnUi(() => ScanLog.Add(msg));
                        }
                    }
                    catch (Exception ex)
                    {
                        failedItems.Insert(0, item);
                        string errMsg = $"Failed to restore '{Path.GetFileName(item.NewPath)}': {ex.Message}";
                        RunOnUi(() => ScanLog.Add(errMsg));
                    }
                }
            });

            // Keep anything that failed in history so Undo can be retried.
            if (failedItems.Count == 0) _renameHistoryBatches.Remove(batch);
            else batch.Items = failedItems;
            SaveRenameUndoHistory();
            ScanProgressText = $"Undo complete: restored {restoredCount} file(s).";
            ScanLog.Add($"[UNDO FINISHED] Restored {restoredCount} file(s).");
            Search();
        }
        finally
        {
            IsRenaming = false;
        }
    }

    private CancellationTokenSource? _renameCts;

    [RelayCommand]
    private Task RenameFiles() => RunRenameAsync(dryRun: false);

    // Lists what Rename Files would do (old name -> new name) without touching any file or the database.
    [RelayCommand]
    private Task PreviewRename() => RunRenameAsync(dryRun: true);

    private static string FormatRenameBaseName(string pattern, string? title, string? artist, string? genre, string brand)
    {
        string cleanTitle = (title ?? string.Empty).Trim();
        string cleanArtist = (artist ?? string.Empty).Trim();
        string cleanGenre = (genre ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(cleanTitle)) return string.Empty;

        string template = string.IsNullOrWhiteSpace(pattern) ? "{Title}" : pattern.Trim();
        if (string.IsNullOrEmpty(cleanArtist) || cleanArtist.Equals("Unknown Artist", StringComparison.OrdinalIgnoreCase))
        {
            return cleanTitle;
        }

        string formatted = template
            .Replace("{Brand}", brand, StringComparison.OrdinalIgnoreCase)
            .Replace("{Artist}", cleanArtist, StringComparison.OrdinalIgnoreCase)
            .Replace("{Title}", cleanTitle, StringComparison.OrdinalIgnoreCase)
            .Replace("{Genre}", string.IsNullOrEmpty(cleanGenre) ? "Karaoke" : cleanGenre, StringComparison.OrdinalIgnoreCase)
            .Replace("()", "")
            .Trim(' ', '-', '_');

        return string.IsNullOrWhiteSpace(formatted) ? cleanTitle : formatted;
    }

    private async Task RunRenameAsync(bool dryRun)
    {
        if (IsRenaming) return;

        if (string.IsNullOrWhiteSpace(RenameFolderPath) || !Directory.Exists(RenameFolderPath))
        {
            System.Windows.MessageBox.Show("Please select a valid folder first.", "Invalid Path", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        string pattern = string.IsNullOrWhiteSpace(SelectedRenamePattern) ? "{Artist} - {Title}" : SelectedRenamePattern;

        if (!dryRun)
        {
            var proceed = System.Windows.MessageBox.Show(
                $"Rename audio/zip files in '{RenameFolderPath}' using pattern '{pattern}'?\nMatching database rows are updated too, and an Undo history record + database backup are created first.\n\nTip: use Preview first to see exactly what will change.",
                "Confirm Rename",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question);
            if (proceed != System.Windows.MessageBoxResult.Yes) return;
        }

        // Shares the log/progress display and the database with the metadata scan and audit.
        const string slotName = "Rename";
        if (!_operation.TryBegin(slotName))
        {
            StatusMessage = $"Can't start: {_operation.Current} is already running.";
            return;
        }

        IsRenaming = true;
        if (!dryRun && !await DatabaseBackup.EnsureBackupAsync("Rename"))
        {
            IsRenaming = false;
            _operation.End(slotName);
            return;
        }
        var cts = new CancellationTokenSource();
        _renameCts = cts;
        var token = cts.Token;
        string folder = RenameFolderPath;
        var planned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var undoBatch = new RenameHistoryBatch
        {
            TimestampUtc = DateTime.UtcNow,
            FolderPath = folder,
            PatternUsed = pattern
        };

        ScanLog.Clear();
        ScanLog.Add(dryRun
            ? $"[PREVIEW] Pattern: {pattern} | No files will be changed. Folder: {folder}"
            : $"[START] Pattern: {pattern} | Renaming files in folder: {folder}");
        ScanProgressText = "Preparing directory scan...";
        ScanProgressPercent = 0;

        void Log(string message) => RunOnUi(() => ScanLog.Add(message));

        try
        {
            // All file I/O and tag reading runs off the UI thread so the window stays responsive
            // and Cancel can be clicked.
            await Task.Run(async () =>
            {
                string[] allFiles = Directory.GetFiles(folder, "*.*", SearchOption.TopDirectoryOnly);

                // Filter files that we can process: standard audio/video formats and zip archives.
                // Exclude matching .cdg files since they don't contain tag metadata; they are renamed dynamically in sync with their matching audio files.
                var supportedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".mp3", ".mp4", ".m4a", ".wma", ".flac", ".wav", ".zip"
                };

                var targetFiles = allFiles
                    .Where(f => supportedExtensions.Contains(Path.GetExtension(f)))
                    .ToList();

                if (targetFiles.Count == 0)
                {
                    Log("No supported audio, video, or zip files found in the folder.");
                    RunOnUi(() => ScanProgressText = "No supported files found.");
                    return;
                }

                int processedCount = 0;
                int renameSuccessCount = 0;

                foreach (string filePath in targetFiles)
                {
                    if (token.IsCancellationRequested)
                    {
                        Log("[CANCEL] Operation cancelled by user.");
                        break;
                    }

                    processedCount++;
                    double percent = (double)processedCount / targetFiles.Count * 100;
                    int current = processedCount;
                    RunOnUi(() =>
                    {
                        ScanProgressPercent = percent;
                        ScanProgressText = $"Processing file {current} of {targetFiles.Count}";
                    });

                    string fileName = Path.GetFileName(filePath);
                    string ext = Path.GetExtension(filePath).ToLowerInvariant();

                    try
                    {
                        string? title = null;
                        string? artist = null;
                        string? genre = null;

                        if (ext == ".zip")
                        {
                            // Open zip to extract the main audio file metadata
                            using var archive = ZipFile.OpenRead(filePath);
                            var audioEntry = archive.Entries.FirstOrDefault(e =>
                                e.FullName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ||
                                e.FullName.EndsWith(".m4a", StringComparison.OrdinalIgnoreCase) ||
                                e.FullName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ||
                                e.FullName.EndsWith(".wma", StringComparison.OrdinalIgnoreCase));

                            if (audioEntry != null)
                            {
                                string tempFile = Path.Combine(Path.GetTempPath(), $"lyra_rename_{Guid.NewGuid()}_{audioEntry.Name}");
                                audioEntry.ExtractToFile(tempFile, true);
                                try
                                {
                                    using var tagFile = TagLib.File.Create(tempFile);
                                    title = tagFile.Tag.Title;
                                    artist = tagFile.Tag.FirstPerformer;
                                    genre = tagFile.Tag.FirstGenre;
                                }
                                finally
                                {
                                    if (File.Exists(tempFile))
                                    {
                                        File.Delete(tempFile);
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Direct audio file metadata
                            using var tagFile = TagLib.File.Create(filePath);
                            title = tagFile.Tag.Title;
                            artist = tagFile.Tag.FirstPerformer;
                            genre = tagFile.Tag.FirstGenre;
                        }

                        if (!string.IsNullOrWhiteSpace(title))
                        {
                            string targetBase = FormatRenameBaseName(pattern, title, artist, genre, ExtractBrand(filePath));
                            string sanitizedTitle = SanitizeFileName(targetBase);
                            if (!string.IsNullOrWhiteSpace(sanitizedTitle))
                            {
                                string directory = Path.GetDirectoryName(filePath) ?? folder;
                                string baseNewPath = Path.Combine(directory, sanitizedTitle);
                                string newPath = baseNewPath + ext;

                                // Prevent duplicate filename overwrites. A path equal to the current file
                                // (ignoring case) is not a collision - the file is already correctly named.
                                int suffix = 1;
                                while (!string.Equals(newPath, filePath, StringComparison.OrdinalIgnoreCase)
                                       && (File.Exists(newPath) || File.Exists(Path.ChangeExtension(newPath, ".cdg"))
                                           || planned.Contains(newPath)))
                                {
                                    suffix++;
                                    newPath = $"{baseNewPath} ({suffix}){ext}";
                                }

                                string newFileName = Path.GetFileName(newPath);

                                if (!string.Equals(fileName, newFileName, StringComparison.OrdinalIgnoreCase))
                                {
                                    // Rename matching .cdg file if it exists (crucial for keeping CDG graphics synced)
                                    string oldCdgPath = Path.ChangeExtension(filePath, ".cdg");
                                    bool hasCdg = File.Exists(oldCdgPath);
                                    string newCdgPath = Path.ChangeExtension(newPath, ".cdg");

                                    if (dryRun)
                                    {
                                        planned.Add(newPath);
                                        renameSuccessCount++;
                                        Log($"Would rename: {fileName} -> {newFileName}" + (hasCdg ? " (+ .cdg)" : string.Empty));
                                        continue;
                                    }

                                    if (hasCdg)
                                    {
                                        File.Move(oldCdgPath, newCdgPath);
                                        Log($"Renamed CDG: {Path.GetFileName(oldCdgPath)} -> {Path.GetFileName(newCdgPath)}");
                                    }

                                    File.Move(filePath, newPath);
                                    undoBatch.Items.Add(new RenameHistoryItem
                                    {
                                        OldPath = filePath,
                                        NewPath = newPath,
                                        OldCdgPath = hasCdg ? oldCdgPath : null,
                                        NewCdgPath = hasCdg ? newCdgPath : null
                                    });
                                    renameSuccessCount++;
                                    // Record undo history as we go, so a crash or abort partway doesn't lose it.
                                    if (undoBatch.Items.Count == 1) _renameHistoryBatches.Add(undoBatch);
                                    if (undoBatch.Items.Count % 25 == 1) SaveRenameUndoHistory();
                                    await UpdateRenamedSongPathAsync(filePath, newPath);
                                    Log($"Renamed: {fileName} -> {newFileName}");
                                }
                                else
                                {
                                    Log($"Skipped (Name matches): {fileName}");
                                }
                            }
                            else
                            {
                                Log($"Skipped (Sanitization empty): {fileName}");
                            }
                        }
                        else
                        {
                            Log($"Skipped (No Title tag): {fileName}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Log($"Error parsing '{fileName}': {ex.Message}");
                    }
                }

                if (!dryRun && undoBatch.Items.Count > 0)
                {
                    SaveRenameUndoHistory();
                }

                RunOnUi(() => ScanProgressText = token.IsCancellationRequested ? "Cancelled" : "Completed");
                Log(dryRun
                    ? $"[PREVIEW DONE] {renameSuccessCount} file(s) would be renamed. Nothing was changed."
                    : $"[FINISHED] Renamed {renameSuccessCount} files successfully.");
            });
        }
        catch (Exception ex)
        {
            ScanLog.Add($"Fatal Error: {ex.Message}");
            ScanProgressText = "Error during rename";
        }
        finally
        {
            IsRenaming = false;
            _operation.End(slotName);
            if (ReferenceEquals(_renameCts, cts)) _renameCts = null;
            cts.Dispose();
        }
    }

    // Keeps the database in step with a renamed file so the row doesn't become an orphan.
    private async Task UpdateRenamedSongPathAsync(string oldPath, string newPath)
    {
        try
        {
            using var context = new LyracistDbContext();
            var dbSongs = await context.Songs.Where(s => s.FilePath == oldPath).ToListAsync();
            if (dbSongs.Count == 0) return;

            var searchService = new SearchService(context);
            foreach (var dbSong in dbSongs)
            {
                dbSong.FilePath = newPath;
            }
            await context.SaveChangesAsync();
            foreach (var dbSong in dbSongs)
            {
                await searchService.IndexSong(dbSong);
            }
        }
        catch (Exception ex)
        {
            RunOnUi(() => ScanLog.Add($"Warning: renamed on disk but database path not updated for '{Path.GetFileName(newPath)}': {ex.Message}"));
            Lyracist.Shared.Globals.LogError("Lyracist", "LyracistDbEditor: Failed to update FilePath after rename", ex);
        }
    }

    [RelayCommand]
    private void CancelRename()
    {
        _renameCts?.Cancel();
    }

    [ObservableProperty]
    private bool _isGeneratingBook;

    [RelayCommand]
    private async Task GenerateBook()
    {
        if (IsGeneratingBook) return;
        IsGeneratingBook = true;
        StatusMessage = "Generating catalog book...";

        try
        {
            bool isKaraoke = ExportCatalogIndex == 0;
            int formatIndex = ExportFormatIndex;

            string filePath = await Task.Run(() =>
            {
                if (formatIndex == 0)
                {
                    return Lyracist.Data.Services.CatalogBookGenerator.GeneratePdf(isKaraoke);
                }
                if (formatIndex == 1)
                {
                    return Lyracist.Data.Services.CatalogBookGenerator.GenerateTxt(isKaraoke);
                }
                return Lyracist.Data.Services.CatalogBookGenerator.GenerateDocx(isKaraoke);
            });

            StatusMessage = $"Catalog exported: {Path.GetFileName(filePath)}";
            System.Windows.MessageBox.Show($"Catalog book generated successfully!\nSaved to: {filePath}", "Export Complete", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);

            if (File.Exists(filePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Catalog export failed: {ex.Message}";
            System.Windows.MessageBox.Show($"Failed to generate catalog book: {ex.Message}", "Export Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsGeneratingBook = false;
        }
    }

    [RelayCommand]
    private void OpenThirdPartyKjMigration()
    {
        ThirdPartyKjMigrationDialog.ShowMigrationDialog(
            System.Windows.Application.Current?.MainWindow,
            string.Empty,
            () =>
            {
                RefreshSubfolderCrates();
                RefreshStats();
                RefreshReadinessCounts();
                Search();
            });
    }

    private static string SanitizeFileName(string fileName)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(c, '_');
        }
        return fileName.Replace("__", "_").Trim();
    }
}
