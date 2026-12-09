// Created on Dec 9, 2026 @ 12:17:00 -> SQLite persistence for Pub Bingo settings, custom patterns, and completed game history
using System.IO;
using System.Text.Json;
using Lyracist.Shared;
using Microsoft.Data.Sqlite;
using PubBingo.Models;

namespace PubBingo.Services;

public interface IPubBingoDatabaseService
{
    string DatabasePath { get; }
    void Initialize();
    List<BingoPatternDefinition> GetAllPatterns();
    long SaveCustomPattern(BingoPatternDefinition pattern);
    void DeleteCustomPattern(string key);
    BingoSettings LoadSettings();
    void SaveSettings(BingoSettings settings);
    long SaveGameRecord(BingoGameRecord record);
    List<BingoGameRecord> GetGameHistory(int limit = 200);
    void DeleteGameRecord(long id);
}

public sealed class PubBingoDatabaseService : IPubBingoDatabaseService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    private readonly string _connectionString;

    public string DatabasePath { get; }

    public PubBingoDatabaseService(string? customDbPath = null)
    {
        DatabasePath = string.IsNullOrWhiteSpace(customDbPath)
            ? Path.Combine(Globals.DataDir, "pubbingo.db")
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
            wal.CommandText = "PRAGMA journal_mode = WAL;";
            wal.ExecuteScalar();
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS CustomPatterns (
                Id                INTEGER PRIMARY KEY AUTOINCREMENT,
                PatternKey        TEXT NOT NULL UNIQUE,
                Name              TEXT NOT NULL,
                Category          TEXT NOT NULL,
                ShortRule         TEXT NOT NULL,
                Description       TEXT NOT NULL,
                CellsMask         TEXT NOT NULL,
                FreeSpaceIncluded INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS GameHistory (
                Id               INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayedUtc        TEXT NOT NULL,
                GameNumber       INTEGER NOT NULL,
                PatternName      TEXT NOT NULL,
                WinnerName       TEXT NOT NULL,
                PrizeText        TEXT NOT NULL,
                BallsCalledCount INTEGER NOT NULL,
                WinningBallCall  TEXT NOT NULL,
                CalledNumbersCsv TEXT NOT NULL,
                VenueName        TEXT NOT NULL DEFAULT '',
                Notes            TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS AppSettings (
                Id   INTEGER PRIMARY KEY CHECK (Id = 1),
                Json TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public List<BingoPatternDefinition> GetAllPatterns()
    {
        var list = BingoPatternCatalog.GetBuiltInPatterns()
            .Select(BingoPatternCatalog.Clone)
            .ToList();

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, PatternKey, Name, Category, ShortRule, Description, CellsMask, FreeSpaceIncluded
            FROM CustomPatterns
            ORDER BY Name COLLATE NOCASE;
            """;

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            string mask = r.GetString(6);
            var cells = new bool[25];
            for (int i = 0; i < Math.Min(25, mask.Length); i++)
            {
                cells[i] = mask[i] == '1';
            }

            list.Add(new BingoPatternDefinition
            {
                Id = r.GetInt64(0),
                Key = r.GetString(1),
                Name = r.GetString(2),
                Category = r.GetString(3),
                ShortRule = r.GetString(4),
                Description = r.GetString(5),
                Cells = cells,
                FreeSpaceIncluded = r.GetInt32(7) != 0,
                IsBuiltIn = false
            });
        }

        return list;
    }

    public long SaveCustomPattern(BingoPatternDefinition pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        string key = string.IsNullOrWhiteSpace(pattern.Key)
            ? $"custom_{Guid.NewGuid():N}"
            : pattern.Key.Trim();

        char[] chars = new char[25];
        for (int i = 0; i < 25; i++)
        {
            chars[i] = i < pattern.Cells.Length && pattern.Cells[i] ? '1' : '0';
        }
        string mask = new(chars);

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO CustomPatterns (PatternKey, Name, Category, ShortRule, Description, CellsMask, FreeSpaceIncluded)
            VALUES ($key, $name, $cat, $rule, $desc, $mask, $free)
            ON CONFLICT(PatternKey) DO UPDATE SET
                Name = excluded.Name,
                Category = excluded.Category,
                ShortRule = excluded.ShortRule,
                Description = excluded.Description,
                CellsMask = excluded.CellsMask,
                FreeSpaceIncluded = excluded.FreeSpaceIncluded;
            SELECT Id FROM CustomPatterns WHERE PatternKey = $key;
            """;
        cmd.Parameters.AddWithValue("$key", key);
        cmd.Parameters.AddWithValue("$name", string.IsNullOrWhiteSpace(pattern.Name) ? "Custom Pattern" : pattern.Name.Trim());
        cmd.Parameters.AddWithValue("$cat", string.IsNullOrWhiteSpace(pattern.Category) ? "Custom" : pattern.Category.Trim());
        cmd.Parameters.AddWithValue("$rule", pattern.ShortRule?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("$desc", pattern.Description?.Trim() ?? string.Empty);
        cmd.Parameters.AddWithValue("$mask", mask);
        cmd.Parameters.AddWithValue("$free", pattern.FreeSpaceIncluded ? 1 : 0);

        long id = Convert.ToInt64(cmd.ExecuteScalar());
        pattern.Id = id;
        pattern.Key = key;
        pattern.IsBuiltIn = false;
        return id;
    }

    public void DeleteCustomPattern(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM CustomPatterns WHERE PatternKey = $key;";
        cmd.Parameters.AddWithValue("$key", key);
        cmd.ExecuteNonQuery();
    }

    public BingoSettings LoadSettings()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Json FROM AppSettings WHERE Id = 1;";
        if (cmd.ExecuteScalar() is string json && !string.IsNullOrWhiteSpace(json))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<BingoSettings>(json);
                if (loaded != null) return loaded;
            }
            catch { }
        }
        return new BingoSettings();
    }

    public void SaveSettings(BingoSettings settings)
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

    public long SaveGameRecord(BingoGameRecord record)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO GameHistory
                (PlayedUtc, GameNumber, PatternName, WinnerName, PrizeText, BallsCalledCount, WinningBallCall, CalledNumbersCsv, VenueName, Notes)
            VALUES
                ($utc, $gnum, $pat, $win, $prize, $cnt, $last, $csv, $venue, $notes);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$utc", record.PlayedUtc.ToString("O"));
        cmd.Parameters.AddWithValue("$gnum", record.GameNumber);
        cmd.Parameters.AddWithValue("$pat", record.PatternName);
        cmd.Parameters.AddWithValue("$win", record.WinnerName);
        cmd.Parameters.AddWithValue("$prize", record.PrizeText);
        cmd.Parameters.AddWithValue("$cnt", record.BallsCalledCount);
        cmd.Parameters.AddWithValue("$last", record.WinningBallCall);
        cmd.Parameters.AddWithValue("$csv", record.CalledNumbersCsv);
        cmd.Parameters.AddWithValue("$venue", record.VenueName);
        cmd.Parameters.AddWithValue("$notes", record.Notes);
        long id = Convert.ToInt64(cmd.ExecuteScalar());
        record.Id = id;
        return id;
    }

    public List<BingoGameRecord> GetGameHistory(int limit = 200)
    {
        var list = new List<BingoGameRecord>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, PlayedUtc, GameNumber, PatternName, WinnerName, PrizeText, BallsCalledCount, WinningBallCall, CalledNumbersCsv, VenueName, Notes
            FROM GameHistory
            ORDER BY Id DESC
            LIMIT $limit;
            """;
        cmd.Parameters.AddWithValue("$limit", limit);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            _ = DateTime.TryParse(r.GetString(1), null, System.Globalization.DateTimeStyles.RoundtripKind, out var played);
            list.Add(new BingoGameRecord
            {
                Id = r.GetInt64(0),
                PlayedUtc = played == default ? DateTime.UtcNow : played,
                GameNumber = r.GetInt32(2),
                PatternName = r.GetString(3),
                WinnerName = r.GetString(4),
                PrizeText = r.GetString(5),
                BallsCalledCount = r.GetInt32(6),
                WinningBallCall = r.GetString(7),
                CalledNumbersCsv = r.GetString(8),
                VenueName = r.GetString(9),
                Notes = r.GetString(10)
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
