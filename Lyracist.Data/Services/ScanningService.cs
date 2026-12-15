// Edited on Dec 15, 2026 @ 07:20:30 -> Explicitly pass CancellationToken.None / cancellationToken to EF async calls to resolve CA2016
using Lyracist.Data.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace Lyracist.Data.Services
{
    public class ScanProgress
    {
        public int TotalFilesFound { get; set; }
        public int FilesProcessed { get; set; }
        public string CurrentFile { get; set; } = string.Empty;
        public double Percentage => TotalFilesFound > 0 ? (double)FilesProcessed / TotalFilesFound * 100 : 0;
    }

    public class ScanningService(LyracistDbContext context)
    {
        private const string UnknownArtist = "Unknown Artist";
        private readonly LyracistDbContext _context = context;

        // Built once: the filename parser runs per file, so constructing these per call was wasted work on big scans.
        private static readonly Regex SunflyPattern = new(@"^(SF\s*\d+)\s*[-_]?\s*(\d+)\s*-\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex KvCodePattern = new(@"^KV\s*(\d+)\s*-\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // ==========================================
        // FILENAME METADATA PARSER
        // ==========================================

        public static (string Artist, string Title) ParseFilename(string filePath)
        {
            string filename = Path.GetFileNameWithoutExtension(filePath);

            // 1. Strip producer codes (e.g., "SF321-04 - ...", "DK123-15 - ...")
            string cleaned = Regex.Replace(filename, @"^[A-Za-z0-9]+-\d+\s*-\s*", "");

            // 2. Strip track/index numbers (e.g., "01 - ...", "01. ...")
            cleaned = Regex.Replace(cleaned, @"^\d+\s*[-.]\s*", "");

            string artist = UnknownArtist;
            string title = cleaned.Trim();

            // 3. Split by " - " to differentiate Artist and Title
            var parts = cleaned.Split([" - "], StringSplitOptions.None);
            if (parts.Length >= 2)
            {
                artist = parts[0].Trim();
                title = string.Join(" - ", parts.Skip(1)).Trim();
            }

            return (artist, title);
        }

        public static (string Artist, string Title, string KaraokeType, bool IsKaraoke) ParseStoreDownload(string filePath)
        {
            string filename = Path.GetFileNameWithoutExtension(filePath);
            string artist = UnknownArtist;
            string title = filename.Trim();
            string karaokeType = "";
            bool isKaraoke = false;
            string catalogCode = "";
            string ext = Path.GetExtension(filePath).ToLowerInvariant();

            string fileNameLower = Path.GetFileName(filePath).ToLowerInvariant();
            string? parentDir = Path.GetDirectoryName(filePath);
            string parentDirName = !string.IsNullOrEmpty(parentDir) ? Path.GetFileName(parentDir).ToLowerInvariant() : string.Empty;

            if (fileNameLower.Contains("karaoke") ||
                fileNameLower.Contains("instrumental") ||
                fileNameLower.Contains("sing-along") ||
                fileNameLower.Contains("singalong") ||
                fileNameLower.Contains("backing track") ||
                parentDirName.Equals("karaoke", StringComparison.OrdinalIgnoreCase) ||
                parentDirName.Contains("karaoke", StringComparison.OrdinalIgnoreCase))
            {
                isKaraoke = true;
            }

            // 2. Sunfly Pattern Matching
            var sfRegex = SunflyPattern;
            var sfMatch = sfRegex.Match(filename);
            if (sfMatch.Success)
            {
                string catNum = sfMatch.Groups[1].Value.Replace(" ", "").ToUpperInvariant();
                string trackNum = sfMatch.Groups[2].Value;
                catalogCode = $"{catNum}-{trackNum}";
                isKaraoke = true;

                string remaining = sfMatch.Groups[3].Value.Trim();
                var parts = remaining.Split([" - "], StringSplitOptions.None);
                if (parts.Length >= 2)
                {
                    artist = parts[0].Trim();
                    title = string.Join(" - ", parts.Skip(1)).Trim();
                }
                else
                {
                    title = remaining;
                }
            }
            else if (fileNameLower.Contains("sunfly") || parentDirName.Contains("sunfly"))
            {
                isKaraoke = true;
                catalogCode = "SF";
            }

            // 3. Karaoke Version Pattern Matching
            bool isKv = false;
            string cleaned = filename;

            if (filename.Contains("Karaoke Version", StringComparison.OrdinalIgnoreCase))
            {
                isKv = true;
                isKaraoke = true;
                cleaned = Regex.Replace(cleaned, @"\s*[-_(\[]\s*Karaoke Version\s*[\)\]]?", "", RegexOptions.IgnoreCase);
            }

            var kvCodeRegex = KvCodePattern;
            var kvMatch = kvCodeRegex.Match(cleaned);
            if (kvMatch.Success)
            {
                isKv = true;
                isKaraoke = true;
                catalogCode = "KV-" + kvMatch.Groups[1].Value;
                cleaned = kvMatch.Groups[2].Value;
            }

            if (isKv)
            {
                var parts = cleaned.Split([" - "], StringSplitOptions.None);
                if (parts.Length >= 2)
                {
                    artist = parts[0].Trim();
                    title = string.Join(" - ", parts.Skip(1)).Trim();
                }
                else
                {
                    title = cleaned.Trim();
                }
            }
            else if (fileNameLower.Contains("karaoke version") || fileNameLower.Contains("karaoke-version"))
            {
                isKaraoke = true;
                if (string.IsNullOrEmpty(catalogCode))
                {
                    catalogCode = "KV";
                }
            }

            // 4. Default ParseFilename fallback
            if (artist == "Unknown Artist" || title == filename)
            {
                var (parsedArtist, parsedTitle) = ParseFilename(filePath);
                if (artist == "Unknown Artist" && parsedArtist != "Unknown Artist")
                {
                    artist = parsedArtist;
                }
                if (title == filename && parsedTitle != filename)
                {
                    title = parsedTitle;
                }
            }

            if (!string.IsNullOrEmpty(catalogCode))
            {
                title = $"{title} [{catalogCode}]";
            }

            if (ext == ".zip")
            {
                var (isZipKaraoke, _) = CheckZipKaraoke(filePath);
                if (isZipKaraoke)
                {
                    isKaraoke = true;
                    karaokeType = "ZIPCDG";
                }
            }
            else if (ext == ".mp4")
            {
                if (IsMp4Karaoke(filePath))
                {
                    isKaraoke = true;
                    karaokeType = "MP4";
                }
            }
            else
            {
                // Check if an accompanying .cdg graphics file exists next to this audio file (classic MP3+G / WAV+G)
                string companionCdg = Path.ChangeExtension(filePath, ".cdg");
                if (File.Exists(companionCdg))
                {
                    isKaraoke = true;
                    karaokeType = "MP3G";
                }
                else if (isKaraoke)
                {
                    karaokeType = "MP3G";
                }
            }

            string typeLabel = isKaraoke ? (string.IsNullOrEmpty(karaokeType) ? "MP3G" : karaokeType) : "Audio";
            return (artist, title, typeLabel, isKaraoke);
        }

        private static bool IsMp4Karaoke(string filePath)
        {
            string pathLower = filePath.ToLowerInvariant();
            return pathLower.Contains("karaoke") ||
                   pathLower.Contains("instrumental") ||
                   pathLower.Contains("singalong") ||
                   pathLower.Contains("sing-along") ||
                   pathLower.Contains("backing track");
        }

        // ==========================================
        // ZIP/CDG ARCHIVE CHECKER
        // ==========================================

        private static (bool IsKaraoke, string AudioEntryName) CheckZipKaraoke(string zipPath)
        {
            try
            {
                using var archive = ZipFile.OpenRead(zipPath);
                bool hasCdg = false;
                string audioEntryName = string.Empty;

                foreach (var entry in archive.Entries)
                {
                    string ext = Path.GetExtension(entry.FullName).ToLowerInvariant();
                    if (ext == ".cdg")
                    {
                        hasCdg = true;
                    }
                    else if (ext == ".mp3" || ext == ".wav")
                    {
                        audioEntryName = entry.FullName;
                    }
                }

                return (hasCdg && !string.IsNullOrEmpty(audioEntryName), audioEntryName);
            }
            catch (Exception ex)
            {
                Lyracist.Shared.Globals.LogError("Lyracist", $"Failed to read zip archive {zipPath}", ex);
                return (false, string.Empty);
            }
        }

        // ==========================================
        // CORE SCAN ENGINE (HIGH-PERFORMANCE BATCH SCAN)
        // ==========================================

        public async Task ScanDirectories(IEnumerable<string> paths, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
        {
            var pathList = paths.ToList();
            // Only directories that actually exist right now were crawled; a missing path is most
            // likely an unmounted drive or share, so its songs must never be treated as deleted.
            var scannedPaths = new List<string>();
            var candidateFiles = new List<string>();

            // 1. Gather all files recursively from directories
            foreach (var path in pathList)
            {
                if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                    continue;

                try
                {
                    var files = SafeEnumerateFiles(path, progress, candidateFiles.Count, cancellationToken);
                    scannedPaths.Add(path);
                    candidateFiles.AddRange(files);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Lyracist.Shared.Globals.LogError("Lyracist", $"Failed to crawl directory {path}", ex);
                }
            }

            int totalFiles = candidateFiles.Count;
            if (totalFiles == 0) return;

            var candidateFilesSet = new HashSet<string>(candidateFiles, StringComparer.OrdinalIgnoreCase);
            LyracistDbContext.EnsureSchemaColumnsAndTables(_context.Database.GetDbConnection());
            var searchService = new SearchService(_context);
            searchService.EnsureFtsTableExists();
            int processed = 0;

            // Query existing song paths for fast local duplicate checks
            // Loaded untracked: ChangeTracker.Clear() runs after every batch below, which would
            // silently detach tracked entities for later batches and drop their updates. Changed
            // rows are re-attached explicitly in ProcessBatchAsync instead.
            var existingSongsMap = await _context.Songs
                .AsNoTracking()
                .ToDictionaryAsync(s => s.FilePath, s => s, StringComparer.OrdinalIgnoreCase, cancellationToken);

            // Load standalone noartist.db cache: tracks missing artists survive even if lyracist.db was deleted
            var noArtistMap = await NoArtistStore.GetAllAsync(cancellationToken);

            // Clean up dead records for files that no longer exist under the scanned directory paths.
            // Check candidateFilesSet in O(1) memory first to avoid 100k+ redundant File.Exists calls on USB drives.
            var songsToRemove = existingSongsMap.Values
                .Where(s => scannedPaths.Any(p => IsPathUnderDirectory(s.FilePath, p))
                    && !candidateFilesSet.Contains(s.FilePath)
                    && !File.Exists(s.FilePath))
                .ToList();

            if (songsToRemove.Count > 0)
            {
                _context.Songs.RemoveRange(songsToRemove);
                await _context.SaveChangesAsync(cancellationToken);
                await NoArtistStore.RemoveBatchAsync(songsToRemove.Select(s => s.FilePath), cancellationToken);
                await searchService.RemoveSongsFromIndexBatch(songsToRemove.Select(s => s.SongId));
                foreach (var s in songsToRemove)
                {
                    existingSongsMap.Remove(s.FilePath);
                }
            }

            // One-time cleanup for libraries scanned before .cdg files stopped being catalogued
            // on their own (see the extension filter in SafeEnumerateFiles): remove any existing
            // .cdg row whose sibling .mp3 is already catalogued under the same name, since that
            // .cdg row is an unplayable duplicate of the real song.
            var duplicateCdgSongs = existingSongsMap.Values
                .Where(s => s.FilePath.EndsWith(".cdg", StringComparison.OrdinalIgnoreCase)
                    && scannedPaths.Any(p => IsPathUnderDirectory(s.FilePath, p))
                    && existingSongsMap.ContainsKey(Path.ChangeExtension(s.FilePath, ".mp3")))
                .ToList();

            if (duplicateCdgSongs.Count > 0)
            {
                _context.Songs.RemoveRange(duplicateCdgSongs);
                await _context.SaveChangesAsync(cancellationToken);
                await searchService.RemoveSongsFromIndexBatch(duplicateCdgSongs.Select(s => s.SongId));
                foreach (var s in duplicateCdgSongs)
                {
                    existingSongsMap.Remove(s.FilePath);
                }
            }

            const int batchSize = 200;
            var batch = new List<string>(batchSize);

            async Task ProcessBatchAsync(List<string> filesBatch)
            {
                var songsToInsert = new List<Song>();
                // Only songs whose parsed fields actually differ from what's stored - existing
                // came from the tracked ToDictionaryAsync above, so EF's own change detection
                // already persists real edits on SaveChangesAsync. Previously every existing song
                // in a batch was pushed through UpdateRange() (which force-marks all properties
                // Modified regardless of whether they changed) and then reindexed into FTS,
                // turning every rescan of an unchanged library into a full rewrite + full reindex.
                var songsToReindex = new List<Song>();
                var songsToUpdate = new List<Song>();

                foreach (var file in filesBatch)
                {
                    if (existingSongsMap.TryGetValue(file, out var existing))
                    {
                        // FAST PATH: If the song is already cataloged with a resolved artist (or already flagged
                        // as NeedsRepair), skip companion CDG disk lookups, ZIP inspection, and regex parsing.
                        if (existing.NeedsRepair || (!string.IsNullOrEmpty(existing.Artist) && existing.Artist != UnknownArtist && !string.IsNullOrEmpty(existing.KaraokeType)))
                        {
                            continue;
                        }

                        var parsed = ParseStoreDownload(file);
                        string typeLabel = parsed.IsKaraoke ? parsed.KaraokeType : "Audio";

                        bool changed = false;

                        // Title/artist come from the filename, which is only a guess. Once a song has a
                        // real artist (from tags, an online lookup, or a manual edit in LyracistDbEditor)
                        // a rescan must not revert it, so the filename only fills in unresolved songs
                        // and never replaces a known artist with "Unknown Artist".
                        if (string.IsNullOrEmpty(existing.Artist) || existing.Artist == UnknownArtist)
                        {
                            if (parsed.Artist != UnknownArtist && existing.Artist != parsed.Artist)
                            {
                                existing.Artist = parsed.Artist;
                                existing.NeedsRepair = false;
                                changed = true;
                            }
                            if (existing.Title != parsed.Title)
                            {
                                existing.Title = parsed.Title;
                                changed = true;
                            }
                        }

                        if (existing.IsKaraoke != parsed.IsKaraoke || existing.KaraokeType != typeLabel)
                        {
                            existing.IsKaraoke = parsed.IsKaraoke;
                            existing.KaraokeType = typeLabel;
                            changed = true;
                        }

                        if (changed)
                        {
                            songsToUpdate.Add(existing);
                            songsToReindex.Add(existing);
                        }
                    }
                    else if (noArtistMap.TryGetValue(file, out var unresolved))
                    {
                        // COLD-SCAN PERSISTENCE: If lyracist.db was deleted or reset, noartist.db preserves
                        // the record of tagless tracks and their measured duration/type so a full rebuild
                        // does not waste time re-probing them from disk.
                        var newSong = new Song
                        {
                            Title = unresolved.Title,
                            Artist = UnknownArtist,
                            FilePath = file,
                            IsKaraoke = unresolved.IsKaraoke,
                            KaraokeType = unresolved.KaraokeType,
                            Duration = unresolved.Duration,
                            Tags = "none",
                            KeyDefault = 0,
                            TempoDefault = 1.0,
                            DateAdded = DateTime.UtcNow,
                            NeedsRepair = true
                        };
                        songsToInsert.Add(newSong);
                        songsToReindex.Add(newSong);
                        existingSongsMap[file] = newSong;
                    }
                    else
                    {
                        var parsed = ParseStoreDownload(file);
                        string typeLabel = parsed.IsKaraoke ? parsed.KaraokeType : "Audio";

                        var newSong = new Song
                        {
                            Title = parsed.Title,
                            Artist = parsed.Artist,
                            FilePath = file,
                            IsKaraoke = parsed.IsKaraoke,
                            KaraokeType = typeLabel,
                            Duration = 0,
                            KeyDefault = 0,
                            TempoDefault = 1.0,
                            DateAdded = DateTime.UtcNow,
                            NeedsRepair = false
                        };
                        songsToInsert.Add(newSong);
                        songsToReindex.Add(newSong);
                        existingSongsMap[file] = newSong;
                    }
                }

                if (songsToInsert.Count > 0)
                {
                    _context.Songs.AddRange(songsToInsert);
                }

                if (songsToReindex.Count > 0)
                {
                    // One transaction per batch covers both the EF SaveChanges and the FTS
                    // upserts (IndexSongsBatch joins the ambient transaction when one exists),
                    // instead of an implicit commit for every single row.
                    await using var transaction = await _context.Database.BeginTransactionAsync(CancellationToken.None);

                    foreach (var song in songsToUpdate)
                    {
                        var entry = _context.Songs.Attach(song);
                        entry.Property(s => s.Title).IsModified = true;
                        entry.Property(s => s.Artist).IsModified = true;
                        entry.Property(s => s.IsKaraoke).IsModified = true;
                        entry.Property(s => s.KaraokeType).IsModified = true;
                        entry.Property(s => s.NeedsRepair).IsModified = true;
                    }

                    await _context.SaveChangesAsync(CancellationToken.None);
                    await searchService.IndexSongsBatch(songsToReindex);

                    await transaction.CommitAsync(CancellationToken.None);

                    var resolvedFilePaths = songsToUpdate
                        .Where(s => !string.IsNullOrEmpty(s.Artist) && s.Artist != UnknownArtist)
                        .Select(s => s.FilePath)
                        .ToList();
                    if (resolvedFilePaths.Count > 0)
                    {
                        await NoArtistStore.RemoveBatchAsync(resolvedFilePaths, cancellationToken);
                    }
                }

                // Nothing later in the scan needs this batch's entities tracked, and leaving them
                // tracked would make every subsequent batch's SaveChangesAsync (and its internal
                // DetectChanges pass) scan an ever-growing graph across the whole scan.
                _context.ChangeTracker.Clear();
            }

            foreach (var file in candidateFiles)
            {
                // Cancellation is only honoured between batches: each batch is saved and indexed
                // in one transaction, so stopping here never leaves a half-written batch.
                if (batch.Count == 0) cancellationToken.ThrowIfCancellationRequested();

                batch.Add(file);
                processed++;

                bool isLastFile = processed == totalFiles;
                if (batch.Count >= batchSize || isLastFile)
                {
                    try
                    {
                        await ProcessBatchAsync(batch);
                    }
                    catch (Exception ex)
                    {
                        Lyracist.Shared.Globals.LogError("Lyracist", $"Directory scanning failed at file {processed}/{totalFiles} ({file})", ex);
                        throw;
                    }
                    finally
                    {
                        batch.Clear();
                    }

                    progress?.Report(new ScanProgress
                    {
                        TotalFilesFound = totalFiles,
                        FilesProcessed = processed,
                        CurrentFile = Path.GetFileName(file)
                    });
                }
            }

            // Ensure FTS5 search index is completely synchronized and deduplicated after scanning
            searchService.EnsureFtsIndexSynchronized(forceCheck: true);
        }

        // ==========================================
        // BACKGROUND METADATA FILL-IN (HIGH-SPEED IN-MEMORY TAGLIB PROBING)
        // ==========================================

        public async Task ProbeMissingMetadataAsync(IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
        {
            var songsNeedingProbe = await _context.Songs
                .Where(s => !s.NeedsRepair && (s.Duration <= 0 || s.Tags == null || s.Tags == "" || s.Artist == "Unknown Artist" || s.Artist == null))
                .ToListAsync(cancellationToken);

            int totalFiles = songsNeedingProbe.Count;
            if (totalFiles == 0) return;

            const int batchSize = 250;
            int processed = 0;

            var searchService = new SearchService(_context);
            int maxConcurrency = Math.Max(8, Environment.ProcessorCount * 2);

            for (int i = 0; i < songsNeedingProbe.Count; i += batchSize)
            {
                // Checked between batches only, so a batch that has been probed is always saved.
                cancellationToken.ThrowIfCancellationRequested();

                var batch = songsNeedingProbe.Skip(i).Take(batchSize).ToList();

                var semaphore = new System.Threading.SemaphoreSlim(maxConcurrency);
                var tasks = batch.Select(async song =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        if (cancellationToken.IsCancellationRequested) return;
                        await ProbeSongMetadataAsync(song);
                    }
                    catch (Exception ex)
                    {
                        Lyracist.Shared.Globals.LogError("Lyracist", $"Failed to probe file {song.FilePath}", ex);
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });
                await Task.WhenAll(tasks);

                _context.Songs.UpdateRange(batch);
                await _context.SaveChangesAsync(CancellationToken.None);

                // Synchronize probed batch with standalone noartist.db:
                // Tracks that could not resolve an artist are saved to noartist.db so they persist across DB clears.
                // Tracks that successfully resolved an artist are removed from noartist.db.
                var unresolvables = batch
                    .Where(s => s.NeedsRepair || s.Artist == UnknownArtist || string.IsNullOrEmpty(s.Artist))
                    .Select(s => new UnresolvedTrack
                    {
                        FilePath = s.FilePath,
                        Title = s.Title,
                        Duration = s.Duration,
                        KaraokeType = s.KaraokeType,
                        IsKaraoke = s.IsKaraoke,
                        DateFlagged = DateTime.UtcNow
                    })
                    .ToList();

                var resolvedPaths = batch
                    .Where(s => !s.NeedsRepair && s.Artist != UnknownArtist && !string.IsNullOrEmpty(s.Artist))
                    .Select(s => s.FilePath)
                    .ToList();

                if (unresolvables.Count > 0)
                {
                    await NoArtistStore.UpsertBatchAsync(unresolvables, cancellationToken);
                }
                if (resolvedPaths.Count > 0)
                {
                    await NoArtistStore.RemoveBatchAsync(resolvedPaths, cancellationToken);
                }

                // Re-index FTS5 index to support tag and genre searching immediately
                await searchService.IndexSongsBatch(batch);

                processed += batch.Count;
                progress?.Report(new ScanProgress
                {
                    TotalFilesFound = totalFiles,
                    FilesProcessed = processed,
                    CurrentFile = batch.Count > 0 ? Path.GetFileName(batch[^1].FilePath) : string.Empty
                });
            }

            int unknownArtistCount = await _context.Songs.CountAsync(s => s.NeedsRepair || s.Artist == "Unknown Artist" || s.Artist == null || s.Artist == "", cancellationToken);
            if (unknownArtistCount > 0)
            {
                Lyracist.Shared.Globals.LogInfo("Lyracist", $"Metadata scan complete. {unknownArtistCount:N0} track(s) remain with 'Unknown Artist' (flagged as Needs Repair in LyracistDbEditor).");
            }

            searchService.EnsureFtsIndexSynchronized(forceCheck: true);
        }

        private static async Task ProbeSongMetadataAsync(Song song)
        {
            if (!File.Exists(song.FilePath)) return;

            bool probedSuccessfully = false;
            string ext = Path.GetExtension(song.FilePath).ToLowerInvariant();

            // 1. Direct TagLib in-memory probing for ZIP-CDG archives (reads audio entry stream without disk temp files)
            if (song.KaraokeType == "ZIPCDG" || ext == ".zip")
            {
                try
                {
                    var (isKaraoke, audioEntryName) = CheckZipKaraoke(song.FilePath);
                    if (isKaraoke && !string.IsNullOrEmpty(audioEntryName))
                    {
                        using var archive = ZipFile.OpenRead(song.FilePath);
                        var entry = archive.GetEntry(audioEntryName);
                        if (entry != null)
                        {
                            using var entryStream = entry.Open();
                            using var memStream = new MemoryStream();
                            await entryStream.CopyToAsync(memStream);
                            memStream.Position = 0;

                            var fileAbstraction = new StreamFileAbstraction(audioEntryName, memStream);
                            using var tagFile = TagLib.File.Create(fileAbstraction);

                            if (song.Duration <= 0 && tagFile.Properties != null && tagFile.Properties.Duration.TotalSeconds > 0)
                            {
                                song.Duration = tagFile.Properties.Duration.TotalSeconds;
                            }

                            if (tagFile.Tag != null)
                            {
                                if (string.IsNullOrWhiteSpace(song.Genre) && !string.IsNullOrWhiteSpace(tagFile.Tag.FirstGenre))
                                {
                                    song.Genre = tagFile.Tag.FirstGenre.Trim();
                                }

                                // If artist was unresolved from filename, check embedded ID3 tags
                                if ((song.Artist == "Unknown Artist" || string.IsNullOrEmpty(song.Artist)) &&
                                    (!string.IsNullOrWhiteSpace(tagFile.Tag.FirstPerformer) || !string.IsNullOrWhiteSpace(tagFile.Tag.FirstAlbumArtist)))
                                {
                                    song.Artist = (tagFile.Tag.FirstPerformer ?? tagFile.Tag.FirstAlbumArtist)!.Trim();
                                }

                                if ((string.IsNullOrEmpty(song.Title) || song.Title == Path.GetFileNameWithoutExtension(song.FilePath)) &&
                                    !string.IsNullOrWhiteSpace(tagFile.Tag.Title))
                                {
                                    song.Title = tagFile.Tag.Title.Trim();
                                }
                            }
                            probedSuccessfully = song.Duration > 0;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Lyracist.Shared.Globals.LogError("Lyracist", $"TagLib zip probing failed for {song.FilePath}", ex);
                }
            }
            else
            {
                // 2. Direct TagLib in-memory probing for MP3, MP4, M4A, WAV, FLAC, WMA
                try
                {
                    using var tagFile = TagLib.File.Create(song.FilePath);
                    if (song.Duration <= 0 && tagFile.Properties != null && tagFile.Properties.Duration.TotalSeconds > 0)
                    {
                        song.Duration = tagFile.Properties.Duration.TotalSeconds;
                    }

                    if (tagFile.Tag != null)
                    {
                        if (string.IsNullOrWhiteSpace(song.Genre) && !string.IsNullOrWhiteSpace(tagFile.Tag.FirstGenre))
                        {
                            song.Genre = tagFile.Tag.FirstGenre.Trim();
                        }

                        // If artist was unresolved from filename, check embedded ID3 tags
                        if ((song.Artist == "Unknown Artist" || string.IsNullOrEmpty(song.Artist)) &&
                            (!string.IsNullOrWhiteSpace(tagFile.Tag.FirstPerformer) || !string.IsNullOrWhiteSpace(tagFile.Tag.FirstAlbumArtist)))
                        {
                            song.Artist = (tagFile.Tag.FirstPerformer ?? tagFile.Tag.FirstAlbumArtist)!.Trim();
                        }

                        if ((string.IsNullOrEmpty(song.Title) || song.Title == Path.GetFileNameWithoutExtension(song.FilePath)) &&
                            !string.IsNullOrWhiteSpace(tagFile.Tag.Title))
                        {
                            song.Title = tagFile.Tag.Title.Trim();
                        }
                    }
                    probedSuccessfully = song.Duration > 0;
                }
                catch (Exception ex)
                {
                    Lyracist.Shared.Globals.LogError("Lyracist", $"TagLib direct probing failed for {song.FilePath}", ex);
                }
            }

            // 3. Fall back to FFprobeRunner only if TagLib could not extract duration (e.g. rare video containers)
            if (!probedSuccessfully && song.Duration <= 0)
            {
                try
                {
                    var probeResult = await FFprobeRunner.ProbeFile(song.FilePath);
                    if (probeResult.Duration > 0)
                    {
                        song.Duration = probeResult.Duration;
                        if (string.IsNullOrWhiteSpace(song.Genre) && !string.IsNullOrWhiteSpace(probeResult.GenreTag))
                        {
                            song.Genre = probeResult.GenreTag;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Lyracist.Shared.Globals.LogError("Lyracist", $"FFprobe fallback failed for {song.FilePath}", ex);
                }
            }

            // 4. Mark Tags as completed with local genre or 'none'.
            // If the artist could still not be resolved (remains Unknown Artist or blank),
            // flag NeedsRepair = true so subsequent scans skip re-probing this unresolvable file
            // until repaired or re-probed from LyracistDbEditor.
            if (string.IsNullOrEmpty(song.Tags))
            {
                song.Tags = !string.IsNullOrWhiteSpace(song.Genre) ? song.Genre : "none";
            }

            if (song.Artist == UnknownArtist || string.IsNullOrEmpty(song.Artist))
            {
                song.NeedsRepair = true;
            }
            else
            {
                song.NeedsRepair = false;
            }
        }

        /// <summary>
        /// True if filePath is inside directoryPath (or a subfolder of it). A plain StartsWith
        /// on the raw strings would also match an unrelated sibling folder that happens to share
        /// the prefix (e.g. scanning "C:\Music" would match "C:\Music2\..."), so this normalizes
        /// with a trailing separator before comparing.
        /// </summary>
        private static bool IsPathUnderDirectory(string filePath, string directoryPath)
        {
            return LibraryMaintenanceService.IsPathUnderDirectory(filePath, directoryPath);
        }

        private static List<string> SafeEnumerateFiles(
            string path,
            IProgress<ScanProgress>? progress = null,
            int priorFilesCount = 0,
            CancellationToken cancellationToken = default)
        {
            var files = new List<string>();
            var dirs = new Queue<string>();
            dirs.Enqueue(path);

            while (dirs.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string currentDir = dirs.Dequeue();
                try
                {
                    foreach (var f in Directory.EnumerateFiles(currentDir))
                    {
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        // .cdg is deliberately not catalogued on its own: a classic MP3+G pair is
                        // one song (Song.mp3 + Song.cdg), and playback locates the .cdg graphics
                        // file itself via Path.ChangeExtension(path, ".cdg") off the .mp3 path
                        // (see MediaEngine.LoadSong) - it never needs its own database row.
                        // Cataloguing it too used to create a second, unplayable "song" for every
                        // unzipped karaoke track, roughly doubling the apparent library size.
                        if (ext == ".mp3" || ext == ".mp4" || ext == ".zip" || ext == ".m4a" || ext == ".flac" || ext == ".wav" || ext == ".wma" || ext == ".aac" || ext == ".ogg")
                        {
                            files.Add(f);
                            int totalDiscovered = priorFilesCount + files.Count;
                            if (progress != null && totalDiscovered % 500 == 0)
                            {
                                progress.Report(new ScanProgress
                                {
                                    TotalFilesFound = totalDiscovered,
                                    FilesProcessed = 0,
                                    CurrentFile = $"Discovering ({totalDiscovered:N0} files)..."
                                });
                            }
                        }
                    }

                    foreach (var d in Directory.EnumerateDirectories(currentDir))
                    {
                        try
                        {
                            var di = new DirectoryInfo(d);
                            // Skip hidden or system directories to avoid permissions issues/recycle bin/system volume info
                            if ((di.Attributes & FileAttributes.Hidden) != 0 ||
                                (di.Attributes & FileAttributes.System) != 0)
                            {
                                continue;
                            }
                            dirs.Enqueue(d);
                        }
                        catch
                        {
                            // Skip directories we cannot read attributes for
                        }
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    // Skip folders we do not have permission to read
                }
                catch (DirectoryNotFoundException)
                {
                    // Skip folders deleted during the scan
                }
                catch (Exception ex)
                {
                    Lyracist.Shared.Globals.LogError("Lyracist", $"Failed to enumerate directory {currentDir}", ex);
                }
            }

            return files;
        }
    }
}