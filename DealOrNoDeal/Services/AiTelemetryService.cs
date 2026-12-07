// Edited on Dec 7, 2026 @ 14:00:00 -> Name AI data files <Venue>_MMMdyyyy.json, with -i while unfinished
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using DealOrNoDeal.Models;
using Lyracist.Shared;

namespace DealOrNoDeal.Services;

public sealed class AiOfferRoundTelemetry
{
    public int RoundNumber { get; set; }
    public int CasesRemaining { get; set; }
    public decimal ExpectedValue { get; set; }
    public decimal SuggestedAmount { get; set; }
    public decimal ActualAmount { get; set; }
    public decimal HostOverrideDelta { get; set; }
    public decimal SuggestedPctOfEv { get; set; }
    public decimal ActualPctOfEv { get; set; }
    public bool IsProveoutWhatIf { get; set; }
    public string Decision { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
}

public sealed class AiGameTelemetryDocument
{
    public int SchemaVersion { get; set; } = 1;
    public string SessionId { get; set; } = string.Empty;
    public long? SavedGameId { get; set; }
    public DateTime StartedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public bool IsCompleted { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string HostName { get; set; } = string.Empty;
    public string PresetName { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = "$";
    public int CaseCount { get; set; }
    public decimal BoardTopPrize { get; set; }
    public string EffectiveBankerPersonality { get; set; } = string.Empty;
    public bool IsMulliganLocked { get; set; }
    public bool IsProveoutBoostEnabled { get; set; }
    public List<int> RoundSchedule { get; set; } = [];
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public GamePhase CurrentPhase { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public GameOutcome Outcome { get; set; }
    public int CurrentRound { get; set; }
    public int CasesOpenedCount { get; set; }
    public int UnopenedCasesCount { get; set; }
    public int? ContestantCaseNumber { get; set; }
    public decimal? ContestantCaseValue { get; set; }
    public decimal? AcceptedDealAmount { get; set; }
    public bool SwappedFinalCase { get; set; }
    public decimal? FinalPayout { get; set; }
    public decimal? HighestBankerOffer { get; set; }
    public decimal? BeatTheBankerDelta { get; set; }
    public List<AiOfferRoundTelemetry> OfferRounds { get; set; } = [];
    public List<CaseSnapshot> Cases { get; set; } = [];
    public List<GameEventEntry> Events { get; set; } = [];
}

public interface IAiTelemetryService
{
    string AiDataDirectory { get; }
    void WriteProgress(DealGameEngine engine, bool isFinal = false);
    int PurgeExpiredFiles(int retentionDays = 30, DateTime? referenceUtc = null);
    List<AiGameTelemetryDocument> ReadAndConsumeForAi(bool includeInProgress = false);
    void WaitForPendingWrites(int timeoutMs = 3000);
}

public sealed class AiTelemetryService : IAiTelemetryService
{
    public const int DefaultRetentionDays = 30;

    private static readonly JsonSerializerOptions WriteJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _fileLock = new();
    private readonly object _queueLock = new();
    private readonly Dictionary<string, AiGameTelemetryDocument> _pendingBySession = new(StringComparer.OrdinalIgnoreCase);
    private bool _writerRunning;
    private int _activeWriters;

    public string AiDataDirectory { get; }

    public AiTelemetryService(string? customAiDataDirectory = null)
    {
        AiDataDirectory = !string.IsNullOrWhiteSpace(customAiDataDirectory)
            ? customAiDataDirectory
            : Globals.AiDataDir;

        Directory.CreateDirectory(AiDataDirectory);
    }

    public void WriteProgress(DealGameEngine engine, bool isFinal = false)
    {
        ArgumentNullException.ThrowIfNull(engine);

        if (engine.Cases.Count == 0 || engine.Phase == GamePhase.Ready)
        {
            return;
        }

        var snap = engine.CreateSnapshot();
        var doc = BuildDocument(snap, isFinal);
        if (string.IsNullOrWhiteSpace(doc.SessionId))
        {
            return;
        }

        bool startWriter;
        lock (_queueLock)
        {
            _pendingBySession[doc.SessionId] = doc;
            startWriter = !_writerRunning;
            if (startWriter)
            {
                _writerRunning = true;
                Interlocked.Increment(ref _activeWriters);
            }
        }

        if (startWriter)
        {
            _ = Task.Run(WriterLoop);
        }
    }

    public int PurgeExpiredFiles(int retentionDays = DefaultRetentionDays, DateTime? referenceUtc = null)
    {
        int days = Math.Max(1, retentionDays);
        DateTime cutoffUtc = (referenceUtc ?? DateTime.UtcNow).AddDays(-days);
        int deleted = 0;

        lock (_fileLock)
        {
            try
            {
                if (!Directory.Exists(AiDataDirectory))
                {
                    return 0;
                }

                foreach (string file in Directory.EnumerateFiles(AiDataDirectory))
                {
                    string ext = Path.GetExtension(file);
                    if (!ext.Equals(".json", StringComparison.OrdinalIgnoreCase) &&
                        !ext.Equals(".tmp", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    try
                    {
                        DateTime lastWriteUtc = File.GetLastWriteTimeUtc(file);
                        if (lastWriteUtc < cutoffUtc)
                        {
                            File.Delete(file);
                            deleted++;
                        }
                    }
                    catch (Exception ex)
                    {
                        Globals.LogError("DealOrNoDeal", $"AiTelemetryService.PurgeExpiredFiles({file})", ex);
                    }
                }
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "AiTelemetryService.PurgeExpiredFiles", ex);
            }
        }

        return deleted;
    }

    /// <summary>
    /// Reads telemetry JSON files from <see cref="AiDataDirectory"/> for AI Banker calibration and
    /// immediately deletes every consumed file once read (leaving active <c>InProgress</c> games untouched
    /// unless <paramref name="includeInProgress"/> is <c>true</c>).
    /// </summary>
    public List<AiGameTelemetryDocument> ReadAndConsumeForAi(bool includeInProgress = false)
    {
        WaitForPendingWrites();
        var results = new List<AiGameTelemetryDocument>();

        lock (_fileLock)
        {
            try
            {
                if (!Directory.Exists(AiDataDirectory))
                {
                    return results;
                }

                var files = Directory.EnumerateFiles(AiDataDirectory, "*.json")
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (string file in files)
                {
                    try
                    {
                        string raw = File.ReadAllText(file);
                        var doc = JsonSerializer.Deserialize<AiGameTelemetryDocument>(raw, WriteJsonOptions);
                        if (doc == null)
                        {
                            continue;
                        }

                        if (!includeInProgress && !doc.IsCompleted)
                        {
                            // Keep active mid-show games on disk so ongoing progress updates continue seamlessly
                            continue;
                        }

                        results.Add(doc);
                        File.Delete(file);
                    }
                    catch (Exception ex)
                    {
                        Globals.LogError("DealOrNoDeal", $"AiTelemetryService.ReadAndConsumeForAi({file})", ex);
                    }
                }
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "AiTelemetryService.ReadAndConsumeForAi", ex);
            }
        }

        return results;
    }

    public void WaitForPendingWrites(int timeoutMs = 3000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (Volatile.Read(ref _activeWriters) > 0 && sw.ElapsedMilliseconds < timeoutMs)
        {
            Thread.Sleep(5);
        }
    }

    /// <summary>The file currently holding this session's data, or null if none has been written.</summary>
    public string? GetFilePathForSession(string sessionId)
    {
        if (!Directory.Exists(AiDataDirectory)) return null;
        string safeId = SanitizeSessionId(sessionId);
        return Directory.EnumerateFiles(AiDataDirectory, "*.json")
            .FirstOrDefault(f => string.Equals(ReadSessionId(f), safeId, StringComparison.OrdinalIgnoreCase));
    }

    private static string? ReadSessionId(string path)
    {
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllBytes(path));
            return json.RootElement.TryGetProperty("SessionId", out var id) ? id.GetString() : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException)
        {
            return null;
        }
    }

    // <Venue>_MMMdyyyy[(n)][-i].json; (n) separates games from the same venue and day
    private string BuildTargetPath(AiGameTelemetryDocument doc, string? currentPath)
    {
        string venue = string.IsNullOrWhiteSpace(doc.VenueName) ? "DOND" : SanitizeSessionId(doc.VenueName);
        string date = doc.StartedUtc.ToLocalTime().ToString("MMMdyyyy", CultureInfo.InvariantCulture);
        string suffix = doc.IsCompleted ? string.Empty : "-i";

        for (int n = 1; ; n++)
        {
            string stem = Path.Combine(AiDataDirectory, n == 1 ? $"{venue}_{date}" : $"{venue}_{date}({n})");
            bool takenByOther = new[] { stem + ".json", stem + "-i.json" }
                .Any(f => File.Exists(f) && !string.Equals(f, currentPath, StringComparison.OrdinalIgnoreCase));
            if (!takenByOther) return stem + suffix + ".json";
        }
    }

    private void WriterLoop()
    {
        try
        {
            while (true)
            {
                List<AiGameTelemetryDocument> batch;
                lock (_queueLock)
                {
                    if (_pendingBySession.Count == 0)
                    {
                        _writerRunning = false;
                        return;
                    }

                    batch = _pendingBySession.Values.ToList();
                    _pendingBySession.Clear();
                }

                foreach (var doc in batch)
                {
                    WriteDocumentToDisk(doc);
                }
            }
        }
        finally
        {
            Interlocked.Decrement(ref _activeWriters);
        }
    }

    private void WriteDocumentToDisk(AiGameTelemetryDocument doc)
    {
        lock (_fileLock)
        {
            try
            {
                Directory.CreateDirectory(AiDataDirectory);
                string? currentPath = GetFilePathForSession(doc.SessionId);
                string targetPath = BuildTargetPath(doc, currentPath);
                string tmpPath = targetPath + ".tmp";
                byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(doc, WriteJsonOptions);

                using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.None))
                {
                    fs.Write(bytes, 0, bytes.Length);
                    fs.Flush(flushToDisk: true);
                }

                File.Move(tmpPath, targetPath, overwrite: true);

                if (currentPath != null && !string.Equals(currentPath, targetPath, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(currentPath);
                }
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", $"AiTelemetryService.WriteDocumentToDisk({doc.SessionId})", ex);
            }
        }
    }

    public static AiGameTelemetryDocument BuildDocument(GameSnapshot snap, bool isFinal = false)
    {
        ArgumentNullException.ThrowIfNull(snap);

        DateTime nowUtc = DateTime.UtcNow;
        // A Deal game stays open while its Proveout runs, unless the host is leaving it
        bool isCompleted = (snap.Phase == GamePhase.GameOver || snap.Outcome != GameOutcome.InProgress)
            && (isFinal || snap.Phase is not (GamePhase.Proveout or GamePhase.ProveoutOffer));
        DateTime? finishedUtc = snap.EventLog.FirstOrDefault(e => e.EventType is "DEAL" or "FINAL_REVEAL")?.TimestampUtc;
        string name = snap.ContestantName?.Trim() ?? string.Empty;
        bool isMulligan = BankerEngine.IsMulliganPreset(snap.PresetName);
        BankerPersonality effectivePersonality = isMulligan ? BankerPersonality.Mulligan : snap.BankerPersonality;

        decimal topPrize = snap.PrizeSlots.Count > 0
            ? snap.PrizeSlots.Max(s => s.Amount)
            : (snap.Cases.Count > 0 ? snap.Cases.Max(c => c.Amount) : 0m);

        var myCase = snap.ContestantCaseNumber.HasValue
            ? snap.Cases.FirstOrDefault(c => c.CaseNumber == snap.ContestantCaseNumber.Value)
            : null;
        decimal? myCaseValue = myCase?.Amount;

        decimal? highestOffer = snap.OfferHistory.Count > 0
            ? snap.OfferHistory.Where(o => o.Decision != "WHAT IF").Select(o => (decimal?)o.ActualAmount).Max()
                ?? snap.OfferHistory.Max(o => o.ActualAmount)
            : snap.CurrentBankerOffer;

        decimal? beatBankerDelta = (snap.FinalPayout.HasValue && myCaseValue.HasValue && snap.Outcome == GameOutcome.DealAccepted)
            ? snap.FinalPayout.Value - myCaseValue.Value
            : null;

        var offerRounds = snap.OfferHistory.Select(o => new AiOfferRoundTelemetry
        {
            RoundNumber = o.RoundNumber,
            CasesRemaining = o.CasesRemaining,
            ExpectedValue = o.ExpectedValue,
            SuggestedAmount = o.SuggestedAmount,
            ActualAmount = o.ActualAmount,
            HostOverrideDelta = o.ActualAmount - o.SuggestedAmount,
            SuggestedPctOfEv = o.ExpectedValue > 0 ? Math.Round(o.SuggestedAmount / o.ExpectedValue, 4) : 0m,
            ActualPctOfEv = o.ExpectedValue > 0 ? Math.Round(o.ActualAmount / o.ExpectedValue, 4) : 0m,
            IsProveoutWhatIf = string.Equals(o.Decision, "WHAT IF", StringComparison.OrdinalIgnoreCase),
            Decision = o.Decision,
            TimestampUtc = o.TimestampUtc
        }).ToList();

        return new AiGameTelemetryDocument
        {
            SchemaVersion = 1,
            SessionId = !string.IsNullOrWhiteSpace(snap.TelemetrySessionId)
                ? SanitizeSessionId(snap.TelemetrySessionId)
                : $"legacy_{snap.StartedUtc:yyyyMMdd_HHmmss}_{snap.SavedGameId ?? 0}",
            SavedGameId = snap.SavedGameId,
            StartedUtc = snap.StartedUtc,
            UpdatedUtc = nowUtc,
            CompletedUtc = isCompleted ? finishedUtc ?? nowUtc : null,
            IsCompleted = isCompleted,
            VenueName = snap.VenueName,
            HostName = snap.HostName,
            PresetName = snap.PresetName,
            CurrencySymbol = snap.CurrencySymbol,
            CaseCount = snap.Cases.Count,
            BoardTopPrize = topPrize,
            EffectiveBankerPersonality = effectivePersonality.ToString(),
            IsMulliganLocked = isMulligan,
            IsProveoutBoostEnabled = snap.DramaticProveoutOffers,
            RoundSchedule = [.. snap.RoundSchedule],
            CurrentPhase = snap.Phase,
            Outcome = snap.Outcome,
            CurrentRound = snap.CurrentRound,
            CasesOpenedCount = snap.Cases.Count(c => c.IsOpened),
            UnopenedCasesCount = snap.Cases.Count(c => !c.IsOpened),
            ContestantCaseNumber = snap.ContestantCaseNumber,
            ContestantCaseValue = myCaseValue,
            AcceptedDealAmount = snap.AcceptedDealAmount,
            SwappedFinalCase = snap.SwappedFinalCase,
            FinalPayout = snap.FinalPayout,
            HighestBankerOffer = highestOffer,
            BeatTheBankerDelta = beatBankerDelta,
            OfferRounds = offerRounds,
            Cases = [.. snap.Cases],
            Events = snap.EventLog.Select(e => new GameEventEntry
            {
                RoundNumber = e.RoundNumber,
                TimestampUtc = e.TimestampUtc,
                EventType = e.EventType,
                Description = name.Length == 0 ? e.Description : e.Description.Replace(name, "Contestant", StringComparison.OrdinalIgnoreCase),
                Amount = e.Amount
            }).ToList()
        };
    }

    private static string SanitizeSessionId(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "unknown";
        char[] invalid = Path.GetInvalidFileNameChars();
        var chars = raw.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        return new string(chars);
    }
}
