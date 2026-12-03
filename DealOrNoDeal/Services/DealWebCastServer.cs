// Edited on Dec 2, 2026 @ 11:17:00 -> Default WebCast Pre-Game Top Prize label fallback to TOP PRIZE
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
  .case { aspect-ratio: 1.05; display: flex; flex-direction: column; align-items: center; justify-content: center; border-radius: 24px / 32px; font-weight: 900; font-size: 3.1vh; position: relative; transition: transform 0.25s ease, opacity 0.25s ease; background: linear-gradient(90deg, #451a03 0%, #92400e 24%, #c26a1b 50%, #85380c 76%, #3b1402 100%); color: #fef08a; border: 2px solid #d97706; box-shadow: 0 6px 14px rgba(0,0,0,0.55), inset 0 12px 0 -6px #1c1917, inset 0 -12px 0 -6px #1c1917; overflow: hidden; }
  .case::before { content: ''; position: absolute; left: 0; right: 0; top: 18%; height: 7px; background: #1c1917; border-top: 1px solid #78716c; border-bottom: 1px solid #57534e; }
  .case::after { content: ''; position: absolute; left: 0; right: 0; bottom: 18%; height: 7px; background: #1c1917; border-top: 1px solid #57534e; border-bottom: 1px solid #78716c; }
  .case.mine { background: linear-gradient(90deg, #92400e 0%, #f59e0b 32%, #fef08a 50%, #d97706 72%, #78350f 100%); border-color: #fef9c3; box-shadow: 0 0 24px rgba(245,158,11,0.7); color: #fef08a; }
  .case.staged { transform: scale(1.12); background: linear-gradient(90deg, #7f1d1d, #dc2626, #7f1d1d); color: #fff; border-color: #fef08a; box-shadow: 0 0 36px rgba(239,68,68,0.85); }
  .case.opened { opacity: 0.2; background: #161217; color: #6b7280; border-color: #2a2029; box-shadow: none; }
  .case-num { position: relative; z-index: 2; background: rgba(22,14,10,0.85); border: 1.5px solid #f59e0b; border-radius: 8px; padding: 0.3vh 0.9vw; text-align: center; }
  .case-sub { font-size: 1.15vh; font-weight: 800; letter-spacing: 0.4px; margin-top: 2px; color: #fde047; }
  .my-case-bar { display: flex; justify-content: space-between; align-items: center; padding: 1.1vh 1.6vw; background: rgba(24,20,38,0.95); border: 1.5px solid #3f385c; border-radius: 12px; font-size: 2.1vh; font-weight: 800; }
  .overlay { position: fixed; inset: 0; display: none; flex-direction: column; align-items: center; justify-content: center; background: rgba(7,6,12,0.92); backdrop-filter: blur(8px); z-index: 50; text-align: center; padding: 4vw; }
  .overlay.show { display: flex; }
  .ov-badge { font-size: 2.6vh; font-weight: 900; letter-spacing: 4px; color: #fbbf24; text-transform: uppercase; margin-bottom: 1.6vh; }
  .ov-big { font-size: 10.5vh; font-weight: 900; background: linear-gradient(180deg, #fef08a, #f59e0b); -webkit-background-clip: text; -webkit-text-fill-color: transparent; text-shadow: 0 0 40px rgba(245,158,11,0.35); margin: 1vh 0; }
  .ov-sub { font-size: 3.1vh; color: #e5e7eb; max-width: 72vw; line-height: 1.35; }
  .ov-pills { display: flex; gap: 3vw; margin-top: 3.5vh; }
  .pill-deal { padding: 1.8vh 4vw; border-radius: 14px; font-size: 3.8vh; font-weight: 900; background: linear-gradient(180deg, #10b981, #047857); color: #fff; border: 2px solid #6ee7b7; }
  .pill-nodeal { padding: 1.8vh 4vw; border-radius: 14px; font-size: 3.8vh; font-weight: 900; background: linear-gradient(180deg, #ef4444, #991b1b); color: #fff; border: 2px solid #fca5a5; }
  .pg-wrap { display: flex; align-items: center; justify-content: center; gap: 3.5vw; width: 100%; max-width: 92vw; }
  .pg-barrel { width: 13vw; height: 42vh; border-radius: 42px / 70px; background: linear-gradient(90deg, #3b1402 0%, #92400e 24%, #c26a1b 50%, #78350f 76%, #2a0e02 100%); border: 3px solid #f59e0b; box-shadow: 0 18px 46px rgba(0,0,0,0.75), 0 0 38px rgba(217,119,6,0.28); position: relative; display: flex; align-items: center; justify-content: center; overflow: hidden; flex-shrink: 0; }
  .pg-barrel::before { content: ''; position: absolute; left: 0; right: 0; top: 15%; height: 14px; background: #1c1917; border-top: 1.5px solid #78716c; border-bottom: 1.5px solid #57534e; box-shadow: 0 4.5vh 0 #1c1917; }
  .pg-barrel::after { content: ''; position: absolute; left: 0; right: 0; bottom: 15%; height: 14px; background: #1c1917; border-top: 1.5px solid #57534e; border-bottom: 1.5px solid #78716c; box-shadow: 0 -4.5vh 0 #1c1917; }
  .pg-barrel-crest { position: relative; z-index: 2; background: rgba(19,10,5,0.92); border: 2px solid #f59e0b; border-radius: 14px; padding: 1.4vh 1.1vw; text-align: center; }
  .pg-barrel-crest-top { font-size: 1.35vh; font-weight: 900; letter-spacing: 1.5px; color: #f59e0b; }
  .pg-barrel-crest-main { font-size: 3.8vh; font-weight: 900; color: #fde047; line-height: 1.05; margin-top: 2px; }
  .pg-center { display: flex; flex-direction: column; align-items: center; justify-content: center; flex: 1; max-width: 58vw; }
  .pg-venue { padding: 0.9vh 2.2vw; border-radius: 999px; background: rgba(120,53,15,0.45); border: 1.5px solid #f59e0b; color: #fde68a; font-size: 2.3vh; font-weight: 900; letter-spacing: 3px; text-transform: uppercase; margin-bottom: 1.6vh; }
  .pg-edition { font-size: 2.4vh; font-weight: 900; letter-spacing: 4px; color: #fbbf24; text-transform: uppercase; margin-bottom: 1.4vh; }
  .pg-title-box { border: 4px solid #f59e0b; border-radius: 22px; padding: 1.8vh 3.8vw; background: linear-gradient(180deg, rgba(38,18,7,0.92), rgba(16,9,7,0.95)); box-shadow: 0 0 42px rgba(245,158,11,0.3); }
  .pg-title { font-size: 7.4vh; font-weight: 900; letter-spacing: 2px; background: linear-gradient(180deg, #fef9c3, #f59e0b); -webkit-background-clip: text; -webkit-text-fill-color: transparent; line-height: 1.08; }
  .pg-sub { font-size: 2.6vh; font-weight: 600; color: #f3f4f6; margin-top: 1.8vh; }
  .pg-prize { margin-top: 2.8vh; padding: 1.6vh 4.2vw; border-radius: 20px; background: linear-gradient(135deg, rgba(180,83,9,0.92), rgba(120,53,15,0.96)); border: 3px solid #fde047; box-shadow: 0 10px 36px rgba(245,158,11,0.35); }
  .pg-prize-lbl { font-size: 2vh; font-weight: 900; letter-spacing: 4px; color: #fef08a; }
  .pg-prize-amt { font-size: 8.6vh; font-weight: 900; color: #fff; text-shadow: 0 4px 16px rgba(0,0,0,0.55); line-height: 1.05; }
  .pg-host { margin-top: 2.4vh; padding: 1vh 2.6vw; border-radius: 999px; background: rgba(20,14,24,0.9); border: 2px solid #d97706; color: #fef08a; font-size: 2.5vh; font-weight: 800; letter-spacing: 1px; }
  .pg-promo { margin-top: 2vh; font-size: 2.15vh; font-weight: 600; color: #d6d3d1; max-width: 54vw; }
  @media (max-width: 900px) { .pg-barrel { display: none; } .pg-center { max-width: 92vw; } }
  .pulse { animation: pulse 1.1s infinite ease-in-out; }
  @keyframes pulse { 0%, 100% { transform: scale(1); } 50% { transform: scale(1.06); } }
  .reveal-ov { position: fixed; inset: 0; display: none; flex-direction: column; align-items: center; justify-content: center; background: rgba(6,4,13,0.92); z-index: 80; perspective: 1400px; }
  .reveal-ov.show { display: flex; }
  .bc-stage { position: relative; width: min(64vw, 760px); height: min(44vh, 380px); animation: bcZoom 0.44s cubic-bezier(.17,.89,.32,1.25) forwards; }
  .bc-base { position: absolute; inset: 0; border-radius: 56px; background: linear-gradient(90deg, #3b1402, #92400e 24%, #b45309 50%, #78350f 76%, #2a0e02); border: 5px solid #f59e0b; box-shadow: 0 22px 60px rgba(0,0,0,0.85); padding: 20px; display: flex; align-items: center; justify-content: center; }
  .bc-velvet { width: 100%; height: 100%; border-radius: 40px; background: radial-gradient(circle at 50% 45%, rgba(253,224,71,0.45), #0d0604 72%); border: 3px solid #451a03; display: flex; align-items: center; justify-content: center; }
  .bc-card { padding: 2.2vh 3.5vw; border-radius: 16px; border: 4px solid #60a5fa; background: linear-gradient(145deg, #1d4ed8, #0f172a); text-align: center; opacity: 0; transform: translateY(70px) scale(0.6); animation: cardPop 0.45s cubic-bezier(.17,.89,.32,1.28) 0.70s forwards; }
  .bc-card.high { border-color: #fde047; background: linear-gradient(145deg, #d97706, #7c2d12); }
  .bc-amt { font-size: 9.5vh; font-weight: 900; color: #fef9c3; text-shadow: 0 4px 14px rgba(0,0,0,0.7); }
  .bc-lbl { font-size: 2.8vh; font-weight: 700; color: #fff; margin-top: 4px; }
  .bc-lid { position: absolute; inset: 0; border-radius: 56px; background: linear-gradient(90deg, #451a03 0%, #92400e 22%, #d97706 46%, #9a3412 76%, #3b1402 100%); border: 5px solid #f59e0b; display: flex; flex-direction: column; align-items: center; justify-content: center; transform-origin: top center; backface-visibility: hidden; animation: lidFlip 0.62s cubic-bezier(.55,.05,.35,1) 0.42s forwards; box-shadow: inset 0 28px 0 -10px #1c1917, inset 0 -28px 0 -10px #1c1917; }
  .bc-lid-badge { background: rgba(17,19,32,0.92); border: 4px solid #f59e0b; border-radius: 16px; padding: 1.5vh 4vw; text-align: center; }
  .bc-lid-num { font-size: 10vh; font-weight: 900; color: #fde047; line-height: 1; }
  .bc-mood { margin-top: 3vh; padding: 1.2vh 3vw; border-radius: 999px; background: rgba(22,18,36,0.92); border: 3px solid #fde047; font-size: 3.1vh; font-weight: 900; color: #fef08a; opacity: 0; transform: scale(0.7); animation: moodPop 0.34s cubic-bezier(.17,.89,.32,1.25) 0.94s forwards; }
  @keyframes bcZoom { from { transform: scale(0.32) translateY(45px); opacity: 0.4; } to { transform: scale(1) translateY(0); opacity: 1; } }
  @keyframes lidFlip { from { transform: rotateX(0deg); } to { transform: rotateX(132deg); opacity: 0; } }
  @keyframes cardPop { to { opacity: 1; transform: translateY(-16px) scale(1); } }
  @keyframes moodPop { to { opacity: 1; transform: scale(1); } }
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
        <span id="myCaseText">YOUR BARREL: —</span>
        <span id="lastRevealText" style="color:#fbbf24;"></span>
      </div>
    </div>
    <div class="col" id="highCol"></div>
  </div>
</div>
<div class="overlay" id="overlay"></div>
<div class="reveal-ov" id="revealOverlay"></div>
<script>
let lastRevealSeq = -1;
let lastStateText = null;
function esc(s) {
  return String(s ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
}
async function poll() {
  try {
    const r = await fetch('/api/state', { cache: 'no-store' });
    if (!r.ok) return;
    const txt = await r.text();
    if (txt === lastStateText) return;
    lastStateText = txt;
    const d = JSON.parse(txt);
    document.getElementById('brandTitle').textContent = d.WelcomeTitle || 'DEAL OR NO DEAL';
    document.getElementById('statusBanner').textContent = d.StatusBanner || '';
    document.getElementById('contestantLabel').textContent = d.ContestantName ? ('CONTESTANT: ' + d.ContestantName) : (d.VenueName || '');
    document.getElementById('myCaseText').textContent = d.ContestantCaseNumber ? ('YOUR BARREL: #' + d.ContestantCaseNumber) : 'SELECT YOUR BARREL';
    document.getElementById('lastRevealText').textContent = d.LastRevealBanner || '';

    const low = document.getElementById('lowCol');
    const high = document.getElementById('highCol');
    low.innerHTML = (d.LowSlots || []).map(s => `<div class="slot low ${s.IsEliminated ? 'elim' : ''}">${esc(s.DisplayText)}</div>`).join('');
    high.innerHTML = (d.HighSlots || []).map(s => `<div class="slot high ${s.IsEliminated ? 'elim' : ''}">${esc(s.DisplayText)}</div>`).join('');

    const grid = document.getElementById('casesGrid');
    grid.innerHTML = (d.Cases || []).map(c => {
      const cls = c.IsStaged ? 'staged pulse' : c.IsContestantCase ? 'mine' : c.IsOpened ? 'opened' : '';
      const sub = c.IsContestantCase ? 'YOUR BARREL' : c.IsOpened ? esc(c.OpenedDisplay) : '';
      return `<div class="case ${cls}"><div class="case-num"><div>${c.CaseNumber}</div>${sub ? `<div class="case-sub">${sub}</div>` : ''}</div></div>`;
    }).join('');

    const ov = document.getElementById('overlay');
    if (d.EffectiveScene === 'Blackout') {
      ov.className = 'overlay show';
      ov.style.background = '#000';
      ov.innerHTML = '';
    } else if (d.EffectiveScene === 'TitleScreen') {
      ov.className = 'overlay show';
      ov.style.background = 'radial-gradient(circle at 50% 35%, #321808 0%, #140a06 58%, #070507 100%)';
      const venueHtml = d.PreGameVenueLine ? `<div class="pg-venue">${esc(d.PreGameVenueLine)}</div>` : '';
      const editionHtml = d.PreGameEditionBadge ? `<div class="pg-edition">${esc(d.PreGameEditionBadge)}</div>` : '';
      const prizeHtml = d.PreGameTopPrizeFormatted ? `<div class="pg-prize"><div class="pg-prize-lbl">${esc(d.PreGameTopPrizeLabel || 'TOP PRIZE')}</div><div class="pg-prize-amt">${esc(d.PreGameTopPrizeFormatted)}</div></div>` : '';
      const hostHtml = d.PreGameHostLine ? `<div class="pg-host">🎙️ ${esc(d.PreGameHostLine)}</div>` : '';
      const promoHtml = d.PreGamePromoMessage ? `<div class="pg-promo">${esc(d.PreGamePromoMessage)}</div>` : '';
      const barrelHtml = (num) => `<div class="pg-barrel"><div class="pg-barrel-crest"><div class="pg-barrel-crest-top">BOURBON BARREL</div><div class="pg-barrel-crest-main">${num}</div></div></div>`;
      ov.innerHTML = `<div class="pg-wrap">${barrelHtml('🥃')}<div class="pg-center">${venueHtml}${editionHtml}<div class="pg-title-box"><div class="pg-title">${esc(d.WelcomeTitle || 'DEAL OR NO DEAL')}</div></div>${d.WelcomeSubtitle ? `<div class="pg-sub">${esc(d.WelcomeSubtitle)}</div>` : ''}${prizeHtml}${hostHtml}${promoHtml}</div>${barrelHtml('🥃')}</div>`;
    } else if (d.EffectiveScene === 'BankerCalling') {
      ov.className = 'overlay show';
      ov.style.background = 'rgba(10,6,18,0.93)';
      ov.innerHTML = `${d.LastRevealBanner ? `<div class="ov-sub" style="color:#38bdf8;font-weight:900;margin-bottom:2vh;">${esc(d.LastRevealBanner)}</div>` : ''}<div class="ov-badge pulse">INCOMING CALL</div><div class="ov-big pulse">📞 BANKER CALLING...</div><div class="ov-sub">${esc(d.ContestantName ? d.ContestantName + ', get ready for the Banker\'s offer!' : 'Get ready for the Banker\'s offer!')}</div>`;
    } else if (d.EffectiveScene === 'BankerOffer') {
      ov.className = 'overlay show';
      ov.style.background = 'rgba(10,6,18,0.93)';
      ov.innerHTML = `<div class="ov-badge">THE BANKER OFFERS</div><div class="ov-big">${esc(d.FormattedBankerOffer)}</div><div class="ov-sub">${esc(d.BankerMessage || '')}</div><div class="ov-pills"><div class="pill-deal">DEAL</div><div class="pill-nodeal">NO DEAL</div></div>`;
    } else if (d.EffectiveScene === 'ProveoutOffer') {
      ov.className = 'overlay show';
      ov.style.background = 'rgba(11,8,22,0.94)';
      ov.innerHTML = `<div class="ov-badge" style="color:#c4b5fd;">PROVEOUT MODE</div><div class="ov-sub" style="color:#f59e0b;font-weight:900;">IF YOU HAD SAID 'NO DEAL', THEN YOUR OFFER WOULD HAVE BEEN</div><div class="ov-big">${esc(d.FormattedBankerOffer)}</div><div class="ov-sub">${esc(d.ProveoutDealTakenText || '')}</div><div class="ov-sub" style="margin-top:1.5vh;font-weight:900;color:${esc(d.ProveoutComparisonColor || '#fde047')};">${esc(d.ProveoutComparisonText || '')}</div>`;
    } else if (d.EffectiveScene === 'FinalResult') {
      ov.className = 'overlay show';
      ov.style.background = 'radial-gradient(circle at 50% 35%, #2e200a, #07060c 82%)';
      ov.innerHTML = `<div class="ov-badge">${esc(d.ResultHeadline || 'GAME OVER')}</div><div class="ov-big">${esc(d.FormattedFinalPayout || '')}</div><div class="ov-sub">${esc(d.ResultSubtext || '')}</div>`;
    } else {
      ov.className = 'overlay';
      ov.innerHTML = '';
    }

    const rov = document.getElementById('revealOverlay');
    if (d.IsRevealAnimationVisible && d.EffectiveScene !== 'Blackout') {
      const bgAlpha = typeof d.RevealBackdropOpacity === 'number' ? d.RevealBackdropOpacity : 0.55;
      rov.style.background = `rgba(9, 5, 4, ${bgAlpha})`;
      if (d.RevealSequenceId !== lastRevealSeq) {
        lastRevealSeq = d.RevealSequenceId;
        const highCls = (d.RevealIsHighTier || d.RevealIsContestantCase) ? 'high' : '';
        rov.innerHTML = `
          <div class="bc-stage">
            <div class="bc-base">
              <div class="bc-velvet">
                <div class="bc-card ${highCls}">
                  <div class="bc-amt">${esc(d.RevealFormattedAmount)}</div>
                  ${d.RevealCustomLabel ? `<div class="bc-lbl">${esc(d.RevealCustomLabel)}</div>` : ''}
                </div>
              </div>
            </div>
            <div class="bc-lid">
              <div class="bc-lid-badge">
                <div style="font-size:2vh;font-weight:900;color:#f59e0b;">BOURBON BARREL</div>
                <div class="bc-lid-num">${d.RevealCaseNumber}</div>
              </div>
            </div>
          </div>
          <div class="bc-mood">${esc(d.RevealMoodText || '')}</div>`;
      }
      rov.className = 'reveal-ov show';
    } else {
      rov.className = 'reveal-ov';
    }
  } catch (e) { lastStateText = null; }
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
    public string PreGameEditionBadge { get; set; } = string.Empty;
    public string PreGameVenueLine { get; set; } = string.Empty;
    public string PreGameHostLine { get; set; } = string.Empty;
    public string PreGameTopPrizeLabel { get; set; } = string.Empty;
    public string PreGameTopPrizeFormatted { get; set; } = string.Empty;
    public string PreGamePromoMessage { get; set; } = string.Empty;
    public string ContestantName { get; set; } = string.Empty;
    public string StatusBanner { get; set; } = string.Empty;
    public string LastRevealBanner { get; set; } = string.Empty;
    public int? ContestantCaseNumber { get; set; }
    public string FormattedBankerOffer { get; set; } = string.Empty;
    public string BankerMessage { get; set; } = string.Empty;
    public string ProveoutDealTakenText { get; set; } = string.Empty;
    public string ProveoutComparisonText { get; set; } = string.Empty;
    public string ProveoutComparisonColor { get; set; } = "#FDE047";
    public string ResultHeadline { get; set; } = string.Empty;
    public string FormattedFinalPayout { get; set; } = string.Empty;
    public string ResultSubtext { get; set; } = string.Empty;
    public int RevealSequenceId { get; set; }
    public bool IsRevealAnimationVisible { get; set; }
    public int RevealCaseNumber { get; set; }
    public string RevealFormattedAmount { get; set; } = string.Empty;
    public string RevealCustomLabel { get; set; } = string.Empty;
    public string RevealMoodText { get; set; } = string.Empty;
    public bool RevealIsHighTier { get; set; }
    public bool RevealIsContestantCase { get; set; }
    public double RevealBackdropOpacity { get; set; } = 0.55;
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
