// Created on Nov 30, 2026 @ 22:48:00 -> Dedicated HTTP Smart TV / BrowserCast / Chromecast web board server on configurable port (default 8088)
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using DealOrNoDeal.Models;
using Lyracist.Shared;

namespace DealOrNoDeal.Services;

public sealed class DealWebCastServer : IDisposable
{
    private const string MjpegBoundary = "dondframe";
    private readonly Func<AudienceBroadcastPayload> _stateProvider;
    private readonly IRotationRenderer? _captureRenderer;
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;

    public bool IsRunning { get; private set; }
    public int Port { get; private set; } = 8088;

    public string BoardUrl
    {
        get
        {
            string ip = LocalNetworkHelper.GetLocalIPv4();
            return $"http://{ip}:{Port}/board";
        }
    }

    public string MjpegUrl
    {
        get
        {
            string ip = LocalNetworkHelper.GetLocalIPv4();
            return $"http://{ip}:{Port}/mjpeg";
        }
    }

    public DealWebCastServer(Func<AudienceBroadcastPayload> stateProvider, IRotationRenderer? captureRenderer = null)
    {
        _stateProvider = stateProvider ?? throw new ArgumentNullException(nameof(stateProvider));
        _captureRenderer = captureRenderer;
    }

    public bool Start(int port)
    {
        Stop();
        Port = port is >= 1024 and <= 65535 ? port : 8088;
        _cts = new CancellationTokenSource();

        try
        {
            _listener = new TcpListener(IPAddress.Any, Port);
            _listener.Start();
            IsRunning = true;
            Globals.LogInfo("DealOrNoDeal", $"DealWebCastServer listening on port {Port}.");
        }
        catch (Exception ex)
        {
            Globals.LogError("DealOrNoDeal", $"DealWebCastServer.Start({Port})", ex);
            _listener = null;
            IsRunning = false;
            return false;
        }

        var listener = _listener;
        var token = _cts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var client = await listener.AcceptTcpClientAsync(token);
                    _ = Task.Run(() => HandleClientAsync(client, token), token);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                // Normal shutdown
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "DealWebCastServer.AcceptLoop", ex);
            }
        }, token);

        return true;
    }

    public void Stop()
    {
        IsRunning = false;
        if (_cts != null)
        {
            try { _cts.Cancel(); } catch { }
            _cts.Dispose();
            _cts = null;
        }

        if (_listener != null)
        {
            try { _listener.Stop(); } catch { }
            _listener = null;
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            try
            {
                client.NoDelay = true;
                await using var stream = client.GetStream();

                string? requestLine = await ReadRequestLineAsync(stream, ct);
                if (string.IsNullOrWhiteSpace(requestLine)) return;

                string[] parts = requestLine.Split(' ');
                string path = parts.Length >= 2 ? parts[1].Split('?')[0].ToLowerInvariant() : "/";

                if (path == "/api/state")
                {
                    var payload = _stateProvider();
                    byte[] body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
                    await WriteResponseAsync(stream, "application/json; charset=utf-8", body, ct);
                }
                else if (path is "/mjpeg" or "/rotation")
                {
                    await StreamMjpegAsync(stream, ct);
                }
                else
                {
                    byte[] html = Encoding.UTF8.GetBytes(BoardHtml);
                    await WriteResponseAsync(stream, "text/html; charset=utf-8", html, ct);
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException)
            {
                // Normal client disconnect
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "DealWebCastServer.HandleClient", ex);
            }
        }
    }

    private async Task StreamMjpegAsync(NetworkStream stream, CancellationToken ct)
    {
        if (_captureRenderer == null)
        {
            await WriteResponseAsync(stream, "text/plain", Encoding.UTF8.GetBytes("Capture unavailable"), ct, "503 Service Unavailable");
            return;
        }

        const string header =
            "HTTP/1.1 200 OK\r\n" +
            $"Content-Type: multipart/x-mixed-replace; boundary={MjpegBoundary}\r\n" +
            "Cache-Control: no-store\r\n" +
            "Access-Control-Allow-Origin: *\r\n" +
            "Connection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(header), ct);

        while (!ct.IsCancellationRequested)
        {
            var bmp = await _captureRenderer.RenderRotationAsync();
            if (bmp != null)
            {
                byte[] png = BitmapToPng(bmp);
                string partHeader =
                    $"--{MjpegBoundary}\r\n" +
                    "Content-Type: image/png\r\n" +
                    $"Content-Length: {png.Length}\r\n\r\n";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(partHeader), ct);
                await stream.WriteAsync(png, ct);
                await stream.WriteAsync(Encoding.ASCII.GetBytes("\r\n"), ct);
                await stream.FlushAsync(ct);
            }
            await Task.Delay(400, ct);
        }
    }

    private static async Task<string?> ReadRequestLineAsync(NetworkStream stream, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));

        byte[] buffer = new byte[4096];
        int total = 0;
        while (total < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), timeoutCts.Token);
            if (read <= 0) return null;
            total += read;

            string text = Encoding.ASCII.GetString(buffer, 0, total);
            int headerEnd = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (headerEnd >= 0)
            {
                int firstLineEnd = text.IndexOf("\r\n", StringComparison.Ordinal);
                return firstLineEnd > 0 ? text[..firstLineEnd] : text;
            }
        }
        return null;
    }

    private static async Task WriteResponseAsync(NetworkStream stream, string contentType, byte[] body, CancellationToken ct, string status = "200 OK")
    {
        string headers =
            $"HTTP/1.1 {status}\r\n" +
            $"Content-Type: {contentType}\r\n" +
            $"Content-Length: {body.Length}\r\n" +
            "Cache-Control: no-store\r\n" +
            "Access-Control-Allow-Origin: *\r\n" +
            "Connection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(headers), ct);
        await stream.WriteAsync(body, ct);
        await stream.FlushAsync(ct);
    }

    private static byte[] BitmapToPng(BitmapSource bmp)
    {
        using var ms = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        encoder.Save(ms);
        return ms.ToArray();
    }

    public void Dispose() => Stop();

    private const string BoardHtml = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8"/>
<meta name="viewport" content="width=device-width, initial-scale=1.0"/>
<title>Deal or No Deal — Live Audience Display</title>
<style>
  * { box-sizing: border-box; margin: 0; padding: 0; }
  html, body { width: 100%; height: 100%; overflow: hidden; background: radial-gradient(circle at 50% 25%, #1f1633 0%, #09070f 75%); color: #f9fafb; font-family: 'Segoe UI', system-ui, sans-serif; }
  .screen { display: flex; flex-direction: column; width: 100vw; height: 100vh; padding: 1.4vh 1.8vw; gap: 1.2vh; }
  .header { display: flex; justify-content: space-between; align-items: center; padding: 1vh 1.6vw; background: rgba(20,16,32,0.92); border: 2px solid #f59e0b; border-radius: 14px; box-shadow: 0 0 28px rgba(245,158,11,0.22); }
  .brand { font-size: 3.1vh; font-weight: 900; letter-spacing: 2px; background: linear-gradient(180deg, #fef08a, #f59e0b); -webkit-background-clip: text; -webkit-text-fill-color: transparent; }
  .status-pill { font-size: 2.1vh; font-weight: 800; color: #fde047; background: #271f3b; padding: 0.7vh 1.4vw; border-radius: 999px; border: 1px solid #f59e0b; }
  .contestant { font-size: 2.1vh; font-weight: 700; color: #e5e7eb; }
  .board { flex: 1; display: grid; grid-template-columns: 18vw 1fr 18vw; gap: 1.4vw; min-height: 0; }
  .col { display: flex; flex-direction: column; gap: 0.55vh; justify-content: space-between; }
  .slot { flex: 1; display: flex; align-items: center; justify-content: center; border-radius: 8px; font-weight: 900; font-size: 2.15vh; letter-spacing: 0.5px; transition: all 0.28s ease; border: 1.5px solid rgba(255,255,255,0.18); }
  .slot.low { background: linear-gradient(90deg, #1d4ed8, #2563eb); color: #fff; box-shadow: inset 0 1px 0 rgba(255,255,255,0.25); }
  .slot.high { background: linear-gradient(90deg, #b45309, #f59e0b); color: #111827; box-shadow: inset 0 1px 0 rgba(255,255,255,0.45); }
  .slot.elim { opacity: 0.2; background: #14121e !important; color: #6b7280 !important; text-decoration: line-through; border-color: #1f2937; box-shadow: none; }
  .center { display: flex; flex-direction: column; gap: 1.2vh; min-height: 0; }
  .cases { flex: 1; display: grid; grid-template-columns: repeat(auto-fit, minmax(8.5vw, 1fr)); gap: 1.1vh 0.9vw; align-content: center; padding: 0.5vh 0.5vw; }
  .case { aspect-ratio: 1.28; display: flex; flex-direction: column; align-items: center; justify-content: center; border-radius: 12px; font-weight: 900; font-size: 3.1vh; position: relative; transition: transform 0.25s ease, opacity 0.25s ease; background: linear-gradient(160deg, #f3f4f6 0%, #cbd5e1 45%, #64748b 100%); color: #0f172a; border: 2px solid #e2e8f0; box-shadow: 0 6px 14px rgba(0,0,0,0.45); }
  .case::before { content: ''; position: absolute; top: -8px; width: 38%; height: 8px; border: 3px solid #94a3b8; border-bottom: none; border-radius: 6px 6px 0 0; }
  .case.mine { background: linear-gradient(160deg, #fef08a 0%, #f59e0b 65%, #b45309 100%); border-color: #fef08a; box-shadow: 0 0 24px rgba(245,158,11,0.65); color: #111827; }
  .case.staged { transform: scale(1.12); background: linear-gradient(160deg, #fecaca, #ef4444); color: #fff; border-color: #fff; box-shadow: 0 0 36px rgba(239,68,68,0.85); }
  .case.opened { opacity: 0.16; background: #181624; color: #4b5563; border-color: #27233a; box-shadow: none; }
  .case-sub { font-size: 1.25vh; font-weight: 800; letter-spacing: 0.5px; margin-top: 2px; }
  .my-case-bar { display: flex; justify-content: space-between; align-items: center; padding: 1.1vh 1.6vw; background: rgba(24,20,38,0.95); border: 1.5px solid #3f385c; border-radius: 12px; font-size: 2.1vh; font-weight: 800; }
  .overlay { position: fixed; inset: 0; display: none; flex-direction: column; align-items: center; justify-content: center; background: rgba(7,6,12,0.92); backdrop-filter: blur(8px); z-index: 50; text-align: center; padding: 4vw; }
  .overlay.show { display: flex; }
  .ov-badge { font-size: 2.6vh; font-weight: 900; letter-spacing: 4px; color: #fbbf24; text-transform: uppercase; margin-bottom: 1.6vh; }
  .ov-big { font-size: 10.5vh; font-weight: 900; background: linear-gradient(180deg, #fef08a, #f59e0b); -webkit-background-clip: text; -webkit-text-fill-color: transparent; text-shadow: 0 0 40px rgba(245,158,11,0.35); margin: 1vh 0; }
  .ov-sub { font-size: 3.1vh; color: #e5e7eb; max-width: 72vw; line-height: 1.35; }
  .ov-pills { display: flex; gap: 3vw; margin-top: 3.5vh; }
  .pill-deal { padding: 1.8vh 4vw; border-radius: 14px; font-size: 3.8vh; font-weight: 900; background: linear-gradient(180deg, #10b981, #047857); color: #fff; border: 2px solid #6ee7b7; }
  .pill-nodeal { padding: 1.8vh 4vw; border-radius: 14px; font-size: 3.8vh; font-weight: 900; background: linear-gradient(180deg, #ef4444, #991b1b); color: #fff; border: 2px solid #fca5a5; }
  .pulse { animation: pulse 1.1s infinite ease-in-out; }
  @keyframes pulse { 0%, 100% { transform: scale(1); } 50% { transform: scale(1.06); } }
</style>
</head>
<body>
<div class="screen" id="mainScreen">
  <div class="header">
    <div class="brand" id="brandTitle">DEAL OR NO DEAL</div>
    <div class="status-pill" id="statusBanner">READY TO PLAY</div>
    <div class="contestant" id="contestantLabel"></div>
  </div>
  <div class="board">
    <div class="col" id="lowCol"></div>
    <div class="center">
      <div class="cases" id="casesGrid"></div>
      <div class="my-case-bar">
        <span id="myCaseText">YOUR CASE: —</span>
        <span id="lastRevealText" style="color:#fbbf24;"></span>
      </div>
    </div>
    <div class="col" id="highCol"></div>
  </div>
</div>
<div class="overlay" id="overlay"></div>
<script>
function esc(s) {
  return String(s ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
}
async function poll() {
  try {
    const r = await fetch('/api/state', { cache: 'no-store' });
    if (!r.ok) return;
    const d = await r.json();
    document.getElementById('brandTitle').textContent = d.WelcomeTitle || 'DEAL OR NO DEAL';
    document.getElementById('statusBanner').textContent = d.StatusBanner || '';
    document.getElementById('contestantLabel').textContent = d.ContestantName ? ('CONTESTANT: ' + d.ContestantName.toUpperCase()) : (d.VenueName || '');
    document.getElementById('myCaseText').textContent = d.ContestantCaseNumber ? ('YOUR CASE: #' + d.ContestantCaseNumber) : 'SELECT YOUR CASE';
    document.getElementById('lastRevealText').textContent = d.LastRevealBanner || '';

    const low = document.getElementById('lowCol');
    const high = document.getElementById('highCol');
    low.innerHTML = (d.LowSlots || []).map(s => `<div class="slot low ${s.IsEliminated ? 'elim' : ''}">${esc(s.DisplayText)}</div>`).join('');
    high.innerHTML = (d.HighSlots || []).map(s => `<div class="slot high ${s.IsEliminated ? 'elim' : ''}">${esc(s.DisplayText)}</div>`).join('');

    const grid = document.getElementById('casesGrid');
    grid.innerHTML = (d.Cases || []).map(c => {
      const cls = c.IsStaged ? 'staged pulse' : c.IsContestantCase ? 'mine' : c.IsOpened ? 'opened' : '';
      const sub = c.IsContestantCase ? 'YOUR CASE' : c.IsOpened ? esc(c.OpenedDisplay) : '';
      return `<div class="case ${cls}"><div>${c.CaseNumber}</div>${sub ? `<div class="case-sub">${sub}</div>` : ''}</div>`;
    }).join('');

    const ov = document.getElementById('overlay');
    if (d.EffectiveScene === 'Blackout') {
      ov.className = 'overlay show';
      ov.style.background = '#000';
      ov.innerHTML = '';
    } else if (d.EffectiveScene === 'TitleScreen') {
      ov.className = 'overlay show';
      ov.style.background = 'radial-gradient(circle at 50% 35%, #271b3d, #07060c 80%)';
      ov.innerHTML = `<div class="ov-badge">${esc(d.VenueName || 'LIVE GAME SHOW')}</div><div class="ov-big">${esc(d.WelcomeTitle || 'DEAL OR NO DEAL')}</div><div class="ov-sub">${esc(d.WelcomeSubtitle || 'Pick Your Case • Beat The Banker')}</div>`;
    } else if (d.EffectiveScene === 'BankerCalling') {
      ov.className = 'overlay show';
      ov.style.background = 'rgba(10,6,18,0.93)';
      ov.innerHTML = `<div class="ov-badge pulse">INCOMING CALL</div><div class="ov-big pulse">📞 BANKER CALLING...</div><div class="ov-sub">${esc(d.ContestantName ? d.ContestantName + ', get ready for the Banker\'s offer!' : 'Get ready for the Banker\'s offer!')}</div>`;
    } else if (d.EffectiveScene === 'BankerOffer') {
      ov.className = 'overlay show';
      ov.style.background = 'rgba(10,6,18,0.93)';
      ov.innerHTML = `<div class="ov-badge">THE BANKER OFFERS</div><div class="ov-big">${esc(d.FormattedBankerOffer)}</div><div class="ov-sub">${esc(d.BankerMessage || '')}</div><div class="ov-pills"><div class="pill-deal">DEAL</div><div class="pill-nodeal">NO DEAL</div></div>`;
    } else if (d.EffectiveScene === 'FinalResult') {
      ov.className = 'overlay show';
      ov.style.background = 'radial-gradient(circle at 50% 35%, #2e200a, #07060c 82%)';
      ov.innerHTML = `<div class="ov-badge">${esc(d.ResultHeadline || 'GAME OVER')}</div><div class="ov-big">${esc(d.FormattedFinalPayout || '')}</div><div class="ov-sub">${esc(d.ResultSubtext || '')}</div>`;
    } else {
      ov.className = 'overlay';
      ov.innerHTML = '';
    }
  } catch (e) {}
}
setInterval(poll, 350);
poll();
</script>
</body>
</html>
""";
}

public class AudienceBroadcastPayload
{
    public string EffectiveScene { get; set; } = "TitleScreen";
    public string WelcomeTitle { get; set; } = "DEAL OR NO DEAL";
    public string WelcomeSubtitle { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string ContestantName { get; set; } = string.Empty;
    public string StatusBanner { get; set; } = string.Empty;
    public string LastRevealBanner { get; set; } = string.Empty;
    public int? ContestantCaseNumber { get; set; }
    public string FormattedBankerOffer { get; set; } = string.Empty;
    public string BankerMessage { get; set; } = string.Empty;
    public string ResultHeadline { get; set; } = string.Empty;
    public string FormattedFinalPayout { get; set; } = string.Empty;
    public string ResultSubtext { get; set; } = string.Empty;
    public List<BroadcastSlotDto> LowSlots { get; set; } = [];
    public List<BroadcastSlotDto> HighSlots { get; set; } = [];
    public List<BroadcastCaseDto> Cases { get; set; } = [];
}

public class BroadcastSlotDto
{
    public string DisplayText { get; set; } = string.Empty;
    public bool IsEliminated { get; set; }
}

public class BroadcastCaseDto
{
    public int CaseNumber { get; set; }
    public bool IsOpened { get; set; }
    public bool IsContestantCase { get; set; }
    public bool IsStaged { get; set; }
    public string OpenedDisplay { get; set; } = string.Empty;
}
