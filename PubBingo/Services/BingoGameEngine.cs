// Created on Dec 9, 2026 @ 12:16:00 -> Cryptographic 1-75 Bingo ball caller engine with Undo, Verification, and Winner state
using System.Security.Cryptography;
using PubBingo.Models;

namespace PubBingo.Services;

public sealed class BingoGameEngine
{
    private readonly List<int> _calledNumbers = [];
    private readonly HashSet<int> _calledSet = [];
    private readonly Stack<EngineSnapshot> _undoStack = [];

    public int GameNumber { get; private set; } = 1;
    public BingoPatternDefinition CurrentPattern { get; private set; } = BingoPatternCatalog.GetByKeyOrDefault("standard");
    public string PrizeText { get; set; } = "$25 Bar Tab";
    public bool FreeSpaceWild { get; set; } = true;

    public bool IsBingoClaimed { get; private set; }
    public bool IsGameOver { get; private set; }
    public string WinnerName { get; private set; } = string.Empty;

    private volatile int[] _calledSnapshot = [];
    private int _version;

    /// <summary>Increments on every state change; lets pollers cheaply detect "nothing changed".</summary>
    public int Version => Volatile.Read(ref _version);

    /// <summary>Raised after any change to called numbers, claim state, winner, or pattern. May fire on the UI thread.</summary>
    public event EventHandler? StateChanged;

    public IReadOnlyList<int> CalledNumbers => _calledNumbers;

    /// <summary>Immutable copy of the called numbers, safe to read from background threads (e.g. the mobile web server).</summary>
    public IReadOnlyList<int> CalledSnapshot => _calledSnapshot;
    public int? CurrentBall => _calledNumbers.Count > 0 ? _calledNumbers[^1] : null;
    public int? PreviousBall => _calledNumbers.Count > 1 ? _calledNumbers[^2] : null;
    public int CalledCount => _calledNumbers.Count;
    public int RemainingCount => BingoBallHelper.MaxBall - _calledNumbers.Count;
    public bool CanSelectNextBall => !IsGameOver && !IsBingoClaimed && RemainingCount > 0;
    public bool CanUndo => _undoStack.Count > 0;

    private sealed record EngineSnapshot(
        int GameNumber,
        List<int> CalledNumbers,
        bool IsBingoClaimed,
        bool IsGameOver,
        string WinnerName);

    public void StartNewGame(BingoPatternDefinition? pattern = null, bool incrementGameNumber = false)
    {
        // Undo never crosses a game boundary (prevents orphaned history records).
        ClearUndoHistory();
        if (incrementGameNumber)
        {
            GameNumber++;
        }
        if (pattern != null)
        {
            CurrentPattern = BingoPatternCatalog.Clone(pattern);
        }
        _calledNumbers.Clear();
        _calledSet.Clear();
        IsBingoClaimed = false;
        IsGameOver = false;
        WinnerName = string.Empty;
        Publish();
    }

    public void ResetSessionGameCounter()
    {
        GameNumber = 1;
    }

    public void SetPattern(BingoPatternDefinition pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        CurrentPattern = BingoPatternCatalog.Clone(pattern);
        Publish();
    }

    /// <summary>
    /// Selects one random uncalled number from 1..75 using cryptographic RNG.
    /// Returns null if all 75 numbers are already called or game is paused/over.
    /// </summary>
    public int? SelectNextNumber()
    {
        if (!CanSelectNextBall)
            return null;

        var available = new List<int>(BingoBallHelper.MaxBall - _calledNumbers.Count);
        for (int n = BingoBallHelper.MinBall; n <= BingoBallHelper.MaxBall; n++)
        {
            if (!_calledSet.Contains(n))
            {
                available.Add(n);
            }
        }

        if (available.Count == 0)
            return null;

        PushUndo();
        int idx = RandomNumberGenerator.GetInt32(available.Count);
        int picked = available[idx];
        _calledNumbers.Add(picked);
        _calledSet.Add(picked);
        Publish();
        return picked;
    }

    /// <summary>
    /// Allows the host to manually mark a specific uncalled ball (e.g., if using a physical ball cage alongside the digital board).
    /// </summary>
    public bool CallSpecificNumber(int number)
    {
        if (number is < BingoBallHelper.MinBall or > BingoBallHelper.MaxBall)
            return false;
        if (IsGameOver || IsBingoClaimed || _calledSet.Contains(number))
            return false;

        PushUndo();
        _calledNumbers.Add(number);
        _calledSet.Add(number);
        Publish();
        return true;
    }

    public bool IsNumberCalled(int number) => _calledSet.Contains(number);

    public int GetCallOrder(int number)
    {
        int index = _calledNumbers.IndexOf(number);
        return index >= 0 ? index + 1 : 0;
    }

    /// <summary>
    /// Verifies a list of numbers read off a player's card against the called numbers in this game.
    /// </summary>
    public CardVerificationResult VerifyNumbers(IEnumerable<int> candidateNumbers)
    {
        var distinct = candidateNumbers
            .Where(n => n is >= BingoBallHelper.MinBall and <= BingoBallHelper.MaxBall)
            .Distinct()
            .ToList();

        var validCalled = new List<int>();
        var uncalled = new List<int>();

        foreach (int n in distinct)
        {
            if (_calledSet.Contains(n))
                validCalled.Add(n);
            else
                uncalled.Add(n);
        }

        return new CardVerificationResult(distinct.Count > 0 && uncalled.Count == 0, validCalled, uncalled);
    }

    public void HoldForBingoClaim()
    {
        if (IsGameOver || IsBingoClaimed || _calledNumbers.Count == 0) return;
        PushUndo();
        IsBingoClaimed = true;
        Publish();
    }

    public void FalseAlarmResumeGame()
    {
        if (!IsBingoClaimed || IsGameOver) return;
        PushUndo();
        IsBingoClaimed = false;
        Publish();
    }

    public void ConfirmWinner(string? winnerName)
    {
        if (IsGameOver) return;
        PushUndo();
        IsBingoClaimed = false;
        IsGameOver = true;
        WinnerName = string.IsNullOrWhiteSpace(winnerName) ? "Lucky Bingo Winner" : winnerName.Trim();
        Publish();
    }

    public bool Undo()
    {
        if (_undoStack.Count == 0) return false;
        var snap = _undoStack.Pop();
        GameNumber = snap.GameNumber;
        _calledNumbers.Clear();
        _calledNumbers.AddRange(snap.CalledNumbers);
        _calledSet.Clear();
        foreach (int n in _calledNumbers) _calledSet.Add(n);
        IsBingoClaimed = snap.IsBingoClaimed;
        IsGameOver = snap.IsGameOver;
        WinnerName = snap.WinnerName;
        Publish();
        return true;
    }

    public void ClearUndoHistory() => _undoStack.Clear();

    private void Publish()
    {
        _calledSnapshot = [.. _calledNumbers];
        Interlocked.Increment(ref _version); // after snapshot, so a reader seeing the new version sees the new snapshot
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void PushUndo()
    {
        if (_undoStack.Count >= 120)
        {
            var items = _undoStack.ToArray();
            _undoStack.Clear();
            for (int i = Math.Min(items.Length - 2, 99); i >= 0; i--)
            {
                _undoStack.Push(items[i]);
            }
        }

        _undoStack.Push(new EngineSnapshot(
            GameNumber,
            [.. _calledNumbers],
            IsBingoClaimed,
            IsGameOver,
            WinnerName));
    }
}

public sealed record CardVerificationResult(
    bool IsAllValid,
    IReadOnlyList<int> CalledMatches,
    IReadOnlyList<int> UncalledNumbers);
