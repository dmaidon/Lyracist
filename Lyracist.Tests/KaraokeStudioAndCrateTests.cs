// Edited on Nov 29, 2026 -> Use real OpenKJ table names; test play totals, catalog filtering, and database saves
// Edited on Nov 29, 2026 @ 07:26:00 -> Add unit tests for ThirdPartyKjMigrationImporter (OpenKJ SQLite, PCDJ/VirtualDJ XML, Karma XML, Karafun M3U, and CSV/CompuHost)
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using Lyracist.Core.Interfaces;
using Lyracist.Data.Services;
using Lyracist.Models;
using Lyracist.Services.Display;
using Lyracist.Services.Media;
using Lyracist.ViewModels;
using Microsoft.Data.Sqlite;
using Lyracist.Data;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Lyracist.Tests;

public class KaraokeStudioAndCrateTests
{
    [Fact]
    public void ParseLyrics_SkipsLrcHeadersAndReadsSingerTags()
    {
        var lines = StudioLyricLine.ParseLyrics("[ti:Song]\n[ar:Band]\n[00:10.50][S2] Hello | Hola\n[00:15.00][BOTH] Together");

        Assert.Equal(2, lines.Count);
        Assert.Equal("Hello", lines[0].LyricText);
        Assert.Equal("Hola", lines[0].TranslationText);
        Assert.Equal("Singer 2", lines[0].SingerAssignment);
        Assert.Equal(10.5, lines[0].StartTimeSeconds, 3);
        Assert.Equal("Both (Duet)", lines[1].SingerAssignment);
    }

    [Fact]
    public void ScaleForTempo_MovesLyricsWithTheAudioWithoutChangingTheOriginals()
    {
        var original = new StudioLyricLine { StartTimeSeconds = 40, EndTimeSeconds = 44, LyricText = "x" };

        var scaled = StudioLyricLine.ScaleForTempo([original], 80);

        Assert.Equal(50, scaled[0].StartTimeSeconds, 3);
        Assert.Equal(55, scaled[0].EndTimeSeconds, 3);
        Assert.Equal(40, original.StartTimeSeconds, 3);
    }

    [Fact]
    public void PitchFilter_ResamplesBeforeChangingTheSampleRate()
    {
        string filter = FfmpegRunner.BuildPitchTempoFilter(3, 1.0);

        Assert.StartsWith("aresample=44100,asetrate=", filter);
        Assert.Empty(FfmpegRunner.BuildPitchTempoFilter(0, 1.0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Export_LeavesTheSourceTrackUntouched_EvenWithAMatchingName(int exportFormat)
    {
        if (!IsFfmpegAvailable()) Assert.Skip("FFmpeg is not installed.");

        string dir = Directory.CreateTempSubdirectory("studio_test_").FullName;
        try
        {
            // 48 kHz source named exactly like the export, in the export folder - the worst case.
            string source = Path.Combine(dir, "Band - Song.mp3");
            await FfmpegRunner.RunAsync($"-y -f lavfi -i sine=frequency=440:duration=12:sample_rate=48000 -ac 2 \"{source}\"", TestContext.Current.CancellationToken);
            byte[] before = await File.ReadAllBytesAsync(source, TestContext.Current.CancellationToken);

            var options = new KaraokeStudioExportOptions
            {
                InputAudioPath = source,
                OutputDirectory = dir,
                SongTitle = "Song",
                ArtistName = "Band",
                VocalIsolationMode = 1,
                GuideVocalPercent = 40,
                KeySemitones = 2,
                TempoPercent = 50,
                ExportFormatIndex = exportFormat,
                Lines = [new StudioLyricLine { StartTimeSeconds = 4, EndTimeSeconds = 7, LyricText = "Hello" }]
            };

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(3));
            string result = await KaraokeStudioExporter.ExportCustomKaraokeTrackAsync(options, null, timeout.Token);

            Assert.NotEqual(source, result);
            Assert.True(new FileInfo(result).Length > 0);
            Assert.Equal(before, await File.ReadAllBytesAsync(source, TestContext.Current.CancellationToken));
            using var tag = TagLib.File.Create(result);
            Assert.InRange(tag.Properties.Duration.TotalSeconds, 22, 26); // 12 s at 50% tempo
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task Ffmpeg_FailureIsReportedInsteadOfIgnored()
    {
        if (!IsFfmpegAvailable()) Assert.Skip("FFmpeg is not installed.");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            FfmpegRunner.RunAsync("-y -i does-not-exist.mp3 out.mp3", TestContext.Current.CancellationToken));
    }

    [Fact]
    public void CrateList_SyncKeepsExistingEntries()
    {
        var target = new ObservableCollection<string> { CrateList.AllCrates, "Country", "Old" };
        bool selectedRemoved = false;
        target.CollectionChanged += (_, e) =>
            selectedRemoved |= e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset
                || (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Remove && e.OldItems!.Contains("Country"));

        CrateList.Sync(target, ["Blues", "Country"]);

        Assert.Equal([CrateList.AllCrates, "Blues", "Country"], target);
        Assert.False(selectedRemoved);
    }

    [Fact]
    public void Undo_IsForgottenWhenTheRotationIsCleared()
    {
        var vm = new RotationViewModel(new Mock<IDisplayService>().Object, new Mock<IMediaEngine>().Object);
        vm.Rotation.Clear();
        var singer = new Singer { Name = "Alice", SongTitle = "Song" };
        vm.Rotation.Add(singer);
        vm.DoneSingerCommand.Execute(singer);
        Assert.True(vm.CanUndoLastFinish);

        vm.Rotation.Clear();

        Assert.False(vm.CanUndoLastFinish);
    }

    [Fact]
    public async Task CrateFilter_MatchesOnlyTheImmediateFolder_AndFuzzySearchStillFindsTypos()
    {
        Lyracist.Data.LyracistDbContext.EnsureSchemaAndRepair();
        string crate = $"Crate{Guid.NewGuid():N}";
        using var context = new Lyracist.Data.LyracistDbContext();
        var search = new SearchService(context);
        var songs = new List<Lyracist.Data.Models.Song>
        {
            new() { Title = "Zyxwvut Anthem", Artist = "Direct", FilePath = Path.Combine(Path.GetTempPath(), crate, "a.mp3"), IsKaraoke = true },
            new() { Title = "Nested", Artist = "Deeper", FilePath = Path.Combine(Path.GetTempPath(), crate, "sub", "b.mp3"), IsKaraoke = true }
        };
        try
        {
            context.Songs.AddRange(songs);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            await search.IndexSongsBatch(songs);

            Assert.Equal("Direct", Assert.Single(search.SearchSync("", true, crate)).Artist);
            Assert.Equal("Direct", Assert.Single(await search.Search("", true, crate)).Artist);
            Assert.Equal("Direct", Assert.Single(search.SearchSync("zyxwvut", true, crate)).Artist);
            Assert.Equal("Direct", Assert.Single(await search.Search("zyxwuvt", true, crate)).Artist);
        }
        finally
        {
            await search.RemoveSongsFromIndexBatch(songs.Select(s => s.SongId));
            context.Songs.RemoveRange(songs);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public void RevertCompletedPerformance_UndoesOneRecording()
    {
        Lyracist.Services.Database.SingerHistoryService.EnsureTableCreated();
        string name = "Undo Tester" + new string(Guid.NewGuid().ToString("N").Where(char.IsLetter).ToArray());
        try
        {
            Lyracist.Services.Database.SingerHistoryService.RecordCompletedPerformance(name, "Some Song", "Some Artist", "Venue");
            Lyracist.Services.Database.SingerHistoryService.RecordCompletedPerformance(name, "Some Song", "Some Artist", "Venue");

            Lyracist.Services.Database.SingerHistoryService.RevertCompletedPerformance(name, "Some Song", "Some Artist");
            Assert.Equal(1, Assert.Single(Lyracist.Services.Database.SingerHistoryService.GetHistory(name)).TimesPerformed);

            Lyracist.Services.Database.SingerHistoryService.RevertCompletedPerformance(name, "Some Song", "Some Artist");
            Assert.Empty(Lyracist.Services.Database.SingerHistoryService.GetHistory(name));
        }
        finally
        {
            Lyracist.Services.Database.SingerHistoryService.DeleteSingerAndHistory(name);
        }
    }

    [Fact]
    public void ThirdPartyKjMigrationImporter_DetectsAndParsesOpenKjSqliteDatabase()
    {
        string dir = Directory.CreateTempSubdirectory("openkj_test_").FullName;
        string dbPath = Path.Combine(dir, "openkj.sqlite");
        try
        {
            using (var conn = new SqliteConnection($"Data Source={dbPath};Pooling=False"))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    CREATE TABLE dbSongs (songid INTEGER PRIMARY KEY, Artist, Title, DiscId, Duration INTEGER, path TEXT, filename TEXT);
                    CREATE TABLE regularSingers (regsingerid INTEGER PRIMARY KEY, Name TEXT);
                    CREATE TABLE regularSongs (regsongid INTEGER PRIMARY KEY, regsingerid INTEGER, songid INTEGER, keychg INTEGER, position INTEGER);
                    CREATE TABLE rotationSingers (singerid INTEGER PRIMARY KEY, name TEXT);
                    CREATE TABLE queueSongs (qsongid INTEGER PRIMARY KEY, singer INTEGER, song INTEGER, keychg INTEGER);
                    CREATE TABLE historySingers (id INTEGER PRIMARY KEY, name TEXT);
                    CREATE TABLE historySongs (id INTEGER PRIMARY KEY, historySinger INTEGER, filepath TEXT, artist TEXT, title TEXT, songid TEXT, keychange INTEGER, plays INTEGER, lastplay TIMESTAMP);
                    INSERT INTO dbSongs VALUES (10, 'Journey', 'Don''t Stop Believin''', 'SC8123', 250000, 'C:\Karaoke\SC8123-01.zip', 'SC8123-01.zip');
                    INSERT INTO regularSingers VALUES (1, 'Sharon Roberts');
                    INSERT INTO regularSongs VALUES (100, 1, 10, 2, 0);
                    INSERT INTO rotationSingers VALUES (5, 'Terry Walker');
                    INSERT INTO queueSongs VALUES (200, 5, 10, -1);
                    INSERT INTO historySingers VALUES (7, 'Sharon Roberts');
                    INSERT INTO historySongs VALUES (300, 7, 'C:\Karaoke\SC8123-01.zip', 'Journey', 'Don''t Stop Believin''', 'SC8123', 3, 6, '2025-03-14T21:30:00');
                ";
                cmd.ExecuteNonQuery();
            }

            var preview = ThirdPartyKjMigrationImporter.AnalyzeFile(dbPath);
            Assert.Equal(KjMigrationSourceFormat.OpenKjSqlite, preview.DetectedFormat);
            Assert.Contains("Sharon Roberts", preview.DistinctSingers);
            Assert.Empty(preview.Warnings);
            Assert.Equal(2, preview.SingerHistoryRecords.Count);
            var hist = Assert.Single(preview.SingerHistoryRecords, h => h.SingerName == "Sharon Roberts");
            Assert.Equal("Journey", hist.Artist);
            Assert.Equal("+3", hist.Key);
            Assert.Equal(6, hist.TimesPerformed);
            Assert.Equal(2025, hist.LastPerformedUtc!.Value.Year);
            var queued = Assert.Single(preview.SingerHistoryRecords, h => h.SingerName == "Terry Walker");
            Assert.Equal("-1", queued.Key);
            Assert.Equal(1, queued.TimesPerformed);
            var song = Assert.Single(preview.CatalogSongs);
            Assert.Equal(250.0, song.DurationSeconds, 1);
            Assert.Equal("ZIPCDG", song.KaraokeType);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void ThirdPartyKjMigrationImporter_DetectsAndParsesPcdjXml_KarmaXml_KarafunM3u_AndCompuHostCsv()
    {
        string dir = Directory.CreateTempSubdirectory("kj_formats_test_").FullName;
        try
        {
            // 1. PCDJ / VirtualDJ XML
            string vdjPath = Path.Combine(dir, "database.xml");
            File.WriteAllText(vdjPath, @"<?xml version=""1.0"" encoding=""UTF-8""?>
<VirtualDJ_Database Version=""8.5"">
  <Song FilePath=""C:\Karaoke\Queen - Bohemian Rhapsody.mp4"">
    <Tags Author=""Queen"" Title=""Bohemian Rhapsody"" Genre=""Rock"" />
    <Infos SongLength=""354.5"" />
  </Song>
</VirtualDJ_Database>");
            var vdjPreview = ThirdPartyKjMigrationImporter.AnalyzeFile(vdjPath);
            Assert.Equal(KjMigrationSourceFormat.PcdjVirtualDjXml, vdjPreview.DetectedFormat);
            var vdjSong = Assert.Single(vdjPreview.CatalogSongs);
            Assert.Equal("Queen", vdjSong.Artist);
            Assert.Equal("Bohemian Rhapsody", vdjSong.Title);
            Assert.Equal("MP4", vdjSong.KaraokeType);

            // 2. Karma XML
            string karmaPath = Path.Combine(dir, "Singers.karmadb");
            File.WriteAllText(karmaPath, @"<KarmaDatabase>
  <History Singer=""Bar Mike Gilmore"" Title=""Friends In Low Places"" Artist=""Garth Brooks"" Key=""-1"" Count=""3"" Venue=""The Tavern"" />
</KarmaDatabase>");
            var karmaPreview = ThirdPartyKjMigrationImporter.AnalyzeFile(karmaPath);
            Assert.Equal(KjMigrationSourceFormat.KarmaExport, karmaPreview.DetectedFormat);
            var karmaHist = Assert.Single(karmaPreview.SingerHistoryRecords);
            Assert.Equal("Bar Mike Gilmore", karmaHist.SingerName);
            Assert.Equal("-1", karmaHist.Key);
            Assert.Equal(3, karmaHist.TimesPerformed);

            // 3. Karafun M3U
            string m3uPath = Path.Combine(dir, "karafun.m3u8");
            File.WriteAllText(m3uPath, "#EXTM3U\n#EXTINF:210,Bon Jovi - Livin' On A Prayer\nC:\\Karaoke\\Bon Jovi - Livin' On A Prayer.cdg");
            var m3uPreview = ThirdPartyKjMigrationImporter.AnalyzeFile(m3uPath);
            Assert.Equal(KjMigrationSourceFormat.KarafunExport, m3uPreview.DetectedFormat);
            var m3uSong = Assert.Single(m3uPreview.CatalogSongs);
            Assert.Equal("Bon Jovi", m3uSong.Artist);
            Assert.Equal("MP3G", m3uSong.KaraokeType);

            // 4. CompuHost CSV
            string csvPath = Path.Combine(dir, "compuhost_history.csv");
            File.WriteAllText(csvPath, "Singer,SongTitle,Artist,KeyChange,TimesSung,Venue\n\"Alice Cooper\",\"Poison\",\"Alice Cooper\",\"+1\",\"4\",\"Main Street Pub\"");
            var csvPreview = ThirdPartyKjMigrationImporter.AnalyzeFile(csvPath);
            Assert.Equal(KjMigrationSourceFormat.CompuHostExport, csvPreview.DetectedFormat);
            var csvHist = Assert.Single(csvPreview.SingerHistoryRecords);
            Assert.Equal("Alice Cooper", csvHist.SingerName);
            Assert.Equal("+1", csvHist.Key);
            Assert.Equal(4, csvHist.TimesPerformed);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void ThirdPartyKjMigrationImporter_AddsRepeatedRows_SkipsPlaceholders_AndLeavesOutPlainMusic()
    {
        string dir = Directory.CreateTempSubdirectory("kj_rules_test_").FullName;
        try
        {
            string logPath = Path.Combine(dir, "log.csv");
            File.WriteAllText(logPath,
                "Singer,Title,Artist,Date\n" +
                "Pat Morgan,Jolene,Dolly Parton,2024-01-05\n" +
                "Pat Morgan,Jolene,Dolly Parton,2024-06-09\n" +
                "pat morgan,jolene,dolly parton,2024-03-02\n" +
                "New Singer,Jolene,Dolly Parton,2024-03-02");
            var log = ThirdPartyKjMigrationImporter.AnalyzeFile(logPath, KjMigrationSourceFormat.GenericCsvTsvJson);
            var entry = Assert.Single(log.SingerHistoryRecords);
            Assert.Equal(3, entry.TimesPerformed);
            Assert.Equal(6, entry.LastPerformedUtc!.Value.Month);
            Assert.Equal("Pat Morgan", Assert.Single(log.DistinctSingers));

            string lonelyAudio = Path.Combine(dir, "plain.mp3");
            string pairedAudio = Path.Combine(dir, "paired.mp3");
            File.WriteAllText(lonelyAudio, "x");
            File.WriteAllText(pairedAudio, "x");
            File.WriteAllText(Path.ChangeExtension(pairedAudio, ".cdg"), "x");
            string vdjPath = Path.Combine(dir, "database.xml");
            File.WriteAllText(vdjPath,
                "<VirtualDJ_Database>" +
                $"<Song FilePath=\"{lonelyAudio}\"><Tags Author=\"A\" Title=\"Plain\" /></Song>" +
                $"<Song FilePath=\"{pairedAudio}\"><Tags Author=\"A\" Title=\"Paired\" /></Song>" +
                "<Song FilePath=\"Q:\\Music\\video.mp4\"><Tags Author=\"A\" Title=\"Clip\" /></Song>" +
                "</VirtualDJ_Database>");
            var vdj = ThirdPartyKjMigrationImporter.AnalyzeFile(vdjPath);
            Assert.Equal("MP3G", Assert.Single(vdj.CatalogSongs).KaraokeType);
            Assert.Equal(2, vdj.SkippedNonKaraokeSongs);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void ThirdPartyKjMigrationImporter_SavesHistoryOnce_AndKeepsSourceDate()
    {
        using (var context = new LyracistDbContext())
        {
            context.Database.Migrate();
        }

        string singer = Lyracist.Shared.NameFormatting.ProperCase($"Migration Tester{Guid.NewGuid():N}");
        string songPath = $@"Z:\Karaoke\{Guid.NewGuid():N}.zip";
        var preview = new KjMigrationPreview
        {
            DistinctSingers = [singer, "New Singer"],
            SingerHistoryRecords =
            [
                new() { SingerName = singer, SongTitle = "Saved Song", Artist = "Band", Key = "+2", TimesPerformed = 4,
                        LastPerformedUtc = new DateTime(2024, 5, 1, 12, 0, 0, DateTimeKind.Utc) }
            ],
            CatalogSongs = [new() { Title = "Saved Song", Artist = "Band", FilePath = songPath }]
        };
        var options = new KjMigrationImportOptions { OnlyImportExistingSongFilesOnDisk = false };

        try
        {
            var first = ThirdPartyKjMigrationImporter.ExecuteImport(preview, options);
            var second = ThirdPartyKjMigrationImporter.ExecuteImport(preview, options);

            Assert.Empty(first.Errors);
            Assert.Empty(second.Errors);
            Assert.Equal(1, first.SingersAddedOrUpdated);
            Assert.Equal(1, first.HistoryEntriesAdded);
            Assert.Equal(1, first.CatalogSongsAdded);
            Assert.Equal(0, second.HistoryEntriesAdded);
            Assert.Equal(1, second.HistoryEntriesMerged);
            Assert.Equal(0, second.CatalogSongsAdded);

            using var conn = new SqliteConnection(LyracistDbContext.GetSingersConnectionString());
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*), SUM(TimesPerformed), MAX(Timestamp), MAX(Key) FROM SingerHistory WHERE SingerName = $name COLLATE NOCASE;";
            cmd.Parameters.AddWithValue("$name", singer);
            using var reader = cmd.ExecuteReader();
            Assert.True(reader.Read());
            Assert.Equal(1, reader.GetInt32(0));
            Assert.Equal(4, reader.GetInt32(1));
            Assert.StartsWith("2024-05-01T12:00:00", reader.GetString(2));
            Assert.Equal("+2", reader.GetString(3));
        }
        finally
        {
            using (var conn = new SqliteConnection(LyracistDbContext.GetSingersConnectionString()))
            {
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM SingerHistory WHERE SingerName = $name COLLATE NOCASE; DELETE FROM Singers WHERE Name = $name COLLATE NOCASE;";
                cmd.Parameters.AddWithValue("$name", singer);
                cmd.ExecuteNonQuery();
            }

            using var context = new LyracistDbContext();
            context.Singers.RemoveRange(context.Singers.Where(s => s.Name == singer));
            context.Songs.RemoveRange(context.Songs.Where(s => s.FilePath == songPath));
            context.SaveChanges();
        }
    }

    private static bool IsFfmpegAvailable()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(FfmpegRunner.ResolveFfmpegPath(), "-version")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            });
            process!.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
