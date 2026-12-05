// Edited on Dec 4, 2026 @ 23:02:00 -> Add CaseVisualStyle enum (ClassicBriefcase default + BourbonBarrel option)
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
    Wildcard = 3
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
