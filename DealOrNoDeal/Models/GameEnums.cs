// Edited on Dec 5, 2026 @ 00:12:00 -> Add BankerPersonality.Mulligan for Mulligan's Game risk-adjusted Banker algorithm
namespace DealOrNoDeal.Models;

public enum GamePhase
{
    Ready = 0,
    SelectContestantCase = 1,
    OpenCases = 2,
    CaseStaged = 3,
    BankerCalling = 4,
    BankerOffer = 5,
    FinalTwoDecision = 6,
    Proveout = 7,
    GameOver = 8,
    ProveoutOffer = 9
}

public enum AudienceSceneMode
{
    Auto = 0,
    TitleScreen = 1,
    GameBoard = 2,
    BankerCalling = 3,
    BankerOffer = 4,
    FinalResult = 5,
    Blackout = 6,
    ProveoutOffer = 7,
    ContestantDraw = 8
}

public enum BankerPersonality
{
    Stingy = 0,
    Classic = 1,
    Generous = 2,
    Wildcard = 3,
    Mulligan = 4
}

public enum GameOutcome
{
    InProgress = 0,
    DealAccepted = 1,
    NoDealKeptCase = 2,
    NoDealSwappedCase = 3,
    Abandoned = 4
}

public enum PrizeTier
{
    Low = 0,
    High = 1
}

public enum CaseVisualStyle
{
    ClassicBriefcase = 0,
    BourbonBarrel = 1
}
