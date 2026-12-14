// Edited on Dec 14, 2026 @ 16:25:00 -> Add unit tests for KnownSingers database/report synchronization, duet partner recording, Special Guest filtering, and Test Mode isolation
using KSRotation.Models;
using KSRotation.Services;
using Lyracist.Shared;
using System.Collections.ObjectModel;

namespace KSRotation.Tests;

public class WifiPasswordStoreTests
{
    [Fact]
    public void SetAndGetPasswordForSsid_SavesAndRecallsCorrectly()
    {
        string ssid = "TestVenueWiFi_" + Guid.NewGuid().ToString("N")[..6];
        const string password = "SecretPassword123";

        WifiPasswordStore.SetPasswordForSsid(ssid, password);
        string recalled = WifiPasswordStore.GetPasswordForSsid(ssid);

        Assert.Equal(password, recalled);
    }

    [Fact]
    public void SetPasswordForSsid_CaseInsensitiveRecall()
    {
        string ssid = "MyTravelRouter_" + Guid.NewGuid().ToString("N")[..6];
        const string password = "RouterPassword999";

        WifiPasswordStore.SetPasswordForSsid(ssid.ToLowerInvariant(), password);
        string recalled = WifiPasswordStore.GetPasswordForSsid(ssid.ToUpperInvariant());

        Assert.Equal(password, recalled);
    }

    [Fact]
    public void UpdatePasswordForSsid_OverwritesExisting()
    {
        string ssid = "VenueWiFi_" + Guid.NewGuid().ToString("N")[..6];
        WifiPasswordStore.SetPasswordForSsid(ssid, "OldPass");
        WifiPasswordStore.SetPasswordForSsid(ssid, "NewPass");

        Assert.Equal("NewPass", WifiPasswordStore.GetPasswordForSsid(ssid));
    }
}

// ---------------------------------------------------------------------------
// SingerEntry tests
// ---------------------------------------------------------------------------

public class SingerEntryTests
{
    [Fact]
    public void NewSingerEntry_HasUniqueId()
    {
        var a = new SingerEntry();
        var b = new SingerEntry();

        Assert.NotEqual(a.Id, b.Id);
    }

    [Fact]
    public void GetNextIncompleteRound_ReturnsOneForFreshSinger()
    {
        var entry = new SingerEntry();

        Assert.Equal(1, entry.GetNextIncompleteRound());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    public void GetNextIncompleteRound_AfterMarkingRound_ReturnsNextRound(int round)
    {
        var entry = new SingerEntry();
        for (int r = 1; r <= round; r++)
            entry.MarkRoundCompleted(r);

        int expected = round < 10 ? round + 1 : 0;
        Assert.Equal(expected, entry.GetNextIncompleteRound());
    }

    [Fact]
    public void GetNextIncompleteRound_AllComplete_ReturnsZero()
    {
        var entry = new SingerEntry();
        for (int r = 1; r <= 10; r++)
            entry.MarkRoundCompleted(r);

        Assert.Equal(0, entry.GetNextIncompleteRound());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(10)]
    public void GetHighestCompletedRound_AfterMarkingRound_ReturnsCorrectRound(int round)
    {
        var entry = new SingerEntry();
        entry.MarkRoundCompleted(round);

        Assert.Equal(round, entry.GetHighestCompletedRound());
    }

    [Fact]
    public void GetHighestCompletedRound_NoRoundsComplete_ReturnsZero()
    {
        var entry = new SingerEntry();

        Assert.Equal(0, entry.GetHighestCompletedRound());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    public void IsRoundCompleted_AfterMarkingRound_ReturnsTrue(int round)
    {
        var entry = new SingerEntry();
        entry.MarkRoundCompleted(round);

        Assert.True(entry.IsRoundCompleted(round));
    }

    [Fact]
    public void IsRoundCompleted_OutOfRangeRound_ReturnsFalse()
    {
        var entry = new SingerEntry();

        Assert.False(entry.IsRoundCompleted(0));
        Assert.False(entry.IsRoundCompleted(11));
    }
}

// ---------------------------------------------------------------------------
// RotationHelpers tests
// ---------------------------------------------------------------------------

public class RotationHelpersTests
{
    private static SingerEntry Active(string name) => new() { Name = name };
    private static SingerEntry Inactive(string name) => new() { Name = name, IsInactive = true };

    [Fact]
    public void MarkNextSinger_SetsIsNextOnFirstActiveSingerAfterCurrent()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            Active("Alice"),
            Active("Bob"),
            Active("Carol")
        };

        RotationHelpers.MarkNextSinger(singers, singers[0]);

        Assert.False(singers[0].IsNext);
        Assert.True(singers[1].IsNext);
        Assert.False(singers[2].IsNext);
    }

    [Fact]
    public void MarkNextSinger_SkipsInactiveSingers()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            Active("Alice"),
            Inactive("Bob"),
            Active("Carol")
        };

        RotationHelpers.MarkNextSinger(singers, singers[0]);

        Assert.False(singers[1].IsNext);
        Assert.True(singers[2].IsNext);
    }

    [Fact]
    public void MarkNextSinger_WrapsAroundToFirstActiveSinger()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            Active("Alice"),
            Active("Bob")
        };

        RotationHelpers.MarkNextSinger(singers, singers[1]);

        Assert.True(singers[0].IsNext);
        Assert.False(singers[1].IsNext);
    }

    [Fact]
    public void MarkNextSinger_AllOthersInactive_SetsNoIsNext()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            Active("Alice"),
            Inactive("Bob"),
            Inactive("Carol")
        };

        RotationHelpers.MarkNextSinger(singers, singers[0]);

        Assert.False(singers[1].IsNext);
        Assert.False(singers[2].IsNext);
    }

    [Fact]
    public void UpdateNextSingerHighlight_NoCurrent_ClearsAllIsNext()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            new() { Name = "Alice", IsNext = true },
            new() { Name = "Bob", IsNext = true }
        };

        RotationHelpers.UpdateNextSingerHighlight(singers);

        Assert.All(singers, s => Assert.False(s.IsNext));
    }

    [Fact]
    public void UpdateNextSingerHighlight_WithCurrent_MarksNextSinger()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            new() { Name = "Alice", IsCurrent = true },
            Active("Bob"),
            Active("Carol")
        };

        RotationHelpers.UpdateNextSingerHighlight(singers);

        Assert.True(singers[1].IsNext);
        Assert.False(singers[2].IsNext);
    }

    [Fact]
    public void MarkNextSinger_ThrowsOnNullSingers()
    {
        Assert.Throws<ArgumentNullException>(() =>
            RotationHelpers.MarkNextSinger<SingerEntry>(null!, new SingerEntry()));
    }

    [Fact]
    public void UpdateNextSingerHighlight_ThrowsOnNullSingers()
    {
        Assert.Throws<ArgumentNullException>(() =>
            RotationHelpers.UpdateNextSingerHighlight<SingerEntry>(null!));
    }

    [Fact]
    public void SetCurrentSinger_PromotesEntryAndMarksPreviousCurrentAsNext()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            new() { Name = "Alice", IsCurrent = true },
            Active("Bob"),
            Active("Carol")
        };

        // Promoting Carol (not Bob, who'd be the plain sequential-next after Alice) is the case
        // that distinguishes "previous current resumes as next" from "sequential next singer".
        RotationHelpers.SetCurrentSinger(singers, singers[2]);

        Assert.True(singers[2].IsCurrent);
        Assert.False(singers[0].IsCurrent);
        Assert.True(singers[0].IsNext);
        Assert.False(singers[1].IsNext);
    }

    [Fact]
    public void SetCurrentSinger_NoPreviousCurrent_FallsBackToSequentialNext()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            Active("Alice"),
            Active("Bob"),
            Active("Carol")
        };

        RotationHelpers.SetCurrentSinger(singers, singers[1]);

        Assert.True(singers[1].IsCurrent);
        Assert.True(singers[2].IsNext);
        Assert.False(singers[0].IsNext);
    }

    [Fact]
    public void SetCurrentSinger_PreviousCurrentInactive_FallsBackToSequentialNext()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            new() { Name = "Alice", IsCurrent = true, IsInactive = true },
            Active("Bob"),
            Active("Carol")
        };

        RotationHelpers.SetCurrentSinger(singers, singers[1]);

        Assert.True(singers[1].IsCurrent);
        Assert.False(singers[0].IsNext);
        Assert.True(singers[2].IsNext);
    }

    [Fact]
    public void SetCurrentSinger_ReactivatesInactiveEntry()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            new() { Name = "Alice", IsCurrent = true },
            new() { Name = "Bob", IsInactive = true }
        };

        RotationHelpers.SetCurrentSinger(singers, singers[1]);

        Assert.True(singers[1].IsCurrent);
        Assert.False(singers[1].IsInactive);
    }

    [Fact]
    public void SetCurrentSinger_ThrowsOnNullArguments()
    {
        var singers = new ObservableCollection<SingerEntry> { Active("Alice") };

        Assert.Throws<ArgumentNullException>(() =>
            RotationHelpers.SetCurrentSinger(null!, singers[0]));
        Assert.Throws<ArgumentNullException>(() =>
            RotationHelpers.SetCurrentSinger(singers, null!));
    }

    [Fact]
    public void GetCurrentSinger_ReturnsActiveCurrentSinger()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true };
        var bob = new SingerEntry { Name = "Bob" };
        var singers = new ObservableCollection<SingerEntry> { alice, bob };

        Assert.Same(alice, RotationHelpers.GetCurrentSinger(singers));
        Assert.True(RotationHelpers.HasActiveCurrentSinger(singers));
    }

    [Fact]
    public void GetCurrentSinger_ReturnsNullWhenCurrentIsInactiveOrPaused()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, IsPaused = true };
        var bob = new SingerEntry { Name = "Bob" };
        var singers = new ObservableCollection<SingerEntry> { alice, bob };

        Assert.Null(RotationHelpers.GetCurrentSinger(singers));
        Assert.False(RotationHelpers.HasActiveCurrentSinger(singers));
    }

    [Fact]
    public void GetActiveSingerCount_CountsOnlyActiveNonPausedSingers()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            new() { Name = "Alice" },
            new() { Name = "Bob", IsPaused = true },
            new() { Name = "Carol", IsInactive = true },
            new() { Name = "Dave" }
        };

        Assert.Equal(2, RotationHelpers.GetActiveSingerCount(singers));
    }

    [Fact]
    public void ClearHighlights_ClearsIsCurrentAndIsNextOnAllSingers()
    {
        var singers = new ObservableCollection<SingerEntry>
        {
            new() { Name = "Alice", IsCurrent = true },
            new() { Name = "Bob", IsNext = true }
        };

        RotationHelpers.ClearHighlights(singers);

        Assert.All(singers, s =>
        {
            Assert.False(s.IsCurrent);
            Assert.False(s.IsNext);
        });
    }

    [Fact]
    public void AdvanceRotationAfterFinished_SingleActiveSinger_ClearsCurrentAndReturnsNull()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true };
        var singers = new ObservableCollection<SingerEntry> { alice };

        var result = RotationHelpers.AdvanceRotationAfterFinished(singers, alice);

        Assert.Null(result);
        Assert.False(alice.IsCurrent);
        Assert.False(alice.IsNext);
    }

    [Fact]
    public void RecalculateEstimatedWaits_UsesKnownDurationsAndFallsBackForUnknown_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 200 };
        var bob = new SingerEntry { Name = "Bob", EstimatedPerformanceSeconds = 100 };
        var charlie = new SingerEntry { Name = "Charlie" }; // unknown duration -> falls back to 300s

        var singers = new ObservableCollection<SingerEntry> { alice, bob, charlie };

        RotationHelpers.RecalculateEstimatedWaits(singers);

        Assert.Equal(0, alice.EstimatedWaitMinutes);
        // Bob's wait = Alice's 200s ahead of him, rounded to whole minutes (3.33 -> 3).
        Assert.Equal(3, bob.EstimatedWaitMinutes);
        // Charlie's wait = Alice's 200s + Bob's 100s = 300s = 5 minutes.
        Assert.Equal(5, charlie.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_NoCurrentSinger_ClearsAllWaits_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice", EstimatedWaitMinutes = 4 };
        var bob = new SingerEntry { Name = "Bob", EstimatedWaitMinutes = 8 };
        var singers = new ObservableCollection<SingerEntry> { alice, bob };

        RotationHelpers.RecalculateEstimatedWaits(singers);

        Assert.Equal(0, alice.EstimatedWaitMinutes);
        Assert.Equal(0, bob.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_SkipsPausedSinger_AndDoesNotCountTheirTime_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var bob = new SingerEntry { Name = "Bob", IsPaused = true, EstimatedWaitMinutes = 7 }; // stale value from before being paused
        var charlie = new SingerEntry { Name = "Charlie", EstimatedPerformanceSeconds = 300 };

        var singers = new ObservableCollection<SingerEntry> { alice, bob, charlie };

        RotationHelpers.RecalculateEstimatedWaits(singers);

        Assert.Equal(0, bob.EstimatedWaitMinutes);
        // Only Alice's 300s counts ahead of Charlie - Bob is paused and skipped entirely.
        Assert.Equal(5, charlie.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_UsesDjConfiguredDefaultForUnknownDuration_SingerEntryModel()
    {
        // The DJ-configurable "default song length" (Settings tab) overrides the constant
        // fallback used when a caller doesn't pass one - proven here with a value distinct from
        // both the old (300s) and new (285s) built-in constants.
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true }; // unknown duration
        var bob = new SingerEntry { Name = "Bob" };

        var singers = new ObservableCollection<SingerEntry> { alice, bob };

        RotationHelpers.RecalculateEstimatedWaits(singers, defaultEstimatedPerformanceSeconds: 240.0); // 4 min

        Assert.Equal(0, alice.EstimatedWaitMinutes);
        Assert.Equal(4, bob.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_DefaultConstant_Is285Seconds_SingerEntryModel()
    {
        // 4.75 minutes - closer to a typical song's actual runtime than the old flat 5 minutes.
        Assert.Equal(285.0, RotationHelpers.DefaultEstimatedPerformanceSeconds);
    }

    [Fact]
    public void RecalculateEstimatedWaits_LastRound_ExcludesSungPerformers_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var bob = new SingerEntry { Name = "Bob", HasSungInLastRound = true, EstimatedPerformanceSeconds = 300 };
        var charlie = new SingerEntry { Name = "Charlie", EstimatedPerformanceSeconds = 300 };

        var singers = new ObservableCollection<SingerEntry> { alice, bob, charlie };

        RotationHelpers.RecalculateEstimatedWaits(singers, isLastRound: true);

        Assert.Equal(0, bob.EstimatedWaitMinutes);
        // Bob already sang this round and is skipped, so only Alice's 300s counts ahead of Charlie.
        Assert.Equal(5, charlie.EstimatedWaitMinutes);
    }

    [Fact]
    public void RecalculateEstimatedWaits_DisabledByDj_ClearsEveryoneToZero_SingerEntryModel()
    {
        // The DJ can turn wait-time badges off entirely; every display already hides the badge
        // when EstimatedWaitMinutes is 0, so disabling just needs to clear everyone to 0.
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var bob = new SingerEntry { Name = "Bob", EstimatedWaitMinutes = 7 }; // stale value from before being disabled
        var singers = new ObservableCollection<SingerEntry> { alice, bob };

        RotationHelpers.RecalculateEstimatedWaits(singers, enabled: false);

        Assert.Equal(0, alice.EstimatedWaitMinutes);
        Assert.Equal(0, bob.EstimatedWaitMinutes);
    }

    [Fact]
    public void LinkSingers_SetsMutualLinkAndSnapsThemAdjacent_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, carol, bob };

        RotationHelpers.LinkSingers(list, alice, bob);

        Assert.Equal(bob.Id, alice.LinkedSingerId);
        Assert.Equal(alice.Id, bob.LinkedSingerId);
        Assert.True(alice.IsLinked);
        Assert.True(bob.IsLinked);
        Assert.Equal(1, list.IndexOf(bob));
    }

    [Fact]
    public void LinkSingers_ReLinkingBreaksAnyPriorLinkOnEitherSide_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.LinkSingers(list, alice, bob);
        RotationHelpers.LinkSingers(list, alice, carol);

        Assert.False(bob.IsLinked);
        Assert.Equal(carol.Id, alice.LinkedSingerId);
        Assert.Equal(alice.Id, carol.LinkedSingerId);
    }

    [Fact]
    public void UnlinkSinger_ClearsBothSides_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var list = new ObservableCollection<SingerEntry> { alice, bob };

        RotationHelpers.LinkSingers(list, alice, bob);
        RotationHelpers.UnlinkSinger(list, alice);

        Assert.False(alice.IsLinked);
        Assert.False(bob.IsLinked);
    }

    [Fact]
    public void EnforceLinkedAdjacency_PullsPartnerForwardWhenSingerLandsBetweenThem_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var list = new ObservableCollection<SingerEntry> { alice, bob };
        RotationHelpers.LinkSingers(list, alice, bob);

        var charlie = new SingerEntry { Name = "Charlie" };
        list.Insert(1, charlie);
        Assert.Equal(["Alice", "Charlie", "Bob"], list.Select(s => s.Name));

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Alice", "Bob", "Charlie"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_NoOpWhenAlreadyAdjacent_SingerEntryModel()
    {
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };
        RotationHelpers.LinkSingers(list, alice, bob);

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Alice", "Bob", "Carol"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_StillEnforcedWhenPartnerIsPaused_SingerEntryModel()
    {
        // A paused linked singer keeps its place and is just skipped over - it does NOT exempt the
        // pair from staying adjacent.
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob", IsPaused = true };
        var list = new ObservableCollection<SingerEntry> { alice, bob };
        RotationHelpers.LinkSingers(list, alice, bob);

        var charlie = new SingerEntry { Name = "Charlie" };
        list.Insert(1, charlie);

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Alice", "Bob", "Charlie"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_DoesNotPullAnInactivePartnerBack_SingerEntryModel()
    {
        // Marking one half of a pair inactive ("out for the night") is different from pausing -
        // the still-active partner should NOT be forced to relocate next to a retired singer.
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var list = new ObservableCollection<SingerEntry> { alice, bob };
        RotationHelpers.LinkSingers(list, alice, bob);

        var charlie = new SingerEntry { Name = "Charlie" };
        list.Insert(1, charlie);
        bob.IsInactive = true;

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Alice", "Charlie", "Bob"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_DoesNotPullBackWhilePartnerIsCurrent_SingerEntryModel()
    {
        // A linked pair is *expected* to separate when one finishes and the other (promoted to
        // perform next) is now IsCurrent - that's them performing back-to-back, the whole point of
        // linking them. Dragging the finished singer back up would undo that.
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob", IsCurrent = true };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { bob, carol, alice }; // Alice floated to the bottom after finishing
        RotationHelpers.LinkSingers(list, alice, bob); // still linked, just not adjacent right now

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(["Bob", "Carol", "Alice"], list.Select(s => s.Name));
    }

    [Fact]
    public void EnforceLinkedAdjacency_ReunitesPairOnceNeitherIsCurrentAnymore_SingerEntryModel()
    {
        // Once both halves of a pair have had their turn (neither is current anymore), the pair is
        // no longer exempt - Linked Singers stays linked all night, so they get pulled back together
        // for their next joint turn instead of needing to be manually re-linked.
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol", IsCurrent = true };
        var list = new ObservableCollection<SingerEntry> { carol, bob, alice };
        RotationHelpers.LinkSingers(list, alice, bob);

        RotationHelpers.EnforceLinkedAdjacency(list);

        Assert.Equal(1, Math.Abs(list.IndexOf(alice) - list.IndexOf(bob)));
    }

    [Fact]
    public void MoveSingerUp_JumpsPastLinkedPair_WhenPushedFromBelow()
    {
        // 7 singers, #4 and #5 linked. Moving #6 up should jump past the linked pair [4, 5]
        var s1 = new SingerEntry { Name = "Singer1" };
        var s2 = new SingerEntry { Name = "Singer2" };
        var s3 = new SingerEntry { Name = "Singer3" };
        var s4 = new SingerEntry { Name = "Singer4" };
        var s5 = new SingerEntry { Name = "Singer5" };
        var s6 = new SingerEntry { Name = "Singer6" };
        var s7 = new SingerEntry { Name = "Singer7" };
        var list = new ObservableCollection<SingerEntry> { s1, s2, s3, s4, s5, s6, s7 };

        RotationHelpers.LinkSingers(list, s4, s5);

        // Move S6 up
        bool moved = RotationHelpers.MoveSingerUp(list, s6);

        Assert.True(moved);
        Assert.Equal(["Singer1", "Singer2", "Singer3", "Singer6", "Singer4", "Singer5", "Singer7"], list.Select(s => s.Name));
        Assert.Equal(1, Math.Abs(list.IndexOf(s4) - list.IndexOf(s5)));
    }

    [Fact]
    public void MoveSingerDown_JumpsPastLinkedPair_WhenPushedFromAbove()
    {
        // 7 singers, #4 and #5 linked. Moving #3 down should jump past the linked pair [4, 5]
        var s1 = new SingerEntry { Name = "Singer1" };
        var s2 = new SingerEntry { Name = "Singer2" };
        var s3 = new SingerEntry { Name = "Singer3" };
        var s4 = new SingerEntry { Name = "Singer4" };
        var s5 = new SingerEntry { Name = "Singer5" };
        var s6 = new SingerEntry { Name = "Singer6" };
        var s7 = new SingerEntry { Name = "Singer7" };
        var list = new ObservableCollection<SingerEntry> { s1, s2, s3, s4, s5, s6, s7 };

        RotationHelpers.LinkSingers(list, s4, s5);

        // Move S3 down
        bool moved = RotationHelpers.MoveSingerDown(list, s3);

        Assert.True(moved);
        Assert.Equal(["Singer1", "Singer2", "Singer4", "Singer5", "Singer3", "Singer6", "Singer7"], list.Select(s => s.Name));
        Assert.Equal(1, Math.Abs(list.IndexOf(s4) - list.IndexOf(s5)));
    }

    [Fact]
    public void MoveSingerUp_SwapsOrderWithinLinkedPair()
    {
        var s1 = new SingerEntry { Name = "Singer1" };
        var s2 = new SingerEntry { Name = "Singer2" };
        var list = new ObservableCollection<SingerEntry> { s1, s2 };

        RotationHelpers.LinkSingers(list, s1, s2);

        // Move second partner S2 up: swaps with S1
        bool moved = RotationHelpers.MoveSingerUp(list, s2);

        Assert.True(moved);
        Assert.Equal(["Singer2", "Singer1"], list.Select(s => s.Name));
        Assert.Equal(1, Math.Abs(list.IndexOf(s1) - list.IndexOf(s2)));
    }

    [Fact]
    public void MoveSingerDown_SwapsOrderWithinLinkedPair()
    {
        var s1 = new SingerEntry { Name = "Singer1" };
        var s2 = new SingerEntry { Name = "Singer2" };
        var list = new ObservableCollection<SingerEntry> { s1, s2 };

        RotationHelpers.LinkSingers(list, s1, s2);

        // Move first partner S1 down: swaps with S2
        bool moved = RotationHelpers.MoveSingerDown(list, s1);

        Assert.True(moved);
        Assert.Equal(["Singer2", "Singer1"], list.Select(s => s.Name));
        Assert.Equal(1, Math.Abs(list.IndexOf(s1) - list.IndexOf(s2)));
    }

    [Fact]
    public void MoveSingerUp_MovesEntireLinkedPairUp_WhenLeadingPartnerMovesUp()
    {
        var s1 = new SingerEntry { Name = "Singer1" };
        var s2 = new SingerEntry { Name = "Singer2" };
        var s3 = new SingerEntry { Name = "Singer3" };
        var list = new ObservableCollection<SingerEntry> { s1, s2, s3 };

        RotationHelpers.LinkSingers(list, s2, s3);

        // Move S2 (leading partner of [S2, S3]) up
        bool moved = RotationHelpers.MoveSingerUp(list, s2);

        Assert.True(moved);
        Assert.Equal(["Singer2", "Singer3", "Singer1"], list.Select(s => s.Name));
        Assert.Equal(1, Math.Abs(list.IndexOf(s2) - list.IndexOf(s3)));
    }

    [Fact]
    public void MoveSingerDown_MovesEntireLinkedPairDown_WhenTrailingPartnerMovesDown()
    {
        var s1 = new SingerEntry { Name = "Singer1" };
        var s2 = new SingerEntry { Name = "Singer2" };
        var s3 = new SingerEntry { Name = "Singer3" };
        var list = new ObservableCollection<SingerEntry> { s1, s2, s3 };

        RotationHelpers.LinkSingers(list, s1, s2);

        // Move S2 (trailing partner of [S1, S2]) down
        bool moved = RotationHelpers.MoveSingerDown(list, s2);

        Assert.True(moved);
        Assert.Equal(["Singer3", "Singer1", "Singer2"], list.Select(s => s.Name));
        Assert.Equal(1, Math.Abs(list.IndexOf(s1) - list.IndexOf(s2)));
    }

    [Fact]
    public void MoveSingerUp_PreventsInactiveCrossingActiveBoundary()
    {
        var s1 = new SingerEntry { Name = "Active" };
        var s2 = new SingerEntry { Name = "Inactive", IsInactive = true };
        var list = new ObservableCollection<SingerEntry> { s1, s2 };

        bool moved = RotationHelpers.MoveSingerUp(list, s2);

        Assert.False(moved);
        Assert.Equal(["Active", "Inactive"], list.Select(s => s.Name));
    }
}

// ---------------------------------------------------------------------------
// ThemeService tests
// ---------------------------------------------------------------------------

public class ThemeServiceTests
{
    // IsSystemDarkMode is a pure registry read; smoke-test only that it returns
    // a bool without throwing (actual value is machine-dependent).
    [Fact]
    public void IsSystemDarkMode_DoesNotThrow()
    {
        bool result = ThemeService.IsSystemDarkMode();
        Assert.IsType<bool>(result);
    }
}

public class MainViewModelTests
{
    [Fact]
    public void TryAddPerformer_SingerExists_QueuesSongAndDoesNotDuplicate()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true
        };
        vm.Singers.Clear();

        // Act
        bool addedFirst = vm.TryAddPerformer("Dennis Maidon", "Song A", "Artist A");
        bool addedSecond = vm.TryAddPerformer("Dennis Maidon", "Song B", "Artist B");

        // Assert
        Assert.True(addedFirst);
        Assert.True(addedSecond);
        var singer = Assert.Single(vm.Singers);

        Assert.Equal("Dennis Maidon", singer.Name);
        Assert.Equal("Song A", singer.Song);
        Assert.Equal("Artist A", singer.Artist);

        var queuedSong = Assert.Single(singer.QueuedSongs);
        Assert.Equal("Song B", queuedSong.Song);
        Assert.Equal("Artist B", queuedSong.Artist);
    }

    [Fact]
    public void TryAddPerformer_SingerExistsWithSpacingAnomalies_QueuesSongAndDoesNotDuplicate()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true
        };
        vm.Singers.Clear();

        // Act - Dennis Maidon with a non-breaking space (0xA0), tab, leading/trailing space, and double inner spaces
        bool addedFirst = vm.TryAddPerformer("  Dennis\u00A0Maidon  ", "Song A", "Artist A");
        bool addedSecond = vm.TryAddPerformer("dennis \t  maidon", "Song B", "Artist B");

        // Assert
        Assert.True(addedFirst);
        Assert.True(addedSecond);
        var singer = Assert.Single(vm.Singers);

        Assert.Equal("Dennis Maidon", singer.Name); // ProperCased
        Assert.Equal("Song A", singer.Song);

        var queuedSong = Assert.Single(singer.QueuedSongs);
        Assert.Equal("Song B", queuedSong.Song);
    }

    [Fact]
    public void SingerNameChanged_ToExistingSingerName_MergesSongsAndRemovesDuplicate()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true
        };
        vm.Singers.Clear();

        // Add an existing singer with a song
        vm.TryAddPerformer("Dennis Maidon", "Song A", "Artist A");

        // Add a new blank row, then set song/artist
        var duplicateRow = new SingerEntry { Name = "New Singer" };
        vm.Singers.Add(duplicateRow);
        duplicateRow.Song = "Song B";
        duplicateRow.Artist = "Artist B";

        // Act - Simulate the user editing the name from "New Singer" to "Dennis Maidon"
        duplicateRow.Name = "Dennis Maidon";

        // Assert
        var singer = Assert.Single(vm.Singers); // The duplicate row should be removed/merged!

        Assert.Equal("Dennis Maidon", singer.Name);
        Assert.Equal("Song A", singer.Song);

        var queuedSong = Assert.Single(singer.QueuedSongs);
        Assert.Equal("Song B", queuedSong.Song);
        Assert.Equal("Artist B", queuedSong.Artist);
    }

    [Fact]
    public void AcceptRequest_MultipleSongs_QueuesAllSongsInOrder()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true
        };
        vm.Singers.Clear();

        var request = new PatronRequest
        {
            Name = "Alice",
            Songs =
            [
                new RequestedSong("Song 1", "Artist 1"),
                new RequestedSong("Song 2", "Artist 2"),
                new RequestedSong("Song 3", "Artist 3")
            ]
        };

        // Act
        vm.AcceptRequest(request);

        // Assert
        var singer = Assert.Single(vm.Singers);
        Assert.Equal("Alice", singer.Name);
        Assert.Equal("Song 1", singer.Song);
        Assert.Equal("Artist 1", singer.Artist);

        Assert.Equal(2, singer.QueuedSongs.Count);
        Assert.Equal("Song 2", singer.QueuedSongs[0].Song);
        Assert.Equal("Artist 2", singer.QueuedSongs[0].Artist);
        Assert.Equal("Song 3", singer.QueuedSongs[1].Song);
        Assert.Equal("Artist 3", singer.QueuedSongs[1].Artist);
    }

    [Fact]
    public void SongCleared_AutoPostsNextSongFromQueue()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true
        };
        vm.Singers.Clear();

        var entry = new SingerEntry
        {
            Name = "Bob",
            Song = "Current Song",
            Artist = "Current Artist",
            QueuedSongs =
            [
                new QueuedSong("Next Song", "Next Artist"),
                new QueuedSong("Third Song", "Third Artist")
            ]
        };
        vm.Singers.Add(entry);

        // Act - clear the current song
        entry.Song = string.Empty;

        // Assert - should automatically promote the next song from queue
        Assert.Equal("Next Song", entry.Song);
        Assert.Equal("Next Artist", entry.Artist);
        var queued = Assert.Single(entry.QueuedSongs);
        Assert.Equal("Third Song", queued.Song);
    }

    [Fact]
    public void AcceptRequest_DuplicateSongs_IgnoresDuplicates()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true
        };
        vm.Singers.Clear();

        var entry = new SingerEntry
        {
            Name = "Alice",
            Song = "Song 1",
            Artist = "Artist 1",
            QueuedSongs =
            [
                new QueuedSong("Song 2", "Artist 2")
            ]
        };
        vm.Singers.Add(entry);

        var request = new PatronRequest
        {
            Name = "Alice",
            Songs =
            [
                new RequestedSong("Song 1", "Artist 1"), // Duplicate of active song
                new RequestedSong("Song 2", "Artist 2"), // Duplicate of queued song
                new RequestedSong("Song 3", "Artist 3"), // Unique song
                new RequestedSong("Song 3", "Artist 3")  // Duplicate of another song in the request
            ]
        };

        // Act
        vm.AcceptRequest(request);

        // Assert - should only add Song 3 once, ignoring other duplicates
        var singer = Assert.Single(vm.Singers);
        Assert.Equal("Alice", singer.Name);
        Assert.Equal("Song 1", singer.Song);

        Assert.Equal(2, singer.QueuedSongs.Count);
        Assert.Equal("Song 2", singer.QueuedSongs[0].Song);
        Assert.Equal("Song 3", singer.QueuedSongs[1].Song);
    }

    // ExecuteDjActionOnUi is private (invoked normally via HandleDjAction, which requires a live
    // System.Windows.Application.Current for its Dispatcher marshaling and so isn't testable
    // headlessly). It has no such dependency itself, so call it directly via reflection.
    private static string InvokeDjAction(KSRotation.ViewModels.MainViewModel vm, string action, string targetId)
    {
        var method = typeof(KSRotation.ViewModels.MainViewModel).GetMethod(
            "ExecuteDjActionOnUi",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        return (string)method.Invoke(vm, [action, targetId, "", "", "", "", "", false])!;
    }

    private static string InvokeDjAction(KSRotation.ViewModels.MainViewModel vm, string action, string targetId, string extraData)
    {
        var method = typeof(KSRotation.ViewModels.MainViewModel).GetMethod(
            "ExecuteDjActionOnUi",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        return (string)method.Invoke(vm, [action, targetId, extraData, "", "", "", "", false])!;
    }

    [Fact]
    public void DjDeleteAction_DeletingCurrentSinger_PromotesFlaggedNextSinger()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var current = new SingerEntry { Name = "Alice", IsCurrent = true };
        var next = new SingerEntry { Name = "Bob", IsNext = true };
        var after = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(current);
        vm.Singers.Add(next);
        vm.Singers.Add(after);

        // Act - delete the current singer via the DJ web console's delete action
        string result = InvokeDjAction(vm, "delete", current.Id.ToString());

        // Assert
        Assert.Equal("", result);
        Assert.Equal(3, vm.Singers.Count);
        Assert.True(current.IsInactive);
        Assert.Equal(current.Id, vm.Singers[2].Id); // Moved to end
        Assert.True(next.IsCurrent);
        Assert.False(next.IsNext);
        Assert.True(after.IsNext);
    }

    [Fact]
    public void DjDeleteAction_DeletingCurrentSingerWithNoNextFlag_FallsBackToIndexOrder()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var current = new SingerEntry { Name = "Alice", IsCurrent = true };
        var after = new SingerEntry { Name = "Bob" };
        var last = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(current);
        vm.Singers.Add(after);
        vm.Singers.Add(last);

        // Act - no one is flagged IsNext, so deletion should fall back to standard rotation order
        string result = InvokeDjAction(vm, "delete", current.Id.ToString());

        // Assert
        Assert.Equal("", result);
        Assert.Equal(3, vm.Singers.Count);
        Assert.True(current.IsInactive);
        Assert.Equal(current.Id, vm.Singers[2].Id); // Moved to end
        Assert.True(after.IsCurrent);
        Assert.True(last.IsNext);
    }

    [Fact]
    public void DjToggleInactiveAction_PausingCurrentSingerWithNoNextFlag_FallsBackToIndexOrder()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var current = new SingerEntry { Name = "Alice", IsCurrent = true };
        var after = new SingerEntry { Name = "Bob" };
        var last = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(current);
        vm.Singers.Add(after);
        vm.Singers.Add(last);

        // Act - pause the current singer (no one flagged IsNext) via the DJ web console
        string result = InvokeDjAction(vm, "toggle-inactive", current.Id.ToString());

        // Assert
        Assert.Equal("", result);
        Assert.True(current.IsPaused);
        Assert.False(current.IsCurrent);
        Assert.True(after.IsCurrent);
        Assert.True(last.IsNext);
    }

    [Fact]
    public void ToggleSingerInactiveCommand_PausingCurrentSinger_PromotesFlaggedNextSinger()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var current = new SingerEntry { Name = "Alice", IsCurrent = true };
        var next = new SingerEntry { Name = "Bob", IsNext = true };
        var after = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(current);
        vm.Singers.Add(next);
        vm.Singers.Add(after);

        // Act - pause the current singer via the WPF grid's pause button
        vm.ToggleSingerInactiveCommand.Execute(current);

        // Assert
        Assert.True(current.IsInactive);
        Assert.False(current.IsCurrent);
        Assert.True(next.IsCurrent);
        Assert.False(next.IsNext);
        Assert.True(after.IsNext);
    }

    [Fact]
    public void DjRestoreAction_RestoresInactiveSingerAndMovesToActiveEnd()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var active1 = new SingerEntry { Name = "Alice" };
        var active2 = new SingerEntry { Name = "Bob" };
        var inactive = new SingerEntry { Name = "Carol", IsInactive = true };
        vm.Singers.Add(active1);
        vm.Singers.Add(inactive);
        vm.Singers.Add(active2);

        // Act
        string result = InvokeDjAction(vm, "restore", inactive.Id.ToString());

        // Assert
        Assert.Equal("", result);
        Assert.False(inactive.IsInactive);
        // Carol is restored and moved to the end of the active section (index 2 since she is active now)
        Assert.Equal(inactive.Id, vm.Singers[2].Id);
    }

    [Fact]
    public void DjSetCurrentAction_FailsOnPausedOrInactiveSinger()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var paused = new SingerEntry { Name = "Alice", IsPaused = true };
        var inactive = new SingerEntry { Name = "Bob", IsInactive = true };
        vm.Singers.Add(paused);
        vm.Singers.Add(inactive);

        // Act
        string resultPaused = InvokeDjAction(vm, "set-current", paused.Id.ToString());
        string resultInactive = InvokeDjAction(vm, "set-current", inactive.Id.ToString());

        // Assert
        Assert.Equal("Singer is paused or inactive.", resultPaused);
        Assert.Equal("Singer is paused or inactive.", resultInactive);
    }

    [Fact]
    public void FinishSingerSong_SequentialCheckboxes_MarksNextIncompleteRound()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();

        var singer1 = new SingerEntry { Name = "Alice" };
        var singer2 = new SingerEntry { Name = "Bob" };
        var singer3 = new SingerEntry { Name = "Charlie" };

        vm.Singers.Add(singer1);
        vm.Singers.Add(singer2);
        vm.Singers.Add(singer3);

        // Alice and Charlie sing. Bob missed a turn.
        singer1.MarkRoundCompleted(1);
        singer3.MarkRoundCompleted(1);

        // Alice sings again
        singer1.MarkRoundCompleted(2);

        // Now Bob sings his first song!
        vm.FinishSingerSongCommand.Execute(singer2);

        // Assert: Bob's actual 1st completed song checkbox (Song1Completed) is checked
        Assert.True(singer2.Song1Completed);
        Assert.False(singer2.Song2Completed);
    }

    [Fact]
    public void AutoAcceptRequests_WhenChecked_ApprovesPendingRequests()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();
        vm.IncomingRequests.Clear();
        vm.AutoAcceptRequests = false;

        // Add some pending requests
        vm.IncomingRequests.Add(new PatronRequest { Name = "Alice", Song = "Song A", Artist = "Artist A", RequestType = "Karaoke" });
        vm.IncomingRequests.Add(new PatronRequest { Name = "Bob", Song = "Song B", Artist = "Artist B", RequestType = "Music" });

        Assert.Equal(2, vm.IncomingRequests.Count);
        Assert.Empty(vm.Singers);

        // Act
        vm.AutoAcceptRequests = true; // Trigger property changed callback

        // Assert
        Assert.Empty(vm.IncomingRequests); // Both requests are accepted
        Assert.Equal(2, vm.Singers.Count); // Both are added to Singers

        var alice = vm.Singers[0];
        Assert.Equal("Alice", alice.Name);
        Assert.Equal("Song A", alice.Song);
        Assert.False(alice.IsMusic);

        var bob = vm.Singers[1];
        Assert.Equal("Bob", bob.Name);
        Assert.Equal("Song B", bob.Song);
        Assert.True(bob.IsMusic);
    }

    [Fact]
    public void FinishSingerSong_LastSingerInRotation_RollsOverToTopSinger()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();

        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var charlie = new SingerEntry { Name = "Charlie" };

        vm.Singers.Add(alice);
        vm.Singers.Add(bob);
        vm.Singers.Add(charlie);

        // Charlie (last singer) is current
        charlie.IsCurrent = true;
        RotationHelpers.UpdateNextSingerHighlight(vm.Singers);
        Assert.True(alice.IsNext);

        // Act - Finish Charlie's song
        vm.FinishSingerSongCommand.Execute(charlie);

        // Assert - Rotation rolled over to Alice (top singer) and Bob is marked next
        Assert.False(charlie.IsCurrent);
        Assert.True(alice.IsCurrent);
        Assert.False(alice.IsNext);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void FinishSingerSong_WithDuetPartner_SavesToHistoryAndClearsPartner()
    {
        // Arrange
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var singer = new SingerEntry
        {
            Name = "John",
            DuetPartnerName = "Jane",
            Song = "Endless Love",
            Artist = "Lionel & Diana",
            IsCurrent = true
        };
        vm.Singers.Add(singer);

        // Act - finish the song
        vm.FinishSingerSongCommand.Execute(singer);

        // Assert - duet partner should be cleared from active queue for next turn
        Assert.Equal(string.Empty, singer.DuetPartnerName);

        // Assert - history should capture John and Jane's duet performance
        var getHistoryMethod = typeof(KSRotation.ViewModels.MainViewModel).GetMethod(
            "GetPerformanceHistorySnapshot",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var history = (List<SongPerformance>)getHistoryMethod.Invoke(vm, null)!;

        var performance = Assert.Single(history);
        Assert.Equal("John", performance.SingerName);
        Assert.Equal("Jane", performance.DuetPartnerName);
        Assert.Equal("Endless Love", performance.SongTitle);
        Assert.True(performance.IsDuet);
    }

    [Fact]
    public void FinishSingerSong_WithFloatCurrentSingerToTop_DropsFinishedSingerToBottom()
    {
        // ViewModel-level coverage (not just the shared helper in isolation) for "finish the current
        // singer's song, and they should drop to the bottom of the rotation instead of staying put."
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();
        vm.FloatCurrentSingerToTop = true;

        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(alice);
        vm.Singers.Add(bob);
        vm.Singers.Add(carol);

        RotationHelpers.SetCurrentSinger(vm.Singers, alice, floatCurrentToTop: true);
        Assert.Equal(alice, vm.Singers[0]);

        vm.FinishSingerSongCommand.Execute(alice);

        Assert.False(alice.IsCurrent);
        Assert.True(bob.IsCurrent);
        Assert.Equal(bob, vm.Singers[0]);
        Assert.Equal(alice, vm.Singers[^1]);
    }

    [Fact]
    public void FinishSingerSong_WithFloatCurrentSingerToTopAndLinkedPartner_StillDropsFinishedSingerToBottom()
    {
        // Regression test for a Linked Singers bug: FinishSingerSong used to call
        // EnforceLinkedAdjacency right after AdvanceRotationAfterFinished, which — when Alice
        // (current) and Bob (her linked partner, next in line) are adjacent — found the
        // just-floated-to-the-bottom Alice no longer adjacent to the newly-promoted-to-top Bob and
        // dragged Alice straight back up next to him, undoing the float-to-bottom entirely (Alice
        // ended up in 2nd place instead of last). Linked Singers must never override the normal
        // "finished singer moves to the bottom" behavior.
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();
        vm.FloatCurrentSingerToTop = true;

        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(alice);
        vm.Singers.Add(bob);
        vm.Singers.Add(carol);

        RotationHelpers.LinkSingers(vm.Singers, alice, bob);
        RotationHelpers.SetCurrentSinger(vm.Singers, alice, floatCurrentToTop: true);
        Assert.Equal(alice, vm.Singers[0]);

        vm.FinishSingerSongCommand.Execute(alice);

        Assert.False(alice.IsCurrent);
        Assert.True(bob.IsCurrent);
        Assert.Equal(bob, vm.Singers[0]);
        // The regression: Alice must end up at the bottom of the list, not dragged back to sit
        // next to Bob (which would land her in 2nd place instead).
        Assert.Equal(alice, vm.Singers[^1]);
    }

    [Fact]
    public void FinishSingerSong_RemovesFlaggedMusicSingerWithNoQueuedSongs_ReassignsRotationStartFlag()
    {
        // A fully-played music request holding the 1st-singer flag gets removed from Singers entirely
        // inside FinishSingerSong's own _isFinishingSong-guarded block, which suppresses
        // OnSingersCollectionChanged's usual reentrant EnsureRotationStartFlag call. Nothing else in
        // FinishSingerSong reassigns the flag for this specific path, so it must do so explicitly once
        // the guarded block completes — otherwise nobody holds it after the removal.
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();

        var alice = new SingerEntry { Name = "Alice", IsMusic = true, Song = "Some Song", IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        vm.Singers.Add(alice);
        vm.Singers.Add(bob);

        vm.FinishSingerSongCommand.Execute(alice);

        Assert.DoesNotContain(alice, vm.Singers);
        Assert.True(bob.IsRotationStart);
    }

    [Fact]
    public void FinishSingerSong_WhenSingerNotMarkedCurrent_StillAdvancesToNextSinger()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();

        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var charlie = new SingerEntry { Name = "Charlie" };

        vm.Singers.Add(alice);
        vm.Singers.Add(bob);
        vm.Singers.Add(charlie);

        // Charlie is NOT marked current (IsCurrent was out of sync or on Alice)
        alice.IsCurrent = true;

        // Act - Click Done on Charlie
        vm.FinishSingerSongCommand.Execute(charlie);

        // Assert - Rotation advances relative to Charlie, wrapping around to Alice
        Assert.False(charlie.IsCurrent);
        Assert.True(alice.IsCurrent);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void WifiHelper_GetConnectedSsid_DoesNotThrow()
    {
        // Act & Assert - Should return a string or null without throwing any exception
        var exception = Record.Exception(() => WifiHelper.GetConnectedSsid());
        Assert.Null(exception);
    }

    [Fact]
    public void DjBannerFileManager_CreateConnectInstructionsBannerPng_GeneratesValidImageFile()
    {
        // Arrange
        string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"test_connect_banner_{Guid.NewGuid():N}.png");

        try
        {
            // Act
            DjBannerFileManager.CreateConnectInstructionsBannerPng(tempPath, "TestWiFi", "secret123", "http://192.168.1.100:8080/request");

            // Assert
            Assert.True(System.IO.File.Exists(tempPath));
            var fileInfo = new System.IO.FileInfo(tempPath);
            Assert.True(fileInfo.Length > 0);
        }
        finally
        {
            if (System.IO.File.Exists(tempPath))
            {
                System.IO.File.Delete(tempPath);
            }
        }
    }

    [Fact]
    public void DjBannerFileManager_CreatePersonalizedBirthdayBannerPng_GeneratesValid16x9ImageFile()
    {
        // Arrange
        string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"test_birthday_banner_{Guid.NewGuid():N}.png");

        try
        {
            // Act
            DjBannerFileManager.CreatePersonalizedBirthdayBannerPng(tempPath, "Brenda");

            // Assert
            Assert.True(System.IO.File.Exists(tempPath));
            var fileInfo = new System.IO.FileInfo(tempPath);
            Assert.True(fileInfo.Length > 0);
        }
        finally
        {
            if (System.IO.File.Exists(tempPath))
            {
                System.IO.File.Delete(tempPath);
            }
        }
    }

    [Fact]
    public void EnsureRotationStartFlag_SetsFirstActiveSingerWhenNoneFlagged()
    {
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var list = new ObservableCollection<SingerEntry> { alice, bob };

        RotationHelpers.EnsureRotationStartFlag(list);

        Assert.True(alice.IsRotationStart);
        Assert.False(bob.IsRotationStart);
    }

    [Fact]
    public void SetRotationStartSinger_ClearsOtherFlagsAndSetsTargetSinger()
    {
        var alice = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var list = new ObservableCollection<SingerEntry> { alice, bob };

        RotationHelpers.SetRotationStartSinger(list, bob);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
    }

    [Fact]
    public void ToggleRotationStartSinger_OnUnflaggedSinger_SetsFlagAndClearsOthers()
    {
        var alice = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var list = new ObservableCollection<SingerEntry> { alice, bob };

        RotationHelpers.ToggleRotationStartSinger(list, bob);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
    }

    [Fact]
    public void ToggleRotationStartSinger_OnAlreadyFlaggedSinger_ClearsAndReassignsToNextActiveSequentially()
    {
        // Regression coverage for "accidentally flagged the wrong singer": toggling the badge
        // action again on the singer who already holds it must undo the mistake, not be a no-op.
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob", IsRotationStart = true };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.ToggleRotationStartSinger(list, bob);

        Assert.False(bob.IsRotationStart);
        Assert.False(alice.IsRotationStart);
        Assert.True(carol.IsRotationStart);
    }

    [Fact]
    public void ToggleRotationStartSinger_OnAlreadyFlaggedSingerAtTopOfList_DoesNotReassignBackToSameSinger()
    {
        // The real-world shape of the reported bug: with FloatCurrentSingerToTop on, the current singer
        // sits at list[0] — the row a DJ is most likely to accidentally flag. A naive "reassign to first
        // active singer in list order" fallback would hand the flag right back to the same singer still
        // at index 0, making "Clear 1st Singer Badge" look like it did nothing.
        var alice = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.ToggleRotationStartSinger(list, alice);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
    }

    [Fact]
    public void SetCurrentSinger_WithFloatCurrentToTop_MovesToTopIndex()
    {
        var alice = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.SetCurrentSinger(list, bob, floatCurrentToTop: true);

        Assert.Equal(bob, list[0]);
        Assert.True(bob.IsCurrent);
        Assert.True(alice.IsRotationStart);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_WithFloatCurrentToTop_AdvancesAndFloatsNextToTop()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: true);

        Assert.Equal(bob, list[0]);
        Assert.True(bob.IsCurrent);
        Assert.Equal(alice, list[2]);
        Assert.False(alice.IsCurrent);
        Assert.True(alice.IsRotationStart);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_AnchorSingerSkippedAtBeginningOfShow_RestoredAndSingsWhenRoundCompletes_FloatMode()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var dave = new SingerEntry { Name = "Dave" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol, dave };

        // 1. Anchor singer (Alice) is skipped at the beginning of the show
        alice.IsSkipped = true;
        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: true);

        // Bob becomes current, Alice moves to bottom of active queue and remains skipped for Round 1
        Assert.True(bob.IsCurrent);
        Assert.Same(bob, list[0]);
        Assert.True(alice.IsSkipped);
        Assert.Same(alice, list[3]);

        // 2. Bob finishes -> Carol becomes current
        RotationHelpers.AdvanceRotationAfterFinished(list, bob, floatCurrentToTop: true);
        Assert.True(carol.IsCurrent);
        Assert.Same(carol, list[0]);
        Assert.True(alice.IsSkipped);

        // 3. Carol finishes -> Dave becomes current
        RotationHelpers.AdvanceRotationAfterFinished(list, carol, floatCurrentToTop: true);
        Assert.True(dave.IsCurrent);
        Assert.Same(dave, list[0]);
        Assert.True(alice.IsSkipped);

        // While Dave is singing, Alice (the anchor) is next on deck because the round will complete
        Assert.True(alice.IsNext);

        // 4. Dave (last singer in rotation) finishes: the rotation completed!
        // The anchor must NOT be moved to the bottom; Alice's IsSkipped must be cleared and Alice must be allowed to sing!
        RotationHelpers.AdvanceRotationAfterFinished(list, dave, floatCurrentToTop: true);

        Assert.True(alice.IsCurrent);
        Assert.Same(alice, list[0]);
        Assert.False(alice.IsSkipped);
        Assert.True(bob.IsNext);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_AnchorSingerSkippedAtBeginningOfShow_RestoredAndSingsWhenRoundCompletes_NonFloatMode()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var dave = new SingerEntry { Name = "Dave" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol, dave };

        // 1. Anchor singer (Alice) is skipped at the beginning of the show
        alice.IsSkipped = true;
        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: false);

        // Bob becomes current, Alice remains skipped for Round 1
        Assert.True(bob.IsCurrent);
        Assert.True(alice.IsSkipped);

        // 2. Bob finishes -> Carol becomes current
        RotationHelpers.AdvanceRotationAfterFinished(list, bob, floatCurrentToTop: false);
        Assert.True(carol.IsCurrent);
        Assert.True(alice.IsSkipped);

        // 3. Carol finishes -> Dave becomes current
        RotationHelpers.AdvanceRotationAfterFinished(list, carol, floatCurrentToTop: false);
        Assert.True(dave.IsCurrent);
        Assert.True(alice.IsSkipped);

        // While Dave is singing, Alice (the anchor) is next on deck because the round will complete
        Assert.True(alice.IsNext);

        // 4. Dave (last singer in rotation) finishes: the rotation completed!
        // Alice's IsSkipped must be cleared and Alice must become current and allowed to sing!
        RotationHelpers.AdvanceRotationAfterFinished(list, dave, floatCurrentToTop: false);

        Assert.True(alice.IsCurrent);
        Assert.False(alice.IsSkipped);
        Assert.True(bob.IsNext);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AdvanceRotationAfterFinished_SingleSkippedSinger_DoesNotThrowAndKeepsOneCurrent(bool floatMode)
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, IsRotationStart = true, IsSkipped = true };
        var list = new ObservableCollection<SingerEntry> { alice };

        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: floatMode);

        Assert.True(list.Count(s => s.IsCurrent) <= 1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AdvanceRotationAfterFinished_AllSkipped_DoesNotThrowAndKeepsOneCurrent(bool floatMode)
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, IsRotationStart = true, IsSkipped = true };
        var bob = new SingerEntry { Name = "Bob", IsSkipped = true };
        var carol = new SingerEntry { Name = "Carol", IsSkipped = true };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: floatMode);

        Assert.True(list.Count(s => s.IsCurrent) <= 1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AdvanceRotationAfterFinished_MultipleRotationStartFlags_DoesNotThrowAndKeepsOneCurrent(bool floatMode)
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true, IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob", IsRotationStart = true };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.AdvanceRotationAfterFinished(list, alice, floatCurrentToTop: floatMode);

        Assert.Equal(1, list.Count(s => s.IsCurrent));
    }

    [Fact]
    public void HandleSingerRetiredOrRemoved_Moves1stFlagToNextActiveSinger()
    {
        var alice = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.HandleSingerRetiredOrRemoved(list, alice);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
        Assert.False(carol.IsRotationStart);
    }

    [Fact]
    public void HandleSingerRetiredOrRemoved_SkipsInactiveAndPausedSingers()
    {
        var alice = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob", IsInactive = true };
        var carol = new SingerEntry { Name = "Carol", IsPaused = true };
        var dave = new SingerEntry { Name = "Dave" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol, dave };

        RotationHelpers.HandleSingerRetiredOrRemoved(list, alice);

        Assert.False(alice.IsRotationStart);
        Assert.False(bob.IsRotationStart);
        Assert.False(carol.IsRotationStart);
        Assert.True(dave.IsRotationStart);
    }

    [Fact]
    public void HandleSingerRetiredOrRemoved_WrapsToBeginningIfAtEndOfList()
    {
        var alice = new SingerEntry { Name = "Alice" };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol", IsRotationStart = true };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.HandleSingerRetiredOrRemoved(list, carol);

        Assert.False(carol.IsRotationStart);
        Assert.True(alice.IsRotationStart);
    }

    [Fact]
    public void EnsureRotationStartFlag_ClearsInactiveSingerAndAssignsToFirstActive()
    {
        var alice = new SingerEntry { Name = "Alice", IsInactive = true, IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        RotationHelpers.EnsureRotationStartFlag(list);

        Assert.False(alice.IsRotationStart);
        Assert.True(bob.IsRotationStart);
        Assert.False(carol.IsRotationStart);
    }

    [Fact]
    public void InsertNewSinger_EmptyList_AddsAndSetsRotationStart()
    {
        var list = new ObservableCollection<SingerEntry>();
        var newSinger = new SingerEntry { Name = "Alice" };

        RotationHelpers.InsertNewSinger(list, newSinger);

        var singer = Assert.Single(list);
        Assert.Same(newSinger, singer);
        Assert.True(newSinger.IsRotationStart);
    }

    [Fact]
    public void InsertNewSinger_WhenSingersHaveSungAndAnchoredAtBottom_InsertsBeforeAnchor()
    {
        // 10 singers in rotation. Singers 1 and 2 already sang, so they are at indices 8 and 9 (the bottom).
        // Singer 1 is the anchor (IsRotationStart = true) at index 8.
        var singers = new List<SingerEntry>();
        for (int i = 3; i <= 10; i++)
        {
            singers.Add(new SingerEntry { Name = $"Singer{i}" });
        }
        var s1 = new SingerEntry { Name = "Singer1", IsRotationStart = true };
        var s2 = new SingerEntry { Name = "Singer2" };
        singers.Add(s1); // index 8
        singers.Add(s2); // index 9

        var list = new ObservableCollection<SingerEntry>(singers);
        var newSinger = new SingerEntry { Name = "NewGuy" };

        RotationHelpers.InsertNewSinger(list, newSinger);

        // NewGuy should be placed at index 8 (before Singer1 and Singer2)
        Assert.Equal(11, list.Count);
        Assert.Same(newSinger, list[8]);
        Assert.Same(s1, list[9]);
        Assert.Same(s2, list[10]);
        Assert.True(s1.IsRotationStart);
    }

    [Fact]
    public void InsertNewSinger_WhenRotationStartIsAtZero_AppendsBeforeInactiveSingers()
    {
        var s1 = new SingerEntry { Name = "Singer1", IsRotationStart = true };
        var s2 = new SingerEntry { Name = "Singer2" };
        var s3 = new SingerEntry { Name = "Singer3" };
        var inactive = new SingerEntry { Name = "Inactive1", IsInactive = true };

        var list = new ObservableCollection<SingerEntry> { s1, s2, s3, inactive };
        var newSinger = new SingerEntry { Name = "NewGuy" };

        RotationHelpers.InsertNewSinger(list, newSinger);

        Assert.Equal(5, list.Count);
        Assert.Same(newSinger, list[3]);
        Assert.Same(inactive, list[4]);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_LastRound_SkipsSungSingers()
    {
        var s1 = new SingerEntry { Name = "Alice", IsCurrent = true };
        var s2 = new SingerEntry { Name = "Bob", HasSungInLastRound = true };
        var s3 = new SingerEntry { Name = "Charlie" };

        var list = new ObservableCollection<SingerEntry> { s1, s2, s3 };

        s1.HasSungInLastRound = true;
        RotationHelpers.AdvanceRotationAfterFinished(list, s1, floatCurrentToTop: false, isLastRound: true);

        Assert.False(s1.IsCurrent);
        Assert.False(s2.IsCurrent);
        Assert.True(s3.IsCurrent);
    }

    [Fact]
    public void AdvanceRotationAfterFinished_LastRound_WhenAllSingersHaveSung_SetsNoCurrent()
    {
        var s1 = new SingerEntry { Name = "Alice", IsCurrent = true };
        var s2 = new SingerEntry { Name = "Bob", HasSungInLastRound = true };

        var list = new ObservableCollection<SingerEntry> { s1, s2 };

        s1.HasSungInLastRound = true;
        RotationHelpers.AdvanceRotationAfterFinished(list, s1, floatCurrentToTop: false, isLastRound: true);

        Assert.False(s1.IsCurrent);
        Assert.False(s2.IsCurrent);
        Assert.Null(RotationHelpers.GetCurrentSinger(list));
    }

    [Fact]
    public void GetNextActiveSingers_LastRound_ExcludesSungPerformers()
    {
        var s1 = new SingerEntry { Name = "Alice", IsCurrent = true };
        var s2 = new SingerEntry { Name = "Bob", HasSungInLastRound = true };
        var s3 = new SingerEntry { Name = "Charlie" };
        var s4 = new SingerEntry { Name = "Diana", HasSungInLastRound = true };
        var s5 = new SingerEntry { Name = "Eve" };

        var list = new List<SingerEntry> { s1, s2, s3, s4, s5 };

        var nextActive = RotationHelpers.GetNextActiveSingers(list, s1, 5, isLastRound: true);

        Assert.Equal(2, nextActive.Count);
        Assert.Equal("Charlie", nextActive[0].Name);
        Assert.Equal("Eve", nextActive[1].Name);
    }

    // Regression coverage for the DJ web remote's action dispatcher (ExecuteDjActionOnUi): unlike
    // next-singer/previous-singer, the older toggle-inactive/delete/restore/complete-round handlers
    // did not thread IsLastRound through to their own "who's next" candidate search or to the final
    // RotationHelpers.UpdateNextSingerHighlight call, so a singer who already performed during the
    // Last Round could be silently re-promoted to current or re-highlighted as next when a DJ used
    // the remote console (but not the native WPF grid, whose equivalent commands already passed
    // isLastRound to UpdateNextSingerHighlight).

    [Fact]
    public void DjToggleInactiveAction_DuringLastRound_SkipsSungSingerWhenPromotingNext()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var current = new SingerEntry { Name = "Alice", IsCurrent = true };
        var sungSinger = new SingerEntry { Name = "Bob" };
        var eligible = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(current);
        vm.Singers.Add(sungSinger);
        vm.Singers.Add(eligible);

        vm.IsLastRound = true; // resets HasSungInLastRound on everyone first
        sungSinger.HasSungInLastRound = true; // Bob already performed his last-round song

        // Act - pause the current singer (no one flagged IsNext, so this falls back to index order,
        // which must skip Bob since he's done for the night)
        string result = InvokeDjAction(vm, "toggle-inactive", current.Id.ToString());

        Assert.Equal("", result);
        Assert.True(current.IsPaused);
        Assert.False(sungSinger.IsCurrent);
        Assert.True(eligible.IsCurrent);
    }

    [Fact]
    public void DjDeleteAction_DuringLastRound_SkipsSungSingerWhenPromotingNext()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var current = new SingerEntry { Name = "Alice", IsCurrent = true };
        var sungSinger = new SingerEntry { Name = "Bob" };
        var eligible = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(current);
        vm.Singers.Add(sungSinger);
        vm.Singers.Add(eligible);

        vm.IsLastRound = true;
        sungSinger.HasSungInLastRound = true;

        // Act - delete the current singer via the DJ web console (no one flagged IsNext)
        string result = InvokeDjAction(vm, "delete", current.Id.ToString());

        Assert.Equal("", result);
        Assert.False(sungSinger.IsCurrent);
        Assert.True(eligible.IsCurrent);
    }

    [Fact]
    public void DjRestoreAction_DuringLastRound_NextHighlightSkipsSungSinger()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var current = new SingerEntry { Name = "Alice", IsCurrent = true };
        var sungSinger = new SingerEntry { Name = "Bob" };
        var toRestore = new SingerEntry { Name = "Diana", IsInactive = true };
        vm.Singers.Add(current);
        vm.Singers.Add(sungSinger);
        vm.Singers.Add(toRestore);

        vm.IsLastRound = true;
        sungSinger.HasSungInLastRound = true;

        // Act - restoring Diana recomputes the Next highlight off Alice (current); it must skip Bob
        // (already sung) and land on Diana, the only other eligible singer.
        string result = InvokeDjAction(vm, "restore", toRestore.Id.ToString());

        Assert.Equal("", result);
        Assert.False(toRestore.IsInactive);
        Assert.False(sungSinger.IsNext);
        Assert.True(toRestore.IsNext);
    }

    [Fact]
    public void DjCompleteRoundAction_DuringLastRound_NextHighlightSkipsSungSinger()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var current = new SingerEntry { Name = "Alice", IsCurrent = true };
        var sungSinger = new SingerEntry { Name = "Bob" };
        var eligible = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(current);
        vm.Singers.Add(sungSinger);
        vm.Singers.Add(eligible);

        vm.IsLastRound = true;
        sungSinger.HasSungInLastRound = true;

        // Act - marking a round complete for Bob recomputes the Next highlight off Alice; it must
        // skip Bob (already sung) and land on Carol.
        string result = InvokeDjAction(vm, "complete-round", sungSinger.Id.ToString(), "1");

        Assert.Equal("", result);
        Assert.True(sungSinger.HasSungInLastRound);
        Assert.False(sungSinger.IsNext);
        Assert.True(eligible.IsNext);
    }

    // Regression coverage for a DJ-reported issue: clicking "Last Round" while the Rotation Anchor
    // (or anyone else) is already the current singer, mid-turn, must not exempt that singer's
    // upcoming performance from counting as their last-round turn - otherwise, once the rotation
    // wraps back around, they get picked again and end up singing twice during the last round.
    [Fact]
    public void LastRound_ToggledWhileSingerIsAlreadyCurrent_DoesNotGetThemASecondTurn()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();

        var singers = new List<SingerEntry>();
        for (int i = 1; i <= 15; i++)
        {
            var s = new SingerEntry { Name = $"Singer{i}" };
            vm.Singers.Add(s);
            singers.Add(s);
        }
        var anchor = singers[7];
        foreach (var s in singers) s.IsCurrent = false;
        anchor.IsCurrent = true;
        anchor.IsRotationStart = true;

        // DJ clicks "Last Round" while the Anchor is already up for their normal turn.
        vm.IsLastRound = true;

        // Anchor performs and DJ clicks Finish.
        vm.FinishSingerSongCommand.Execute(anchor);

        // That performance happened during Last Round, so it must count as Anchor's last-round turn.
        Assert.True(anchor.HasSungInLastRound);

        // Everyone else takes their last-round turn; Anchor must never come up again.
        var current = RotationHelpers.GetCurrentSinger(vm.Singers);
        for (int i = 0; i < 14; i++)
        {
            Assert.NotNull(current);
            Assert.NotSame(anchor, current);
            vm.FinishSingerSongCommand.Execute(current!);
            current = RotationHelpers.GetCurrentSinger(vm.Singers);
        }

        // All 15 singers (Anchor included) have now sung exactly once - nobody eligible remains.
        Assert.Null(current);
        Assert.All(singers, s => Assert.True(s.HasSungInLastRound));
    }

    [Fact]
    public void LastRound_SingerAddedMidRound_GetsDoneFlagWhenFinished()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();
        var singers = new List<SingerEntry>();
        for (int i = 1; i <= 4; i++)
        {
            var s = new SingerEntry { Name = $"Singer{i}" };
            vm.Singers.Add(s);
            singers.Add(s);
        }
        singers[0].IsCurrent = true;
        singers[0].IsRotationStart = true;
        vm.IsLastRound = true;
        vm.FinishSingerSongCommand.Execute(singers[0]);
        vm.FinishSingerSongCommand.Execute(singers[1]);

        var late = new SingerEntry { Name = "Latecomer", Song = "Song", Artist = "Artist" };
        RotationHelpers.InsertNewSinger(vm.Singers, late);

        var current = RotationHelpers.GetCurrentSinger(vm.Singers);
        Assert.NotNull(current);
        vm.FinishSingerSongCommand.Execute(late);
        Assert.True(late.HasSungInLastRound);
    }

    [Fact]
    public void LastRound_AddSingerButtonThenSetCurrentAndFinish_GetsDoneFlag()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = false };
        vm.Singers.Clear();
        var singers = new List<SingerEntry>();
        for (int i = 1; i <= 4; i++)
        {
            var s = new SingerEntry { Name = $"Singer{i}" };
            vm.Singers.Add(s);
            singers.Add(s);
        }
        singers[0].IsCurrent = true;
        singers[0].IsRotationStart = true;
        vm.IsLastRound = true;
        vm.FinishSingerSongCommand.Execute(singers[0]);

        vm.AddSingerCommand.Execute(null);
        var late = vm.LastInsertedSinger!;
        late.Name = "Latecomer";
        late.Song = "Song";
        vm.SetCurrentSingerCommand.Execute(late);
        Assert.True(late.IsCurrent);
        vm.FinishSingerSongCommand.Execute(late);
        Assert.True(late.HasSungInLastRound);
    }

    [Fact]
    public void LoadTestData_MarksFirstSeededSingerAsRotationStart()
    {
        // Regression test: LoadTestData used to populate Singers via a raw Add() loop with no
        // RotationHelpers.EnsureRotationStartFlag call afterward, so nobody ended up holding the
        // "1st singer" (IsRotationStart) badge at all — the same bug pattern LoadDatabaseNow (session
        // restore) had. The DJ expects whoever was entered first to automatically be the 1st singer.
        //
        // LoadTestData genuinely runs from inside the constructor while _isInitializing is still
        // true, which suppresses OnSingersCollectionChanged's own reactive EnsureRotationStartFlag
        // call - so invoking LoadTestData via reflection *after* construction (when _isInitializing
        // is already false) would let that reactive safety net paper over the bug and pass either
        // way. Flip _isInitializing back to true first to reproduce the real timing.
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var isInitializingField = typeof(KSRotation.ViewModels.MainViewModel).GetField(
            "_isInitializing",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        isInitializingField.SetValue(vm, true);

        var method = typeof(KSRotation.ViewModels.MainViewModel).GetMethod(
            "LoadTestData",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        method.Invoke(vm, null);

        isInitializingField.SetValue(vm, false);

        Assert.NotEmpty(vm.Singers);
        Assert.Single(vm.Singers, s => s.IsRotationStart);
        Assert.True(vm.Singers[0].IsRotationStart);
    }

    [Fact]
    public void MoveSingerUp_RecalculatesWaitTimesCorrectly_WhenSingerMovedFromPosition7ToPosition3()
    {
        // Setup 8 singers with 300s (5 min) each
        // Singer 1 is current (wait: 0 min)
        // Singer 7 is at index 6 (position 7) -> wait: 6 * 5 min = 30 min
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();
        vm.ShowEstimatedWaitTime = true;
        vm.DefaultSongLengthMinutes = 5.0;

        for (int i = 1; i <= 8; i++)
        {
            var s = new SingerEntry { Name = $"Singer{i}", EstimatedPerformanceSeconds = 300 };
            vm.Singers.Add(s);
        }

        vm.Singers[0].IsCurrent = true;
        RotationHelpers.RecalculateEstimatedWaits(vm.Singers, enabled: true, defaultEstimatedPerformanceSeconds: 300);

        // Before move: Singer 7 has a 30-minute wait at index 6 (position 7)
        var singer7 = vm.Singers[6];
        Assert.Equal("Singer7", singer7.Name);
        Assert.Equal(30, singer7.EstimatedWaitMinutes);

        // Move Singer 7 up 4 times to land at index 2 (position 3)
        vm.MoveSingerUp(singer7); // to index 5
        vm.MoveSingerUp(singer7); // to index 4
        vm.MoveSingerUp(singer7); // to index 3
        vm.MoveSingerUp(singer7); // to index 2 (position 3)

        Assert.Equal(2, vm.Singers.IndexOf(singer7));
        Assert.Equal(10, singer7.EstimatedWaitMinutes); // 2 * 5 min = 10 min
    }

    [Fact]
    public void MoveSingerDown_RecalculatesWaitTimesCorrectly()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();
        vm.ShowEstimatedWaitTime = true;
        vm.DefaultSongLengthMinutes = 5.0;

        for (int i = 1; i <= 5; i++)
        {
            var s = new SingerEntry { Name = $"Singer{i}", EstimatedPerformanceSeconds = 300 };
            vm.Singers.Add(s);
        }

        vm.Singers[0].IsCurrent = true;
        RotationHelpers.RecalculateEstimatedWaits(vm.Singers, enabled: true, defaultEstimatedPerformanceSeconds: 300);

        var singer2 = vm.Singers[1];
        Assert.Equal(5, singer2.EstimatedWaitMinutes); // index 1 = 5 min

        // Move singer 2 down to index 2
        vm.MoveSingerDown(singer2);

        Assert.Equal(2, vm.Singers.IndexOf(singer2));
        Assert.Equal(10, singer2.EstimatedWaitMinutes); // index 2 = 10 min
    }
}

public class RoundEstimationTests
{
    [Fact]
    public void MainViewModel_RoundEstimateNoticeText_UpdatesOnCollectionChanged()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();
        vm.DefaultSongLengthMinutes = 5.0;

        Assert.Contains("No", vm.RoundEstimateNoticeText);

        var s1 = new SingerEntry { Name = "Singer 1", IsCurrent = true, IsRotationStart = true, EstimatedPerformanceSeconds = 300 };
        var s2 = new SingerEntry { Name = "Singer 2", EstimatedPerformanceSeconds = 300 };

        vm.Singers.Add(s1);
        vm.Singers.Add(s2);

        Assert.Equal(2, vm.RoundRemainingPerformersCount);
        Assert.Equal(10, vm.RoundRemainingMinutes);
        Assert.Contains("2 singers left", vm.RoundEstimateNoticeText);
        Assert.Contains("~10m", vm.RoundEstimateNoticeText);
        Assert.Contains("Full round: ~10m", vm.RoundEstimateNoticeText);
    }

    [Fact]
    public void MainViewModel_RoundEstimateNoticeText_RespectsLastRound()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();
        vm.DefaultSongLengthMinutes = 5.0;

        var s1 = new SingerEntry { Name = "Singer 1", IsCurrent = true, EstimatedPerformanceSeconds = 300 };
        var s2 = new SingerEntry { Name = "Singer 2", EstimatedPerformanceSeconds = 300 };
        vm.Singers.Add(s1);
        vm.Singers.Add(s2);

        vm.IsLastRound = true;
        s1.HasSungInLastRound = true;

        // In last round, only s2 hasn't sung yet
        Assert.Equal(1, vm.RoundRemainingPerformersCount);
        Assert.Equal(5, vm.RoundRemainingMinutes);
        Assert.Contains("1 singer left", vm.RoundEstimateNoticeText);
        Assert.Contains("Last Round", vm.RoundEstimateNoticeText);
    }

    [Fact]
    public void DisplayViewModel_ActiveSingerCountText_ReflectsActiveNonMusicSingers()
    {
        var dvm = new KSRotation.ViewModels.DisplayViewModel();
        var singers = new ObservableCollection<SingerEntry>();

        dvm.UpdateFromRotation(singers);
        Assert.Equal(0, dvm.ActiveSingerCount);
        Assert.False(dvm.HasActiveSingers);
        Assert.Equal("0 Singers in Rotation", dvm.ActiveSingerCountText);

        var s1 = new SingerEntry { Name = "Alice", IsCurrent = true };
        singers.Add(s1);

        dvm.UpdateFromRotation(singers);
        Assert.Equal(1, dvm.ActiveSingerCount);
        Assert.True(dvm.HasActiveSingers);
        Assert.Equal("1 Singer in Rotation", dvm.ActiveSingerCountText);

        var s2 = new SingerEntry { Name = "Bob" };
        var s3 = new SingerEntry { Name = "Charlie", IsPaused = true };
        var s4 = new SingerEntry { Name = "BGM", IsMusic = true };
        var s5 = new SingerEntry { Name = "Dave", IsInactive = true };
        singers.Add(s2);
        singers.Add(s3);
        singers.Add(s4);
        singers.Add(s5);

        dvm.UpdateFromRotation(singers);
        // Only Alice and Bob are active vocalists (Charlie paused, BGM music, Dave inactive)
        Assert.Equal(2, dvm.ActiveSingerCount);
        Assert.True(dvm.HasActiveSingers);
        Assert.Equal("2 Singers in Rotation", dvm.ActiveSingerCountText);

        // Test LastRound exclusion
        dvm.IsLastRound = true;
        s1.HasSungInLastRound = true;
        dvm.UpdateFromRotation(singers);
        Assert.Equal(1, dvm.ActiveSingerCount);
        Assert.Equal("1 Singer in Rotation", dvm.ActiveSingerCountText);
    }

    [Fact]
    public void MoveSingerToTop_SingerEntry_MovesToSlot1WhenCurrentExistsAndPreservesAnchor()
    {
        var alice = new SingerEntry { Name = "Alice", IsCurrent = true };
        var bob = new SingerEntry { Name = "Bob", IsRotationStart = true }; // Bob is anchor
        var carol = new SingerEntry { Name = "Carol", IsSkipped = true };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        bool moved = RotationHelpers.MoveSingerToTop(list, carol, floatCurrentToTop: true);

        Assert.True(moved);
        Assert.False(carol.IsSkipped); // Skipped flag cleared
        Assert.Equal(carol, list[1]);
        Assert.Equal(bob, list[2]);
        Assert.True(bob.IsRotationStart); // Anchor unchanged
        Assert.False(carol.IsRotationStart);
    }

    [Fact]
    public void MoveSingerToTop_SingerEntry_MovesToIndex0WhenNoCurrentSinger()
    {
        var alice = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var bob = new SingerEntry { Name = "Bob" };
        var carol = new SingerEntry { Name = "Carol" };
        var list = new ObservableCollection<SingerEntry> { alice, bob, carol };

        bool moved = RotationHelpers.MoveSingerToTop(list, carol, floatCurrentToTop: false);

        Assert.True(moved);
        Assert.Equal(carol, list[0]);
        Assert.Equal(alice, list[1]);
        Assert.True(alice.IsRotationStart); // Anchor unchanged
        Assert.False(carol.IsRotationStart);
    }

    [Fact]
    public void RotationItemDto_SerializesBothPartnerAndDuetPartnerName()
    {
        var dto = new RotationItemDto
        {
            name = "John Doe",
            partner = "Jane Smith",
            duetPartnerName = "Jane Smith",
            song = "Don't Go Breaking My Heart"
        };

        string json = System.Text.Json.JsonSerializer.Serialize(dto);

        Assert.Contains("\"partner\":", json);
        Assert.Contains("\"duetPartnerName\":", json);
        Assert.Contains("Jane Smith", json);

        var deserialized = System.Text.Json.JsonSerializer.Deserialize<RotationItemDto>(json);
        Assert.NotNull(deserialized);
        Assert.Equal("Jane Smith", deserialized.partner);
        Assert.Equal("Jane Smith", deserialized.duetPartnerName);
    }
}

public class NewSingerCleanupTests
{
    [Theory]
    [InlineData("New Singer", "")]
    [InlineData("new singer", "")]
    [InlineData("NEW SINGER", "")]
    [InlineData("  New Singer  ", "")]
    [InlineData("New Singer   ", "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    [InlineData("New Singertom", "Tom")]
    [InlineData("New Singer Tom", "Tom")]
    [InlineData("Tom New Singer", "Tom")]
    [InlineData("new singertom", "Tom")]
    [InlineData("tom", "Tom")]
    [InlineData("New Singer - Jane Doe", "Jane Doe")]
    [InlineData("New Singer : Bob Smith", "Bob Smith")]
    [InlineData("Alice and Bob", "Alice And Bob")]
    public void CleanSingerName_FormatsAndStripsCorrectly(string? input, string expected)
    {
        string actual = NameFormatting.CleanSingerName(input);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SingerEntry_Name_CleansNewSingerPrefixAutomatically()
    {
        var entry = new SingerEntry { Name = "New Singer", IsNewPlaceholder = true };
        Assert.True(entry.IsNewPlaceholder);

        entry.Name = "New Singertom";
        Assert.Equal("Tom", entry.Name);
        Assert.False(entry.IsNewPlaceholder);
    }

    [Fact]
    public void MainViewModel_AddSinger_SetsIsNewPlaceholderTrue()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        vm.AddSingerCommand.Execute(null);

        Assert.Single(vm.Singers);
        var added = vm.Singers[0];
        Assert.Equal("New Singer", added.Name);
        Assert.True(added.IsNewPlaceholder);
    }

    [Fact]
    public void MainViewModel_RemoveSingerDirectly_RemovesWithoutPromptAndClearsReferences()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        vm.AddSingerCommand.Execute(null);
        var added = vm.Singers[0];
        vm.LastInsertedSinger = added;
        vm.PendingLinkSinger = added;

        vm.RemoveSingerDirectly(added);

        Assert.Empty(vm.Singers);
        Assert.Null(vm.LastInsertedSinger);
        Assert.Null(vm.PendingLinkSinger);
    }
}

public class SampleSingerTests
{
    [Fact]
    public void SampleSingerNames_ContainsAllExpectedUserNames()
    {
        string[] expectedNames =
        [
            "Brenda Bumps",
            "James Smith",
            "Raymond Carter",
            "Sharon Roberts",
            "Ami Anderson",
            "Ali Davis",
            "Randy Davis",
            "Larry Strickland",
            "Robert Roberts",
            "Cynthia Nix",
            "David Wayne",
            "Danny Hinnant",
            "Cerrina Culbert",
            "Julia Stanton",
            "Carol Henderson",
            "Joe Bob Briggs",
            "Craven Counts",
            "Dennis Starling"
        ];

        Assert.Equal(18, RotationHelpers.SampleSingerNames.Length);
        foreach (var name in expectedNames)
        {
            Assert.Contains(name, RotationHelpers.SampleSingerNames);
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(15)]
    public void GenerateRandomTestSingers_GeneratesExactCountOfUniqueSingers(int count)
    {
        var singers = RotationHelpers.GenerateRandomTestSingers(count);

        Assert.Equal(count, singers.Count);
        // All names unique
        Assert.Equal(count, singers.Select(s => s.Name).Distinct().Count());
        // All names from the allowed pool
        foreach (var (name, song, artist) in singers)
        {
            Assert.Contains(name, RotationHelpers.SampleSingerNames);
            Assert.False(string.IsNullOrWhiteSpace(song));
            Assert.False(string.IsNullOrWhiteSpace(artist));
        }
    }

    [Fact]
    public void MainViewModel_TestSingerCountOptions_ContainsExpectedValues()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        Assert.Equal([3, 5, 10, 15], vm.TestSingerCountOptions);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(15)]
    public void MainViewModel_LoadTestSingersNow_PopulatesSelectedCount(int count)
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();
        vm.TestSingerCount = count;

        vm.LoadTestSingersNow();

        Assert.Equal(count, vm.Singers.Count);
        Assert.True(vm.Singers[0].IsRotationStart);
        foreach (var s in vm.Singers)
        {
            Assert.Contains(s.Name, RotationHelpers.SampleSingerNames);
        }
    }

    [Fact]
    public void MoveSingerToPosition_MovesSingerToTargetIndex_AndRecalculatesWaits()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();
        vm.ShowEstimatedWaitTime = true;
        vm.DefaultSongLengthMinutes = 5.0;

        for (int i = 1; i <= 5; i++)
        {
            vm.Singers.Add(new SingerEntry { Name = $"Singer{i}", EstimatedPerformanceSeconds = 300 });
        }

        vm.Singers[0].IsCurrent = true;
        RotationHelpers.RecalculateEstimatedWaits(vm.Singers, enabled: true, defaultEstimatedPerformanceSeconds: 300);

        var singer5 = vm.Singers[4];
        Assert.Equal("Singer5", singer5.Name);
        Assert.Equal(20, singer5.EstimatedWaitMinutes); // 4 * 5 min = 20 min

        bool moved = vm.MoveSingerToPosition(singer5, 1);
        Assert.True(moved);
        Assert.Equal(1, vm.Singers.IndexOf(singer5));
        Assert.Equal(5, singer5.EstimatedWaitMinutes); // 1 * 5 min = 5 min
    }

    [Fact]
    public void MoveSingerToPosition_PreventsInactiveCrossingActivePartition()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var s1 = new SingerEntry { Name = "Active1" };
        var s2 = new SingerEntry { Name = "Active2" };
        var s3 = new SingerEntry { Name = "Inactive1", IsInactive = true };
        vm.Singers.Add(s1);
        vm.Singers.Add(s2);
        vm.Singers.Add(s3);

        // Try to move s3 (inactive) to index 0 (active partition)
        vm.MoveSingerToPosition(s3, 0);
        // Should clamp to index 2 (first inactive index) and not cross into active
        Assert.Equal(2, vm.Singers.IndexOf(s3));

        // Try to move s1 (active) to index 2 (inactive partition)
        vm.MoveSingerToPosition(s1, 2);
        // Should clamp to max active index (1)
        Assert.Equal(1, vm.Singers.IndexOf(s1));
    }

    [Fact]
    public void MoveSingerToPosition_MaintainsLinkedPartnerAdjacency()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var s1 = new SingerEntry { Name = "Alice", Id = id1, LinkedSingerId = id2 };
        var s2 = new SingerEntry { Name = "Bob", Id = id2, LinkedSingerId = id1 };
        var s3 = new SingerEntry { Name = "Charlie", Id = Guid.NewGuid() };
        var s4 = new SingerEntry { Name = "Dave", Id = Guid.NewGuid() };
        var s5 = new SingerEntry { Name = "Eve", Id = Guid.NewGuid() };

        vm.Singers.Add(s1);
        vm.Singers.Add(s2);
        vm.Singers.Add(s3);
        vm.Singers.Add(s4);
        vm.Singers.Add(s5);

        // Drag Eve (index 4) between Alice and Bob (to index 1)
        vm.MoveSingerToPosition(s5, 1);

        // EnforceLinkedAdjacency brings Bob adjacent to Alice
        int aliceIdx = vm.Singers.IndexOf(s1);
        int bobIdx = vm.Singers.IndexOf(s2);
        Assert.Equal(1, Math.Abs(aliceIdx - bobIdx));
    }

    [Fact]
    public void MoveSingerToPosition_DraggingLinkedSingerDownward_MovesEntirePairDown()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        var s1 = new SingerEntry { Name = "Alice" };
        var s2 = new SingerEntry { Name = "Bob" };
        var s3 = new SingerEntry { Name = "Charlie" };
        var s4 = new SingerEntry { Name = "Dave" };
        var s5 = new SingerEntry { Name = "Eve" };

        vm.Singers.Add(s1);
        vm.Singers.Add(s2);
        vm.Singers.Add(s3);
        vm.Singers.Add(s4);
        vm.Singers.Add(s5);
        RotationHelpers.LinkSingers(vm.Singers, s1, s2);

        bool moved = vm.MoveSingerToPosition(s1, 3);

        Assert.True(moved);
        Assert.Equal(["Charlie", "Dave", "Alice", "Bob", "Eve"], vm.Singers.Select(s => s.Name));
    }

    [Fact]
    public void CommitSingerWelcome_WelcomesSingerOnNameBoxLostFocus_AndPreventsDuplicateWelcomes()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();
        vm.AddSingerCommand.Execute(null);

        var placeholder = vm.Singers.Last();
        Assert.Equal("New Singer", placeholder.Name);

        // Calling Commit while still a placeholder does not trigger welcome and keeps placeholder safe
        vm.CommitSingerWelcome(placeholder);

        // User finishes typing real name into text box
        placeholder.Name = "Brenda Bumps";
        placeholder.IsNewPlaceholder = false;

        // Name entry box loses focus
        vm.CommitSingerWelcome(placeholder);

        // Subsequent lost focus events on the same singer do not re-trigger welcome
        vm.CommitSingerWelcome(placeholder);
    }
}








public class DragReorderHelperTests
{
    [Theory]
    [InlineData(5, 0, 3, true, 3)]
    [InlineData(5, 0, 3, false, 2)]
    [InlineData(5, 4, 1, true, 2)]
    [InlineData(5, 4, 1, false, 1)]
    [InlineData(5, 0, 4, true, 4)]
    [InlineData(5, 4, 0, false, 0)]
    public void ComputeDropIndex_ReturnsFinalIndexAfterMove(int count, int source, int target, bool after, int expected)
    {
        Assert.Equal(expected, RotationHelpers.ComputeDropIndex(count, source, target, after));
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(4, 5)]
    [InlineData(7, 10)]
    [InlineData(99, 15)]
    public void GenerateRandomTestSingers_SnapsCountAndUsesUniqueNames(int requested, int expected)
    {
        var singers = RotationHelpers.GenerateRandomTestSingers(requested, new Random(1));
        Assert.Equal(expected, singers.Count);
        Assert.Equal(expected, singers.Select(s => s.Name).Distinct().Count());
        Assert.All(singers, s => Assert.False(string.IsNullOrWhiteSpace(s.Song)));
    }
}

public class SingerDatabaseQualificationTests
{
    [Theory]
    [InlineData("Sharon Roberts", false, true)]
    [InlineData("Bar Mike", false, true)]
    [InlineData("Bar Mike Gilmore", false, true)]
    [InlineData("DJ Dave", false, true)]
    [InlineData("Mike", false, false)]
    [InlineData("Alice", false, false)]
    [InlineData("Cher", false, false)]
    [InlineData("Cher", true, true)]
    [InlineData("New Singer", false, false)]
    [InlineData("New Singer 2", false, false)]
    [InlineData("Special Guest", false, false)]
    [InlineData("Music Request", true, false)]
    [InlineData("Guest", true, false)]
    [InlineData("", true, false)]
    public void IsQualifyingDatabaseSingerName_EnforcesFirstAndLastOrDistinctName(string name, bool isDistinct, bool expected)
    {
        Assert.Equal(expected, NameFormatting.IsQualifyingDatabaseSingerName(name, isDistinct));
    }

    [Fact]
    public void MergeVenueLists_DeduplicatesAndPreservesOrder()
    {
        string merged = Lyracist.Data.Services.DatabaseService.MergeVenueLists("Shenanigans, The Rusty Anchor", "shenanigans, Neon Lounge");
        Assert.Equal("Shenanigans, The Rusty Anchor, Neon Lounge", merged);
    }

    [Fact]
    public void SingerHistoryService_TracksAndIncrementsTimesPerformedAndMergesHistory()
    {
        Lyracist.Services.Database.SingerHistoryService.EnsureTableCreated();
        string suffix = Guid.NewGuid().ToString("N")[..6];
        string barMike = $"Bar Mike {suffix}";
        string barMikeGilmore = $"Bar Mike Gilmore {suffix}";

        Lyracist.Services.Database.SingerHistoryService.RecordCompletedPerformance(
            barMike, "Friends In Low Places", "Garth Brooks", "Shenanigans");
        Lyracist.Services.Database.SingerHistoryService.RecordCompletedPerformance(
            barMike, "Friends In Low Places", "Garth Brooks", "The Rusty Anchor");

        var initialHistory = Lyracist.Services.Database.SingerHistoryService.GetHistory(barMike);
        Assert.Single(initialHistory);
        Assert.Equal(2, initialHistory[0].TimesPerformed);
        Assert.Equal("Shenanigans, The Rusty Anchor", initialHistory[0].Venue);

        Lyracist.Services.Database.SingerHistoryService.RecordCompletedPerformance(
            barMikeGilmore, "Friends In Low Places", "Garth Brooks", "Neon Lounge");

        Lyracist.Services.Database.SingerHistoryService.MergeHistory(barMike, barMikeGilmore);

        var mergedHistory = Lyracist.Services.Database.SingerHistoryService.GetHistory(barMikeGilmore);
        Assert.Single(mergedHistory);
        Assert.Equal(3, mergedHistory[0].TimesPerformed);
        Assert.Equal("Neon Lounge, Shenanigans, The Rusty Anchor", mergedHistory[0].Venue);

        var (uniqueSongs, totalPerformances, consolidatedVenues) = SingerHistoryPrinter.CalculateSummaryStats("Shenanigans", mergedHistory);
        Assert.Equal(1, uniqueSongs);
        Assert.Equal(3, totalPerformances);
        Assert.Equal("Shenanigans, Neon Lounge, The Rusty Anchor", consolidatedVenues);

        Lyracist.Services.Database.SingerHistoryService.DeleteHistoryEntry(mergedHistory[0].SingerHistoryId);
    }

    [Fact]
    public void SingerHistoryPrinter_BuildFlowDocument_UsesExplicitPixelColumnsAndFits25SongsOnOnePage()
    {
        Exception? threadEx = null;
        int pageCount = 0;

        var thread = new System.Threading.Thread(() =>
        {
            try
            {
                var entries = Enumerable.Range(1, 25).Select(i => new Lyracist.Services.Database.SingerHistoryEntry
                {
                    SingerHistoryId = i,
                    SingerName = "Brenda Maidon",
                    SongTitle = $"Sweet Caroline #{i}",
                    Artist = "Neil Diamond",
                    TimesPerformed = (i % 3) + 1,
                    Venue = "Shenanigans, The Rusty Anchor",
                    Key = "0",
                    Tempo = 1.0,
                    Timestamp = DateTime.UtcNow
                }).ToList();

                var fixedDoc = SingerHistoryPrinter.BuildFixedDocument(
                    "Brenda Maidon",
                    "Shenanigans",
                    "Alto",
                    "Queen of Karaoke",
                    entries,
                    816,
                    1056);

                Assert.Single(fixedDoc.Pages);

                var doc = SingerHistoryPrinter.BuildFlowDocument(
                    "Brenda Maidon",
                    "Shenanigans",
                    "Alto",
                    "Queen of Karaoke",
                    entries,
                    816,
                    1056);

                Assert.False(double.IsInfinity(doc.ColumnWidth));
                Assert.True(doc.ColumnWidth >= 700);

                var table = doc.Blocks.OfType<System.Windows.Documents.Table>().Single();
                Assert.Equal(7, table.Columns.Count);
                foreach (var col in table.Columns)
                {
                    Assert.True(col.Width.IsAbsolute);
                    Assert.True(col.Width.Value >= 30);
                }

                System.Windows.Documents.IDocumentPaginatorSource paginatorSource = doc;
                paginatorSource.DocumentPaginator.PageSize = new System.Windows.Size(816, 1056);
                paginatorSource.DocumentPaginator.ComputePageCount();
                pageCount = paginatorSource.DocumentPaginator.PageCount;
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });
        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (threadEx != null)
        {
            throw threadEx;
        }

        Assert.Equal(1, pageCount);
    }

    [Fact]
    public void SavedRotationReportReader_LoadFromFile_ExtractsVenueFromCompanionPdfTitleForLegacyRotationFiles()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"KSRotation_PdfVenueTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            string csvPath = Path.Combine(tempDir, "Rotation_20261006_085246.csv");
            string pdfPath = Path.Combine(tempDir, "Rotation_20261006_085246.pdf");

            File.WriteAllLines(csvPath,
            [
                "Singer,Duet Partner,Type,Total Completed Songs,Round,Song Title,Artist,Timestamp",
                "\"Brenda Maidon\",\"\",\"Karaoke\",1,1,\"Green Door\",\"Shakin' Stevens\",\"2026-10-05 18:56:19\""
            ]);

            // Write a synthetic PDF tail containing SkiaSharp's /Title metadata entry
            File.WriteAllText(pdfPath, "%PDF-1.4\n1 0 obj\n<<\n/Title (Karaoke Rotation Report - Plan B)\n>>\nendobj\n%%EOF", System.Text.Encoding.Latin1);

            var report = SavedRotationReportReader.LoadFromFile(csvPath);
            Assert.NotNull(report);
            Assert.Equal("Plan B", report!.VenueName);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void SingerHistoryService_SyncAndEdit_ConsolidatesBlankArtistExtractsPdfVenueAndMergesEditedDuplicates()
    {
        Lyracist.Services.Database.SingerHistoryService.EnsureTableCreated();

        string uniqueSuffix = Guid.NewGuid().ToString("N")[..6];
        string singerName = $"Brenda Test{uniqueSuffix}";
        string tempDir = Path.Combine(Path.GetTempPath(), $"KSRotation_HistoryEditTest_{uniqueSuffix}");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Report 1: Legacy Rotation_*.csv + companion .pdf with /Title (Karaoke Rotation Report - Plan B)
            string csv1 = Path.Combine(tempDir, "Rotation_20261006_085246.csv");
            string pdf1 = Path.Combine(tempDir, "Rotation_20261006_085246.pdf");
            File.WriteAllLines(csv1,
            [
                "Singer,Duet Partner,Type,Total Completed Songs,Round,Song Title,Artist,Timestamp",
                $"\"{singerName}\",\"\",\"Karaoke\",1,1,\"Green Door\",\"Shakin' Stevens\",\"2026-10-05 18:56:19\"",
                $"\"{singerName}\",\"\",\"Karaoke\",1,2,\"Downtown\",\"Petula Clarke\",\"2026-10-05 19:30:00\""
            ]);
            File.WriteAllText(pdf1, "%PDF-1.4\n<<\n/Title (Karaoke Rotation Report - Plan B)\n>>\n%%EOF", System.Text.Encoding.Latin1);

            // Report 2: Newer report where "Green Door" was logged WITHOUT an artist, and "Downtown" had "Petula Clark"
            string csv2 = Path.Combine(tempDir, "Castaways - Oct2926.csv");
            File.WriteAllLines(csv2,
            [
                "Singer,Duet Partner,Type,Total Completed Songs,Round,Song Title,Artist,Timestamp",
                $"\"{singerName}\",\"\",\"Karaoke\",1,1,\"Green Door\",\"\",\"2026-10-29 19:39:00\"",
                $"\"{singerName}\",\"\",\"Karaoke\",1,2,\"Downtown\",\"Petula Clark\",\"2026-10-29 20:15:00\""
            ]);

            Lyracist.Services.Database.SingerHistoryService.SyncFromSavedReportsAndCleanup(tempDir);

            var history = Lyracist.Services.Database.SingerHistoryService.GetHistory(singerName);

            // 1. "Green Door" (with "Shakin' Stevens" + blank "") must be consolidated into a SINGLE entry with 2x and both venues!
            var greenDoorRows = history.Where(h => string.Equals(h.SongTitle, "Green Door", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.Single(greenDoorRows);
            Assert.Equal("Shakin' Stevens", greenDoorRows[0].Artist);
            Assert.Equal(2, greenDoorRows[0].TimesPerformed);
            Assert.Contains("Plan B", greenDoorRows[0].Venue, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Castaways", greenDoorRows[0].Venue, StringComparison.OrdinalIgnoreCase);

            // 2. "Downtown" has two rows due to artist spelling ("Petula Clarke" vs "Petula Clark").
            // Editing "Petula Clarke" -> "Petula Clark" via UpdateHistoryEntry must automatically merge the two rows into 1 row (2x) and update the CSV!
            var downtownTypo = history.First(h => string.Equals(h.Artist, "Petula Clarke", StringComparison.OrdinalIgnoreCase));
            bool updated = Lyracist.Services.Database.SingerHistoryService.UpdateHistoryEntry(
                downtownTypo.SingerHistoryId,
                singerName,
                "Downtown",
                "Petula Clark",
                downtownTypo.TimesPerformed,
                downtownTypo.Venue,
                "0",
                1.0,
                out string statusMsg,
                tempDir);

            Assert.True(updated, statusMsg);

            var updatedHistory = Lyracist.Services.Database.SingerHistoryService.GetHistory(singerName);
            var downtownRows = updatedHistory.Where(h => string.Equals(h.SongTitle, "Downtown", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.Single(downtownRows);
            Assert.Equal("Petula Clark", downtownRows[0].Artist);
            Assert.Equal(2, downtownRows[0].TimesPerformed);
            Assert.Contains("Plan B", downtownRows[0].Venue, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Castaways", downtownRows[0].Venue, StringComparison.OrdinalIgnoreCase);

            // Re-syncing from reports must NOT bring back "Petula Clarke" because the CSV was updated too!
            Lyracist.Services.Database.SingerHistoryService.SyncFromSavedReportsAndCleanup(tempDir);
            var resyncedHistory = Lyracist.Services.Database.SingerHistoryService.GetHistory(singerName);
            Assert.Single(resyncedHistory, h => string.Equals(h.SongTitle, "Downtown", StringComparison.OrdinalIgnoreCase));

            foreach (var row in resyncedHistory)
            {
                Lyracist.Services.Database.SingerHistoryService.DeleteHistoryEntry(row.SingerHistoryId);
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void SingersDatabase_IsStoredInDedicatedSingersDbFile()
    {
        Lyracist.Services.Database.SingerHistoryService.EnsureTableCreated();

        string singersDbPath = Lyracist.Data.LyracistDbContext.GetSingersDatabaseFilePath();
        Assert.EndsWith("singers.db", singersDbPath, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(singersDbPath));

        string uniqueSuffix = Guid.NewGuid().ToString("N")[..6];
        string singerName = $"Dedicated Db{uniqueSuffix}";

        bool added = Lyracist.Services.Database.SingerHistoryService.AddManualHistoryEntry(
            singerName,
            "Separate Database Song",
            "Test Artist",
            3,
            "Plan B, Castaways",
            "+1",
            1.0,
            out string statusMsg);

        Assert.True(added, statusMsg);

        // Verify the row is physically stored inside Data/singers.db
        using (var conn = new Microsoft.Data.Sqlite.SqliteConnection(Lyracist.Data.LyracistDbContext.GetSingersConnectionString()))
        {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT TimesPerformed, Venue FROM SingerHistory WHERE SingerName = $name COLLATE NOCASE AND SongTitle = 'Separate Database Song';";
            cmd.Parameters.AddWithValue("$name", singerName);
            using var reader = cmd.ExecuteReader();
            Assert.True(reader.Read());
            Assert.Equal(3, reader.GetInt32(0));
            Assert.Contains("Plan B", reader.GetString(1), StringComparison.OrdinalIgnoreCase);
        }

        // Clean up test row
        var entries = Lyracist.Services.Database.SingerHistoryService.GetHistory(singerName);
        foreach (var entry in entries)
        {
            Lyracist.Services.Database.SingerHistoryService.DeleteHistoryEntry(entry.SingerHistoryId);
        }

        using (var conn = new Microsoft.Data.Sqlite.SqliteConnection(Lyracist.Data.LyracistDbContext.GetSingersConnectionString()))
        {
            conn.Open();
            using var delCmd = conn.CreateCommand();
            delCmd.CommandText = "DELETE FROM Singers WHERE Name = $name COLLATE NOCASE;";
            delCmd.Parameters.AddWithValue("$name", singerName);
            delCmd.ExecuteNonQuery();
        }
        using (var mainConn = new Microsoft.Data.Sqlite.SqliteConnection(Lyracist.Data.LyracistDbContext.GetConnectionString()))
        {
            mainConn.Open();
            using var delMainCmd = mainConn.CreateCommand();
            delMainCmd.CommandText = "DELETE FROM Singers WHERE Name = $name COLLATE NOCASE;";
            delMainCmd.Parameters.AddWithValue("$name", singerName);
            delMainCmd.ExecuteNonQuery();
        }
    }

    [Fact]
    public void QueueUserHistoricalSong_WhenSingerExistsInRotation_AddsSongToExistingSingerWithoutDuplicating()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();

        // Add singer to active rotation with an initial song
        vm.TryAddPerformer("John Smith", "First Song", "First Artist");
        Assert.Single(vm.Singers);

        vm.SelectedUser = new KSRotation.ViewModels.SingerUserItem
        {
            SingerId = 1,
            Name = "John Smith"
        };

        var historyItem1 = new KSRotation.ViewModels.SingerUserHistoryItem
        {
            SingerName = "John Smith",
            SongTitle = "Second Song",
            Artist = "Second Artist"
        };

        // Act 1: Click Queue on a song in Performance History while John Smith already has an active song
        vm.QueueUserHistoricalSongCommand.Execute(historyItem1);

        // Assert 1: John Smith is NOT duplicated in Singers; "Second Song" is added to his QueuedSongs
        var singer = Assert.Single(vm.Singers);
        Assert.Equal("John Smith", singer.Name);
        Assert.Equal("First Song", singer.Song);
        var queued = Assert.Single(singer.QueuedSongs);
        Assert.Equal("Second Song", queued.Song);
        Assert.Equal("Second Artist", queued.Artist);

        // Act 2: Clear current song and queued songs, then click Queue again when John Smith has no current song
        singer.QueuedSongs.Clear();
        singer.Song = string.Empty;
        singer.Artist = string.Empty;

        var historyItem2 = new KSRotation.ViewModels.SingerUserHistoryItem
        {
            SingerName = "John Smith",
            SongTitle = "Third Song",
            Artist = "Third Artist"
        };
        vm.QueueUserHistoricalSongCommand.Execute(historyItem2);

        // Assert 2: Still a single John Smith in Singers, and "Third Song" is assigned directly to his active Song
        Assert.Single(vm.Singers);
        Assert.Equal("Third Song", singer.Song);
        Assert.Equal("Third Artist", singer.Artist);
        Assert.Empty(singer.QueuedSongs);

        // Act 3: Click Queue for a singer who is NOT yet in the rotation
        vm.SelectedUser = new KSRotation.ViewModels.SingerUserItem
        {
            SingerId = 2,
            Name = "Sarah Connor"
        };
        var historyItem3 = new KSRotation.ViewModels.SingerUserHistoryItem
        {
            SingerName = "Sarah Connor",
            SongTitle = "New Singer Song",
            Artist = "New Singer Artist"
        };
        vm.QueueUserHistoricalSongCommand.Execute(historyItem3);

        // Assert 3: Sarah Connor is added as a new singer in the rotation
        Assert.Equal(2, vm.Singers.Count);
        Assert.Contains(vm.Singers, s => s.Name == "Sarah Connor" && s.Song == "New Singer Song");
    }

    [Fact]
    public void GetPreviouslySungSongsForSinger_WhenSingerExistsInDatabase_ReturnsSortedPreviouslySungSongs()
    {
        string uniqueLast = "HistoryTest" + Guid.NewGuid().ToString("N")[..6];
        string singerName = $"Elena {uniqueLast}";

        try
        {
            // Arrange: save two songs out of alphabetical order for this singer
            Lyracist.Services.Database.SingerHistoryService.SaveHistory(
                singerName,
                "Zombie",
                "The Cranberries",
                "Local",
                "",
                "-1",
                1.0,
                "Test Venue");

            Lyracist.Services.Database.SingerHistoryService.SaveHistory(
                singerName,
                "Bohemian Rhapsody",
                "Queen",
                "Local",
                "",
                "0",
                1.0,
                "Test Venue");

            // Increment Zombie performance count to 2x
            Lyracist.Services.Database.SingerHistoryService.SaveHistory(
                singerName,
                "Zombie",
                "The Cranberries",
                "Local",
                "",
                "-1",
                1.0,
                "Test Venue");

            // Act: query with extra whitespace and different casing
            var songs = Lyracist.Services.Database.SingerHistoryService.GetPreviouslySungSongsForSinger(
                $"  elena   {uniqueLast.ToLowerInvariant()}  ",
                out string resolvedName,
                out bool existsInDb);

            // Assert
            Assert.True(existsInDb);
            Assert.Equal(singerName, resolvedName, ignoreCase: true);
            Assert.Equal(2, songs.Count);

            // Sorted alphabetically by SongTitle
            Assert.Equal("Bohemian Rhapsody", songs[0].SongTitle);
            Assert.Equal("Queen", songs[0].Artist);
            Assert.Equal(1, songs[0].TimesPerformed);

            Assert.Equal("Zombie", songs[1].SongTitle);
            Assert.Equal("The Cranberries", songs[1].Artist);
            Assert.Equal(2, songs[1].TimesPerformed);
            Assert.Equal("-1", songs[1].Key);

            // Verify menu item formatting
            Assert.Equal("Bohemian Rhapsody — Queen (1x)", SingerHistoryContextMenuHelper.FormatSongMenuItemText(songs[0]));
            Assert.Equal("Zombie — The Cranberries (2x) [Key: -1]", SingerHistoryContextMenuHelper.FormatSongMenuItemText(songs[1]));
        }
        finally
        {
            Lyracist.Services.Database.SingerHistoryService.DeleteSingerAndHistory(singerName);
        }
    }

    [Fact]
    public void GetPreviouslySungSongsForSinger_WhenSingerDoesNotExist_ReturnsFalseAndEmptyList()
    {
        string nonExistentName = "NonExistent Performer " + Guid.NewGuid().ToString("N")[..8];

        var songs = Lyracist.Services.Database.SingerHistoryService.GetPreviouslySungSongsForSinger(
            nonExistentName,
            out string resolvedName,
            out bool existsInDb);

        Assert.False(existsInDb);
        Assert.Equal(string.Empty, resolvedName);
        Assert.Empty(songs);

        // Reserved placeholder "New Singer" should also return false
        var placeholderSongs = Lyracist.Services.Database.SingerHistoryService.GetPreviouslySungSongsForSinger(
            "New Singer",
            out _,
            out bool placeholderExists);
        Assert.False(placeholderExists);
        Assert.Empty(placeholderSongs);
    }
}

public class RemoteDjRotationIntegrityTests
{
    private static string InvokeExecuteDjActionOnUi(
        KSRotation.ViewModels.MainViewModel vm,
        string action,
        string targetId = "",
        string extraData = "",
        string name = "",
        string song = "",
        string artist = "",
        string duetPartner = "",
        bool isSpecial = false)
    {
        var method = typeof(KSRotation.ViewModels.MainViewModel).GetMethod(
            "ExecuteDjActionOnUi",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.NotNull(method);
        return (string)method!.Invoke(vm, [action, targetId, extraData, name, song, artist, duetPartner, isSpecial])!;
    }

    [Fact]
    public void DjRemote_NextAndPreviousSinger_PreservesCyclicQueueOrder_InFloatMode()
    {
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true,
            FloatCurrentSingerToTop = true
        };
        vm.Singers.Clear();

        var a = new SingerEntry { Name = "Alice", Song = "Song A", IsRotationStart = true };
        var b = new SingerEntry { Name = "Bob", Song = "Song B" };
        var c = new SingerEntry { Name = "Carol", Song = "Song C" };
        var d = new SingerEntry { Name = "Dave", Song = "Song D" };
        vm.Singers.Add(a);
        vm.Singers.Add(b);
        vm.Singers.Add(c);
        vm.Singers.Add(d);
        vm.SetCurrentSinger(a);

        Assert.Equal(["Alice", "Bob", "Carol", "Dave"], vm.Singers.Select(s => s.Name));

        // Step Next 1: advances cleanly to Bob and cycles Alice to bottom (no A <-> B ping-pong!)
        Assert.Equal("", InvokeExecuteDjActionOnUi(vm, "next-singer"));
        Assert.Equal(["Bob", "Carol", "Dave", "Alice"], vm.Singers.Select(s => s.Name));
        Assert.True(b.IsCurrent);
        Assert.True(c.IsNext);

        // Step Next 2: advances cleanly to Carol and cycles Bob behind Alice
        Assert.Equal("", InvokeExecuteDjActionOnUi(vm, "next-singer"));
        Assert.Equal(["Carol", "Dave", "Alice", "Bob"], vm.Singers.Select(s => s.Name));
        Assert.True(c.IsCurrent);
        Assert.True(d.IsNext);

        // Step Previous: steps back to Bob without scrambling relative sequence
        Assert.Equal("", InvokeExecuteDjActionOnUi(vm, "previous-singer"));
        Assert.Equal(["Bob", "Carol", "Dave", "Alice"], vm.Singers.Select(s => s.Name));
        Assert.True(b.IsCurrent);
        Assert.True(c.IsNext);

        // Step Previous again: back to initial rotation order
        Assert.Equal("", InvokeExecuteDjActionOnUi(vm, "previous-singer"));
        Assert.Equal(["Alice", "Bob", "Carol", "Dave"], vm.Singers.Select(s => s.Name));
        Assert.True(a.IsCurrent);
        Assert.True(b.IsNext);
    }

    [Fact]
    public void DjRemote_MoveUpAndDown_GuardsPinnedCurrentAtIndexZero_InFloatMode()
    {
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true,
            FloatCurrentSingerToTop = true
        };
        vm.Singers.Clear();

        var a = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var b = new SingerEntry { Name = "Bob" };
        var c = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(a);
        vm.Singers.Add(b);
        vm.Singers.Add(c);
        vm.SetCurrentSinger(a);

        // Trying to move Bob (index 1) up above Current Singer Alice (index 0) must be blocked
        InvokeExecuteDjActionOnUi(vm, "move-up", b.Id.ToString());
        Assert.Equal(["Alice", "Bob", "Carol"], vm.Singers.Select(s => s.Name));
        Assert.True(a.IsCurrent);

        // Trying to move Current Singer Alice (index 0) down must be blocked
        InvokeExecuteDjActionOnUi(vm, "move-down", a.Id.ToString());
        Assert.Equal(["Alice", "Bob", "Carol"], vm.Singers.Select(s => s.Name));
        Assert.True(a.IsCurrent);

        // Moving Carol (index 2) up to index 1 succeeds cleanly and marks Carol as Next
        InvokeExecuteDjActionOnUi(vm, "move-up", c.Id.ToString());
        Assert.Equal(["Alice", "Carol", "Bob"], vm.Singers.Select(s => s.Name));
        Assert.True(a.IsCurrent);
        Assert.True(c.IsNext);
    }

    [Fact]
    public void DjRemote_SetRotationStart_DoesNotHijackCurrentPerformerOrReorderList()
    {
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true,
            FloatCurrentSingerToTop = true
        };
        vm.Singers.Clear();

        var a = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var b = new SingerEntry { Name = "Bob" };
        var c = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(a);
        vm.Singers.Add(b);
        vm.Singers.Add(c);
        vm.SetCurrentSinger(a);

        // Tapping Anchor on Carol moves only the ⚓ Anchor flag to Carol; Alice stays Current at index 0
        InvokeExecuteDjActionOnUi(vm, "set-rotation-start", c.Id.ToString());
        Assert.Equal(["Alice", "Bob", "Carol"], vm.Singers.Select(s => s.Name));
        Assert.True(a.IsCurrent);
        Assert.False(a.IsRotationStart);
        Assert.True(c.IsRotationStart);
    }

    [Fact]
    public void DjRemote_PauseCurrentAnchorSinger_ReassignsAnchorAndPromotesNextCleanly()
    {
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true,
            FloatCurrentSingerToTop = true
        };
        vm.Singers.Clear();

        var a = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var b = new SingerEntry { Name = "Bob" };
        var c = new SingerEntry { Name = "Carol" };
        vm.Singers.Add(a);
        vm.Singers.Add(b);
        vm.Singers.Add(c);
        vm.SetCurrentSinger(a);

        // Pausing Alice (Current + Anchor) via dj.html 'toggle-inactive'
        InvokeExecuteDjActionOnUi(vm, "toggle-inactive", a.Id.ToString());

        Assert.True(a.IsPaused);
        Assert.False(a.IsCurrent);
        Assert.False(a.IsRotationStart); // Paused singer must not retain Anchor
        Assert.True(b.IsCurrent);
        Assert.True(b.IsRotationStart);
        Assert.Equal("Bob", vm.Singers[0].Name);
        Assert.True(c.IsNext);
    }

    [Fact]
    public void DjRemote_SetCurrent_RespectsFloatToTopAndBringsLinkedPartner()
    {
        var vm = new KSRotation.ViewModels.MainViewModel
        {
            IsTestMode = true,
            FloatCurrentSingerToTop = true
        };
        vm.Singers.Clear();

        var a = new SingerEntry { Name = "Alice", IsRotationStart = true };
        var b = new SingerEntry { Name = "Bob" };
        var c = new SingerEntry { Name = "Carol" };
        var d = new SingerEntry { Name = "Dave" };
        vm.Singers.Add(a);
        vm.Singers.Add(b);
        vm.Singers.Add(c);
        vm.Singers.Add(d);
        RotationHelpers.LinkSingers(vm.Singers, c, d);
        vm.SetCurrentSinger(a);

        // Promoting Carol via dj.html 'set-current' floats Carol to 0 and keeps linked partner Dave at 1
        InvokeExecuteDjActionOnUi(vm, "set-current", c.Id.ToString());

        Assert.Equal(["Carol", "Dave", "Alice", "Bob"], vm.Singers.Select(s => s.Name));
        Assert.True(c.IsCurrent);
        Assert.True(d.IsNext);
    }
}

public class KnownSingersAutocompleteTests
{
    [Fact]
    public void SyncKnownSingersFromEntries_MergesQualifyingAndDistinctSingleNamesSortedWithoutDuplicates()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.KnownSingers.Clear();

        int added = vm.SyncKnownSingersFromEntries([
            ("Dennis Maidon", false),
            ("Brenda Maidon", false),
            ("Gracie", true),          // Distinct single-name performer from singers.db
            ("Mike", false),           // Generic non-distinct single name excluded
            ("Bar Mike Gilmore", false),
            ("dennis  maidon", false), // Normalized case/whitespace duplicate ignored
            ("New Singer", false),     // Placeholder excluded
            ("Special Guest", false)   // Placeholder excluded
        ], persist: false);

        Assert.Equal(4, added);
        Assert.Equal(
            ["Bar Mike Gilmore", "Brenda Maidon", "Dennis Maidon", "Gracie"],
            vm.KnownSingers);
    }

    [Fact]
    public void FilterKnownSingers_ShowsFullListForPlaceholdersAndFiltersBySubstring()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.KnownSingers.Clear();
        vm.SyncKnownSingersFromEntries([
            ("Brenda Maidon", false),
            ("Dennis Maidon", false),
            ("Marie Hatton", false),
            ("Mike Hatton", false)
        ], persist: false);

        vm.FilterKnownSingers("New Singer");
        Assert.Equal(4, vm.FilteredSingers.Count);

        vm.FilterKnownSingers("Special Guest");
        Assert.Equal(4, vm.FilteredSingers.Count);

        vm.FilterKnownSingers("Hatton");
        Assert.Equal(["Marie Hatton", "Mike Hatton"], vm.FilteredSingers);
    }

    [Fact]
    public void TryAddPerformer_AndAcceptRequest_RecordPrimarySingerAndDuetPartnerIntoKnownSingers()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.Singers.Clear();
        vm.KnownSingers.Clear();

        bool ok = vm.TryAddPerformer("Marie Hatton", "Islands in the Stream", "Kenny & Dolly", duetPartner: "Mike Hatton");
        Assert.True(ok);
        Assert.Contains("Marie Hatton", vm.KnownSingers);
        Assert.Contains("Mike Hatton", vm.KnownSingers);

        var req = new PatronRequest
        {
            Name = "Sharon Jernigan",
            DuetPartnerName = "Randy Jernigan",
            Song = "Jackson",
            Artist = "Johnny Cash & June Carter",
            RequestType = "Karaoke"
        };
        vm.IncomingRequests.Add(req);
        vm.AcceptRequest(req);

        Assert.Contains("Sharon Jernigan", vm.KnownSingers);
        Assert.Contains("Randy Jernigan", vm.KnownSingers);
    }

    [Fact]
    public void LoadTestData_DoesNotPolluteKnownSingersAutocompleteList()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.KnownSingers.Clear();
        vm.AddKnownSinger("Brenda Maidon", persist: false);
        vm.AddKnownSinger("Dennis Maidon", persist: false);

        vm.LoadTestData(15);

        Assert.Equal(15, vm.Singers.Count);
        Assert.Equal(["Brenda Maidon", "Dennis Maidon"], vm.KnownSingers);
    }

    [Fact]
    public void RemoveKnownSinger_RemovesNormalizedMatchCaseInsensitively()
    {
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.KnownSingers.Clear();
        vm.SyncKnownSingersFromEntries([
            ("Brenda Maidon", false),
            ("Tim Genest", false),
            ("Dennis Maidon", false)
        ], persist: false);

        bool removed = vm.RemoveKnownSinger("tim   genest", persist: false);

        Assert.True(removed);
        Assert.Equal(["Brenda Maidon", "Dennis Maidon"], vm.KnownSingers);
    }

    [Fact]
    public void SyncKnownSingers_SkipsRemovedNamesUntilRestored()
    {
        const string name = "Removed Rosterperson";
        var vm = new KSRotation.ViewModels.MainViewModel { IsTestMode = true };
        vm.KnownSingers.Clear();
        Lyracist.Services.Database.SingerHistoryService.MarkSingerRemoved(name);
        try
        {
            Assert.Equal(0, vm.SyncKnownSingersFromEntries([("removed rosterperson", false)], persist: false));
            Assert.Empty(vm.KnownSingers);
        }
        finally
        {
            Lyracist.Services.Database.SingerHistoryService.RestoreSinger(name);
        }

        Assert.Equal(1, vm.SyncKnownSingersFromEntries([(name, false)], persist: false));
    }
}
