// Created on Dec 2, 2026 @ 10:09:00 -> Power-failure resilient atomic JSON checkpointing and startup crash-recovery service
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using DealOrNoDeal.Models;
using Lyracist.Shared;

namespace DealOrNoDeal.Services;

public sealed class RecoveryCheckpoint
{
    public GameSnapshot Snapshot { get; set; } = new();
    public AudienceSceneMode SceneOverride { get; set; } = AudienceSceneMode.Auto;
    public DateTime SavedUtc { get; set; } = DateTime.UtcNow;
    public bool WasCleanExit { get; set; }
}

public interface IGameRecoveryService
{
    string CheckpointPath { get; }
    bool HasPendingCheckpoint();
    void SaveCheckpoint(DealGameEngine engine, AudienceSceneMode sceneOverride, bool isCleanExit = false);
    RecoveryCheckpoint? TryLoadCheckpoint();
    void ClearCheckpoint();
    bool IsRecoverablePhase(GamePhase phase);
}

public sealed class GameRecoveryService : IGameRecoveryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _fileLock = new();

    public string CheckpointPath { get; }

    public GameRecoveryService(string? customCheckpointPath = null)
    {
        if (!string.IsNullOrWhiteSpace(customCheckpointPath))
        {
            CheckpointPath = customCheckpointPath;
        }
        else
        {
            Directory.CreateDirectory(Globals.DataDir);
            CheckpointPath = Path.Combine(Globals.DataDir, "dealornodeal_recovery.json");
        }

        string? dir = Path.GetDirectoryName(CheckpointPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    public bool IsRecoverablePhase(GamePhase phase) =>
        phase is GamePhase.SelectContestantCase
            or GamePhase.OpenCases
            or GamePhase.CaseStaged
            or GamePhase.BankerCalling
            or GamePhase.BankerOffer
            or GamePhase.FinalTwoDecision
            or GamePhase.Proveout
            or GamePhase.ProveoutOffer;

    public bool HasPendingCheckpoint()
    {
        var cp = TryLoadCheckpoint();
        return cp != null && cp.Snapshot.Cases.Count > 0 && IsRecoverablePhase(cp.Snapshot.Phase);
    }

    public void SaveCheckpoint(DealGameEngine engine, AudienceSceneMode sceneOverride, bool isCleanExit = false)
    {
        ArgumentNullException.ThrowIfNull(engine);

        if (engine.Cases.Count == 0 || !IsRecoverablePhase(engine.Phase))
        {
            if (isCleanExit || engine.Phase == GamePhase.GameOver)
            {
                ClearCheckpoint();
            }
            return;
        }

        var checkpoint = new RecoveryCheckpoint
        {
            Snapshot = engine.CreateSnapshot(),
            SceneOverride = sceneOverride,
            SavedUtc = DateTime.UtcNow,
            WasCleanExit = isCleanExit
        };

        lock (_fileLock)
        {
            try
            {
                // Write-to-temp + Flush(flushToDisk: true) + atomic rename survives sudden power loss
                AtomicJsonFile.Serialize(CheckpointPath, checkpoint, JsonOptions);
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "GameRecoveryService.SaveCheckpoint", ex);
            }
        }
    }

    public RecoveryCheckpoint? TryLoadCheckpoint()
    {
        lock (_fileLock)
        {
            if (!File.Exists(CheckpointPath))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(CheckpointPath);
                if (string.IsNullOrWhiteSpace(json)) return null;

                var checkpoint = JsonSerializer.Deserialize<RecoveryCheckpoint>(json, JsonOptions);
                if (checkpoint?.Snapshot == null || checkpoint.Snapshot.Cases.Count == 0)
                {
                    return null;
                }

                return checkpoint;
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "GameRecoveryService.TryLoadCheckpoint", ex);
                return null;
            }
        }
    }

    public void ClearCheckpoint()
    {
        lock (_fileLock)
        {
            try
            {
                if (File.Exists(CheckpointPath))
                {
                    File.Delete(CheckpointPath);
                }

                string tmp = CheckpointPath + ".tmp";
                if (File.Exists(tmp))
                {
                    File.Delete(tmp);
                }
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "GameRecoveryService.ClearCheckpoint", ex);
            }
        }
    }
}
