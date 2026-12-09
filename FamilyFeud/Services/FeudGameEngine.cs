// Edited on Dec 8, 2026 @ 15:22:00 -> Enforce 300-point automatic win rule (regular rounds only, no Fast Money)
using FamilyFeud.Models;

namespace FamilyFeud.Services;

public sealed class FeudGameEngine
{
    public const int WinningScore = 300;

    private readonly Stack<FeudUndoState> _undo = new();

    /// <summary>Multiplier schedule; only changes between games (ignored once a round has been dealt).</summary>
    public FeudGameFormat Format { get; private set; } = FeudGameFormat.ThreeOneX;

    public bool SetFormat(FeudGameFormat format)
    {
        if (RoundNumber > 0 && Phase != FeudGamePhase.GameOver) return false;
        Format = format;
        return true;
    }

    private int MultiplierForRound(int round) => Format == FeudGameFormat.TwoOneX
        ? (round <= 2 ? 1 : round == 3 ? 2 : 3)
        : (round <= 3 ? 1 : round == 4 ? 2 : 3);

    public string Team1Name { get; set; } = "Family 1";
    public string Team2Name { get; set; } = "Family 2";
    public int Team1Score { get; private set; }
    public int Team2Score { get; private set; }
    public int RoundNumber { get; private set; }
    public int RoundMultiplier { get; private set; } = 1;
    public int RoundBank { get; private set; }
    private int _suddenDeathWinner; // 0 = decided by score, else team number
    private int _bankBasePoints; // un-multiplied points actually banked this round
    public int Strikes { get; private set; }
    public FeudGamePhase Phase { get; private set; } = FeudGamePhase.Ready;
    public FeudSurvey? CurrentSurvey { get; private set; }
    public List<string> EventLog { get; } = [];

    public bool CanUndo => _undo.Count > 0;
    public bool IsGameOver => Phase == FeudGamePhase.GameOver;
    /// <summary>
    /// True when Sudden Death may be played: a 3x round has been awarded and nobody reached 300,
    /// or both families are tied at/above 300 after an awarded round. (Name kept for UI bindings.)
    /// </summary>
    public bool IsTieGame => Phase == FeudGamePhase.RoundComplete
        && CurrentSurvey?.IsSuddenDeath != true
        && ((RoundMultiplier == 3 && Math.Max(Team1Score, Team2Score) < WinningScore)
            || (Team1Score == Team2Score && Team1Score >= WinningScore));
    public int WinnerTeam => _suddenDeathWinner != 0 ? _suddenDeathWinner
        : Team1Score > Team2Score ? 1 : Team2Score > Team1Score ? 2 : 0;
    public bool IsSuddenDeathActive => CurrentSurvey?.IsSuddenDeath == true;
    public string WinnerName => WinnerTeam == 1 ? Team1Name : WinnerTeam == 2 ? Team2Name : "Tie Game";

    public void StartNewGame(string team1Name, string team2Name)
    {
        Team1Name = string.IsNullOrWhiteSpace(team1Name) ? "Family 1" : team1Name.Trim();
        Team2Name = string.IsNullOrWhiteSpace(team2Name) ? "Family 2" : team2Name.Trim();
        Team1Score = 0;
        Team2Score = 0;
        RoundNumber = 0;
        RoundMultiplier = 1;
        RoundBank = 0;
        _bankBasePoints = 0;
        Strikes = 0;
        _suddenDeathWinner = 0;
        CurrentSurvey = null;
        Phase = FeudGamePhase.Ready;
        _undo.Clear();
        EventLog.Clear();
        Log($"New game started: {Team1Name} vs. {Team2Name}.");
    }

    public void LoadSurvey(FeudSurvey survey, int? overrideMultiplier = null)
    {
        ArgumentNullException.ThrowIfNull(survey);
        if (Phase == FeudGamePhase.GameOver) return;
        if (survey.IsSuddenDeath)
        {
            LoadSuddenDeath(survey);
            return;
        }

        PushUndo();

        RoundNumber++;
        RoundMultiplier = overrideMultiplier ?? MultiplierForRound(RoundNumber);
        RoundBank = 0;
        _bankBasePoints = 0;
        Strikes = 0;

        // Clone answers so each round tracks its own reveal state cleanly
        CurrentSurvey = CloneSurvey(survey, singleAnswerOnly: false);

        Phase = FeudGamePhase.FaceOff;
        Log($"Round {RoundNumber} ({RoundMultiplier}x): \"{CurrentSurvey.Question}\" [{CurrentSurvey.Category}]");
    }

    public bool LoadSuddenDeath(FeudSurvey survey)
    {
        ArgumentNullException.ThrowIfNull(survey);
        if (!IsTieGame) return false;

        PushUndo();
        RoundNumber++;
        RoundMultiplier = 3;
        RoundBank = 0;
        _bankBasePoints = 0;
        Strikes = 0;

        var cloned = CloneSurvey(survey, singleAnswerOnly: true);
        cloned.IsSuddenDeath = true;
        CurrentSurvey = cloned;

        Phase = FeudGamePhase.FaceOff;
        Log($"⚡ SUDDEN DEATH TIE-BREAKER ({RoundMultiplier}x — Top Answer Only): \"{CurrentSurvey.Question}\"");
        return true;
    }

    public void SetScores(int team1Score, int team2Score)
    {
        PushUndo();
        Team1Score = Math.Max(0, team1Score);
        Team2Score = Math.Max(0, team2Score);
        Log($"Scores adjusted: {Team1Name} {Team1Score} — {Team2Score} {Team2Name}.");
    }

    public void SetMultiplier(int multiplier)
    {
        multiplier = Math.Clamp(multiplier, 1, 3);
        if (RoundMultiplier == multiplier) return;
        PushUndo();

        RoundMultiplier = multiplier;
        RecalculateBank();
        Log($"Multiplier set to {RoundMultiplier}x (Round Bank: {RoundBank}).");
    }

    public bool RevealAnswer(int rank, bool addPoints = true)
    {
        if (CurrentSurvey == null) return false;
        var answer = CurrentSurvey.Answers.FirstOrDefault(a => a.Rank == rank);
        if (answer == null || answer.IsRevealed) return false;

        PushUndo();
        answer.IsRevealed = true;
        if (addPoints)
        {
            _bankBasePoints += answer.Points;
            RoundBank = _bankBasePoints * RoundMultiplier;
            if (Phase == FeudGamePhase.FaceOff) Phase = FeudGamePhase.PlayingRound;
        }

        Log($"Revealed #{answer.Rank}: {answer.AnswerText} ({answer.Points} pts × {RoundMultiplier}x). Bank: {RoundBank}.");
        return true;
    }

    public void RevealAllRemainingWithoutPoints()
    {
        if (CurrentSurvey == null) return;
        if (CurrentSurvey.Answers.All(a => a.IsRevealed)) return;

        PushUndo();
        foreach (var a in CurrentSurvey.Answers) a.IsRevealed = true;
        Log("Revealed remaining unguessed answers (no points added).");
    }

    public int AddStrike()
    {
        if (CurrentSurvey == null || Phase is FeudGamePhase.RoundComplete or FeudGamePhase.GameOver) return Strikes;
        PushUndo();
        Strikes = Math.Min(3, Strikes + 1);
        if (Strikes >= 3 && Phase == FeudGamePhase.PlayingRound)
        {
            Phase = FeudGamePhase.StealAttempt;
        }
        Log($"Strike {Strikes} of 3!");
        return Strikes;
    }

    public void ClearStrikes()
    {
        if (Strikes == 0) return;
        PushUndo();
        Strikes = 0;
        Log("Strikes cleared.");
    }

    public bool AwardBankToTeam(int teamNumber)
    {
        if (CurrentSurvey == null || Phase is FeudGamePhase.GameOver or FeudGamePhase.RoundComplete) return false;
        PushUndo();

        int awarded = RoundBank;
        bool wasSuddenDeath = CurrentSurvey.IsSuddenDeath;

        if (teamNumber == 1)
        {
            Team1Score += awarded;
            Log($"{Team1Name} won {awarded} pts! Total: {Team1Score}.");
        }
        else
        {
            Team2Score += awarded;
            Log($"{Team2Name} won {awarded} pts! Total: {Team2Score}.");
        }

        RoundBank = 0;
        _bankBasePoints = 0;

        bool reached300Win = Math.Max(Team1Score, Team2Score) >= WinningScore && Team1Score != Team2Score;
        // Sudden Death is a single winner-take-all game: whoever the bank goes to wins, no replays.
        bool suddenDeathWin = wasSuddenDeath;
        if (suddenDeathWin) _suddenDeathWinner = teamNumber == 1 ? 1 : 2;

        if (reached300Win || suddenDeathWin)
        {
            Phase = FeudGamePhase.GameOver;
            int winScore = Math.Max(Team1Score, Team2Score);
            Log(suddenDeathWin ? $"🏆 {WinnerName} WINS SUDDEN DEATH AND THE GAME!" : $"🏆 {WinnerName} WINS THE GAME ({winScore} pts)!");
            return true;
        }

        Phase = FeudGamePhase.RoundComplete;
        return false;
    }

    public void FinishGame()
    {
        if (Phase == FeudGamePhase.GameOver) return;
        PushUndo();
        Phase = FeudGamePhase.GameOver;
        Log($"Game finished! {Team1Name}: {Team1Score} | {Team2Name}: {Team2Score} ({WinnerName}).");
    }

    public bool Undo()
    {
        if (_undo.Count == 0) return false;
        var state = _undo.Pop();
        Team1Score = state.Team1Score;
        Team2Score = state.Team2Score;
        RoundNumber = state.RoundNumber;
        RoundMultiplier = state.RoundMultiplier;
        RoundBank = state.RoundBank;
        _bankBasePoints = state.BankBasePoints;
        Strikes = state.Strikes;
        _suddenDeathWinner = state.SuddenDeathWinner;
        Phase = state.Phase;
        CurrentSurvey = state.SurveySnapshot;
        Log("Undid last action.");
        return true;
    }

    private void RecalculateBank()
    {
        RoundBank = _bankBasePoints * RoundMultiplier;
    }

    private void PushUndo()
    {
        FeudSurvey? snap = CurrentSurvey == null ? null : CloneSurvey(CurrentSurvey, singleAnswerOnly: false, preserveRevealState: true);
        _undo.Push(new FeudUndoState(Team1Score, Team2Score, RoundNumber, RoundMultiplier, RoundBank, _bankBasePoints, Strikes, Phase, snap, _suddenDeathWinner));
    }

    private static FeudSurvey CloneSurvey(FeudSurvey survey, bool singleAnswerOnly, bool preserveRevealState = false)
    {
        var sourceAnswers = singleAnswerOnly ? survey.Answers.OrderBy(a => a.Rank).Take(1) : survey.Answers;
        return new FeudSurvey
        {
            Id = survey.Id,
            Category = survey.Category,
            Question = survey.Question,
            IsAdultOnly = survey.IsAdultOnly,
            IsSuddenDeath = survey.IsSuddenDeath,
            IsBuiltIn = survey.IsBuiltIn,
            TimesPlayed = survey.TimesPlayed,
            Answers = sourceAnswers.Select((a, idx) => new SurveyAnswer
            {
                Id = a.Id,
                SurveyId = a.SurveyId,
                Rank = singleAnswerOnly ? 1 : a.Rank,
                AnswerText = a.AnswerText,
                Points = a.Points,
                Synonyms = a.Synonyms,
                IsRevealed = preserveRevealState && a.IsRevealed
            }).ToList()
        };
    }

    private void Log(string msg) => EventLog.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {msg}");

    private sealed record FeudUndoState(
        int Team1Score,
        int Team2Score,
        int RoundNumber,
        int RoundMultiplier,
        int RoundBank,
        int BankBasePoints,
        int Strikes,
        FeudGamePhase Phase,
        FeudSurvey? SurveySnapshot,
        int SuddenDeathWinner);
}
