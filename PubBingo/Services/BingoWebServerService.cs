// Edited on Dec 20, 2026 @ 11:39:00 -> Move autoDaub event listener below const autoDaub declaration (fixes TDZ ReferenceError)
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Windows.Media.Imaging;
using PubBingo.Models;
using QRCoder;

namespace PubBingo.Services;

public sealed class BingoPlayerSession
{
    public string PlayerId { get; init; } = Guid.NewGuid().ToString("N")[..12];
    public string DisplayName { get; set; } = "Player";
    public int[] CardNumbers { get; set; } = [];
    public DateTime JoinedUtc { get; init; } = DateTime.UtcNow;
    public DateTime LastSeenUtc { get; set; } = DateTime.UtcNow;
    public bool IsVerifiedWinner { get; set; }
    public int[] WinningLineIndices { get; set; } = [];
    public string StatusNote { get; set; } = "Playing";
    public int MatchedCount { get; set; }
}

public sealed class BingoClaimEventArgs : EventArgs
{
    public required BingoPlayerSession Player { get; init; }
    public required BingoCardCheckResult Result { get; init; }
}

public sealed class BingoWebServerService : IDisposable
{
    private readonly BingoGameEngine _engine;
    private readonly Func<string> _getPrizeText;
    private readonly Func<string> _getVenueName;
    private readonly ConcurrentDictionary<string, BingoPlayerSession> _players = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _cardSignatures = new(StringComparer.Ordinal);
    private readonly object _cardLock = new();

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private int _port = 5075;
    private string _lastGameSignature = string.Empty;

    public bool IsRunning { get; private set; }
    public bool IsLanAccessible { get; private set; }
    public string? ServerWarning { get; private set; }
    public int Port => _port;
    public string LocalIpAddress { get; private set; } = "127.0.0.1";
    public string JoinUrl => $"http://{LocalIpAddress}:{_port}/";
    public int PlayerCount => _players.Count;

    public event EventHandler? PlayersChanged;
    public event EventHandler<BingoClaimEventArgs>? BingoClaimReceived;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public BingoWebServerService(
        BingoGameEngine engine,
        Func<string> getPrizeText,
        Func<string> getVenueName)
    {
        _engine = engine;
        _getPrizeText = getPrizeText;
        _getVenueName = getVenueName;
        LocalIpAddress = DetectLocalLanIp();
        _lastGameSignature = $"{_engine.GameNumber}:{_engine.CurrentPattern.Key}";
    }

    public IReadOnlyList<BingoPlayerSession> GetPlayersSnapshot()
    {
        RefreshPlayerEvaluations();
        return _players.Values
            .OrderByDescending(p => p.IsVerifiedWinner)
            .ThenByDescending(p => p.MatchedCount)
            .ThenBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void Start(int preferredPort = 5075)
    {
        if (IsRunning) return;

        LocalIpAddress = DetectLocalLanIp();
        Exception? lastError = null;

        for (int port = preferredPort; port < preferredPort + 20; port++)
        {
            var listener = new TcpListener(IPAddress.Any, port);
            try
            {
                listener.Start();
                _listener = listener;
                _port = port;
                IsLanAccessible = true;
                ServerWarning = null;
                break;
            }
            catch (SocketException ex)
            {
                listener.Stop();
                lastError = ex;
            }
        }

        if (_listener == null)
        {
            throw new InvalidOperationException($"Could not start Pub Bingo web server: {lastError?.Message}");
        }

        _cts = new CancellationTokenSource();
        IsRunning = true;
        _ = Task.Run(() => ListenLoopAsync(_listener, _cts.Token));
    }

    public void Stop()
    {
        IsRunning = false;
        try { _cts?.Cancel(); } catch { }
        try { _listener?.Stop(); } catch { }
        _listener = null;
        _cts?.Dispose();
        _cts = null;
    }

    public void DealFreshCardsToAllPlayers()
    {
        lock (_cardLock)
        {
            _cardSignatures.Clear();
            foreach (var player in _players.Values)
            {
                player.CardNumbers = BingoCardService.GenerateUniqueCard(_cardSignatures);
                player.IsVerifiedWinner = false;
                player.WinningLineIndices = [];
                player.MatchedCount = _engine.FreeSpaceWild ? 1 : 0;
                player.StatusNote = "New Card";
            }
        }
        _lastGameSignature = $"{_engine.GameNumber}:{_engine.CurrentPattern.Key}";
        PlayersChanged?.Invoke(this, EventArgs.Empty);
    }

    public void RefreshPlayerEvaluations()
    {
        var currentGameSig = $"{_engine.GameNumber}:{_engine.CurrentPattern.Key}";
        if (_lastGameSignature != currentGameSig)
        {
            _lastGameSignature = currentGameSig;
        }

        foreach (var player in _players.Values)
        {
            var eval = BingoCardService.EvaluateCard(
                player.CardNumbers,
                _engine.CalledNumbers,
                _engine.CurrentPattern,
                _engine.FreeSpaceWild);

            player.IsVerifiedWinner = eval.IsWinner;
            player.WinningLineIndices = eval.WinningLineIndices;
            player.MatchedCount = eval.MatchedIndices.Length;
            player.StatusNote = eval.IsWinner ? "BINGO!" : "Playing";
        }
    }

    public void ClearAllPlayers()
    {
        lock (_cardLock)
        {
            _players.Clear();
            _cardSignatures.Clear();
        }
        PlayersChanged?.Invoke(this, EventArgs.Empty);
    }

    public void RemovePlayer(string playerId)
    {
        if (_players.TryRemove(playerId, out _))
        {
            PlayersChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public static BitmapImage? GenerateQrCodeImage(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        var pngQr = new PngByteQRCode(data);
        byte[] bytes = pngQr.GetGraphic(10);

        var image = new BitmapImage();
        using var ms = new MemoryStream(bytes);
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = ms;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private async Task ListenLoopAsync(TcpListener listener, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
            }
            catch
            {
                break;
            }

            _ = Task.Run(() => HandleClientAsync(client), ct);
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;
                using var stream = client.GetStream();

                var headerBytes = new List<byte>(1024);
                var single = new byte[1];
                while (headerBytes.Count < 16384)
                {
                    int read = await stream.ReadAsync(single.AsMemory(0, 1)).ConfigureAwait(false);
                    if (read == 0) return;
                    headerBytes.Add(single[0]);
                    int count = headerBytes.Count;
                    if (count >= 4 &&
                        headerBytes[count - 4] == '\r' && headerBytes[count - 3] == '\n' &&
                        headerBytes[count - 2] == '\r' && headerBytes[count - 1] == '\n')
                        break;
                }

                string headerText = Encoding.UTF8.GetString(headerBytes.ToArray());
                var lines = headerText.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length == 0) return;

                var requestParts = lines[0].Split(' ');
                if (requestParts.Length < 2) return;

                string method = requestParts[0].ToUpperInvariant();
                string rawTarget = requestParts[1];
                string path = rawTarget;
                string query = string.Empty;
                int qIdx = rawTarget.IndexOf('?');
                if (qIdx >= 0)
                {
                    path = rawTarget[..qIdx];
                    query = rawTarget[(qIdx + 1)..];
                }

                int contentLength = 0;
                foreach (var line in lines.Skip(1))
                {
                    if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase) &&
                        int.TryParse(line[15..].Trim(), out int cl))
                    {
                        contentLength = Math.Clamp(cl, 0, 65536);
                    }
                }

                string body = string.Empty;
                if (contentLength > 0)
                {
                    byte[] bodyBuf = new byte[contentLength];
                    int totalRead = 0;
                    while (totalRead < contentLength)
                    {
                        int n = await stream.ReadAsync(bodyBuf.AsMemory(totalRead, contentLength - totalRead)).ConfigureAwait(false);
                        if (n == 0) break;
                        totalRead += n;
                    }
                    body = Encoding.UTF8.GetString(bodyBuf, 0, totalRead);
                }

                if (method == "GET" && (path == "/" || path == "/index.html"))
                {
                    await WriteResponseAsync(stream, 200, "OK", "text/html; charset=utf-8", MobileHtmlPage).ConfigureAwait(false);
                    return;
                }

                if (method == "POST" && path == "/api/join")
                {
                    var req = JsonSerializer.Deserialize<JoinRequest>(body, JsonOptions) ?? new JoinRequest();
                    var player = GetOrCreatePlayer(req.PlayerId, req.Name);
                    var payload = BuildStatePayload(player);
                    await WriteJsonAsync(stream, 200, "OK", payload).ConfigureAwait(false);
                    return;
                }

                if (method == "GET" && path == "/api/state")
                {
                    string? playerId = GetQueryParam(query, "playerId");
                    BingoPlayerSession? player = null;
                    if (!string.IsNullOrWhiteSpace(playerId) && _players.TryGetValue(playerId, out var existing))
                    {
                        existing.LastSeenUtc = DateTime.UtcNow;
                        player = existing;
                    }

                    var payload = BuildStatePayload(player);
                    await WriteJsonAsync(stream, 200, "OK", payload).ConfigureAwait(false);
                    return;
                }

                if (method == "POST" && path == "/api/claim")
                {
                    var req = JsonSerializer.Deserialize<ClaimRequest>(body, JsonOptions) ?? new ClaimRequest();
                    if (string.IsNullOrWhiteSpace(req.PlayerId) || !_players.TryGetValue(req.PlayerId, out var player))
                    {
                        await WriteJsonAsync(stream, 404, "Not Found", new { ok = false, message = "Player session not found. Please rejoin." }).ConfigureAwait(false);
                        return;
                    }

                    player.LastSeenUtc = DateTime.UtcNow;
                    var eval = BingoCardService.EvaluateCard(
                        player.CardNumbers,
                        _engine.CalledNumbers,
                        _engine.CurrentPattern,
                        _engine.FreeSpaceWild);

                    player.IsVerifiedWinner = eval.IsWinner;
                    player.WinningLineIndices = eval.WinningLineIndices;
                    player.MatchedCount = eval.MatchedIndices.Length;
                    player.StatusNote = eval.IsWinner ? "BINGO VERIFIED!" : "Claim checked";

                    BingoClaimReceived?.Invoke(this, new BingoClaimEventArgs { Player = player, Result = eval });
                    PlayersChanged?.Invoke(this, EventArgs.Empty);

                    await WriteJsonAsync(stream, 200, "OK", new
                    {
                        ok = eval.IsWinner,
                        message = eval.IsWinner
                            ? $"BINGO VERIFIED! The host has been notified for {player.DisplayName}!"
                            : $"Not quite yet — {eval.Reason}",
                        winningLineIndices = eval.WinningLineIndices,
                        matchedIndices = eval.MatchedIndices
                    }).ConfigureAwait(false);
                    return;
                }

                await WriteResponseAsync(stream, 404, "Not Found", "text/plain", "Not Found").ConfigureAwait(false);
            }
            catch { }
        }
    }

    private static string? GetQueryParam(string query, string key)
    {
        if (string.IsNullOrEmpty(query)) return null;
        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.IndexOf('=');
            if (eq < 0) continue;
            string k = Uri.UnescapeDataString(part[..eq]);
            if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(part[(eq + 1)..]);
            }
        }
        return null;
    }

    private BingoPlayerSession GetOrCreatePlayer(string? playerId, string? rawName)
    {
        string cleanName = string.IsNullOrWhiteSpace(rawName) ? "Player" : rawName.Trim();
        if (cleanName.Length > 28) cleanName = cleanName[..28];

        if (!string.IsNullOrWhiteSpace(playerId) && _players.TryGetValue(playerId, out var existing))
        {
            if (!string.IsNullOrWhiteSpace(rawName))
            {
                existing.DisplayName = cleanName;
            }
            if (existing.CardNumbers == null || existing.CardNumbers.Length != 25)
            {
                lock (_cardLock)
                {
                    existing.CardNumbers = BingoCardService.GenerateUniqueCard(_cardSignatures);
                }
            }
            existing.LastSeenUtc = DateTime.UtcNow;
            PlayersChanged?.Invoke(this, EventArgs.Empty);
            return existing;
        }

        BingoPlayerSession created;
        lock (_cardLock)
        {
            var id = !string.IsNullOrWhiteSpace(playerId) && playerId.Length <= 32
                ? playerId
                : Guid.NewGuid().ToString("N")[..12];

            created = new BingoPlayerSession
            {
                PlayerId = id,
                DisplayName = cleanName,
                CardNumbers = BingoCardService.GenerateUniqueCard(_cardSignatures)
            };
            _players[id] = created;
        }

        PlayersChanged?.Invoke(this, EventArgs.Empty);
        return created;
    }

    private object BuildStatePayload(BingoPlayerSession? player)
    {
        var called = _engine.CalledNumbers.ToArray();
        var current = _engine.CurrentBall;
        BingoCardCheckResult? eval = null;

        if (player != null)
        {
            eval = BingoCardService.EvaluateCard(
                player.CardNumbers,
                called,
                _engine.CurrentPattern,
                _engine.FreeSpaceWild);

            player.IsVerifiedWinner = eval.IsWinner;
            player.WinningLineIndices = eval.WinningLineIndices;
            player.MatchedCount = eval.MatchedIndices.Length;
        }

        return new
        {
            venueName = _getVenueName(),
            prizeText = _getPrizeText(),
            gameNumber = _engine.GameNumber,
            patternName = _engine.CurrentPattern.Name,
            patternShortRule = _engine.CurrentPattern.ShortRule,
            patternCells = _engine.CurrentPattern.Cells,
            freeSpaceWild = _engine.FreeSpaceWild,
            currentBall = current,
            currentBallCall = current.HasValue ? BingoBallHelper.FormatCall(current.Value) : null,
            currentBallLetter = current.HasValue ? BingoBallHelper.GetLetterString(current.Value) : null,
            currentBallAccent = current.HasValue ? BingoBallHelper.GetColumnAccentHex(current.Value) : "#F59E0B",
            calledNumbers = called,
            recentCalls = called.Reverse().Take(8).Select(n => new
            {
                number = n,
                call = BingoBallHelper.FormatCall(n),
                accent = BingoBallHelper.GetColumnAccentHex(n)
            }).ToArray(),
            calledCount = called.Length,
            isBingoClaimed = _engine.IsBingoClaimed,
            isGameOver = _engine.IsGameOver,
            winnerName = _engine.WinnerName,
            player = player == null ? null : new
            {
                playerId = player.PlayerId,
                name = player.DisplayName,
                card = player.CardNumbers,
                matchedIndices = eval?.MatchedIndices ?? [],
                winningLineIndices = eval?.WinningLineIndices ?? [],
                isWinner = eval?.IsWinner ?? false,
                statusText = eval?.Reason ?? ""
            }
        };
    }

    private static async Task WriteJsonAsync(NetworkStream stream, int statusCode, string reason, object data)
    {
        string json = JsonSerializer.Serialize(data, JsonOptions);
        await WriteResponseAsync(stream, statusCode, reason, "application/json; charset=utf-8", json).ConfigureAwait(false);
    }

    private static async Task WriteResponseAsync(NetworkStream stream, int statusCode, string reason, string contentType, string body)
    {
        byte[] bodyBytes = Encoding.UTF8.GetBytes(body);
        string header =
            $"HTTP/1.1 {statusCode} {reason}\r\n" +
            $"Content-Type: {contentType}\r\n" +
            $"Content-Length: {bodyBytes.Length}\r\n" +
            "Cache-Control: no-store\r\n" +
            "Connection: close\r\n\r\n";
        byte[] headerBytes = Encoding.ASCII.GetBytes(header);
        await stream.WriteAsync(headerBytes).ConfigureAwait(false);
        await stream.WriteAsync(bodyBytes).ConfigureAwait(false);
        await stream.FlushAsync().ConfigureAwait(false);
    }

    private static string DetectLocalLanIp()
    {
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                    continue;

                foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
                    {
                        return ua.Address.ToString();
                    }
                }
            }
        }
        catch { }

        return "127.0.0.1";
    }

    public void Dispose() => Stop();

    private sealed class JoinRequest
    {
        public string? PlayerId { get; set; }
        public string? Name { get; set; }
    }

    private sealed class ClaimRequest
    {
        public string? PlayerId { get; set; }
    }

    private const string MobileHtmlPage = """
<!DOCTYPE html>
<html lang="en" data-theme="system">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no" />
<title>Pub Bingo — Player Card</title>
<style>
  :root {
    --bg: #0a0e17;
    --surface: #111827;
    --surface-2: #1e293b;
    --border: #334155;
    --text: #f8fafc;
    --muted: #94a3b8;
    --accent: #10b981;
    --accent-2: #f59e0b;
    --danger: #ef4444;
    --cell-bg: #1e293b;
    --cell-text: #f1f5f9;
    --daub-bg: #059669;
    --daub-ring: #34d399;
    --win-bg: #f59e0b;
    --win-text: #0a0e17;
  }
  @media (prefers-color-scheme: light) {
    :root[data-theme="system"] {
      --bg: #f1f5f9;
      --surface: #ffffff;
      --surface-2: #e2e8f0;
      --border: #cbd5e1;
      --text: #0f172a;
      --muted: #475569;
      --cell-bg: #f8fafc;
      --cell-text: #0f172a;
      --daub-bg: #10b981;
      --daub-ring: #047857;
    }
  }
  :root[data-theme="light"] {
    --bg: #f1f5f9;
    --surface: #ffffff;
    --surface-2: #e2e8f0;
    --border: #cbd5e1;
    --text: #0f172a;
    --muted: #475569;
    --cell-bg: #f8fafc;
    --cell-text: #0f172a;
    --daub-bg: #10b981;
    --daub-ring: #047857;
  }
  * { box-sizing: border-box; -webkit-tap-highlight-color: transparent; }
  body {
    margin: 0; font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
    background: var(--bg); color: var(--text); min-height: 100vh;
    display: flex; flex-direction: column; align-items: center; padding: 12px;
  }
  .app { width: 100%; max-width: 460px; display: flex; flex-direction: column; gap: 10px; }
  .card-panel {
    background: var(--surface); border: 1px solid var(--border);
    border-radius: 16px; padding: 14px; box-shadow: 0 6px 20px rgba(0,0,0,0.18);
  }
  .top-row { display: flex; justify-content: space-between; align-items: center; gap: 8px; }
  .brand { font-weight: 900; font-size: 1.05rem; color: var(--accent); letter-spacing: 0.04em; }
  .theme-select {
    background: var(--surface-2); color: var(--text); border: 1px solid var(--border);
    border-radius: 8px; padding: 4px 8px; font-size: 0.8rem; font-weight: 600;
  }
  .sub { font-size: 0.8rem; color: var(--muted); }
  .ball-banner {
    display: flex; align-items: center; justify-content: space-between; gap: 12px;
  }
  .big-ball {
    min-width: 68px; height: 68px; border-radius: 50%;
    display: flex; flex-direction: column; align-items: center; justify-content: center;
    background: var(--accent-2); color: #0a0e17; font-weight: 900;
    box-shadow: 0 0 0 3px rgba(255,255,255,0.2);
  }
  .big-ball .ltr { font-size: 0.72rem; line-height: 1; }
  .big-ball .num { font-size: 1.55rem; line-height: 1.05; }
  .recent { display: flex; gap: 6px; overflow-x: auto; padding-top: 8px; }
  .chip {
    flex: 0 0 auto; padding: 3px 8px; border-radius: 999px; font-size: 0.75rem;
    font-weight: 800; color: #fff;
  }
  .bingo-grid { display: grid; grid-template-columns: repeat(5, 1fr); gap: 6px; }
  .hdr {
    text-align: center; font-weight: 900; font-size: 1.1rem; padding: 6px 0;
    border-radius: 8px; color: #fff;
  }
  .h-B { background: #3b82f6; } .h-I { background: #ef4444; }
  .h-N { background: #f59e0b; } .h-G { background: #10b981; } .h-O { background: #a855f7; }
  .cell {
    aspect-ratio: 1 / 1; border-radius: 12px; border: 2px solid var(--border);
    background: var(--cell-bg); color: var(--cell-text);
    display: flex; align-items: center; justify-content: center;
    font-size: 1.25rem; font-weight: 900; cursor: pointer; user-select: none;
    transition: transform 0.08s ease, background 0.15s ease, border-color 0.15s ease;
  }
  .cell:active { transform: scale(0.94); }
  .cell.free { font-size: 0.78rem; letter-spacing: 0.04em; color: var(--accent-2); }
  .cell.daubed {
    background: var(--daub-bg); border-color: var(--daub-ring); color: #ffffff;
  }
  .cell.called-hint { border-color: var(--accent-2); }
  .cell.winner {
    background: var(--win-bg) !important; border-color: #fde047 !important;
    color: var(--win-text) !important; animation: pulse 0.9s infinite alternate;
  }
  @keyframes pulse { from { transform: scale(1); } to { transform: scale(1.04); } }
  .btn {
    width: 100%; border: none; border-radius: 12px; padding: 13px 16px;
    font-size: 1.05rem; font-weight: 900; cursor: pointer; letter-spacing: 0.03em;
  }
  .btn-bingo { background: linear-gradient(135deg, #f59e0b, #ea580c); color: #0a0e17; }
  .btn-join { background: var(--accent); color: #052e16; }
  .btn:disabled { opacity: 0.55; cursor: not-allowed; }
  input[type="text"] {
    width: 100%; padding: 12px; border-radius: 10px; border: 1px solid var(--border);
    background: var(--surface-2); color: var(--text); font-size: 1rem; margin: 8px 0 12px;
  }
  .status-bar {
    padding: 9px 12px; border-radius: 10px; font-size: 0.86rem; font-weight: 700;
    background: var(--surface-2); text-align: center;
  }
  .status-win { background: #f59e0b; color: #0a0e17; }
  .status-err { background: #7f1d1d; color: #fecaca; }
  .toggle-row { display: flex; justify-content: space-between; align-items: center; font-size: 0.85rem; }
  .hidden { display: none !important; }
</style>
</head>
<body>
<div class="app">
  <div class="card-panel top-row">
    <div>
      <div class="brand">🎱 PUB BINGO</div>
      <div class="sub" id="venueName">Live Player Card</div>
    </div>
    <select id="themeSelect" class="theme-select" aria-label="Theme">
      <option value="system">System</option>
      <option value="dark">Dark</option>
      <option value="light">Light</option>
    </select>
  </div>

  <!-- Join Screen -->
  <div class="card-panel" id="joinScreen">
    <h2 style="margin:0 0 6px;">Join the Game</h2>
    <div class="sub">Enter your name to get your own unique 5×5 Bingo card.</div>
    <input type="text" id="playerNameInput" maxlength="28" placeholder="Your Name (e.g. Alex)" />
    <div id="joinError" class="status-bar status-err hidden" style="margin-bottom:10px;"></div>
    <button class="btn btn-join" id="joinBtn">Get My Bingo Card</button>
  </div>

  <!-- Game Screen -->
  <div id="gameScreen" class="hidden" style="display:flex; flex-direction:column; gap:10px;">
    <div class="card-panel">
      <div class="ball-banner">
        <div>
          <div class="sub" id="gameInfo">Game #1</div>
          <div style="font-weight:900; font-size:1.05rem;" id="patternName">Standard Bingo</div>
          <div class="sub" id="prizeInfo"></div>
        </div>
        <div class="big-ball" id="bigBall">
          <div class="ltr" id="ballLtr">WAIT</div>
          <div class="num" id="ballNum">—</div>
        </div>
      </div>
      <div class="recent" id="recentCalls"></div>
    </div>

    <div class="card-panel">
      <div class="top-row" style="margin-bottom:8px;">
        <div style="font-weight:800; font-size:0.9rem;" id="playerLabel">Card</div>
        <label class="toggle-row" style="gap:6px; cursor:pointer;">
          <input type="checkbox" id="autoDaub" checked />
          <span class="sub">Auto-daub</span>
        </label>
      </div>
      <div class="bingo-grid" id="bingoGrid"></div>
    </div>

    <div id="statusMsg" class="status-bar hidden"></div>
    <button class="btn btn-bingo" id="claimBtn">🚨 BINGO!</button>
  </div>
</div>

<script>
  const themeSelect = document.getElementById('themeSelect');
  const savedTheme = localStorage.getItem('pb_theme') || 'system';
  document.documentElement.setAttribute('data-theme', savedTheme);
  themeSelect.value = savedTheme;
  themeSelect.addEventListener('change', () => {
    document.documentElement.setAttribute('data-theme', themeSelect.value);
    localStorage.setItem('pb_theme', themeSelect.value);
  });

  let playerId = localStorage.getItem('pb_player_id') || '';
  let playerName = localStorage.getItem('pb_player_name') || '';
  let currentGameNumber = null;
  let manualDaubs = new Set(JSON.parse(localStorage.getItem('pb_daubs') || '[]'));
  let lastCardKey = '';
  let lastState = null;

  const joinScreen = document.getElementById('joinScreen');
  const gameScreen = document.getElementById('gameScreen');
  const nameInput = document.getElementById('playerNameInput');
  const joinBtn = document.getElementById('joinBtn');
  const claimBtn = document.getElementById('claimBtn');
  const autoDaub = document.getElementById('autoDaub');
  const statusMsg = document.getElementById('statusMsg');

  autoDaub.addEventListener('change', () => {
    if (lastState) renderState(lastState);
  });

  if (playerName) nameInput.value = playerName;

  function showStatus(text, kind) {
    statusMsg.textContent = text;
    statusMsg.className = 'status-bar' + (kind === 'win' ? ' status-win' : kind === 'err' ? ' status-err' : '');
    statusMsg.classList.remove('hidden');
  }

  async function joinGame(name) {
    const joinError = document.getElementById('joinError');
    if (joinError) joinError.classList.add('hidden');
    joinBtn.disabled = true;
    try {
      const res = await fetch('/api/join', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ playerId, name })
      });
      if (!res.ok) {
        throw new Error(`Server returned ${res.status}`);
      }
      const data = await res.json();
      if (data.player) {
        playerId = data.player.playerId;
        playerName = data.player.name;
        localStorage.setItem('pb_player_id', playerId);
        localStorage.setItem('pb_player_name', playerName);
        joinScreen.classList.add('hidden');
        gameScreen.classList.remove('hidden');
        renderState(data);
      } else {
        throw new Error('Card was not returned by server.');
      }
    } catch (err) {
      if (joinError) {
        joinError.textContent = `Could not generate card: ${err.message || err}`;
        joinError.classList.remove('hidden');
      }
    } finally {
      joinBtn.disabled = false;
    }
  }

  joinBtn.addEventListener('click', () => {
    const n = nameInput.value.trim() || 'Player';
    joinGame(n);
  });

  claimBtn.addEventListener('click', async () => {
    if (!playerId) return;
    claimBtn.disabled = true;
    try {
      const res = await fetch('/api/claim', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ playerId })
      });
      const data = await res.json();
      showStatus(data.message, data.ok ? 'win' : 'err');
    } catch {
      showStatus('Connection error. Please try again.', 'err');
    } finally {
      claimBtn.disabled = false;
    }
  });

  function renderState(s) {
    lastState = s;
    document.getElementById('venueName').textContent = s.venueName || 'Live Player Card';
    document.getElementById('gameInfo').textContent = `Game #${s.gameNumber} • ${s.calledCount}/75 called`;
    document.getElementById('patternName').textContent = s.patternName;
    document.getElementById('prizeInfo').textContent = s.prizeText ? `Prize: ${s.prizeText}` : '';
    updateWakeLock(!s.isGameOver);

    const bigBall = document.getElementById('bigBall');
    document.getElementById('ballLtr').textContent = s.currentBallLetter || 'WAIT';
    document.getElementById('ballNum').textContent = s.currentBall || '—';
    bigBall.style.background = s.currentBallAccent || '#f59e0b';

    const recent = document.getElementById('recentCalls');
    recent.innerHTML = '';
    (s.recentCalls || []).forEach(c => {
      const el = document.createElement('div');
      el.className = 'chip';
      el.style.background = c.accent;
      el.textContent = c.call;
      recent.appendChild(el);
    });

    if (s.isGameOver) {
      showStatus(`🏆 Game Over — Winner: ${s.winnerName}`, 'win');
    } else if (s.isBingoClaimed) {
      showStatus('🚨 BINGO CLAIMED — Host is verifying!', 'win');
    } else if (s.player && s.player.isWinner) {
      showStatus('🎉 You have a BINGO! Tap the BINGO! button!', 'win');
    }

    if (!s.player) return;
    document.getElementById('playerLabel').textContent = `${s.player.name}'s Card`;

    const cardKey = `${s.gameNumber}:${(s.player.card || []).join(',')}`;
    if (cardKey !== lastCardKey) {
      lastCardKey = cardKey;
      currentGameNumber = s.gameNumber;
      manualDaubs.clear();
      localStorage.setItem('pb_daubs', '[]');
    }

    const calledSet = new Set((s.calledNumbers || []).map(n => Number(n)));
    const winSet = new Set((s.player.winningLineIndices || []).map(i => Number(i)));
    const grid = document.getElementById('bingoGrid');
    grid.innerHTML = '';

    ['B','I','N','G','O'].forEach(l => {
      const h = document.createElement('div');
      h.className = `hdr h-${l}`;
      h.textContent = l;
      grid.appendChild(h);
    });

    (s.player.card || []).forEach((rawNum, idx) => {
      const num = Number(rawNum);
      const cell = document.createElement('div');
      const isFree = idx === 12;
      const isCalled = isFree ? !!s.freeSpaceWild : calledSet.has(num);
      const isDaubed = (autoDaub.checked && isCalled) || manualDaubs.has(idx);

      cell.className = 'cell' +
        (isFree ? ' free' : '') +
        (isDaubed ? ' daubed' : '') +
        (!isDaubed && isCalled ? ' called-hint' : '') +
        (winSet.has(idx) ? ' winner' : '');
      cell.textContent = isFree ? 'FREE' : num;
      cell.addEventListener('click', () => {
        if (manualDaubs.has(idx)) manualDaubs.delete(idx);
        else manualDaubs.add(idx);
        localStorage.setItem('pb_daubs', JSON.stringify([...manualDaubs]));
        cell.classList.toggle('daubed');
      });
      grid.appendChild(cell);
    });
  }

  async function poll() {
    if (!playerId) return;
    try {
      const res = await fetch(`/api/state?playerId=${encodeURIComponent(playerId)}&_=${Date.now()}`, { cache: 'no-store' });
      if (!res.ok) return;
      const data = await res.json();
      if (data.player) {
        renderState(data);
      } else {
        // Server restarted and no longer has this player in memory; rejoin automatically.
        await joinGame(playerName || 'Player');
      }
    } catch { }
  }

  let wakeLock = null;
  let gameActive = false;

  async function updateWakeLock(shouldKeepAwake) {
    gameActive = shouldKeepAwake;
    if (!('wakeLock' in navigator)) return;
    try {
      if (shouldKeepAwake && !wakeLock) {
        wakeLock = await navigator.wakeLock.request('screen');
        wakeLock.addEventListener('release', () => { wakeLock = null; });
      } else if (!shouldKeepAwake && wakeLock) {
        await wakeLock.release();
        wakeLock = null;
      }
    } catch { }
  }

  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible' && gameActive && !wakeLock) {
      updateWakeLock(true);
    }
  });

  if (playerId) {
    joinGame(playerName || 'Player');
  }
  setInterval(poll, 2000);
</script>
</body>
</html>
""";
}
