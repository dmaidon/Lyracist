// Created on Dec 20, 2026 @ 13:40:00 -> Tests for BingoCardService, mobile web server (join/remove/claim/limits) and MobilePlayersViewModel
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using PubBingo.Models;
using PubBingo.Services;
using PubBingo.ViewModels;

namespace PubBingo.Tests;

public class BingoCardServiceTests
{
    private static BingoPatternDefinition Standard => new() { Key = "standard", Name = "Standard Bingo", IsAnyLinePattern = true };

    private static BingoPatternDefinition Mask(string key, params int[] cells)
    {
        var def = new BingoPatternDefinition { Key = key, Name = key, Cells = new bool[25] };
        foreach (int c in cells) def.Cells[c] = true;
        return def;
    }

    // Deterministic card: column c, row r => c*15 + r + 1 (valid ranges), free at 12.
    private static int[] FixedCard()
    {
        var card = new int[25];
        for (int r = 0; r < 5; r++)
            for (int c = 0; c < 5; c++)
                card[r * 5 + c] = c * 15 + r + 1;
        card[12] = 0;
        return card;
    }

    [Fact]
    public void GeneratedCard_IsValid()
    {
        for (int n = 0; n < 200; n++)
        {
            var card = BingoCardService.GenerateCardNumbers();
            Assert.Equal(25, card.Length);
            Assert.Equal(0, card[12]);
            for (int col = 0; col < 5; col++)
            {
                var values = new List<int>();
                for (int row = 0; row < 5; row++)
                {
                    int idx = row * 5 + col;
                    if (idx == 12) continue;
                    values.Add(card[idx]);
                    Assert.InRange(card[idx], col * 15 + 1, col * 15 + 15);
                }
                Assert.Equal(values.Count, values.Distinct().Count());
            }
        }
    }

    [Fact]
    public void GenerateUniqueCard_ProducesDistinctSignatures()
    {
        var sigs = new HashSet<string>();
        for (int i = 0; i < 300; i++)
            BingoCardService.GenerateUniqueCard(sigs);
        Assert.Equal(300, sigs.Count);
    }

    [Fact]
    public void Evaluate_RowWins_AndNoCallsDoesNot()
    {
        var card = FixedCard();
        Assert.False(BingoCardService.EvaluateCard(card, new HashSet<int>(), Standard).IsWinner);

        var row0 = new[] { 1, 16, 31, 46, 61 };
        var result = BingoCardService.EvaluateCard(card, row0, Standard);
        Assert.True(result.IsWinner);
        Assert.Equal([0, 1, 2, 3, 4], result.WinningLineIndices);
    }

    [Fact]
    public void Evaluate_FreeSpaceWildOffBlocksMiddleLine()
    {
        var card = FixedCard();
        var middleRow = new[] { 3, 18, 33, 48, 63 }; // row 2, free at idx 12 not counted
        Assert.True(BingoCardService.EvaluateCard(card, middleRow, Standard, freeSpaceWild: true).IsWinner);
        Assert.False(BingoCardService.EvaluateCard(card, middleRow, Standard, freeSpaceWild: false).IsWinner);
    }

    [Fact]
    public void Evaluate_DoubleNeedsTwoLines()
    {
        var card = FixedCard();
        var dbl = new BingoPatternDefinition { Key = "double", Name = "Double Bingo" };
        var oneRow = new[] { 1, 16, 31, 46, 61 };
        Assert.False(BingoCardService.EvaluateCard(card, oneRow, dbl).IsWinner);
        var twoRows = oneRow.Concat([2, 17, 32, 47, 62]).ToArray();
        Assert.True(BingoCardService.EvaluateCard(card, twoRows, dbl).IsWinner);
    }

    [Fact]
    public void Evaluate_MaskPattern_FourCorners()
    {
        var card = FixedCard();
        var corners = Mask("corners", 0, 4, 20, 24);
        Assert.False(BingoCardService.EvaluateCard(card, new[] { 1, 61, 5 }, corners).IsWinner);
        Assert.True(BingoCardService.EvaluateCard(card, new[] { 1, 61, 5, 65 }, corners).IsWinner);
    }

    [Fact]
    public void SquaresAway_Standard_CountsFewestMissing()
    {
        var card = FixedCard();
        Assert.Equal(4, BingoCardService.EvaluateCard(card, new HashSet<int>(), Standard).SquaresAway); // free-space row/col/diag
        Assert.Equal(3, BingoCardService.EvaluateCard(card, new[] { 1, 16 }, Standard).SquaresAway);   // row 0, 2 of 5
        Assert.Equal(1, BingoCardService.EvaluateCard(card, new[] { 1, 16, 31, 46 }, Standard).SquaresAway);
        Assert.Equal(0, BingoCardService.EvaluateCard(card, new[] { 1, 16, 31, 46, 61 }, Standard).SquaresAway);
        Assert.Equal(BingoCardService.UnknownAway, BingoCardService.EvaluateCard([1, 2], new[] { 1 }, Standard).SquaresAway);
    }

    [Fact]
    public void SquaresAway_Double_CountsSharedSquaresOnce()
    {
        var card = FixedCard();
        var dbl = new BingoPatternDefinition { Key = "double", Name = "Double Bingo" };
        // Two lines through the free square (middle row + middle column) share 1 square: 4 + 4 = 8 distinct.
        Assert.Equal(8, BingoCardService.EvaluateCard(card, new HashSet<int>(), dbl).SquaresAway);
        Assert.Equal(0, BingoCardService.EvaluateCard(card, new[] { 1, 16, 31, 46, 61, 2, 17, 32, 47, 62 }, dbl).SquaresAway);
    }

    [Fact]
    public void SquaresAway_Mask_CountsMissingPatternSquares()
    {
        var card = FixedCard();
        var corners = Mask("corners", 0, 4, 20, 24);
        Assert.Equal(4, BingoCardService.EvaluateCard(card, new HashSet<int>(), corners).SquaresAway);
        Assert.Equal(1, BingoCardService.EvaluateCard(card, new[] { 1, 61, 5 }, corners).SquaresAway);
        Assert.Equal(0, BingoCardService.EvaluateCard(card, new[] { 1, 61, 5, 65 }, corners).SquaresAway);
    }

    [Fact]
    public void Evaluate_EmptyMaskAndInvalidCard()    {
        Assert.False(BingoCardService.EvaluateCard(FixedCard(), new[] { 1 }, Mask("empty")).IsWinner);
        Assert.False(BingoCardService.EvaluateCard([1, 2, 3], new[] { 1 }, Standard).IsWinner);
    }
}

public class BingoGameEngineSnapshotTests
{
    [Fact]
    public void Snapshot_IsIndependentCopy_AndStateChangedFires()
    {
        var engine = new BingoGameEngine();
        int changes = 0;
        engine.StateChanged += (_, _) => changes++;

        Assert.True(engine.CallSpecificNumber(7));
        var snap = engine.CalledSnapshot;
        Assert.Equal([7], snap);

        Assert.True(engine.CallSpecificNumber(9));
        Assert.Equal([7], snap);                         // earlier snapshot unchanged
        Assert.Equal([7, 9], engine.CalledSnapshot);

        engine.Undo();
        Assert.Equal([7], engine.CalledSnapshot);
        engine.StartNewGame();
        Assert.Empty(engine.CalledSnapshot);
        Assert.True(changes >= 4);
    }
}

public sealed class MobileServerTests : IDisposable
{
    private readonly BingoGameEngine _engine = new();
    private readonly BingoWebServerService _server;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public MobileServerTests()
    {
        _server = new BingoWebServerService(_engine, () => "Prize", () => "Venue") { ClaimCooldown = TimeSpan.FromMilliseconds(300) };
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int free = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        _server.Start(free);
        _http.BaseAddress = new Uri($"http://127.0.0.1:{_server.Port}/");
        _http.DefaultRequestHeaders.Add("X-PubBingo", "1");
    }

    public void Dispose()
    {
        _server.Dispose();
        _http.Dispose();
    }

    private async Task<(HttpStatusCode Status, JsonElement Json)> PostAsync(string path, object body)
    {
        var res = await _http.PostAsync(path, new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"));
        var text = await res.Content.ReadAsStringAsync();
        return (res.StatusCode, JsonDocument.Parse(text).RootElement.Clone());
    }

    private async Task<JsonElement> GetStateAsync(string playerId)
    {
        var text = await _http.GetStringAsync($"api/state?playerId={playerId}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    private static int[] CardOf(JsonElement state) =>
        [.. state.GetProperty("player").GetProperty("card").EnumerateArray().Select(e => e.GetInt32())];

    [Fact]
    public async Task Index_ServesHtml()
    {
        var html = await _http.GetStringAsync("");
        Assert.Contains("Pub Bingo", html);
        Assert.DoesNotContain("user-scalable=no", html);
    }

    [Fact]
    public async Task Join_ReturnsUniqueValidCard()
    {
        var (status, json) = await PostAsync("api/join", new { name = "Alex" });
        Assert.Equal(HttpStatusCode.OK, status);
        var card = CardOf(json);
        Assert.Equal(25, card.Length);
        Assert.Equal(0, card[12]);
        Assert.Equal(1, _server.PlayerCount);
    }

    [Fact]
    public async Task DuplicateNames_GetSuffix_AndControlCharsStripped()
    {
        var (_, a) = await PostAsync("api/join", new { name = "Sam" });
        var (_, b) = await PostAsync("api/join", new { name = "sam" });
        var (_, c) = await PostAsync("api/join", new { name = "Ev\u0007e" });
        Assert.Equal("Sam", a.GetProperty("player").GetProperty("name").GetString());
        Assert.Equal("sam 2", b.GetProperty("player").GetProperty("name").GetString());
        Assert.Equal("Eve", c.GetProperty("player").GetProperty("name").GetString());
    }

    [Fact]
    public async Task RemovedPlayer_IsNotAutoRecreated_ButCanRejoinExplicitly()
    {
        var (_, join) = await PostAsync("api/join", new { name = "Kim" });
        string id = join.GetProperty("player").GetProperty("playerId").GetString()!;

        _server.RemovePlayer(id);
        Assert.Equal(0, _server.PlayerCount);

        var state = await GetStateAsync(id);
        Assert.True(state.GetProperty("removed").GetBoolean());
        Assert.Equal(JsonValueKind.Null, state.GetProperty("player").ValueKind);
        Assert.Equal(0, _server.PlayerCount); // polling must not resurrect the player

        var (status, rejoin) = await PostAsync("api/join", new { playerId = id, name = "Kim" });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(1, _server.PlayerCount);
        Assert.False((await GetStateAsync(id)).GetProperty("removed").GetBoolean());
        Assert.Equal(id, rejoin.GetProperty("player").GetProperty("playerId").GetString());
    }

    [Fact]
    public async Task ClearAll_MarksEveryoneRemoved()
    {
        var (_, j1) = await PostAsync("api/join", new { name = "A" });
        var (_, j2) = await PostAsync("api/join", new { name = "B" });
        _server.ClearAllPlayers();
        foreach (var j in new[] { j1, j2 })
        {
            string id = j.GetProperty("player").GetProperty("playerId").GetString()!;
            Assert.True((await GetStateAsync(id)).GetProperty("removed").GetBoolean());
        }
    }

    [Fact]
    public async Task UnknownPlayer_NotRemoved_ReturnsNullPlayer()
    {
        var state = await GetStateAsync("serverRestartedId");
        Assert.False(state.GetProperty("removed").GetBoolean());
        Assert.Equal(JsonValueKind.Null, state.GetProperty("player").ValueKind);
    }

    [Fact]
    public async Task Claim_NotWinner_Then_Winner_Then_Cooldown()
    {
        var (_, join) = await PostAsync("api/join", new { name = "Pat" });
        string id = join.GetProperty("player").GetProperty("playerId").GetString()!;
        var card = CardOf(join);

        BingoClaimEventArgs? received = null;
        _server.BingoClaimReceived += (_, e) => received = e;

        var (_, early) = await PostAsync("api/claim", new { playerId = id });
        Assert.False(early.GetProperty("ok").GetBoolean());
        Assert.NotNull(received);
        Assert.False(received!.Result.IsWinner);

        // Called numbers = first row of the card -> verified standard bingo.
        foreach (int idx in new[] { 0, 1, 2, 3, 4 })
            _engine.CallSpecificNumber(card[idx]);

        var (_, tooSoon) = await PostAsync("api/claim", new { playerId = id });
        Assert.False(tooSoon.GetProperty("ok").GetBoolean());
        Assert.Contains("wait", tooSoon.GetProperty("message").GetString());

        await Task.Delay(400);
        var (_, win) = await PostAsync("api/claim", new { playerId = id });
        Assert.True(win.GetProperty("ok").GetBoolean());
        Assert.True(received!.Result.IsWinner);
    }

    [Fact]
    public async Task Claim_BlockedWhenGameOverOrAlreadyClaimed()
    {
        var (_, join) = await PostAsync("api/join", new { name = "Lee" });
        string id = join.GetProperty("player").GetProperty("playerId").GetString()!;
        var card = CardOf(join);
        foreach (int idx in new[] { 0, 1, 2, 3, 4 })
            _engine.CallSpecificNumber(card[idx]);

        int claims = 0;
        _server.BingoClaimReceived += (_, _) => claims++;

        _engine.HoldForBingoClaim();
        var (_, held) = await PostAsync("api/claim", new { playerId = id });
        Assert.False(held.GetProperty("ok").GetBoolean());
        Assert.Contains("already being verified", held.GetProperty("message").GetString());

        _engine.ConfirmWinner("Someone");
        var (_, over) = await PostAsync("api/claim", new { playerId = id });
        Assert.False(over.GetProperty("ok").GetBoolean());
        Assert.Contains("over", over.GetProperty("message").GetString());
        Assert.Equal(0, claims);
    }

    [Fact]
    public async Task MalformedJson_Returns400_NotDroppedConnection()
    {
        var res = await _http.PostAsync("api/join", new StringContent("{not json", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task OversizedBody_IsRejected()
    {
        // The server may answer 400 and close before the client finishes uploading, which surfaces as a reset.
        try
        {
            var res = await _http.PostAsync("api/join", new StringContent(new string('x', 70000), Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }
        catch (HttpRequestException) { }

        Assert.Equal(0, _server.PlayerCount);
        var (status, _) = await PostAsync("api/join", new { name = "After" });
        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Fact]
    public async Task StalledConnection_DoesNotBlockOthers()
    {
        using var stalled = new TcpClient();
        await stalled.ConnectAsync(IPAddress.Loopback, _server.Port);
        await stalled.GetStream().WriteAsync("GET / HTTP/1.1\r\nHost: x\r\n"u8.ToArray()); // never finishes headers

        var (status, _) = await PostAsync("api/join", new { name = "Fast" });
        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Fact]
    public async Task Requests_AreSafeWhileBallsAreCalledConcurrently()
    {
        var (_, join) = await PostAsync("api/join", new { name = "Race" });
        string id = join.GetProperty("player").GetProperty("playerId").GetString()!;

        var caller = Task.Run(() =>
        {
            for (int round = 0; round < 20; round++)
            {
                _engine.StartNewGame();
                for (int n = 1; n <= 75; n++) _engine.CallSpecificNumber(n);
            }
        });

        for (int i = 0; i < 60; i++)
        {
            var state = await GetStateAsync(id); // must always parse as valid JSON
            Assert.True(state.GetProperty("calledCount").GetInt32() <= 75);
        }
        await caller;
    }

    [Fact]
    public async Task State_WithMatchingKey_ReturnsUnchanged_ThenFullAfterBall()
    {
        var (_, join) = await PostAsync("api/join", new { name = "Poll" });
        string id = join.GetProperty("player").GetProperty("playerId").GetString()!;
        string key = join.GetProperty("stateKey").GetString()!;

        async Task<JsonElement> StateWith(string k) =>
            JsonDocument.Parse(await _http.GetStringAsync($"api/state?playerId={id}&k={Uri.EscapeDataString(k)}")).RootElement.Clone();

        var same = await StateWith(key);
        Assert.True(same.GetProperty("unchanged").GetBoolean());
        Assert.False(same.TryGetProperty("player", out _)); // tiny payload

        _engine.CallSpecificNumber(42);
        var changed = await StateWith(key);
        Assert.False(changed.TryGetProperty("unchanged", out _));
        Assert.Equal(1, changed.GetProperty("calledCount").GetInt32());
        Assert.NotEqual(key, changed.GetProperty("stateKey").GetString());
    }

    [Fact]
    public async Task Evaluation_IsCached_UntilStateChanges_AndStaysCorrect()
    {
        var p = _server.GetOrCreatePlayer(null, "Cache")!;
        _server.RefreshPlayerEvaluations();
        var first = p.CachedEval;
        _server.RefreshPlayerEvaluations();
        Assert.Same(first, p.CachedEval);               // no recompute

        _engine.CallSpecificNumber(p.CardNumbers[0]);
        _server.RefreshPlayerEvaluations();
        Assert.NotSame(first, p.CachedEval);            // recomputed after a ball
        Assert.Equal(2, p.MatchedCount);                // free space + the called number

        _engine.FreeSpaceWild = false;                  // setting changes without a Publish
        _server.RefreshPlayerEvaluations();
        Assert.Equal(1, p.MatchedCount);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task ManyStalledConnections_DoNotStarveRealRequests()
    {
        var stalled = new List<TcpClient>();
        try
        {
            for (int i = 0; i < 100; i++)
            {
                var c = new TcpClient();
                await c.ConnectAsync(IPAddress.Loopback, _server.Port);
                stalled.Add(c);
            }
            var (status, _) = await PostAsync("api/join", new { name = "Real" });
            Assert.Equal(HttpStatusCode.OK, status);
        }
        finally { foreach (var c in stalled) c.Dispose(); }
    }

    [Fact]
    public async Task SquaresAway_AppearsInStatePayload_AndPlayersSortClosestFirst()
    {
        var far = _server.GetOrCreatePlayer(null, "Far")!;
        var near = _server.GetOrCreatePlayer(null, "Near")!;
        foreach (int idx in new[] { 0, 1, 2, 3 }) _engine.CallSpecificNumber(near.CardNumbers[idx]);

        var state = await GetStateAsync(near.PlayerId);
        Assert.Equal(1, state.GetProperty("player").GetProperty("squaresAway").GetInt32());

        var list = _server.GetPlayersSnapshot();
        Assert.Equal("Near", list[0].DisplayName);
        Assert.True(list[0].SquaresAway < list[1].SquaresAway);
    }

    [Fact]
    public async Task OnlineStatus_FollowsLastSeen()
    {
        var p = _server.GetOrCreatePlayer(null, "Dot")!;
        Assert.True(p.IsOnline);
        p.LastSeenUtc = DateTime.UtcNow - BingoPlayerSession.OnlineWindow - TimeSpan.FromSeconds(1);
        Assert.False(p.IsOnline);

        await GetStateAsync(p.PlayerId); // a poll marks the phone online again
        Assert.True(p.IsOnline);
    }

    [Fact]
    public async Task Post_WithoutMarkerHeader_IsForbidden()
    {
        using var plain = new HttpClient { BaseAddress = _http.BaseAddress };
        var res = await plain.PostAsync("api/join", new StringContent("{\"name\":\"X\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal(0, _server.PlayerCount);
    }

    [Fact]
    public async Task Join_IsRateLimitedPerIp_AndLogged()
    {
        var log = new List<string>();
        _server.Log = log.Add;
        _server.JoinRateLimitPerMinute = 3;
        for (int i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.OK, (await PostAsync("api/join", new { name = $"P{i}" })).Status);

        var (status, json) = await PostAsync("api/join", new { name = "Fourth" });
        Assert.Equal((HttpStatusCode)429, status);
        Assert.Contains("Too many", json.GetProperty("message").GetString());
        Assert.Equal(3, _server.PlayerCount);
        Assert.Contains(log, l => l.Contains("rate limit"));

        _server.JoinRateLimitPerMinute = 0; // unlimited again
        Assert.Equal(HttpStatusCode.OK, (await PostAsync("api/join", new { name = "Fifth" })).Status);
    }

    [Fact]
    public async Task StrictWinWindow_RejectsLateClaims()
    {
        var (_, join) = await PostAsync("api/join", new { name = "Late" });
        string id = join.GetProperty("player").GetProperty("playerId").GetString()!;
        var card = CardOf(join);
        foreach (int idx in new[] { 0, 1, 2, 3, 4 }) _engine.CallSpecificNumber(card[idx]);
        _engine.CallSpecificNumber(Enumerable.Range(1, 75).First(n => !card.Contains(n))); // one more ball after the win

        _server.StrictWinWindow = true;
        var (_, late) = await PostAsync("api/claim", new { playerId = id });
        Assert.False(late.GetProperty("ok").GetBoolean());
        Assert.Contains("Too late", late.GetProperty("message").GetString());

        _server.StrictWinWindow = false;
        await Task.Delay(400);
        var (_, ok) = await PostAsync("api/claim", new { playerId = id });
        Assert.True(ok.GetProperty("ok").GetBoolean());
    }

    [Fact]
    public async Task StrictWinWindow_AcceptsClaimOnWinningBall()
    {
        _server.StrictWinWindow = true;
        var (_, join) = await PostAsync("api/join", new { name = "OnTime" });
        string id = join.GetProperty("player").GetProperty("playerId").GetString()!;
        foreach (int idx in new[] { 0, 1, 2, 3, 4 }) _engine.CallSpecificNumber(CardOf(join)[idx]);
        var (_, res) = await PostAsync("api/claim", new { playerId = id });
        Assert.True(res.GetProperty("ok").GetBoolean());
    }

    [Theory]
    [InlineData("Bitch", "Player")]
    [InlineData("Fucker99", "Player")]
    [InlineData("f u c k", "Player")]         // spaced-out letters are caught too
    [InlineData("Dick Hancock", "Dick Hancock")]
    [InlineData("Scunthorpe Sam", "Scunthorpe Sam")]
    public void NameFilter_BlocksOffensiveWholeWords_ButNotInnocentNames(string input, string expected)
    {
        var p = _server.GetOrCreatePlayer(null, input)!;
        Assert.Equal(expected, p.DisplayName);
    }

    [Fact]
    public void NameFilter_CanBeDisabled()
    {
        _server.NameFilterEnabled = false;
        Assert.Equal("Bitch", _server.GetOrCreatePlayer(null, "Bitch")!.DisplayName);
    }

    [Fact]
    public async Task SelfTest_PassesWhileRunning_FailsWhenStopped()
    {
        var running = await _server.SelfTestAsync();
        Assert.True(running.Ok, running.Message);
        _server.Stop();
        Assert.False((await _server.SelfTestAsync()).Ok);
    }

    [Fact]
    public void Sessions_AreRestoredAfterRestart_WithSameCards()
    {
        string file = Path.Combine(Path.GetTempPath(), $"pb_sessions_{Guid.NewGuid():N}.json");
        try
        {
            _server.SessionStorePath = file;
            var p = _server.GetOrCreatePlayer(null, "Keeper")!;
            _server.SaveSessionsNow();

            using var second = new BingoWebServerService(new BingoGameEngine(), () => "", () => "") { SessionStorePath = file };
            Assert.Equal(1, second.LoadSessions());
            var restored = second.GetPlayersSnapshot().Single();
            Assert.Equal(p.PlayerId, restored.PlayerId);
            Assert.Equal("Keeper", restored.DisplayName);
            Assert.Equal(p.CardNumbers, restored.CardNumbers);
            Assert.False(restored.IsOnline);                   // offline until the phone polls
            Assert.Equal(0, second.LoadSessions());            // never overwrites a non-empty lobby
        }
        finally { try { File.Delete(file); } catch { } }
    }

    [Fact]
    public void Sessions_CorruptOrStaleFile_IsIgnored()
    {
        string file = Path.Combine(Path.GetTempPath(), $"pb_sessions_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(file, "{ not json");
            using var s1 = new BingoWebServerService(new BingoGameEngine(), () => "", () => "") { SessionStorePath = file };
            Assert.Equal(0, s1.LoadSessions());

            File.WriteAllText(file, "{\"savedUtc\":\"2000-01-01T00:00:00Z\",\"players\":[{\"id\":\"abc\",\"name\":\"Old\",\"card\":[1,2,3]}]}");
            using var s2 = new BingoWebServerService(new BingoGameEngine(), () => "", () => "") { SessionStorePath = file };
            Assert.Equal(0, s2.LoadSessions());
        }
        finally { try { File.Delete(file); } catch { } }
    }

    [Fact]
    public void LobbyCap_ReturnsNullAtMaxPlayers()    {
        for (int i = 0; i < BingoWebServerService.MaxPlayers; i++)
            Assert.NotNull(_server.GetOrCreatePlayer(null, $"P{i}"));
        Assert.Null(_server.GetOrCreatePlayer(null, "OneTooMany"));
    }

    [Fact]
    public void InvalidClientPlayerId_IsReplaced()
    {
        var p = _server.GetOrCreatePlayer("../../bad id!", "X");
        Assert.NotNull(p);
        Assert.Matches("^[0-9a-f]{12}$", p!.PlayerId);
    }

    [Fact]
    public void PlayersChanged_FiresWhenBallCalled()
    {
        int fired = 0;
        _server.PlayersChanged += (_, _) => fired++;
        _engine.CallSpecificNumber(10);
        Assert.True(fired > 0);
    }

    [Fact]
    public void DealFreshCards_ChangesCards_AndResetsWinners()
    {
        var p = _server.GetOrCreatePlayer(null, "Dee")!;
        var before = p.CardNumbers.ToArray();
        _server.DealFreshCardsToAllPlayers();
        Assert.NotEqual(before, p.CardNumbers);
        Assert.False(p.IsVerifiedWinner);
    }
}

public class MobilePlayersViewModelTests
{
    [Fact]
    public void RefreshPlayers_UpdatesRowsInPlace_AndRemovesGone()
    {
        var engine = new BingoGameEngine();
        using var server = new BingoWebServerService(engine, () => "", () => "");
        var vm = new MobilePlayersViewModel(server, _ => { });

        var a = server.GetOrCreatePlayer(null, "Ann")!;
        var b = server.GetOrCreatePlayer(null, "Bob")!;
        vm.RefreshPlayers();
        Assert.Equal(2, vm.Players.Count);
        var annRow = vm.Players.First(r => r.PlayerId == a.PlayerId);

        engine.CallSpecificNumber(a.CardNumbers[0]);
        vm.RefreshPlayers();
        Assert.Same(annRow, vm.Players.First(r => r.PlayerId == a.PlayerId)); // same row object, no flicker
        Assert.True(annRow.MatchedCount >= 2); // free space + called number

        server.RemovePlayer(b.PlayerId);
        vm.RefreshPlayers();
        Assert.Single(vm.Players);
        Assert.Equal("📱 Players (1)", vm.PlayersNavLabel);
    }

    [Fact]
    public void RefreshPlayers_ShowsOnlineDotAndAwayText()
    {
        var engine = new BingoGameEngine();
        using var server = new BingoWebServerService(engine, () => "", () => "");
        var vm = new MobilePlayersViewModel(server, _ => { });
        var p = server.GetOrCreatePlayer(null, "Ann")!;
        foreach (int idx in new[] { 0, 1, 2, 3 }) engine.CallSpecificNumber(p.CardNumbers[idx]);
        vm.RefreshPlayers();

        var row = vm.Players.Single();
        Assert.True(row.IsOnline);
        Assert.Equal("#22C55E", row.DotColor);
        Assert.Contains("1 away", row.ProgressText);

        p.LastSeenUtc = DateTime.UtcNow - TimeSpan.FromMinutes(5);
        vm.RefreshPlayers();
        Assert.False(row.IsOnline);
        Assert.Equal("#475569", row.DotColor);
    }

    private sealed class FakeFirewall : IBingoFirewallService
    {
        public FirewallRuleState State = FirewallRuleState.Missing;
        public int AddCalls;
        public Task<FirewallRuleState> GetStateAsync() => Task.FromResult(State);
        public Task<(bool Ok, string Message)> AddRuleAsync() { AddCalls++; State = FirewallRuleState.Present; return Task.FromResult((true, "added")); }
    }

    [Fact]
    public async Task Firewall_CheckAndAllow_RespectConfirmation()
    {
        using var server = new BingoWebServerService(new BingoGameEngine(), () => "", () => "");
        var fw = new FakeFirewall();
        bool confirm = false;
        var vm = new MobilePlayersViewModel(server, _ => { }, firewall: fw, confirmAddFirewallRule: () => confirm);

        await vm.CheckFirewallCommand.ExecuteAsync(null);
        Assert.Contains("no rule", vm.FirewallStatus);

        await vm.AllowFirewallCommand.ExecuteAsync(null);   // host declines the prompt
        Assert.Equal(0, fw.AddCalls);

        confirm = true;
        await vm.AllowFirewallCommand.ExecuteAsync(null);
        Assert.Equal(1, fw.AddCalls);
        Assert.Contains("rule found", vm.FirewallStatus);
    }

    [Fact]
    public void LeaderText_ShowsClosestPlayers_AndClearsOnWinner()
    {
        var engine = new BingoGameEngine();
        using var server = new BingoWebServerService(engine, () => "", () => "");
        var texts = new List<string>();
        var vm = new MobilePlayersViewModel(server, _ => { }, onLeadersChanged: texts.Add);
        var p = server.GetOrCreatePlayer(null, "Ann")!;
        server.GetOrCreatePlayer(null, "Bob");

        foreach (int i in new[] { 0, 1, 2 }) engine.CallSpecificNumber(p.CardNumbers[i]);
        vm.RefreshPlayers();
        Assert.Equal("2 away: Ann", texts.Last());

        engine.CallSpecificNumber(p.CardNumbers[3]);
        vm.RefreshPlayers();
        Assert.Equal("🔥 1 AWAY: Ann", texts.Last());

        engine.CallSpecificNumber(p.CardNumbers[4]);
        vm.RefreshPlayers();
        Assert.Equal(string.Empty, texts.Last());
    }

    [Fact]
    public void StrictWinWindow_Toggle_FlowsToServer()
    {
        using var server = new BingoWebServerService(new BingoGameEngine(), () => "", () => "");
        var vm = new MobilePlayersViewModel(server, _ => { });
        vm.StrictWinWindow = true;
        Assert.True(server.StrictWinWindow);
    }

    [Fact]
    public void NearWin_AlertsOncePerApproach_NotForWinners()
    {
        var engine = new BingoGameEngine();
        using var server = new BingoWebServerService(engine, () => "", () => "");
        var alerts = new List<string>();
        var toasts = new List<string>();
        var vm = new MobilePlayersViewModel(server, toasts.Add, onNearWin: alerts.Add);
        var p = server.GetOrCreatePlayer(null, "Ann")!;

        for (int i = 0; i < 3; i++) engine.CallSpecificNumber(p.CardNumbers[i]);
        vm.RefreshPlayers();
        Assert.Empty(alerts);                                   // 2 away: no alert

        engine.CallSpecificNumber(p.CardNumbers[3]);            // now 1 away
        vm.RefreshPlayers();
        vm.RefreshPlayers();
        Assert.Equal(["Ann"], alerts);                          // exactly once
        Assert.Contains("1 square away", vm.LastClaimBanner);
        Assert.Contains(toasts, m => m.Contains("1 square away"));

        engine.Undo();                                          // back to 2 away -> re-arm
        vm.RefreshPlayers();
        engine.CallSpecificNumber(p.CardNumbers[3]);
        vm.RefreshPlayers();
        Assert.Equal(2, alerts.Count);

        engine.CallSpecificNumber(p.CardNumbers[4]);            // BINGO: no near-win alert
        vm.RefreshPlayers();
        Assert.Equal(2, alerts.Count);
    }

    [Fact]
    public void DealFreshCards_Cancelled_DoesNothing()
    {
        var engine = new BingoGameEngine();
        using var server = new BingoWebServerService(engine, () => "", () => "");
        bool reset = false;
        var vm = new MobilePlayersViewModel(server, _ => { }, onResetGameForFreshCards: () => reset = true, confirmDealFreshCards: () => false);
        var p = server.GetOrCreatePlayer(null, "Zed")!;
        var before = p.CardNumbers.ToArray();

        vm.DealFreshCardsCommand.Execute(null);

        Assert.False(reset);
        Assert.Equal(before, p.CardNumbers);
    }
}
