// Edited on Dec 5, 2026 @ 15:02:00 -> Add BadgeRemovalMode enum (Automatic after X seconds vs ManualByHost)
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
    ContestantDraw = 8,
    PhotoBackdrop = 9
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

public enum BadgeRemovalMode
{
    Automatic = 0,
    ManualByHost = 1
}
