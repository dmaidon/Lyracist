// Edited on Dec 5, 2026 @ 15:02:00 -> Validate BadgeAutoRemoveSeconds bounds when loading persisted DealSettings
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DealOrNoDeal.Models;
using Lyracist.Shared;
using Microsoft.Data.Sqlite;

namespace DealOrNoDeal.Services;

public interface IDealDatabaseService
{
    string DatabasePath { get; }
    void Initialize();

    // Prize board presets (dollar amounts persisted from game to game)
    List<PrizeBoardPreset> GetAllPresets();
    PrizeBoardPreset? GetPresetById(long id);
    PrizeBoardPreset GetActiveDefaultPreset();
    long SavePreset(PrizeBoardPreset preset);
    void SetDefaultPreset(long presetId);
    bool DeletePreset(long presetId);

    // Saved & played games
    long SaveGame(SavedGameRecord record);
    /// <summary>List query. SnapshotJson is intentionally empty; use <see cref="GetSavedGameById"/> for the full record.</summary>
    List<SavedGameRecord> GetSavedGames(string? searchQuery = null, bool? completedOnly = null);
    SavedGameRecord? GetSavedGameById(long id);
    bool DeleteSavedGame(long id);
    GameHistoryStats GetHistoryStats();
    string ExportHistoryToCsv(IEnumerable<SavedGameRecord> records);

    // App settings
    DealSettings LoadSettings();
    void SaveSettings(DealSettings settings);

    // Contestant draw & phone sign-up pool
    List<ContestantApplicant> GetApplicants();
    ContestantApplicant? AddApplicant(string rawName, string source, out bool alreadyExists);
    void UpdateApplicant(ContestantApplicant applicant);
    bool DeleteApplicant(long id);
    void ClearApplicants(bool drawnWinnersOnly = false);
}

public sealed class DealDatabaseService : IDealDatabaseService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static bool _sqliteInitialized;
    private static readonly object _initLock = new();

    public string DatabasePath { get; }

    public DealDatabaseService(string? customDatabasePath = null)
    {
        EnsureSqliteInitialized();

        if (!string.IsNullOrWhiteSpace(customDatabasePath))
        {
            DatabasePath = customDatabasePath;
        }
        else
        {
            Directory.CreateDirectory(Globals.DataDir);
            DatabasePath = Path.Combine(Globals.DataDir, "dealornodeal.db");
        }

        string? dir = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    private static void EnsureSqliteInitialized()
    {
        if (_sqliteInitialized) return;
        lock (_initLock)
        {
            if (_sqliteInitialized) return;
            SQLitePCL.Batteries_V2.Init();
            _sqliteInitialized = true;
        }
    }

    private SqliteConnection OpenConnection()
    {
        var cs = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();

        var conn = new SqliteConnection(cs);
        conn.Open();
        using (var pragma = conn.CreateCommand())
        {
            pragma.CommandText = "PRAGMA busy_timeout = 3000;";
            pragma.ExecuteNonQuery();
        }
        return conn;
    }

    public void Initialize()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            PRAGMA journal_mode = WAL;
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS PrizeBoardPresets (
                Id                INTEGER PRIMARY KEY AUTOINCREMENT,
                Name              TEXT    NOT NULL,
                Description       TEXT    NOT NULL DEFAULT '',
                CurrencySymbol    TEXT    NOT NULL DEFAULT '$',
                CaseCount         INTEGER NOT NULL,
                IsDefault         INTEGER NOT NULL DEFAULT 0,
                IsBuiltIn         INTEGER NOT NULL DEFAULT 0,
                SlotsJson         TEXT    NOT NULL,
                RoundScheduleJson TEXT    NOT NULL,
                CreatedUtc        TEXT    NOT NULL,
                UpdatedUtc        TEXT    NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SavedGames (
                Id                   INTEGER PRIMARY KEY AUTOINCREMENT,
                SaveTitle            TEXT    NOT NULL,
                ContestantName       TEXT    NOT NULL DEFAULT '',
                HostName             TEXT    NOT NULL DEFAULT 'Guest DJ',
                VenueName            TEXT    NOT NULL DEFAULT '',
                PresetId             INTEGER NULL,
                PresetName           TEXT    NOT NULL DEFAULT '',
                CurrencySymbol       TEXT    NOT NULL DEFAULT '$',
                CaseCount            INTEGER NOT NULL DEFAULT 26,
                Outcome              INTEGER NOT NULL DEFAULT 0,
                CurrentPhase         INTEGER NOT NULL DEFAULT 0,
                ContestantCaseNumber INTEGER NULL,
                ContestantCaseValue  TEXT    NULL,
                FinalPayout          TEXT    NULL,
                HighestBankerOffer   TEXT    NULL,
                RoundsPlayed         INTEGER NOT NULL DEFAULT 0,
                CasesOpenedCount     INTEGER NOT NULL DEFAULT 0,
                Notes                TEXT    NOT NULL DEFAULT '',
                SnapshotJson         TEXT    NOT NULL,
                StartedUtc           TEXT    NOT NULL,
                UpdatedUtc           TEXT    NOT NULL,
                CompletedUtc         TEXT    NULL
            );

            CREATE INDEX IF NOT EXISTS IX_SavedGames_UpdatedUtc ON SavedGames (UpdatedUtc DESC);
            CREATE INDEX IF NOT EXISTS IX_SavedGames_Outcome    ON SavedGames (Outcome);

            CREATE TABLE IF NOT EXISTS AppSettings (
                Key        TEXT PRIMARY KEY,
                ValueJson  TEXT NOT NULL,
                UpdatedUtc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS ContestantApplicants (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Name        TEXT    NOT NULL,
                Source      TEXT    NOT NULL DEFAULT 'Host',
                IsEligible  INTEGER NOT NULL DEFAULT 1,
                HasWon      INTEGER NOT NULL DEFAULT 0,
                CreatedUtc  TEXT    NOT NULL
            );
        ";
        cmd.ExecuteNonQuery();

        // Seed built-in presets if empty
        using var countCmd = conn.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM PrizeBoardPresets;";
        long existingCount = Convert.ToInt64(countCmd.ExecuteScalar(), CultureInfo.InvariantCulture);

        if (existingCount == 0)
        {
            foreach (var preset in PrizeBoardPreset.CreateBuiltInPresets())
            {
                SavePresetInternal(conn, preset);
            }
        }
        else
        {
            // Keep built-in preset names/descriptions aligned with Case / Cases terminology on existing databases
            using var migCmd = conn.CreateCommand();
            migCmd.CommandText = @"
                UPDATE PrizeBoardPresets
                SET Name = REPLACE(REPLACE(Name, '-Barrel ', '-Case '), ' Barrels ', ' Cases '),
                    Description = REPLACE(Description, '-barrel ', '-case ')
                WHERE IsBuiltIn = 1
                  AND (Name LIKE '%Barrel%' OR Description LIKE '%-barrel %');

                UPDATE PrizeBoardPresets
                SET Name = 'Mulligan''s Game - 26 cases ($1 - $1000)'
                WHERE IsBuiltIn = 1 AND Name = 'Mulligan''s Game';";
            migCmd.ExecuteNonQuery();

            // Non-destructively insert any newly introduced built-in presets on existing databases
            var existingNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var namesCmd = conn.CreateCommand())
            {
                namesCmd.CommandText = "SELECT Name FROM PrizeBoardPresets;";
                using var r = namesCmd.ExecuteReader();
                while (r.Read())
                {
                    existingNames.Add(r.GetString(0));
                }
            }

            foreach (var builtIn in PrizeBoardPreset.CreateBuiltInPresets())
            {
                if (!existingNames.Contains(builtIn.Name))
                {
                    builtIn.IsDefault = false;
                    SavePresetInternal(conn, builtIn);
                }
            }
        }
    }

    public List<PrizeBoardPreset> GetAllPresets()
    {
        var list = new List<PrizeBoardPreset>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, Name, Description, CurrencySymbol, CaseCount, IsDefault, IsBuiltIn,
                   SlotsJson, RoundScheduleJson, CreatedUtc, UpdatedUtc
            FROM PrizeBoardPresets
            ORDER BY IsDefault DESC, IsBuiltIn DESC, Name ASC;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(ReadPreset(reader));
        }

        return list;
    }

    public PrizeBoardPreset? GetPresetById(long id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, Name, Description, CurrencySymbol, CaseCount, IsDefault, IsBuiltIn,
                   SlotsJson, RoundScheduleJson, CreatedUtc, UpdatedUtc
            FROM PrizeBoardPresets
            WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? ReadPreset(reader) : null;
    }

    public PrizeBoardPreset GetActiveDefaultPreset()
    {
        var presets = GetAllPresets();
        var active = presets.FirstOrDefault(p => p.IsDefault) ?? presets.FirstOrDefault();
        if (active != null)
        {
            return active;
        }

        var fallback = PrizeBoardPreset.CreateBuiltInPresets()[0];
        fallback.Id = SavePreset(fallback);
        return fallback;
    }

    public long SavePreset(PrizeBoardPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        using var conn = OpenConnection();
        return SavePresetInternal(conn, preset);
    }

    private static long SavePresetInternal(SqliteConnection conn, PrizeBoardPreset preset)
    {
        // Always sort slots ascending so the prize ladder stays ordered low -> high
        preset.Slots = preset.Slots
            .OrderBy(s => s.Amount)
            .Select((s, i) => new PrizeSlotDefinition
            {
                SortOrder = i,
                Amount = Math.Max(0m, s.Amount),
                CustomLabel = s.CustomLabel?.Trim() ?? string.Empty
            })
            .ToList();

        if (preset.RoundSchedule == null || preset.RoundSchedule.Count == 0)
        {
            preset.RoundSchedule = PrizeBoardPreset.BuildDefaultRoundSchedule(preset.Slots.Count);
        }

        string slotsJson = JsonSerializer.Serialize(preset.Slots, JsonOptions);
        string scheduleJson = JsonSerializer.Serialize(preset.RoundSchedule, JsonOptions);
        DateTime now = DateTime.UtcNow;
        preset.UpdatedUtc = now;

        using var tx = conn.BeginTransaction();

        if (preset.IsDefault)
        {
            using var clearCmd = conn.CreateCommand();
            clearCmd.Transaction = tx;
            clearCmd.CommandText = "UPDATE PrizeBoardPresets SET IsDefault = 0;";
            clearCmd.ExecuteNonQuery();
        }

        if (preset.Id > 0)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"
                UPDATE PrizeBoardPresets
                SET Name = $name,
                    Description = $desc,
                    CurrencySymbol = $cur,
                    CaseCount = $cnt,
                    IsDefault = $def,
                    SlotsJson = $slots,
                    RoundScheduleJson = $sched,
                    UpdatedUtc = $upd
                WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", preset.Id);
            cmd.Parameters.AddWithValue("$name", preset.Name.Trim());
            cmd.Parameters.AddWithValue("$desc", preset.Description?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("$cur", string.IsNullOrWhiteSpace(preset.CurrencySymbol) ? "$" : preset.CurrencySymbol.Trim());
            cmd.Parameters.AddWithValue("$cnt", preset.Slots.Count);
            cmd.Parameters.AddWithValue("$def", preset.IsDefault ? 1 : 0);
            cmd.Parameters.AddWithValue("$slots", slotsJson);
            cmd.Parameters.AddWithValue("$sched", scheduleJson);
            cmd.Parameters.AddWithValue("$upd", now.ToString("O"));
            cmd.ExecuteNonQuery();
            tx.Commit();
            return preset.Id;
        }
        else
        {
            preset.CreatedUtc = now;
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"
                INSERT INTO PrizeBoardPresets
                    (Name, Description, CurrencySymbol, CaseCount, IsDefault, IsBuiltIn, SlotsJson, RoundScheduleJson, CreatedUtc, UpdatedUtc)
                VALUES
                    ($name, $desc, $cur, $cnt, $def, $builtin, $slots, $sched, $cre, $upd);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$name", preset.Name.Trim());
            cmd.Parameters.AddWithValue("$desc", preset.Description?.Trim() ?? string.Empty);
            cmd.Parameters.AddWithValue("$cur", string.IsNullOrWhiteSpace(preset.CurrencySymbol) ? "$" : preset.CurrencySymbol.Trim());
            cmd.Parameters.AddWithValue("$cnt", preset.Slots.Count);
            cmd.Parameters.AddWithValue("$def", preset.IsDefault ? 1 : 0);
            cmd.Parameters.AddWithValue("$builtin", preset.IsBuiltIn ? 1 : 0);
            cmd.Parameters.AddWithValue("$slots", slotsJson);
            cmd.Parameters.AddWithValue("$sched", scheduleJson);
            cmd.Parameters.AddWithValue("$cre", now.ToString("O"));
            cmd.Parameters.AddWithValue("$upd", now.ToString("O"));

            long newId = Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            preset.Id = newId;
            tx.Commit();
            return newId;
        }
    }

    public void SetDefaultPreset(long presetId)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();

        using (var clearCmd = conn.CreateCommand())
        {
            clearCmd.Transaction = tx;
            clearCmd.CommandText = "UPDATE PrizeBoardPresets SET IsDefault = 0;";
            clearCmd.ExecuteNonQuery();
        }

        using (var setCmd = conn.CreateCommand())
        {
            setCmd.Transaction = tx;
            setCmd.CommandText = "UPDATE PrizeBoardPresets SET IsDefault = 1, UpdatedUtc = $upd WHERE Id = $id;";
            setCmd.Parameters.AddWithValue("$id", presetId);
            setCmd.Parameters.AddWithValue("$upd", DateTime.UtcNow.ToString("O"));
            setCmd.ExecuteNonQuery();
        }

        tx.Commit();
    }

    public bool DeletePreset(long presetId)
    {
        using var conn = OpenConnection();
        using var countCmd = conn.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM PrizeBoardPresets;";
        long total = Convert.ToInt64(countCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        if (total <= 1)
        {
            return false; // Always keep at least one preset
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM PrizeBoardPresets WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", presetId);
        int affected = cmd.ExecuteNonQuery();

        if (affected > 0)
        {
            // Ensure a default still exists
            using var checkDef = conn.CreateCommand();
            checkDef.CommandText = "SELECT COUNT(*) FROM PrizeBoardPresets WHERE IsDefault = 1;";
            long defCount = Convert.ToInt64(checkDef.ExecuteScalar(), CultureInfo.InvariantCulture);
            if (defCount == 0)
            {
                using var fixDef = conn.CreateCommand();
                fixDef.CommandText = "UPDATE PrizeBoardPresets SET IsDefault = 1 WHERE Id = (SELECT Id FROM PrizeBoardPresets ORDER BY Id ASC LIMIT 1);";
                fixDef.ExecuteNonQuery();
            }
        }

        return affected > 0;
    }

    public long SaveGame(SavedGameRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        using var conn = OpenConnection();
        DateTime now = DateTime.UtcNow;
        record.UpdatedUtc = now;

        if (record.Id > 0)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                UPDATE SavedGames
                SET SaveTitle = $title,
                    ContestantName = $contestant,
                    HostName = $host,
                    VenueName = $venue,
                    PresetId = $presetId,
                    PresetName = $presetName,
                    CurrencySymbol = $cur,
                    CaseCount = $caseCount,
                    Outcome = $outcome,
                    CurrentPhase = $phase,
                    ContestantCaseNumber = $caseNum,
                    ContestantCaseValue = $caseVal,
                    FinalPayout = $payout,
                    HighestBankerOffer = $highOffer,
                    RoundsPlayed = $rounds,
                    CasesOpenedCount = $opened,
                    Notes = $notes,
                    SnapshotJson = $snap,
                    UpdatedUtc = $upd,
                    CompletedUtc = $comp
                WHERE Id = $id;";
            BindSavedGameParameters(cmd, record);
            cmd.Parameters.AddWithValue("$id", record.Id);
            if (cmd.ExecuteNonQuery() > 0)
            {
                return record.Id;
            }

            // The row was deleted (e.g. removed from History): fall through and store it as a new record
            record.Id = 0;
        }

        {
            if (record.StartedUtc == default) record.StartedUtc = now;
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO SavedGames
                    (SaveTitle, ContestantName, HostName, VenueName, PresetId, PresetName, CurrencySymbol,
                     CaseCount, Outcome, CurrentPhase, ContestantCaseNumber, ContestantCaseValue,
                     FinalPayout, HighestBankerOffer, RoundsPlayed, CasesOpenedCount, Notes,
                     SnapshotJson, StartedUtc, UpdatedUtc, CompletedUtc)
                VALUES
                    ($title, $contestant, $host, $venue, $presetId, $presetName, $cur,
                     $caseCount, $outcome, $phase, $caseNum, $caseVal,
                     $payout, $highOffer, $rounds, $opened, $notes,
                     $snap, $started, $upd, $comp);
                SELECT last_insert_rowid();";
            BindSavedGameParameters(cmd, record);
            cmd.Parameters.AddWithValue("$started", record.StartedUtc.ToString("O"));
            long newId = Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            record.Id = newId;
            return newId;
        }
    }

    private static void BindSavedGameParameters(SqliteCommand cmd, SavedGameRecord record)
    {
        cmd.Parameters.AddWithValue("$title", string.IsNullOrWhiteSpace(record.SaveTitle) ? "Deal or No Deal Game" : record.SaveTitle.Trim());
        cmd.Parameters.AddWithValue("$contestant", record.ContestantName?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("$host", string.IsNullOrWhiteSpace(record.HostName) ? "Guest DJ" : record.HostName.Trim());
        cmd.Parameters.AddWithValue("$venue", record.VenueName?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("$presetId", (object?)record.PresetId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$presetName", record.PresetName?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("$cur", string.IsNullOrWhiteSpace(record.CurrencySymbol) ? "$" : record.CurrencySymbol.Trim());
        cmd.Parameters.AddWithValue("$caseCount", record.CaseCount);
        cmd.Parameters.AddWithValue("$outcome", (int)record.Outcome);
        cmd.Parameters.AddWithValue("$phase", (int)record.CurrentPhase);
        cmd.Parameters.AddWithValue("$caseNum", (object?)record.ContestantCaseNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$caseVal", record.ContestantCaseValue.HasValue ? record.ContestantCaseValue.Value.ToString(CultureInfo.InvariantCulture) : DBNull.Value);
        cmd.Parameters.AddWithValue("$payout", record.FinalPayout.HasValue ? record.FinalPayout.Value.ToString(CultureInfo.InvariantCulture) : DBNull.Value);
        cmd.Parameters.AddWithValue("$highOffer", record.HighestBankerOffer.HasValue ? record.HighestBankerOffer.Value.ToString(CultureInfo.InvariantCulture) : DBNull.Value);
        cmd.Parameters.AddWithValue("$rounds", record.RoundsPlayed);
        cmd.Parameters.AddWithValue("$opened", record.CasesOpenedCount);
        cmd.Parameters.AddWithValue("$notes", record.Notes?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("$snap", record.SnapshotJson ?? "{}");
        cmd.Parameters.AddWithValue("$upd", record.UpdatedUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$comp", record.CompletedUtc.HasValue ? record.CompletedUtc.Value.ToString("O") : DBNull.Value);
    }

    public List<SavedGameRecord> GetSavedGames(string? searchQuery = null, bool? completedOnly = null)
    {
        var list = new List<SavedGameRecord>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();

        var clauses = new List<string>();
        if (completedOnly == true)
        {
            clauses.Add("Outcome IN (1, 2, 3)");
        }
        else if (completedOnly == false)
        {
            clauses.Add("Outcome = 0");
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            clauses.Add("(SaveTitle LIKE $q OR ContestantName LIKE $q OR VenueName LIKE $q OR PresetName LIKE $q OR Notes LIKE $q)");
            cmd.Parameters.AddWithValue("$q", $"%{searchQuery.Trim()}%");
        }

        string where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : string.Empty;
        cmd.CommandText = $@"
            SELECT Id, SaveTitle, ContestantName, HostName, VenueName, PresetId, PresetName,
                   CurrencySymbol, CaseCount, Outcome, CurrentPhase, ContestantCaseNumber,
                   ContestantCaseValue, FinalPayout, HighestBankerOffer, RoundsPlayed,
                   CasesOpenedCount, Notes, '' AS SnapshotJson, StartedUtc, UpdatedUtc, CompletedUtc
            FROM SavedGames
            {where}
            ORDER BY UpdatedUtc DESC;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(ReadSavedGame(reader));
        }

        return list;
    }

    public SavedGameRecord? GetSavedGameById(long id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, SaveTitle, ContestantName, HostName, VenueName, PresetId, PresetName,
                   CurrencySymbol, CaseCount, Outcome, CurrentPhase, ContestantCaseNumber,
                   ContestantCaseValue, FinalPayout, HighestBankerOffer, RoundsPlayed,
                   CasesOpenedCount, Notes, SnapshotJson, StartedUtc, UpdatedUtc, CompletedUtc
            FROM SavedGames
            WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? ReadSavedGame(reader) : null;
    }

    public bool DeleteSavedGame(long id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM SavedGames WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    }

    public GameHistoryStats GetHistoryStats()
    {
        // GetSavedGames omits the (large) snapshot column, so this stays cheap on big histories.
        var all = GetSavedGames();
        var completed = all.Where(g => g.IsCompleted).ToList();
        var inProgress = all.Count(g => g.IsInProgress);

        decimal biggest = 0m;
        decimal total = 0m;
        string topWinner = "—";

        foreach (var g in completed)
        {
            decimal payout = g.FinalPayout ?? 0m;
            total += payout;
            if (payout > biggest)
            {
                biggest = payout;
                topWinner = string.IsNullOrWhiteSpace(g.ContestantName) ? g.SaveTitle : g.ContestantName;
            }
        }

        return new GameHistoryStats
        {
            TotalCompletedGames = completed.Count,
            InProgressSaves = inProgress,
            DealsTaken = completed.Count(g => g.Outcome == GameOutcome.DealAccepted),
            PlayedToEnd = completed.Count(g => g.Outcome is GameOutcome.NoDealKeptCase or GameOutcome.NoDealSwappedCase),
            BiggestPayout = biggest,
            TotalPayouts = total,
            AveragePayout = completed.Count > 0 ? Math.Round(total / completed.Count, 2) : 0m,
            TopWinnerName = topWinner
        };
    }

    public string ExportHistoryToCsv(IEnumerable<SavedGameRecord> records)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id,Date,SaveTitle,Contestant,Host,Venue,Preset,Cases,Outcome,ContestantCase,ContestantCaseValue,FinalPayout,HighestOffer,RoundsPlayed,Notes");

        static string Csv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string escaped = value.Replace("\"", "\"\"");
            return $"\"{escaped}\"";
        }

        foreach (var r in records)
        {
            sb.Append(r.Id).Append(',');
            sb.Append(Csv(r.UpdatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))).Append(',');
            sb.Append(Csv(r.SaveTitle)).Append(',');
            sb.Append(Csv(r.ContestantName)).Append(',');
            sb.Append(Csv(r.HostName)).Append(',');
            sb.Append(Csv(r.VenueName)).Append(',');
            sb.Append(Csv(r.PresetName)).Append(',');
            sb.Append(r.CaseCount).Append(',');
            sb.Append(Csv(r.OutcomeLabel)).Append(',');
            sb.Append(r.ContestantCaseNumber?.ToString(CultureInfo.InvariantCulture) ?? "").Append(',');
            sb.Append(r.ContestantCaseValue?.ToString(CultureInfo.InvariantCulture) ?? "").Append(',');
            sb.Append(r.FinalPayout?.ToString(CultureInfo.InvariantCulture) ?? "").Append(',');
            sb.Append(r.HighestBankerOffer?.ToString(CultureInfo.InvariantCulture) ?? "").Append(',');
            sb.Append(r.RoundsPlayed).Append(',');
            sb.AppendLine(Csv(r.Notes));
        }

        return sb.ToString();
    }

    public DealSettings LoadSettings()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT ValueJson FROM AppSettings WHERE Key = 'DealSettings';";
        var raw = cmd.ExecuteScalar() as string;

        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<DealSettings>(raw, JsonOptions);
                if (loaded != null)
                {
                    if (string.IsNullOrWhiteSpace(loaded.HostName)) loaded.HostName = "Guest DJ";
                    if (loaded.WebCastPort is < 1024 or > 65535) loaded.WebCastPort = 8088;
                    if (loaded.BadgeAutoRemoveSeconds <= 0 || double.IsNaN(loaded.BadgeAutoRemoveSeconds)) loaded.BadgeAutoRemoveSeconds = 2.5;
                    else loaded.BadgeAutoRemoveSeconds = Math.Clamp(loaded.BadgeAutoRemoveSeconds, 0.5, 30.0);
                    if (string.Equals(loaded.WelcomeSubtitle, "Pick Your Bourbon Barrel • Beat The Banker", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(loaded.WelcomeSubtitle, "Pick Your Briefcase • Beat The Banker", StringComparison.OrdinalIgnoreCase))
                    {
                        loaded.WelcomeSubtitle = "Pick Your Case • Beat The Banker";
                    }
                    if (string.Equals(loaded.PreGameEditionBadge, "🥃 BOURBON BARREL EDITION", StringComparison.OrdinalIgnoreCase))
                    {
                        loaded.PreGameEditionBadge = "💼 LIVE GAME SHOW EDITION";
                    }
                    if (string.Equals(loaded.PreGamePromoMessage, "Sign up with your host for a chance to crack open a Bourbon Barrel!", StringComparison.OrdinalIgnoreCase))
                    {
                        loaded.PreGamePromoMessage = "Sign up with your host for a chance to open a Case & Beat The Banker!";
                    }
                    loaded.SelectedMonitorDeviceNames ??= [];
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "DealDatabaseService.LoadSettings", ex);
            }
        }

        var defaults = new DealSettings
        {
            ActivePresetId = GetActiveDefaultPreset().Id
        };
        SaveSettings(defaults);
        return defaults;
    }

    public void SaveSettings(DealSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO AppSettings (Key, ValueJson, UpdatedUtc)
            VALUES ('DealSettings', $val, $upd)
            ON CONFLICT(Key) DO UPDATE SET ValueJson = excluded.ValueJson, UpdatedUtc = excluded.UpdatedUtc;";
        cmd.Parameters.AddWithValue("$val", JsonSerializer.Serialize(settings, JsonOptions));
        cmd.Parameters.AddWithValue("$upd", DateTime.UtcNow.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    public List<ContestantApplicant> GetApplicants()
    {
        var list = new List<ContestantApplicant>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, Name, Source, IsEligible, HasWon, CreatedUtc
            FROM ContestantApplicants
            ORDER BY Id ASC;";

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ContestantApplicant
            {
                Id = r.GetInt64(0),
                Name = r.GetString(1),
                Source = r.GetString(2),
                IsEligible = r.GetInt32(3) != 0,
                HasWon = r.GetInt32(4) != 0,
                CreatedUtc = DateTime.TryParse(r.GetString(5), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt)
                    ? dt
                    : DateTime.UtcNow
            });
        }

        return list;
    }

    public ContestantApplicant? AddApplicant(string rawName, string source, out bool alreadyExists)
    {
        alreadyExists = false;
        string cleaned = NameFormatting.ProperCase(rawName?.Trim() ?? string.Empty);
        if (string.IsNullOrWhiteSpace(cleaned)) return null;
        if (cleaned.Length > 60) cleaned = cleaned[..60].Trim();

        using var conn = OpenConnection();

        // Case-insensitive deduplication so a patron tapping Submit twice on their phone only gets 1 ticket in the barrel
        using (var checkCmd = conn.CreateCommand())
        {
            checkCmd.CommandText = @"
                SELECT Id, Name, Source, IsEligible, HasWon, CreatedUtc
                FROM ContestantApplicants
                WHERE LOWER(Name) = LOWER($name)
                LIMIT 1;";
            checkCmd.Parameters.AddWithValue("$name", cleaned);
            using var r = checkCmd.ExecuteReader();
            if (r.Read())
            {
                alreadyExists = true;
                return new ContestantApplicant
                {
                    Id = r.GetInt64(0),
                    Name = r.GetString(1),
                    Source = r.GetString(2),
                    IsEligible = r.GetInt32(3) != 0,
                    HasWon = r.GetInt32(4) != 0,
                    CreatedUtc = DateTime.TryParse(r.GetString(5), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt)
                        ? dt
                        : DateTime.UtcNow
                };
            }
        }

        var now = DateTime.UtcNow;
        string safeSource = string.IsNullOrWhiteSpace(source) ? "Host" : source.Trim();

        using var insCmd = conn.CreateCommand();
        insCmd.CommandText = @"
            INSERT INTO ContestantApplicants (Name, Source, IsEligible, HasWon, CreatedUtc)
            VALUES ($name, $src, 1, 0, $created);
            SELECT last_insert_rowid();";
        insCmd.Parameters.AddWithValue("$name", cleaned);
        insCmd.Parameters.AddWithValue("$src", safeSource);
        insCmd.Parameters.AddWithValue("$created", now.ToString("O"));

        long newId = Convert.ToInt64(insCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        return new ContestantApplicant
        {
            Id = newId,
            Name = cleaned,
            Source = safeSource,
            IsEligible = true,
            HasWon = false,
            CreatedUtc = now
        };
    }

    public void UpdateApplicant(ContestantApplicant applicant)
    {
        ArgumentNullException.ThrowIfNull(applicant);
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            UPDATE ContestantApplicants
            SET Name = $name,
                Source = $src,
                IsEligible = $elig,
                HasWon = $won
            WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$name", NameFormatting.ProperCase(applicant.Name?.Trim() ?? string.Empty));
        cmd.Parameters.AddWithValue("$src", applicant.Source ?? "Host");
        cmd.Parameters.AddWithValue("$elig", applicant.IsEligible ? 1 : 0);
        cmd.Parameters.AddWithValue("$won", applicant.HasWon ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", applicant.Id);
        cmd.ExecuteNonQuery();
    }

    public bool DeleteApplicant(long id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM ContestantApplicants WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        return cmd.ExecuteNonQuery() > 0;
    }

    public void ClearApplicants(bool drawnWinnersOnly = false)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = drawnWinnersOnly
            ? "DELETE FROM ContestantApplicants WHERE HasWon = 1;"
            : "DELETE FROM ContestantApplicants;";
        cmd.ExecuteNonQuery();
    }

    private static PrizeBoardPreset ReadPreset(SqliteDataReader r)
    {
        string slotsJson = r.GetString(7);
        string schedJson = r.GetString(8);

        var slots = JsonSerializer.Deserialize<List<PrizeSlotDefinition>>(slotsJson, JsonOptions) ?? [];
        var sched = JsonSerializer.Deserialize<List<int>>(schedJson, JsonOptions) ?? [];

        return new PrizeBoardPreset
        {
            Id = r.GetInt64(0),
            Name = r.GetString(1),
            Description = r.GetString(2),
            CurrencySymbol = r.GetString(3),
            IsDefault = r.GetInt32(5) != 0,
            IsBuiltIn = r.GetInt32(6) != 0,
            Slots = slots,
            RoundSchedule = sched.Count > 0 ? sched : PrizeBoardPreset.BuildDefaultRoundSchedule(slots.Count),
            CreatedUtc = DateTime.TryParse(r.GetString(9), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var c) ? c : DateTime.UtcNow,
            UpdatedUtc = DateTime.TryParse(r.GetString(10), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var u) ? u : DateTime.UtcNow
        };
    }

    private static SavedGameRecord ReadSavedGame(SqliteDataReader r)
    {
        static decimal? ParseDecimal(SqliteDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal)) return null;
            string s = reader.GetString(ordinal);
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : null;
        }

        static DateTime ParseDate(string text) =>
            DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt) ? dt : DateTime.UtcNow;

        return new SavedGameRecord
        {
            Id = r.GetInt64(0),
            SaveTitle = r.GetString(1),
            ContestantName = r.GetString(2),
            HostName = r.GetString(3),
            VenueName = r.GetString(4),
            PresetId = r.IsDBNull(5) ? null : r.GetInt64(5),
            PresetName = r.GetString(6),
            CurrencySymbol = r.GetString(7),
            CaseCount = r.GetInt32(8),
            Outcome = (GameOutcome)r.GetInt32(9),
            CurrentPhase = (GamePhase)r.GetInt32(10),
            ContestantCaseNumber = r.IsDBNull(11) ? null : r.GetInt32(11),
            ContestantCaseValue = ParseDecimal(r, 12),
            FinalPayout = ParseDecimal(r, 13),
            HighestBankerOffer = ParseDecimal(r, 14),
            RoundsPlayed = r.GetInt32(15),
            CasesOpenedCount = r.GetInt32(16),
            Notes = r.GetString(17),
            SnapshotJson = r.GetString(18),
            StartedUtc = ParseDate(r.GetString(19)),
            UpdatedUtc = ParseDate(r.GetString(20)),
            CompletedUtc = r.IsDBNull(21) ? null : ParseDate(r.GetString(21))
        };
    }
}
