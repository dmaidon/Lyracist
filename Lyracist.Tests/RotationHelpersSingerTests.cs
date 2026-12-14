// Edited on Dec 14, 2026 @ 12:35:30 -> Add unit tests for StepNextSinger, StepPreviousSinger, and floatCurrentToTop MoveSingerUp/Down guards
using Lyracist.Models;
using Lyracist.Shared;

namespace Lyracist.Tests;

/// <summary>
/// Covers Lyracist.Shared.RotationHelpers through Lyracist's own Singer model (an
/// ObservableObject with [ObservableProperty] IsCurrent/IsNext/IsPaused/IsInactive), as a
/// counterpart to KSRotation.Tests' coverage of the same helper through SingerEntry.
/// </summary>
public class RotationHelpersSingerTests
{
    private static Singer Active(string name) => new() { Name = name };
    private static Singer Inactive(string name) => new() { Name = name, IsInactive = true };
    private static Singer Paused(string name) => new() { Name = name, IsPaused = true };
    private static Singer Skipped(string name) => new() { Name = name, IsSkipped = true };
    private static Singer Special(string name) => new() { Name = name, IsSpecial = true };

    [Fact]
    public void SetCurrentSinger_PromotesEntryAndMarksPreviousCurrentAsNext()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var singers = new List<Singer> { alice, bob, carol };

        // Manually promote Carol (e.g. the KJ's "Set as Current Performer" override).
        RotationHelpers.SetCurrentSinger(singers, carol);

        Assert.True(carol.IsCurrent);
        Assert.False(alice.IsCurrent);
        // The displaced current singer (Alice) should resume as next, not whoever is
        // sequentially after Carol (Bob) — this is the behavior that was being silently
        // undone by KaraokeViewModel re-deriving state after the fact.
        Assert.True(alice.IsNext);
        Assert.False(bob.IsNext);
    }

    [Fact]
    public void SetCurrentSinger_NoPreviousCurrent_FallsBackToSequentialNext()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var singers = new List<Singer> { alice, bob, carol };

        RotationHelpers.SetCurrentSinger(singers, bob);

        Assert.True(bob.IsCurrent);
        Assert.True(carol.IsNext);
        Assert.False(alice.IsNext);
    }

    [Fact]
    public void SetCurrentSinger_PreviousCurrentIsInactive_FallsBackToSequentialNext()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, IsInactive = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var singers = new List<Singer> { alice, bob, carol };

        RotationHelpers.SetCurrentSinger(singers, bob);

        Assert.True(bob.IsCurrent);
        // Alice is inactive, so she can't become next — Carol (sequentially next) should be.
        Assert.False(alice.IsNext);
        Assert.True(carol.IsNext);
    }

    [Fact]
    public void SetCurrentSinger_ReactivatesPausedOrInactiveEntry()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = Paused("Bob");
        bob.IsInactive = true;
        var singers = new List<Singer> { alice, bob };

        RotationHelpers.SetCurrentSinger(singers, bob);

        Assert.True(bob.IsCurrent);
        Assert.False(bob.IsPaused);
        Assert.False(bob.IsInactive);
    }

    [Fact]
    public void SetCurrentSinger_PromotingTheAlreadyCurrentSinger_IsIdempotent()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob" };
        var singers = new List<Singer> { alice, bob };

        RotationHelpers.SetCurrentSinger(singers, alice);

        Assert.True(alice.IsCurrent);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void MarkNextSinger_SkipsPausedAndInactiveSingers()
    {
        var singers = new List<Singer>
        {
            Active("Alice"),
            Paused("Bob"),
            Inactive("Carol"),
            Active("Dave")
        };

        RotationHelpers.MarkNextSinger(singers, singers[0]);

        Assert.False(singers[1].IsNext);
        Assert.False(singers[2].IsNext);
        Assert.True(singers[3].IsNext);
    }

    [Fact]
    public void GetNextActiveSingers_ReturnsUpToMaxCountInSequentialOrder()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = Inactive("Carol");
        var dave = new Singer { Name = "Dave" };
        var singers = new List<Singer> { alice, bob, carol, dave };

        var next = RotationHelpers.GetNextActiveSingers(singers, alice, maxCount: 5);

        Assert.Equal(["Bob", "Dave"], next.Select(s => s.Name));
    }

    [Fact]
    public void EnsureRotationStartFlag_SetsFirstActiveSingerWhenNoneFlagged()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var list = new List<Singer> { alice, bob };

        RotationHelpers.EnsureRotationStartFlag(list);

        Assert.True(alice.IsRotationStart);
        Assert.False(bob.IsRotationStart);
    }

    [Fact]
    public void SetRotationStartSinger_ClearsOtherFlagsAndSetsChosenSinger()
    {
        var alice = new Singer { Name = "Alice", IsRotationStart = true };
        var bob = new Singer { Name = "Bob" };
        var list = new List<Singer> { alice, bob };

        RotationHelpers.SetRotationStartSinger(list, bob);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
    }

    [Fact]
    public void ToggleRotationStartSinger_OnUnflaggedSinger_SetsFlagAndClearsOthers()
    {
        var alice = new Singer { Name = "Alice", IsRotationStart = true };
        var bob = new Singer { Name = "Bob" };
        var list = new List<Singer> { alice, bob };

        RotationHelpers.ToggleRotationStartSinger(list, bob);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
    }

    [Fact]
    public void ToggleRotationStartSinger_OnAlreadyFlaggedSinger_ClearsAndReassignsToNextActiveSequentially()
    {
        // Regression coverage for "accidentally flagged the wrong singer": clicking the badge
        // action again on the singer who already holds it must undo the mistake rather than
        // being a no-op (which is what unconditionally calling SetRotationStartSinger would do,
        // since it would just re-set the same singer as its own chosen target).
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob", IsRotationStart = true };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { alice, bob, carol };

        RotationHelpers.ToggleRotationStartSinger(list, bob);

        Assert.False(bob.IsRotationStart);
        // Reassigns to whoever sequentially follows bob (Carol), matching HandleSingerRetiredOrRemoved's
        // search — not to "first active in list order," which would have picked Alice regardless of
        // where the cleared singer sat, and could just reassign it right back to bob himself (see the
        // next test).
        Assert.False(alice.IsRotationStart);
        Assert.True(carol.IsRotationStart);
    }

    [Fact]
    public void ToggleRotationStartSinger_OnAlreadyFlaggedSingerAtTopOfList_DoesNotReassignBackToSameSinger()
    {
        // This is the exact real-world shape of the bug: with FloatCurrentSingerToTop on, the current
        // singer sits at list[0]. If a DJ flags the current/top singer by mistake and clears it, a naive
        // "reassign to first active singer in list order" fallback would immediately hand the flag right
        // back to the same singer (still at index 0), making "clear" look like it did nothing.
        var alice = new Singer { Name = "Alice", IsRotationStart = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { alice, bob, carol };

        RotationHelpers.ToggleRotationStartSinger(list, alice);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
    }

    [Fact]
    public void ToggleRotationStartSinger_OnAlreadyFlaggedSinger_WithNoOtherActiveSingers_ReassignsBackToSameSinger()
    {
        var alice = new Singer { Name = "Alice", IsRotationStart = true };
        var bob = new Singer { Name = "Bob", IsInactive = true };
        var list = new List<Singer> { alice, bob };

        RotationHelpers.ToggleRotationStartSinger(list, alice);

        // With nobody else eligible, EnsureRotationStartFlag's invariant reclaims Alice as the
        // only sane default — clearing to "nobody" isn't a supported end state.
        Assert.True(alice.IsRotationStart);
    }

    [Fact]
    public void SetCurrentSinger_WithFloatCurrentToTop_FloatsCurrentToTop()
    {
        var alice = new Singer { Name = "Alice", IsRotationStart = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { alice, bob, carol };

        RotationHelpers.SetCurrentSinger(list, bob, floatCurrentToTop: true);

        Assert.Equal(bob, list[0]);
        Assert.True(bob.IsCurrent);
        Assert.True(alice.IsRotationStart); // Flag remains intact
    }

    [Fact]
    public void SetCurrentSinger_LastRound_DoesNotResumePreviousCurrentIfTheyAlreadySang()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, HasSungInLastRound = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var singers = new List<Singer> { alice, bob, carol };

        // A KJ manually promotes Carol while Alice (the displaced current singer) has already
        // performed her last-round song. Without isLastRound threaded through, SetCurrentSinger
        // would resume Alice as Next even though she's done for the night.
        RotationHelpers.SetCurrentSinger(singers, carol, isLastRound: true);

        Assert.True(carol.IsCurrent);
        Assert.False(alice.IsNext);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void SetCurrentSinger_LastRoundWithFloatCurrentToTop_NextHighlightSkipsSungSinger()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob", HasSungInLastRound = true };
        var carol = new Singer { Name = "Carol" };
        var singers = new List<Singer> { alice, bob, carol };

        RotationHelpers.SetCurrentSinger(singers, alice, floatCurrentToTop: true, isLastRound: true);

        Assert.True(alice.IsCurrent);
        Assert.False(bob.IsNext);
        Assert.True(carol.IsNext);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_WithFloatCurrentToTop_AdvancesAndFloatsNextToTop()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { alice, bob, carol };

        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: true);

        // After finished, Alice moves to end of active queue, Bob becomes current and floats to index 0
        Assert.Equal(bob, list[0]);
        Assert.True(bob.IsCurrent);
        Assert.Equal(alice, list[2]);
        Assert.False(alice.IsCurrent);
        Assert.True(alice.IsRotationStart);
    }

    [Fact]
    public void HandleSingerRetiredOrRemoved_MovesFlagToNextActiveSinger()
    {
        var alice = new Singer { Name = "Alice", IsRotationStart = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { alice, bob, carol };

        RotationHelpers.HandleSingerRetiredOrRemoved(list, alice);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
        Assert.False(carol.IsRotationStart);
    }

    [Fact]
    public void HandleSingerRetiredOrRemoved_SkipsInactiveAndPausedSingers()
    {
        var alice = new Singer { Name = "Alice", IsRotationStart = true };
        var bob = Inactive("Bob");
        var carol = Paused("Carol");
        var dave = new Singer { Name = "Dave" };
        var list = new List<Singer> { alice, bob, carol, dave };

        RotationHelpers.HandleSingerRetiredOrRemoved(list, alice);

        Assert.False(alice.IsRotationStart);
        Assert.False(bob.IsRotationStart);
        Assert.False(carol.IsRotationStart);
        Assert.True(dave.IsRotationStart);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_LastRound_SkipsSungSingers_SingerModel()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob", HasSungInLastRound = true };
        var charlie = new Singer { Name = "Charlie" };

        var list = new List<Singer> { alice, bob, charlie };

        alice.HasSungInLastRound = true;
        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: false, isLastRound: true);

        Assert.False(alice.IsCurrent);
        Assert.False(bob.IsCurrent);
        Assert.True(charlie.IsCurrent);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_LastRound_WhenAllSingersHaveSung_SetsNoCurrent_SingerModel()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob", HasSungInLastRound = true };

        var list = new List<Singer> { alice, bob };

        alice.HasSungInLastRound = true;
        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: false, isLastRound: true);

        Assert.False(alice.IsCurrent);
        Assert.False(bob.IsCurrent);
        Assert.Null(RotationHelpers.GetCurrentSinger(list));
    }

    [Fact]
    public void GetNextActiveSingers_LastRound_ExcludesSungPerformers_SingerModel()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob", HasSungInLastRound = true };
        var charlie = new Singer { Name = "Charlie" };
        var diana = new Singer { Name = "Diana", HasSungInLastRound = true };
        var eve = new Singer { Name = "Eve" };

        var list = new List<Singer> { alice, bob, charlie, diana, eve };

        var nextActive = RotationHelpers.GetNextActiveSingers(list, alice, 5, isLastRound: true);

        Assert.Equal(2, nextActive.Count);
        Assert.Equal("Charlie", nextActive[0].Name);
        Assert.Equal("Eve", nextActive[1].Name);
    }

    [Fact]
    public void RecalculateEstimatedWaits_UsesKnownDurationsAndFallsBackForUnknown_SingerModel()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 200 };
        var bob = new Singer { Name = "Bob", EstimatedPerformanceSeconds = 100 };
        var charlie = new Singer { Name = "Charlie" }; // unknown duration -> falls back to 300s

        var list = new List<Singer> { alice, bob, charlie };

        RotationHelpers.RecalculateEstimatedWaits(list);

        Assert.Equal(0, alice.EstimatedWaitMinutes);
        // Bob's wait = Alice's 200s ahead of him, rounded to whole minutes (3.33 -> 3).
        Assert.Equal(3, bob.EstimatedWaitMinutes);
        // Charlie's wait = Alice's 200s + Bob's 100s = 300s = 5 minutes.
        Assert.Equal(5, charlie.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_NoCurrentSinger_ClearsAllWaits_SingerModel()
    {
        var alice = new Singer { Name = "Alice", EstimatedWaitMinutes = 4 };
        var bob = new Singer { Name = "Bob", EstimatedWaitMinutes = 8 };
        var list = new List<Singer> { alice, bob };

        RotationHelpers.RecalculateEstimatedWaits(list);

        Assert.Equal(0, alice.EstimatedWaitMinutes);
        Assert.Equal(0, bob.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_SkipsPausedSinger_AndDoesNotCountTheirTime_SingerModel()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var bob = Paused("Bob");
        bob.EstimatedWaitMinutes = 7; // stale value from before being paused
        var charlie = new Singer { Name = "Charlie", EstimatedPerformanceSeconds = 300 };

        var list = new List<Singer> { alice, bob, charlie };

        RotationHelpers.RecalculateEstimatedWaits(list);

        Assert.Equal(0, bob.EstimatedWaitMinutes);
        // Only Alice's 300s counts ahead of Charlie - Bob is paused and skipped entirely.
        Assert.Equal(5, charlie.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_UsesDjConfiguredDefaultForUnknownDuration_SingerModel()
    {
        // The DJ-configurable "default song length" (Settings page) overrides the constant
        // fallback used when a caller doesn't pass one - proven here with a value distinct from
        // both the old (300s) and new (285s) built-in constants.
        var alice = new Singer { Name = "Alice", IsCurrent = true }; // unknown duration
        var bob = new Singer { Name = "Bob" };

        var list = new List<Singer> { alice, bob };

        RotationHelpers.RecalculateEstimatedWaits(list, defaultEstimatedPerformanceSeconds: 240.0); // 4 min

        Assert.Equal(0, alice.EstimatedWaitMinutes);
        Assert.Equal(4, bob.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_DefaultConstant_Is285Seconds_SingerModel()
    {
        // 4.75 minutes - closer to a typical song's actual runtime than the old flat 5 minutes.
        Assert.Equal(285.0, RotationHelpers.DefaultEstimatedPerformanceSeconds);
    }

    [Fact]
    public void RecalculateEstimatedWaits_LastRound_ExcludesSungPerformers_SingerModel()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var bob = new Singer { Name = "Bob", HasSungInLastRound = true, EstimatedPerformanceSeconds = 300 };
        var charlie = new Singer { Name = "Charlie", EstimatedPerformanceSeconds = 300 };

        var list = new List<Singer> { alice, bob, charlie };

        RotationHelpers.RecalculateEstimatedWaits(list, isLastRound: true);

        Assert.Equal(0, bob.EstimatedWaitMinutes);
        // Bob already sang this round and is skipped, so only Alice's 300s counts ahead of Charlie.
        Assert.Equal(5, charlie.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_DisabledByDj_ClearsEveryoneToZero_SingerModel()
    {
        // The DJ can turn wait-time badges off entirely; every display already hides the badge
        // when EstimatedWaitMinutes is 0, so disabling just needs to clear everyone to 0.
        var alice = new Singer { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var bob = new Singer { Name = "Bob", EstimatedWaitMinutes = 7 }; // stale value from before being disabled
        var list = new List<Singer> { alice, bob };

        RotationHelpers.RecalculateEstimatedWaits(list, enabled: false);

        Assert.Equal(0, alice.EstimatedWaitMinutes);
        Assert.Equal(0, bob.EstimatedWaitMinutes);
    }

    [Fact]
    public void LinkSingers_SetsMutualLinkAndSnapsThemAdjacent_SingerModel()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { alice, carol, bob };

        RotationHelpers.LinkSingers(list, alice, bob);

        Assert.Equal(bob.Id, alice.LinkedSingerId);
        Assert.Equal(alice.Id, bob.LinkedSingerId);
        Assert.True(alice.IsLinked);
        Assert.True(bob.IsLinked);
        // Bob (originally after Carol) should have been pulled up to sit right after Alice.
        Assert.Equal(1, list.IndexOf(bob));
    }

    [Fact]
    public void LinkSingers_ReLinkingBreaksAnyPriorLinkOnEitherSide_SingerModel()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { alice, bob, carol };

        RotationHelpers.LinkSingers(list, alice, bob);
        RotationHelpers.LinkSingers(list, alice, carol);

        Assert.False(bob.IsLinked);
        Assert.Equal(carol.Id, alice.LinkedSingerId);
        Assert.Equal(alice.Id, carol.LinkedSingerId);
    }

    [Fact]
    public void UnlinkSinger_ClearsBothSides_SingerModel()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var list = new List<Singer> { alice, bob };

        RotationHelpers.LinkSingers(list, alice, bob);
        RotationHelpers.UnlinkSinger(list, alice);

        Assert.False(alice.IsLinked);
        Assert.False(bob.IsLinked);
    }

    [Fact]
    public void EnforceLinkedAdjacency_PullsPartnerForwardWhenSingerLandsBetweenThem_SingerModel()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var list = new List<Singer> { alice, bob };
        RotationHelpers.LinkSingers(list, alice, bob);

        // A third singer gets inserted directly between the linked pair (e.g. a new patron signup).
        var charlie = new Singer { Name = "Charlie" };
        list.Insert(1, charlie);
        Assert.Equal(["Alice", "Charlie", "Bob"], list.Select(s => s.Name));

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Alice", "Bob", "Charlie"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_PullsPartnerBackwardWhenSingerLandsBetweenThem_SingerModel()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var list = new List<Singer> { alice, bob };
        RotationHelpers.LinkSingers(list, alice, bob);

        var charlie = new Singer { Name = "Charlie" };
        list.Insert(1, charlie);
        Assert.Equal(["Alice", "Charlie", "Bob"], list.Select(s => s.Name));

        // Fix from Bob's perspective this time (mirrors whichever half of the pair the caller
        // happens to scan first) - same end state either way.
        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(1, list.IndexOf(bob) - list.IndexOf(alice));
    }

    [Fact]
    public void EnforceLinkedAdjacency_NoOpWhenAlreadyAdjacent_SingerModel()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { alice, bob, carol };
        RotationHelpers.LinkSingers(list, alice, bob);

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Alice", "Bob", "Carol"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_StillEnforcedWhenPartnerIsPaused_SingerModel()
    {
        // A paused linked singer keeps its place and is just skipped over - it does NOT exempt the
        // pair from staying adjacent.
        var alice = new Singer { Name = "Alice" };
        var bob = Paused("Bob");
        var list = new List<Singer> { alice, bob };
        RotationHelpers.LinkSingers(list, alice, bob);

        var charlie = new Singer { Name = "Charlie" };
        list.Insert(1, charlie);

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Alice", "Bob", "Charlie"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_DoesNotPullAnInactivePartnerBack_SingerModel()
    {
        // Marking one half of a pair inactive ("out for the night") is different from pausing -
        // the still-active partner should NOT be forced to relocate next to a retired singer.
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var list = new List<Singer> { alice, bob };
        RotationHelpers.LinkSingers(list, alice, bob);

        var charlie = new Singer { Name = "Charlie" };
        list.Insert(1, charlie);
        bob.IsInactive = true;

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Alice", "Charlie", "Bob"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_DoesNotPullBackWhilePartnerIsCurrent_SingerModel()
    {
        // A linked pair is *expected* to separate when one finishes and the other (promoted to
        // perform next) is now IsCurrent - that's them performing back-to-back, the whole point of
        // linking them. Dragging the finished singer back up would undo that.
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob", IsCurrent = true };
        var carol = new Singer { Name = "Carol" };
        var list = new List<Singer> { bob, carol, alice }; // Alice floated to the bottom after finishing
        RotationHelpers.LinkSingers(list, alice, bob); // still linked, just not adjacent right now

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Bob", "Carol", "Alice"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_ReunitesPairOnceNeitherIsCurrentAnymore_SingerModel()
    {
        // Once both halves of a pair have had their turn (neither is current anymore), the pair is
        // no longer exempt - Linked Singers stays linked all night, so they get pulled back together
        // for their next joint turn instead of needing to be manually re-linked.
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol", IsCurrent = true };
        var list = new List<Singer> { carol, bob, alice };
        RotationHelpers.LinkSingers(list, alice, bob);

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(1, Math.Abs(list.IndexOf(alice) - list.IndexOf(bob)));
    }

    [Fact]
    public void MoveSingerUp_JumpsPastLinkedPair_WhenPushedFromBelow_SingerModel()
    {
        var s1 = new Singer { Name = "Singer1" };
        var s2 = new Singer { Name = "Singer2" };
        var s3 = new Singer { Name = "Singer3" };
        var s4 = new Singer { Name = "Singer4" };
        var s5 = new Singer { Name = "Singer5" };
        var s6 = new Singer { Name = "Singer6" };
        var s7 = new Singer { Name = "Singer7" };
        var list = new List<Singer> { s1, s2, s3, s4, s5, s6, s7 };

        RotationHelpers.LinkSingers(list, s4, s5);

        bool moved = RotationHelpers.MoveSingerUp(list, s6);

        Assert.True(moved);
        Assert.Equal(["Singer1", "Singer2", "Singer3", "Singer6", "Singer4", "Singer5", "Singer7"], list.Select(s => s.Name));
        Assert.Equal(1, Math.Abs(list.IndexOf(s4) - list.IndexOf(s5)));
    }

    [Fact]
    public void MoveSingerDown_JumpsPastLinkedPair_WhenPushedFromAbove_SingerModel()
    {
        var s1 = new Singer { Name = "Singer1" };
        var s2 = new Singer { Name = "Singer2" };
        var s3 = new Singer { Name = "Singer3" };
        var s4 = new Singer { Name = "Singer4" };
        var s5 = new Singer { Name = "Singer5" };
        var s6 = new Singer { Name = "Singer6" };
        var s7 = new Singer { Name = "Singer7" };
        var list = new List<Singer> { s1, s2, s3, s4, s5, s6, s7 };

        RotationHelpers.LinkSingers(list, s4, s5);

        bool moved = RotationHelpers.MoveSingerDown(list, s3);

        Assert.True(moved);
        Assert.Equal(["Singer1", "Singer2", "Singer4", "Singer5", "Singer3", "Singer6", "Singer7"], list.Select(s => s.Name));
        Assert.Equal(1, Math.Abs(list.IndexOf(s4) - list.IndexOf(s5)));
    }

    [Fact]
    public void UpdateNextSingerHighlight_SkipsSkippedSingers()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = Skipped("Bob");
        var carol = Active("Carol");
        var singers = new List<Singer> { alice, bob, carol };

        RotationHelpers.UpdateNextSingerHighlight(singers);

        Assert.False(bob.IsNext);
        Assert.True(carol.IsNext);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_BypassesSkippedSinger_NonFloat()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = Skipped("Bob");
        var carol = Active("Carol");
        var singers = new List<Singer> { alice, bob, carol };

        RotationHelpers.AdvanceRotationAfterFinished(singers, alice, floatCurrentToTop: false);

        Assert.False(alice.IsCurrent);
        Assert.False(bob.IsCurrent);
        Assert.True(carol.IsCurrent);
        // Bob retains place in rotation and remains skipped for this round
        Assert.True(bob.IsSkipped);
        Assert.Equal("Bob", singers[1].Name);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_BypassesSkippedSinger_FloatMode()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = Skipped("Bob");
        var carol = Active("Carol");
        var singers = new List<Singer> { alice, bob, carol };

        RotationHelpers.AdvanceRotationAfterFinished(singers, alice, floatCurrentToTop: true);

        // Bob was bypassed, Carol becomes current
        Assert.True(carol.IsCurrent);
        Assert.False(alice.IsCurrent);
        Assert.False(bob.IsCurrent);
        // Bob is still skipped and stays in queue
        Assert.True(bob.IsSkipped);
        Assert.Contains(bob, singers);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_ClearsSkippedOnRoundRollover()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = Skipped("Bob");
        var carol = Active("Carol");
        var singers = new List<Singer> { alice, bob, carol };

        // Advance past Alice: Bob skipped -> Carol becomes current
        RotationHelpers.AdvanceRotationAfterFinished(singers, alice, floatCurrentToTop: false);
        Assert.True(carol.IsCurrent);
        Assert.True(bob.IsSkipped);

        // Carol finishes: round wraps back to Alice (the RotationStart anchor)
        RotationHelpers.AdvanceRotationAfterFinished(singers, carol, floatCurrentToTop: false);
        Assert.True(alice.IsCurrent);
        // Bob's IsSkipped should automatically be cleared on round rollover!
        Assert.False(bob.IsSkipped);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_AnchorSingerSkippedAtBeginningOfShow_RestoredAndSingsWhenRoundCompletes_FloatMode()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = Active("Bob");
        var carol = Active("Carol");
        var dave = Active("Dave");
        var singers = new List<Singer> { alice, bob, carol, dave };

        // 1. Anchor singer (Alice) is skipped at the beginning of the show
        alice.IsSkipped = true;
        RotationHelpers.AdvanceRotationAfterFinished(singers, alice, floatCurrentToTop: true);

        // Bob becomes current, Alice moves to bottom of active queue and remains skipped for Round 1
        Assert.True(bob.IsCurrent);
        Assert.Same(bob, singers[0]);
        Assert.True(alice.IsSkipped);
        Assert.Same(alice, singers[3]);

        // 2. Bob finishes -> Carol becomes current
        RotationHelpers.AdvanceRotationAfterFinished(singers, bob, floatCurrentToTop: true);
        Assert.True(carol.IsCurrent);
        Assert.Same(carol, singers[0]);
        Assert.True(alice.IsSkipped);

        // 3. Carol finishes -> Dave becomes current
        RotationHelpers.AdvanceRotationAfterFinished(singers, carol, floatCurrentToTop: true);
        Assert.True(dave.IsCurrent);
        Assert.Same(dave, singers[0]);
        Assert.True(alice.IsSkipped);

        // While Dave is singing, Alice (the anchor) is next on deck because the round will complete
        Assert.True(alice.IsNext);

        // 4. Dave (last singer in rotation) finishes: the rotation completed!
        // The anchor must NOT be moved to the bottom; Alice's IsSkipped must be cleared and Alice must be allowed to sing!
        RotationHelpers.AdvanceRotationAfterFinished(singers, dave, floatCurrentToTop: true);

        Assert.True(alice.IsCurrent);
        Assert.Same(alice, singers[0]);
        Assert.False(alice.IsSkipped);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_AnchorSingerSkippedAtBeginningOfShow_RestoredAndSingsWhenRoundCompletes_NonFloatMode()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = Active("Bob");
        var carol = Active("Carol");
        var dave = Active("Dave");
        var singers = new List<Singer> { alice, bob, carol, dave };

        // 1. Anchor singer (Alice) is skipped at the beginning of the show
        alice.IsSkipped = true;
        RotationHelpers.AdvanceRotationAfterFinished(singers, alice, floatCurrentToTop: false);

        // Bob becomes current, Alice remains skipped for Round 1
        Assert.True(bob.IsCurrent);
        Assert.True(alice.IsSkipped);

        // 2. Bob finishes -> Carol becomes current
        RotationHelpers.AdvanceRotationAfterFinished(singers, bob, floatCurrentToTop: false);
        Assert.True(carol.IsCurrent);
        Assert.True(alice.IsSkipped);

        // 3. Carol finishes -> Dave becomes current
        RotationHelpers.AdvanceRotationAfterFinished(singers, carol, floatCurrentToTop: false);
        Assert.True(dave.IsCurrent);
        Assert.True(alice.IsSkipped);

        // While Dave is singing, Alice (the anchor) is next on deck because the round will complete
        Assert.True(alice.IsNext);

        // 4. Dave (last singer in rotation) finishes: the rotation completed!
        // Alice's IsSkipped must be cleared and Alice must become current and allowed to sing!
        RotationHelpers.AdvanceRotationAfterFinished(singers, dave, floatCurrentToTop: false);

        Assert.True(alice.IsCurrent);
        Assert.False(alice.IsSkipped);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void RecalculateEstimatedWaits_ExcludesSkippedSingers()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = Skipped("Bob");
        var carol = Active("Carol");
        var singers = new List<Singer> { alice, bob, carol };

        RotationHelpers.RecalculateEstimatedWaits(singers, defaultEstimatedPerformanceSeconds: 180, enabled: true);

        // Carol only waits for Alice (1 song = 180s = 3 mins), Bob is skipped so he doesn't add wait time
        Assert.Equal(3, carol.EstimatedWaitMinutes);
    }

    [Fact]
    public void ResetSkippedSingers_ClearsFlagOnAllEntries()
    {
        var s1 = Skipped("S1");
        var s2 = Active("S2");
        var s3 = Skipped("S3");
        var singers = new List<Singer> { s1, s2, s3 };

        RotationHelpers.ResetSkippedSingers(singers);

        Assert.False(s1.IsSkipped);
        Assert.False(s2.IsSkipped);
        Assert.False(s3.IsSkipped);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AdvanceRotationAfterFinished_DisplacedSingerFinishedAfterSpecialPromoted_KeepsSpecialCurrent(bool floatToTop)
    {
        // #1 finished singing but wasn't marked done; a Special singer was added (taking over as current),
        // then #1 is marked finished. The Special singer must stay current and #2 must stay Next.
        var one = new Singer { Name = "One", IsCurrent = true, IsRotationStart = true };
        var two = Active("Two");
        var special = Special("Special");
        var singers = new List<Singer> { one, two };

        RotationHelpers.InsertNewSinger(singers, special);
        Assert.True(special.IsCurrent);
        Assert.True(one.IsNext);

        RotationHelpers.AdvanceRotationAfterFinished(singers, one, floatCurrentToTop: floatToTop);

        Assert.True(special.IsCurrent);
        Assert.Same(special, singers[0]);
        Assert.False(two.IsCurrent);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_SpecialSinger_BecomesInactiveAndResumesPreservedNext()
    {
        // Setup: Bob was currently singing, Carol was next.
        // Special guest Dave is inserted for one performance.
        var bob = new Singer { Name = "Bob", IsCurrent = true, IsRotationStart = true };
        var carol = Active("Carol");
        var dave = Special("Dave");
        var singers = new List<Singer> { bob, carol, dave };

        // Dave is set as current (displacing Bob as Next)
        RotationHelpers.SetCurrentSinger(singers, dave);
        Assert.True(dave.IsCurrent);
        Assert.True(dave.IsSpecial);
        Assert.True(bob.IsNext);

        // Dave finishes his special performance
        RotationHelpers.AdvanceRotationAfterFinished(singers, dave, floatCurrentToTop: false);

        // Dave is automatically marked inactive
        Assert.True(dave.IsInactive);
        Assert.False(dave.IsCurrent);

        // One-time Special status is cleared so a later reactivation isn't still Special
        Assert.False(dave.IsSpecial);

        // Rotation resumes with the preserved Next singer (Bob)
        Assert.True(bob.IsCurrent);
        Assert.False(bob.IsNext);
        Assert.True(carol.IsNext);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_SpecialSinger_FloatToTop_MovesToInactiveSection()
    {
        var alice = new Singer { Name = "Alice", IsRotationStart = true };
        var specialGuest = new Singer { Name = "Special Guest", IsSpecial = true, IsCurrent = true };
        var bob = Active("Bob");
        var singers = new List<Singer> { specialGuest, alice, bob };

        // Advance past special guest in floating mode
        RotationHelpers.AdvanceRotationAfterFinished(singers, specialGuest, floatCurrentToTop: true);

        // Special guest is marked inactive and placed at the end
        Assert.True(specialGuest.IsInactive);
        Assert.False(specialGuest.IsCurrent);
        Assert.Equal(specialGuest, singers.Last());

        // Alice (the next active singer) is floated to index 0 and marked current
        Assert.Equal(alice, singers[0]);
        Assert.True(alice.IsCurrent);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void EnsureRotationStartFlag_SkipsSpecialSingers()
    {
        var special = Special("Guest Star");
        var alice = Active("Alice");
        var bob = Active("Bob");
        var singers = new List<Singer> { special, alice, bob };

        // Call EnsureRotationStartFlag when no one has it
        RotationHelpers.EnsureRotationStartFlag(singers);

        // Special guest should NOT receive the anchor; Alice should
        Assert.False(special.IsRotationStart);
        Assert.True(alice.IsRotationStart);
    }

    [Fact]
    public void InsertNewSinger_SpecialSinger_PlacedAtTopOfListAndMadeCurrent()
    {
        var bob = new Singer { Name = "Bob", IsCurrent = true, IsRotationStart = true };
        var carol = Active("Carol");
        var dave = Special("Dave");
        var singers = new List<Singer> { bob, carol };

        // Insert new special singer into active rotation
        RotationHelpers.InsertNewSinger(singers, dave);

        // Dave should be at index 0 and marked Current
        Assert.Equal(dave, singers[0]);
        Assert.True(dave.IsCurrent);
        Assert.True(dave.IsSpecial);

        // Bob (previous current) should now be Next
        Assert.True(bob.IsNext);
        Assert.False(carol.IsNext);

        // Dave finishes his performance
        RotationHelpers.AdvanceRotationAfterFinished(singers, dave, floatCurrentToTop: false);

        // Dave becomes inactive
        Assert.True(dave.IsInactive);
        Assert.False(dave.IsCurrent);

        // Bob resumes as Current, Carol becomes Next
        Assert.True(bob.IsCurrent);
        Assert.True(carol.IsNext);
    }

    [Fact]
    public void InsertNewSinger_SpecialSinger_EmptyList_PlacedAtTopAndMadeCurrent()
    {
        var dave = Special("Dave");
        var singers = new List<Singer>();

        RotationHelpers.InsertNewSinger(singers, dave);

        Assert.Single(singers);
        Assert.Equal(dave, singers[0]);
        Assert.True(dave.IsCurrent);
        Assert.True(dave.IsSpecial);
    }

    [Fact]
    public void PromoteSpecialSingerToCurrent_ExistingSinger_MovesToTopAndBecomesCurrent()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = Active("Bob");
        var dave = Active("Dave");
        var singers = new List<Singer> { alice, bob, dave };

        // Promote Dave to special singer
        RotationHelpers.PromoteSpecialSingerToCurrent(singers, dave);

        // Dave should now be at index 0 and Current
        Assert.Equal(dave, singers[0]);
        Assert.True(dave.IsCurrent);
        Assert.True(dave.IsSpecial);

        // Alice (previous current) should be Next
        Assert.True(alice.IsNext);
        Assert.False(bob.IsNext);
    }

    [Fact]
    public void CalculateRoundEstimation_StandardRotation_CalculatesRemainingAndDurationCorrectly()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, IsRotationStart = true, EstimatedPerformanceSeconds = 300 };
        var bob = new Singer { Name = "Bob", EstimatedPerformanceSeconds = 300 };
        var carol = new Singer { Name = "Carol", EstimatedPerformanceSeconds = 300 };
        var dave = new Singer { Name = "Dave", EstimatedPerformanceSeconds = 300 };
        var singers = new List<Singer> { alice, bob, carol, dave };

        var now = new DateTime(2026, 9, 21, 20, 0, 0);
        var result = RotationHelpers.CalculateRoundEstimation(singers, isLastRound: false, defaultEstimatedPerformanceSeconds: 300, now: now);

        Assert.Equal(4, result.PerformersRemaining);
        Assert.Equal(1200, result.RemainingSeconds);
        Assert.Equal(1200, result.FullRoundSeconds);
        Assert.Equal(20, result.RemainingMinutes);
        Assert.Equal(20, result.FullRoundMinutes);
        Assert.Equal(new DateTime(2026, 9, 21, 20, 20, 0), result.EstimatedCompletionTime);
        Assert.Contains("4 singers left", result.SummaryText);
        Assert.Contains("~20m", result.SummaryText);
        Assert.Contains("ends ~8:20 PM", result.SummaryText);
        Assert.Contains("Full round: ~20m", result.SummaryText);
    }

    [Fact]
    public void CalculateRoundEstimation_MidRound_CalculatesOnlyRemainingUntilAnchor()
    {
        var alice = new Singer { Name = "Alice", IsRotationStart = true, EstimatedPerformanceSeconds = 300 };
        var bob = new Singer { Name = "Bob", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var carol = new Singer { Name = "Carol", EstimatedPerformanceSeconds = 300 };
        var dave = new Singer { Name = "Dave", EstimatedPerformanceSeconds = 300 };
        var singers = new List<Singer> { alice, bob, carol, dave };

        var now = new DateTime(2026, 9, 21, 20, 0, 0);
        var result = RotationHelpers.CalculateRoundEstimation(singers, isLastRound: false, defaultEstimatedPerformanceSeconds: 300, now: now);

        // Bob, Carol, Dave remaining until round loops back to Alice
        Assert.Equal(3, result.PerformersRemaining);
        Assert.Equal(900, result.RemainingSeconds);
        Assert.Equal(1200, result.FullRoundSeconds);
        Assert.Equal(15, result.RemainingMinutes);
        Assert.Equal(20, result.FullRoundMinutes);
        Assert.Equal(new DateTime(2026, 9, 21, 20, 15, 0), result.EstimatedCompletionTime);
        Assert.Contains("3 singers left", result.SummaryText);
    }

    [Fact]
    public void CalculateRoundEstimation_WrappedRound_WhenCurrentAfterAnchor()
    {
        // Anchor is Bob (index 1), Current is Dave (index 3).
        // Remaining until anchor: Dave (index 3), Alice (index 0).
        var alice = new Singer { Name = "Alice", EstimatedPerformanceSeconds = 300 };
        var bob = new Singer { Name = "Bob", IsRotationStart = true, EstimatedPerformanceSeconds = 300 };
        var carol = new Singer { Name = "Carol", EstimatedPerformanceSeconds = 300 };
        var dave = new Singer { Name = "Dave", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var singers = new List<Singer> { alice, bob, carol, dave };

        var now = new DateTime(2026, 9, 21, 20, 0, 0);
        var result = RotationHelpers.CalculateRoundEstimation(singers, isLastRound: false, defaultEstimatedPerformanceSeconds: 300, now: now);

        Assert.Equal(2, result.PerformersRemaining);
        Assert.Equal(600, result.RemainingSeconds);
        Assert.Equal(10, result.RemainingMinutes);
        Assert.Equal(new DateTime(2026, 9, 21, 20, 10, 0), result.EstimatedCompletionTime);
    }

    [Fact]
    public void CalculateRoundEstimation_ExcludesPausedSkippedInactiveAndMusic()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, IsRotationStart = true, EstimatedPerformanceSeconds = 300 };
        var bob = new Singer { Name = "Bob", IsPaused = true, EstimatedPerformanceSeconds = 300 };
        var carol = new Singer { Name = "Music Track", IsMusic = true, EstimatedPerformanceSeconds = 300 };
        var dave = new Singer { Name = "Dave", EstimatedPerformanceSeconds = 300 };
        var eve = new Singer { Name = "Eve", IsInactive = true, EstimatedPerformanceSeconds = 300 };
        var singers = new List<Singer> { alice, bob, carol, dave, eve };

        var now = new DateTime(2026, 9, 21, 20, 0, 0);
        var result = RotationHelpers.CalculateRoundEstimation(singers, isLastRound: false, defaultEstimatedPerformanceSeconds: 300, now: now);

        // Only Alice and Dave should count
        Assert.Equal(2, result.PerformersRemaining);
        Assert.Equal(600, result.RemainingSeconds);
        Assert.Equal(600, result.FullRoundSeconds);
    }

    [Fact]
    public void CalculateRoundEstimation_LastRound_ConsidersHasSungInLastRound()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, HasSungInLastRound = false, EstimatedPerformanceSeconds = 300 };
        var bob = new Singer { Name = "Bob", HasSungInLastRound = true, EstimatedPerformanceSeconds = 300 };
        var carol = new Singer { Name = "Carol", HasSungInLastRound = false, EstimatedPerformanceSeconds = 300 };
        var dave = new Singer { Name = "Dave", HasSungInLastRound = false, EstimatedPerformanceSeconds = 300 };
        var singers = new List<Singer> { alice, bob, carol, dave };

        var now = new DateTime(2026, 9, 21, 20, 0, 0);
        var result = RotationHelpers.CalculateRoundEstimation(singers, isLastRound: true, defaultEstimatedPerformanceSeconds: 300, now: now);

        // Bob has already sung in the last round, so 3 remain: Alice, Carol, Dave
        Assert.Equal(3, result.PerformersRemaining);
        Assert.Equal(900, result.RemainingSeconds);
        Assert.Equal(15, result.RemainingMinutes);
        Assert.Contains("3 singers left", result.SummaryText);
        Assert.Contains("Last Round", result.SummaryText);
    }

    [Fact]
    public void CalculateRoundEstimation_EmptyOrAllInactive_ReturnsZeroNotice()
    {
        var singers = new List<Singer>();
        var result = RotationHelpers.CalculateRoundEstimation(singers, isLastRound: false, defaultEstimatedPerformanceSeconds: 300);

        Assert.Equal(0, result.PerformersRemaining);
        Assert.Equal(0, result.RemainingSeconds);
        Assert.Equal(0, result.FullRoundSeconds);
        Assert.Contains("No performers", result.SummaryText);
    }

    [Fact]
    public void RecalculateNextSinger_LastRound_ClearingFinishedFlagRestoresSingerAsNext()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob", HasSungInLastRound = true }; // Accidental finish
        var carol = new Singer { Name = "Carol", HasSungInLastRound = false };
        var singers = new List<Singer> { alice, bob, carol };

        // While Bob is marked finished, Carol is next
        RotationHelpers.UpdateNextSingerHighlight(singers, isLastRound: true);
        Assert.False(bob.IsNext);
        Assert.True(carol.IsNext);

        // Clear Bob's accidental last-round done flag
        bob.HasSungInLastRound = false;
        RotationHelpers.UpdateNextSingerHighlight(singers, isLastRound: true);

        // Bob is immediately after Alice and now eligible again, so Bob becomes next
        Assert.True(bob.IsNext);
        Assert.False(carol.IsNext);
    }

    [Fact]
    public void RecalculateEstimatedWaits_LastRound_ClearingFinishedFlagRestoresEstimatedWait()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var bob = new Singer { Name = "Bob", HasSungInLastRound = true, EstimatedPerformanceSeconds = 300 };
        var singers = new List<Singer> { alice, bob };

        RotationHelpers.RecalculateEstimatedWaits(singers, isLastRound: true, defaultEstimatedPerformanceSeconds: 300, enabled: true);
        Assert.Equal(0, bob.EstimatedWaitMinutes); // marked done in last round, so wait is 0

        // Clear accidental done flag
        bob.HasSungInLastRound = false;
        RotationHelpers.RecalculateEstimatedWaits(singers, isLastRound: true, defaultEstimatedPerformanceSeconds: 300, enabled: true);
        Assert.True(bob.EstimatedWaitMinutes > 0);
    }

    [Fact]
    public void MoveSingerToTop_NoCurrentSinger_MovesSingerToIndex0()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var singers = new List<Singer> { alice, bob, carol };

        bool result = RotationHelpers.MoveSingerToTop(singers, carol);

        Assert.True(result);
        Assert.Equal(carol, singers[0]);
        Assert.Equal(alice, singers[1]);
        Assert.Equal(bob, singers[2]);
    }

    [Fact]
    public void MoveSingerToTop_WithCurrentSingerAtTop_MovesSingerToIndex1AndMarksAsNext()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob", IsNext = true };
        var carol = new Singer { Name = "Carol" };
        var singers = new List<Singer> { alice, bob, carol };

        bool result = RotationHelpers.MoveSingerToTop(singers, carol, floatCurrentToTop: true);

        Assert.True(result);
        Assert.Equal(alice, singers[0]);
        Assert.Equal(carol, singers[1]);
        Assert.Equal(bob, singers[2]);
        Assert.True(alice.IsCurrent);
        Assert.True(carol.IsNext);
        Assert.False(bob.IsNext);
    }

    [Fact]
    public void MoveSingerToTop_DoesNotChangeAnchorSinger()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob", IsRotationStart = true }; // Bob is the anchor
        var carol = new Singer { Name = "Carol" };
        var david = new Singer { Name = "David" };
        var singers = new List<Singer> { alice, bob, carol, david };

        bool result = RotationHelpers.MoveSingerToTop(singers, david, floatCurrentToTop: true);

        Assert.True(result);
        Assert.Equal(david, singers[1]);
        // Anchor singer MUST remain Bob and NOT change
        Assert.True(bob.IsRotationStart);
        Assert.False(david.IsRotationStart);
        Assert.False(alice.IsRotationStart);
        Assert.False(carol.IsRotationStart);
    }

    [Fact]
    public void MoveSingerToTop_SkippedSinger_ClearsSkippedFlagAndRestoresToRotation()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol", IsSkipped = true };
        var singers = new List<Singer> { alice, bob, carol };

        bool result = RotationHelpers.MoveSingerToTop(singers, carol, floatCurrentToTop: true);

        Assert.True(result);
        Assert.False(carol.IsSkipped);
        Assert.Equal(carol, singers[1]);
        Assert.True(carol.IsNext);
    }

    [Fact]
    public void MoveSingerToTop_WhenAnchorSingerItselfIsMoved_RetainsAnchorFlag()
    {
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol", IsRotationStart = true };
        var singers = new List<Singer> { alice, bob, carol };

        bool result = RotationHelpers.MoveSingerToTop(singers, carol, floatCurrentToTop: true);

        Assert.True(result);
        Assert.Equal(carol, singers[1]);
        Assert.True(carol.IsRotationStart);
        Assert.False(alice.IsRotationStart);
        Assert.False(bob.IsRotationStart);
    }

    [Fact]
    public void MoveSingerToTop_LinkedPartner_PreservesAdjacency()
    {
        var carolId = Guid.NewGuid();
        var daveId = Guid.NewGuid();
        var alice = new Singer { Name = "Alice", Id = Guid.NewGuid(), IsCurrent = true };
        var bob = new Singer { Name = "Bob", Id = Guid.NewGuid() };
        var carol = new Singer { Name = "Carol", Id = carolId, LinkedSingerId = daveId };
        var dave = new Singer { Name = "Dave", Id = daveId, LinkedSingerId = carolId };
        var singers = new List<Singer> { alice, bob, carol, dave };

        bool result = RotationHelpers.MoveSingerToTop(singers, carol, floatCurrentToTop: true);

        Assert.True(result);
        Assert.Equal(alice, singers[0]);
        Assert.Equal(carol, singers[1]);
        Assert.Equal(dave, singers[2]); // Dave pulled adjacent right after Carol
        Assert.Equal(bob, singers[3]);
    }

    [Fact]
    public void MoveSingerToIndex_DraggingLinkedSingerDownward_MovesEntirePairDown()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var dave = new Singer { Name = "Dave" };
        var eve = new Singer { Name = "Eve" };
        var list = new List<Singer> { alice, bob, carol, dave, eve };

        RotationHelpers.LinkSingers(list, alice, bob);

        // Drag leading partner (Alice) down to index 3
        bool moved = RotationHelpers.MoveSingerToIndex(list, alice, 3);

        Assert.True(moved);
        Assert.Equal(["Carol", "Dave", "Alice", "Bob", "Eve"], list.Select(s => s.Name));
    }

    [Fact]
    public void MoveSingerToIndex_DraggingTrailingLinkedPartnerDownward_MovesEntirePairDown()
    {
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var carol = new Singer { Name = "Carol" };
        var dave = new Singer { Name = "Dave" };
        var eve = new Singer { Name = "Eve" };
        var list = new List<Singer> { alice, bob, carol, dave, eve };

        RotationHelpers.LinkSingers(list, alice, bob);

        // Drag trailing partner (Bob) down to index 3
        bool moved = RotationHelpers.MoveSingerToIndex(list, bob, 3);

        Assert.True(moved);
        Assert.Equal(["Carol", "Dave", "Alice", "Bob", "Eve"], list.Select(s => s.Name));
    }

    [Fact]
    public void SetCurrentSinger_WithFloatCurrentToTop_BringsLinkedPartnerToIndexOne()
    {
        var carol = new Singer { Name = "Carol", IsCurrent = true };
        var dave = new Singer { Name = "Dave" };
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob" };
        var list = new List<Singer> { carol, dave, alice, bob };

        RotationHelpers.LinkSingers(list, alice, bob);

        RotationHelpers.SetCurrentSinger(list, alice, floatCurrentToTop: true);

        Assert.Equal(["Alice", "Bob", "Carol", "Dave"], list.Select(s => s.Name));
        Assert.True(alice.IsCurrent);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_WithPausedLinkedPartner_DoesNotPullFinishedSingerBackIntoCurrentRound()
    {
        var carol = new Singer { Name = "Carol", IsRotationStart = true };
        var alice = new Singer { Name = "Alice", IsCurrent = true };
        var bob = Paused("Bob");
        var eve = new Singer { Name = "Eve" };
        var list = new List<Singer> { alice, bob, eve, carol };

        RotationHelpers.LinkSingers(list, alice, bob);

        // Alice finishes her performance in FloatCurrentToTop mode while Bob is paused
        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: true);
        RotationHelpers.EnforceLinkedAdjacency(list);

        // Eve becomes current at index 0; Alice and Bob stay together at the bottom after Carol (Anchor)
        Assert.Equal("Eve", list[0].Name);
        Assert.True(eve.IsCurrent);
        Assert.Equal("Carol", list[1].Name);
        Assert.Equal(1, Math.Abs(list.IndexOf(alice) - list.IndexOf(bob)));
        Assert.True(list.IndexOf(alice) > list.IndexOf(carol));
    }

    [Fact]
    public void InsertNewSinger_WhenTrailingLinkedPartnerIsRotationStart_InsertsBeforeEntirePair()
    {
        var carol = new Singer { Name = "Carol", IsCurrent = true };
        var alice = new Singer { Name = "Alice" };
        var bob = new Singer { Name = "Bob", IsRotationStart = true };
        var list = new List<Singer> { carol, alice, bob };

        RotationHelpers.LinkSingers(list, alice, bob);

        var dave = new Singer { Name = "Dave" };
        RotationHelpers.InsertNewSinger(list, dave);
        RotationHelpers.EnforceLinkedAdjacency(list);

        // Dave must sit before the linked pair [Alice, Bob], not pushed after the anchor Bob
        Assert.Equal(["Carol", "Dave", "Alice", "Bob"], list.Select(s => s.Name));
    }

    [Fact]
    public void StepNextSinger_And_StepPreviousSinger_PreserveCyclicOrder_InFloatAndNonFloatModes()
    {
        var s1 = new Singer { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var s2 = new Singer { Name = "Bob" };
        var s3 = new Singer { Name = "Carol" };
        var s4 = new Singer { Name = "Dave" };
        var inactive = Inactive("Retired");
        var list = new List<Singer> { s1, s2, s3, s4, inactive };

        // Float mode: stepping forward rotates active ring cleanly while keeping inactive partition at bottom
        RotationHelpers.StepNextSinger(list, floatCurrentToTop: true);
        Assert.Equal(["Bob", "Carol", "Dave", "Alice", "Retired"], list.Select(s => s.Name));
        Assert.True(s2.IsCurrent);
        Assert.True(s3.IsNext);

        RotationHelpers.StepNextSinger(list, floatCurrentToTop: true);
        Assert.Equal(["Carol", "Dave", "Alice", "Bob", "Retired"], list.Select(s => s.Name));
        Assert.True(s3.IsCurrent);

        // Step backward reverses cleanly
        RotationHelpers.StepPreviousSinger(list, floatCurrentToTop: true);
        Assert.Equal(["Bob", "Carol", "Dave", "Alice", "Retired"], list.Select(s => s.Name));
        Assert.True(s2.IsCurrent);

        // Non-float mode: list order stays fixed while IsCurrent / IsNext step around ring
        RotationHelpers.StepNextSinger(list, floatCurrentToTop: false);
        Assert.Equal(["Bob", "Carol", "Dave", "Alice", "Retired"], list.Select(s => s.Name));
        Assert.True(s3.IsCurrent);
        Assert.True(s4.IsNext);

        RotationHelpers.StepPreviousSinger(list, floatCurrentToTop: false);
        Assert.Equal(["Bob", "Carol", "Dave", "Alice", "Retired"], list.Select(s => s.Name));
        Assert.True(s2.IsCurrent);
        Assert.True(s3.IsNext);
    }

    [Fact]
    public void MoveSingerUpAndDown_WithFloatCurrentToTop_ProtectsCurrentSingerAtIndexZero()
    {
        var s1 = new Singer { Name = "Alice", IsCurrent = true };
        var s2 = new Singer { Name = "Bob" };
        var s3 = new Singer { Name = "Carol" };
        var list = new List<Singer> { s1, s2, s3 };

        Assert.False(RotationHelpers.MoveSingerUp(list, s2, floatCurrentToTop: true));
        Assert.False(RotationHelpers.MoveSingerDown(list, s1, floatCurrentToTop: true));
        Assert.Equal(["Alice", "Bob", "Carol"], list.Select(s => s.Name));

        Assert.True(RotationHelpers.MoveSingerUp(list, s3, floatCurrentToTop: true));
        Assert.Equal(["Alice", "Carol", "Bob"], list.Select(s => s.Name));
    }
}


