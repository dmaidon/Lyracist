// Edited on Dec 8, 2026 @ 17:40:00 -> Incrementally seed newly added built-in surveys into existing familyfeud.db databases
using System.IO;
using System.Text.Json;
using FamilyFeud.Models;
using Lyracist.Shared;
using Microsoft.Data.Sqlite;

namespace FamilyFeud.Services;

public interface IFamilyFeudDatabaseService
{
    string DatabasePath { get; }
    void Initialize();
    List<string> GetCategories(bool includeAdultOnly, bool includeSuddenDeath = false);
    List<FeudSurvey> GetSurveys(string? categoryFilter = null, bool includeAdultOnly = true, string? search = null, bool includeSuddenDeath = false);
    FeudSurvey? GetRandomSurvey(string? categoryFilter, bool includeAdultOnly, IReadOnlyCollection<long>? excludeIds = null);
    FeudSurvey? GetRandomSuddenDeathSurvey(bool includeAdultOnly, IReadOnlyCollection<long>? excludeIds = null);
    int CountSurveys(bool includeAdultOnly = true, bool includeSuddenDeath = true);
    long SaveSurvey(FeudSurvey survey);
    void DeleteSurvey(long surveyId);
    void IncrementSurveyPlayed(long surveyId);
    void DecrementSurveyPlayed(long surveyId);
    FeudSettings LoadSettings();
    void SaveSettings(FeudSettings settings);
    long SaveGameRecord(FeudGameRecord record);
    List<FeudGameRecord> GetGameHistory(int limit = 200);
    void DeleteGameRecord(long id);
}

public sealed class FamilyFeudDatabaseService : IFamilyFeudDatabaseService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private readonly string _connectionString;

    public string DatabasePath { get; }

    public FamilyFeudDatabaseService(string? customDbPath = null)
    {
        DatabasePath = string.IsNullOrWhiteSpace(customDbPath)
            ? Path.Combine(Globals.DataDir, "familyfeud.db")
            : customDbPath;

        string? dir = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();
    }

    private SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA synchronous = NORMAL;";
        pragma.ExecuteNonQuery();
        return conn;
    }

    public void Initialize()
    {
        using var conn = OpenConnection();
        using (var wal = conn.CreateCommand())
        {
            wal.CommandText = "PRAGMA journal_mode = WAL;"; // persistent; set once
            wal.ExecuteScalar();
        }
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Surveys (
                Id            INTEGER PRIMARY KEY AUTOINCREMENT,
                Category      TEXT NOT NULL,
                Question      TEXT NOT NULL,
                IsAdultOnly   INTEGER NOT NULL DEFAULT 0,
                IsSuddenDeath INTEGER NOT NULL DEFAULT 0,
                IsBuiltIn     INTEGER NOT NULL DEFAULT 1,
                TimesPlayed   INTEGER NOT NULL DEFAULT 0,
                CreatedUtc    TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS SurveyAnswers (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                SurveyId    INTEGER NOT NULL REFERENCES Surveys(Id) ON DELETE CASCADE,
                Rank        INTEGER NOT NULL,
                AnswerText  TEXT NOT NULL,
                Points      INTEGER NOT NULL,
                Synonyms    TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS GameHistory (
                Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayedUtc      TEXT NOT NULL,
                Team1Name      TEXT NOT NULL,
                Team2Name      TEXT NOT NULL,
                Team1Score     INTEGER NOT NULL,
                Team2Score     INTEGER NOT NULL,
                WinnerName     TEXT NOT NULL,
                CategoryFilter TEXT NOT NULL,
                RoundsPlayed   INTEGER NOT NULL,
                Notes          TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS AppSettings (
                Id          INTEGER PRIMARY KEY CHECK (Id = 1),
                Json        TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();

        EnsureSuddenDeathColumn(conn);
        SeedMissingBuiltInSurveys(conn);
    }

    private static void EnsureSuddenDeathColumn(SqliteConnection conn)
    {
        bool hasColumn = false;
        using (var info = conn.CreateCommand())
        {
            info.CommandText = "PRAGMA table_info(Surveys);";
            using var r = info.ExecuteReader();
            while (r.Read())
            {
                if (string.Equals(r.GetString(1), "IsSuddenDeath", StringComparison.OrdinalIgnoreCase))
                {
                    hasColumn = true;
                    break;
                }
            }
        }

        if (!hasColumn)
        {
            using var alter = conn.CreateCommand();
            alter.CommandText = "ALTER TABLE Surveys ADD COLUMN IsSuddenDeath INTEGER NOT NULL DEFAULT 0;";
            alter.ExecuteNonQuery();
        }
    }

    private static void SeedMissingBuiltInSurveys(SqliteConnection conn)
    {
        var existingQuestions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var qCmd = conn.CreateCommand())
        {
            qCmd.CommandText = "SELECT Question FROM Surveys;";
            using var r = qCmd.ExecuteReader();
            while (r.Read())
            {
                existingQuestions.Add(r.GetString(0).Trim());
            }
        }

        var builtIns = SurveySeedData.BuildAllSurveys()
            .Concat(SurveySeedData.BuildSuddenDeathSurveys())
            .Where(s => !existingQuestions.Contains(s.Question.Trim()))
            .ToList();

        if (builtIns.Count == 0) return;

        using var tx = conn.BeginTransaction();
        foreach (var s in builtIns)
        {
            if (existingQuestions.Add(s.Question.Trim()))
            {
                InsertSurveyInternal(conn, tx, s);
            }
        }
        tx.Commit();
    }

    private static long InsertSurveyInternal(SqliteConnection conn, SqliteTransaction? tx, FeudSurvey survey)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO Surveys (Category, Question, IsAdultOnly, IsSuddenDeath, IsBuiltIn, TimesPlayed, CreatedUtc)
            VALUES ($cat, $q, $adult, $sd, $builtin, $played, $created);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$cat", survey.Category.Trim());
        cmd.Parameters.AddWithValue("$q", survey.Question.Trim());
        cmd.Parameters.AddWithValue("$adult", survey.IsAdultOnly ? 1 : 0);
        cmd.Parameters.AddWithValue("$sd", survey.IsSuddenDeath ? 1 : 0);
        cmd.Parameters.AddWithValue("$builtin", survey.IsBuiltIn ? 1 : 0);
        cmd.Parameters.AddWithValue("$played", survey.TimesPlayed);
        cmd.Parameters.AddWithValue("$created", survey.CreatedUtc.ToString("O"));
        long id = Convert.ToInt64(cmd.ExecuteScalar());

        for (int i = 0; i < survey.Answers.Count; i++)
        {
            var a = survey.Answers[i];
            using var acmd = conn.CreateCommand();
            acmd.Transaction = tx;
            acmd.CommandText = """
                INSERT INTO SurveyAnswers (SurveyId, Rank, AnswerText, Points, Synonyms)
                VALUES ($sid, $rank, $text, $pts, $syn);
                """;
            acmd.Parameters.AddWithValue("$sid", id);
            acmd.Parameters.AddWithValue("$rank", a.Rank > 0 ? a.Rank : i + 1);
            acmd.Parameters.AddWithValue("$text", a.AnswerText.Trim());
            acmd.Parameters.AddWithValue("$pts", a.Points);
            acmd.Parameters.AddWithValue("$syn", a.Synonyms ?? string.Empty);
            acmd.ExecuteNonQuery();
        }
        return id;
    }

    public List<string> GetCategories(bool includeAdultOnly, bool includeSuddenDeath = false)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        var clauses = new List<string>();
        if (!includeAdultOnly) clauses.Add("IsAdultOnly = 0");
        if (!includeSuddenDeath) clauses.Add("IsSuddenDeath = 0");
        string where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : string.Empty;
        cmd.CommandText = $"SELECT DISTINCT Category FROM Surveys {where} ORDER BY IsSuddenDeath ASC, IsAdultOnly ASC, Category ASC;";
        var list = new List<string>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    public List<FeudSurvey> GetSurveys(string? categoryFilter = null, bool includeAdultOnly = true, string? search = null, bool includeSuddenDeath = false)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();

        var clauses = new List<string>();
        if (!includeAdultOnly) clauses.Add("IsAdultOnly = 0");
        bool explicitlySuddenDeath = string.Equals(categoryFilter?.Trim(), SurveySeedData.CategorySuddenDeath, StringComparison.OrdinalIgnoreCase);
        if (!includeSuddenDeath && !explicitlySuddenDeath)
        {
            clauses.Add("IsSuddenDeath = 0");
        }
        if (!string.IsNullOrWhiteSpace(categoryFilter) && !string.Equals(categoryFilter, "All Categories", StringComparison.OrdinalIgnoreCase))
        {
            clauses.Add("Category = $cat");
            cmd.Parameters.AddWithValue("$cat", categoryFilter.Trim());
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            clauses.Add("Question LIKE $q");
            cmd.Parameters.AddWithValue("$q", $"%{search.Trim()}%");
        }

        string where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : string.Empty;
        cmd.CommandText = $"SELECT Id, Category, Question, IsAdultOnly, IsSuddenDeath, IsBuiltIn, TimesPlayed, CreatedUtc FROM Surveys {where} ORDER BY Id ASC;";

        var surveys = new List<FeudSurvey>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                surveys.Add(new FeudSurvey
                {
                    Id = r.GetInt64(0),
                    Category = r.GetString(1),
                    Question = r.GetString(2),
                    IsAdultOnly = r.GetInt32(3) == 1,
                    IsSuddenDeath = r.GetInt32(4) == 1,
                    IsBuiltIn = r.GetInt32(5) == 1,
                    TimesPlayed = r.GetInt32(6),
                    CreatedUtc = DateTime.TryParse(r.GetString(7), out var dt) ? dt : DateTime.UtcNow
                });
            }
        }

        if (surveys.Count == 0) return surveys;

        var lookup = surveys.ToDictionary(s => s.Id);
        using var acmd = conn.CreateCommand();
        // Only read answers for the surveys that matched the filter (same parameters as the survey query).
        foreach (SqliteParameter p in cmd.Parameters) acmd.Parameters.AddWithValue(p.ParameterName, p.Value);
        acmd.CommandText = $"SELECT Id, SurveyId, Rank, AnswerText, Points, Synonyms FROM SurveyAnswers WHERE SurveyId IN (SELECT Id FROM Surveys {where}) ORDER BY SurveyId ASC, Rank ASC;";
        using var ar = acmd.ExecuteReader();
        while (ar.Read())
        {
            long sid = ar.GetInt64(1);
            if (lookup.TryGetValue(sid, out var parent))
            {
                parent.Answers.Add(new SurveyAnswer
                {
                    Id = ar.GetInt64(0),
                    SurveyId = sid,
                    Rank = ar.GetInt32(2),
                    AnswerText = ar.GetString(3),
                    Points = ar.GetInt32(4),
                    Synonyms = ar.GetString(5)
                });
            }
        }

        return surveys;
    }

    public FeudSurvey? GetRandomSurvey(string? categoryFilter, bool includeAdultOnly, IReadOnlyCollection<long>? excludeIds = null)
    {
        var pool = GetSurveys(categoryFilter, includeAdultOnly, search: null, includeSuddenDeath: false)
            .Where(s => !s.IsSuddenDeath)
            .ToList();
        if (pool.Count == 0) return null;

        return PickLeastPlayed(pool, excludeIds);
    }

    /// <summary>Skips surveys already used this game, then prefers the least-played so a venue cycles the whole bank before repeating.</summary>
    private static FeudSurvey PickLeastPlayed(List<FeudSurvey> pool, IReadOnlyCollection<long>? excludeIds)
    {
        if (excludeIds is { Count: > 0 })
        {
            var fresh = pool.Where(s => !excludeIds.Contains(s.Id)).ToList();
            if (fresh.Count > 0) pool = fresh;
        }

        int min = pool.Min(s => s.TimesPlayed);
        var least = pool.Where(s => s.TimesPlayed == min).ToList();
        return least[Random.Shared.Next(least.Count)];
    }

    public FeudSurvey? GetRandomSuddenDeathSurvey(bool includeAdultOnly, IReadOnlyCollection<long>? excludeIds = null)
    {
        var pool = GetSurveys(SurveySeedData.CategorySuddenDeath, includeAdultOnly, search: null, includeSuddenDeath: true)
            .Where(s => s.IsSuddenDeath)
            .ToList();
        if (pool.Count == 0) return null;

        return PickLeastPlayed(pool, excludeIds);
    }

    public int CountSurveys(bool includeAdultOnly = true, bool includeSuddenDeath = true)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        var clauses = new List<string>();
        if (!includeAdultOnly) clauses.Add("IsAdultOnly = 0");
        if (!includeSuddenDeath) clauses.Add("IsSuddenDeath = 0");
        string where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : string.Empty;
        cmd.CommandText = $"SELECT COUNT(*) FROM Surveys {where};";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public long SaveSurvey(FeudSurvey survey)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        if (survey.Id > 0)
        {
            using var del = conn.CreateCommand();
            del.Transaction = tx;
            del.CommandText = "DELETE FROM Surveys WHERE Id = $id;";
            del.Parameters.AddWithValue("$id", survey.Id);
            del.ExecuteNonQuery();
        }
        long id = InsertSurveyInternal(conn, tx, survey);
        survey.Id = id;
        tx.Commit();
        return id;
    }

    public void DeleteSurvey(long surveyId)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Surveys WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", surveyId);
        cmd.ExecuteNonQuery();
    }

    public void IncrementSurveyPlayed(long surveyId)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Surveys SET TimesPlayed = TimesPlayed + 1 WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", surveyId);
        cmd.ExecuteNonQuery();
    }

    public void DecrementSurveyPlayed(long surveyId)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Surveys SET TimesPlayed = MAX(TimesPlayed - 1, 0) WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", surveyId);
        cmd.ExecuteNonQuery();
    }

    public FeudSettings LoadSettings()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Json FROM AppSettings WHERE Id = 1;";
        var raw = cmd.ExecuteScalar() as string;
        if (string.IsNullOrWhiteSpace(raw)) return new FeudSettings();
        try
        {
            return JsonSerializer.Deserialize<FeudSettings>(raw, JsonOpts) ?? new FeudSettings();
        }
        catch
        {
            return new FeudSettings();
        }
    }

    public void SaveSettings(FeudSettings settings)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO AppSettings (Id, Json) VALUES (1, $json)
            ON CONFLICT(Id) DO UPDATE SET Json = excluded.Json;
            """;
        cmd.Parameters.AddWithValue("$json", JsonSerializer.Serialize(settings, JsonOpts));
        cmd.ExecuteNonQuery();
    }

    public long SaveGameRecord(FeudGameRecord record)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO GameHistory (PlayedUtc, Team1Name, Team2Name, Team1Score, Team2Score, WinnerName, CategoryFilter, RoundsPlayed, Notes)
            VALUES ($utc, $t1, $t2, $s1, $s2, $win, $cat, $rounds, $notes);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$utc", record.PlayedUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$t1", record.Team1Name);
        cmd.Parameters.AddWithValue("$t2", record.Team2Name);
        cmd.Parameters.AddWithValue("$s1", record.Team1Score);
        cmd.Parameters.AddWithValue("$s2", record.Team2Score);
        cmd.Parameters.AddWithValue("$win", record.WinnerName);
        cmd.Parameters.AddWithValue("$cat", record.CategoryFilter);
        cmd.Parameters.AddWithValue("$rounds", record.RoundsPlayed);
        cmd.Parameters.AddWithValue("$notes", record.Notes ?? string.Empty);
        long id = Convert.ToInt64(cmd.ExecuteScalar());
        record.Id = id;
        return id;
    }

    public List<FeudGameRecord> GetGameHistory(int limit = 200)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, PlayedUtc, Team1Name, Team2Name, Team1Score, Team2Score, WinnerName, CategoryFilter, RoundsPlayed, Notes FROM GameHistory ORDER BY Id DESC LIMIT $lim;";
        cmd.Parameters.AddWithValue("$lim", limit);
        var list = new List<FeudGameRecord>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new FeudGameRecord
            {
                Id = r.GetInt64(0),
                PlayedUtc = DateTime.TryParse(r.GetString(1), out var dt) ? dt : DateTime.UtcNow,
                Team1Name = r.GetString(2),
                Team2Name = r.GetString(3),
                Team1Score = r.GetInt32(4),
                Team2Score = r.GetInt32(5),
                WinnerName = r.GetString(6),
                CategoryFilter = r.GetString(7),
                RoundsPlayed = r.GetInt32(8),
                Notes = r.GetString(9)
            });
        }
        return list;
    }

    public void DeleteGameRecord(long id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM GameHistory WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}
