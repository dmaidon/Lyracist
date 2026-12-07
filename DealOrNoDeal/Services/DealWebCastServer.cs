// Edited on Dec 7, 2026 @ 14:00:00 -> Title screen case number follows the board size
using System.Globalization;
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
    private static readonly JsonSerializerOptions WebJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };
    private readonly Func<AudienceBroadcastPayload> _stateProvider;
    private readonly IRotationRenderer? _captureRenderer;
    private Func<ApplicantPortalInfo>? _applicantInfoProvider;
    private Func<string, ApplicantSubmitResult>? _applicantSubmitHandler;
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

    public string ApplyUrl
    {
        get
        {
            string ip = LocalNetworkHelper.GetLocalIPv4();
            return $"http://{ip}:{Port}/apply";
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

    public void SetApplicantCallbacks(
        Func<ApplicantPortalInfo> infoProvider,
        Func<string, ApplicantSubmitResult> submitHandler)
    {
        _applicantInfoProvider = infoProvider;
        _applicantSubmitHandler = submitHandler;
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

                var req = await ReadHttpRequestAsync(stream, ct);
                if (req == null) return;

                string method = req.Value.Method;
                string path = req.Value.Path;

                if (method == "OPTIONS")
                {
                    await WriteOptionsResponseAsync(stream, ct);
                }
                else if (path == "/api/state")
                {
                    var payload = _stateProvider();
                    payload.VenueLogoDataUri = PublishVenueLogo(payload.VenueLogoDataUri);
                    byte[] body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
                    await WriteResponseAsync(stream, "application/json; charset=utf-8", body, ct);
                }
                else if (path == "/api/apply-info")
                {
                    var info = _applicantInfoProvider?.Invoke() ?? new ApplicantPortalInfo { IsOpen = false };
                    byte[] body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(info));
                    await WriteResponseAsync(stream, "application/json; charset=utf-8", body, ct);
                }
                else if (path == "/api/apply" && method == "POST")
                {
                    ApplicantSubmitResult res;
                    if (_applicantSubmitHandler == null)
                    {
                        res = new ApplicantSubmitResult { Ok = false, Message = "Contestant sign-ups are not active right now." };
                    }
                    else
                    {
                        string submittedName = string.Empty;
                        try
                        {
                            using var doc = JsonDocument.Parse(req.Value.Body);
                            if (doc.RootElement.TryGetProperty("name", out var nameProp) && nameProp.ValueKind == JsonValueKind.String)
                            {
                                submittedName = nameProp.GetString() ?? string.Empty;
                            }
                        }
                        catch
                        {
                            submittedName = string.Empty;
                        }

                        res = _applicantSubmitHandler(submittedName);
                    }

                    byte[] body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(res));
                    await WriteResponseAsync(stream, "application/json; charset=utf-8", body, ct);
                }
                else if (path is "/apply" or "/join" or "/signup")
                {
                    byte[] html = Encoding.UTF8.GetBytes(ApplyHtml);
                    await WriteResponseAsync(stream, "text/html; charset=utf-8", html, ct);
                }
                else if (path == "/assets/venue-logo" && _venueLogo is { } logo)
                {
                    await WriteResponseAsync(stream, logo.ContentType, logo.Bytes, ct, cacheControl: StaticCacheControl);
                }
                else if (path == "/assets/opening-bg.jpg")
                {
                    byte[] body = DealSoundService.ReadBundledAsset("assets/opening_bg.jpg") ?? [];
                    await WriteResponseAsync(stream, "image/jpeg", body, ct, cacheControl: StaticCacheControl);
                }
                else if (path == "/assets/opening-logo.png")
                {
                    byte[] body = DealSoundService.ReadBundledAsset("assets/opening_logo.png") ?? [];
                    await WriteResponseAsync(stream, "image/png", body, ct, cacheControl: StaticCacheControl);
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

    private static async Task<(string Method, string Path, string Body)?> ReadHttpRequestAsync(NetworkStream stream, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));

        byte[] buffer = new byte[12288];
        int total = 0;
        int headerEndByteIdx = -1;
        int contentLength = 0;
        string method = "GET";
        string path = "/";

        while (total < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), timeoutCts.Token);
            if (read <= 0) break;
            total += read;

            if (headerEndByteIdx < 0)
            {
                for (int i = 0; i <= total - 4; i++)
                {
                    if (buffer[i] == '\r' && buffer[i + 1] == '\n' && buffer[i + 2] == '\r' && buffer[i + 3] == '\n')
                    {
                        headerEndByteIdx = i + 4;
                        string headerText = Encoding.ASCII.GetString(buffer, 0, i);
                        string[] lines = headerText.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
                        if (lines.Length == 0) return null;

                        string[] reqParts = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (reqParts.Length >= 1) method = reqParts[0].ToUpperInvariant();
                        if (reqParts.Length >= 2) path = reqParts[1].Split('?')[0].ToLowerInvariant();

                        foreach (string line in lines.Skip(1))
                        {
                            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                            {
                                string rawLen = line["Content-Length:".Length..].Trim();
                                if (int.TryParse(rawLen, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cl))
                                {
                                    contentLength = Math.Clamp(cl, 0, 8192);
                                }
                            }
                        }
                        break;
                    }
                }
            }

            if (headerEndByteIdx >= 0 && total >= headerEndByteIdx + contentLength)
            {
                string body = contentLength > 0
                    ? Encoding.UTF8.GetString(buffer, headerEndByteIdx, contentLength)
                    : string.Empty;
                return (method, path, body);
            }
        }

        return null;
    }

    private static async Task WriteOptionsResponseAsync(NetworkStream stream, CancellationToken ct)
    {
        const string headers =
            "HTTP/1.1 204 No Content\r\n" +
            "Access-Control-Allow-Origin: *\r\n" +
            "Access-Control-Allow-Methods: GET, POST, OPTIONS\r\n" +
            "Access-Control-Allow-Headers: Content-Type\r\n" +
            "Connection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(headers), ct);
        await stream.FlushAsync(ct);
    }

    private const string StaticCacheControl = "public, max-age=3600";
    private volatile VenueLogoAsset? _venueLogo;

    private sealed record VenueLogoAsset(string DataUri, string ContentType, byte[] Bytes, string Url);

    /// <summary>Swaps the inline logo for a versioned URL so TVs don't re-download megabytes on every poll.</summary>
    private string PublishVenueLogo(string dataUri)
    {
        var current = _venueLogo;
        if (current != null && string.Equals(current.DataUri, dataUri, StringComparison.Ordinal)) return current.Url;

        int comma = dataUri.IndexOf(',');
        int semi = dataUri.IndexOf(';');
        if (!dataUri.StartsWith("data:", StringComparison.Ordinal) || semi < 0 || comma < semi) return dataUri;

        byte[] bytes = Convert.FromBase64String(dataUri[(comma + 1)..]);
        string version = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))[..16];
        var asset = new VenueLogoAsset(dataUri, dataUri[5..semi], bytes, $"/assets/venue-logo?v={version}");
        _venueLogo = asset;
        return asset.Url;
    }

    private static async Task WriteResponseAsync(NetworkStream stream, string contentType, byte[] body, CancellationToken ct, string status = "200 OK", string cacheControl = "no-store")
    {
        string headers =
            $"HTTP/1.1 {status}\r\n" +
            $"Content-Type: {contentType}\r\n" +
            $"Content-Length: {body.Length}\r\n" +
            $"Cache-Control: {cacheControl}\r\n" +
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
  .slot.pending { background: linear-gradient(90deg, #991b1b, #ef4444, #991b1b) !important; color: #fef9c3 !important; border: 3.5px solid #fef9c3 !important; box-shadow: 0 0 26px rgba(239,68,68,0.95), 0 0 12px rgba(254,240,138,0.92) !important; z-index: 6; }
  .slot.elim { opacity: 0.2; background: #14121e !important; color: #6b7280 !important; text-decoration: line-through; border-color: #1f2937; box-shadow: none; }
  .center { display: flex; flex-direction: column; gap: 1.2vh; min-height: 0; }
  .cases { flex: 1; display: grid; grid-template-columns: repeat(auto-fit, minmax(8.5vw, 1fr)); gap: 1.5vh 0.9vw; align-content: center; padding: 1.2vh 0.5vw; }
  .case { aspect-ratio: 1.32; display: flex; flex-direction: column; align-items: center; justify-content: center; border-radius: 10px; font-weight: 900; font-size: 3.1vh; position: relative; transition: transform 0.25s ease, opacity 0.25s ease; background: linear-gradient(180deg, #f8fafc 0%, #cbd5e1 28%, #94a3b8 68%, #475569 100%); color: #0f172a; border: 2.5px solid #e2e8f0; box-shadow: 0 8px 18px rgba(0,0,0,0.6), inset 0 2px 0 #ffffff, inset 0 -4px 0 #334155; overflow: visible; margin-top: 0.8vh; }
  .case::before { content: ''; position: absolute; top: -1.1vh; width: 36%; height: 1.1vh; border: 3px solid #cbd5e1; border-bottom: none; border-radius: 7px 7px 0 0; background: transparent; box-shadow: 0 -2px 6px rgba(0,0,0,0.5); }
  .case::after { content: ''; position: absolute; top: 8%; left: 18%; right: 18%; height: 5px; background: linear-gradient(90deg, #f59e0b 0 18%, transparent 18% 82%, #f59e0b 82% 100%); }
  .case.barrel { aspect-ratio: 1.32; border-radius: 10px; background: linear-gradient(180deg, transparent 15%, #1c1917 15% 23%, transparent 23% 77%, #1c1917 77% 85%, transparent 85%), repeating-linear-gradient(90deg, rgba(36,12,2,0.34) 0 2px, transparent 2px 20%), linear-gradient(90deg, #451a03 0%, #92400e 24%, #c26a1b 50%, #85380c 76%, #3b1402 100%); color: #fef08a; border: 2.5px solid #d97706; box-shadow: 0 8px 18px rgba(0,0,0,0.62); overflow: visible; margin-top: 0.8vh; }
  .case.barrel::before { content: ''; position: absolute; top: -1.1vh; width: 36%; height: 1.1vh; border: 3px solid #d97706; border-bottom: none; border-radius: 7px 7px 0 0; background: #1c1917; box-shadow: 0 -2px 6px rgba(0,0,0,0.55); }
  .case.mine { background: linear-gradient(180deg, #fef9c3 0%, #fde047 32%, #f59e0b 72%, #b45309 100%); border-color: #fef9c3; box-shadow: 0 0 24px rgba(245,158,11,0.75); color: #111827; }
  .case.barrel.mine { background: linear-gradient(90deg, #92400e 0%, #f59e0b 32%, #fef08a 50%, #d97706 72%, #78350f 100%); color: #fef08a; }
  .case.staged { transform: scale(1.12); background: linear-gradient(180deg, #ef4444, #991b1b); color: #fff; border-color: #fef08a; box-shadow: 0 0 36px rgba(239,68,68,0.85); }
  .case.opened { opacity: 0.2; background: #161217; color: #6b7280; border-color: #2a2029; box-shadow: none; }
  .case-num { position: relative; z-index: 2; background: rgba(15,23,42,0.92); color: #f8fafc; border: 1.5px solid #f59e0b; border-radius: 7px; padding: 0.25vh 0.85vw; text-align: center; }
  .case.barrel .case-num { background: rgba(22,14,10,0.88); color: #fef08a; }
  .case-sub { font-size: 1.15vh; font-weight: 800; letter-spacing: 0.4px; margin-top: 2px; color: #fde047; }
  .my-case-bar { display: flex; justify-content: space-between; align-items: center; padding: 1.1vh 1.6vw; background: rgba(24,20,38,0.95); border: 1.5px solid #3f385c; border-radius: 12px; font-size: 2.1vh; font-weight: 800; }
  .prev-offers-bar { display: none; flex-wrap: wrap; align-items: center; justify-content: center; gap: 0.6vw; padding: 0.7vh 1.2vw; background: rgba(18,14,32,0.92); border: 1.5px solid #3b3358; border-radius: 11px; }
  .prev-offers-bar.show { display: flex; }
  .po-lbl { font-size: 1.55vh; font-weight: 900; color: #f59e0b; letter-spacing: 1px; margin-right: 0.4vw; }
  .po-chip { display: inline-flex; align-items: center; gap: 0.45vw; padding: 0.4vh 0.85vw; border-radius: 8px; background: rgba(24,19,43,0.95); border: 2px solid #475569; font-weight: 900; }
  .po-chip.high { border-color: #f59e0b; }
  .po-chip.whatif { background: rgba(45,25,82,0.95); border-color: #a78bfa; }
  .po-chip.deal { background: rgba(6,78,59,0.95); border-color: #34d399; }
  .po-rd { font-size: 1.4vh; color: #94a3b8; }
  .po-amt { font-size: 1.95vh; color: #fde047; }
  .po-chip.whatif .po-amt { color: #ddd6fe; }
  .po-chip.deal .po-amt { color: #6ee7b7; }
  .overlay { position: fixed; inset: 0; display: none; flex-direction: column; align-items: center; justify-content: center; background: rgba(7,6,12,0.92); backdrop-filter: blur(8px); z-index: 50; text-align: center; padding: 4vw; }
  .overlay.show { display: flex; }
  .ov-badge { font-size: 2.6vh; font-weight: 900; letter-spacing: 4px; color: #fbbf24; text-transform: uppercase; margin-bottom: 1.6vh; }
  .ov-big { font-size: 10.5vh; font-weight: 900; background: linear-gradient(180deg, #fef08a, #f59e0b); -webkit-background-clip: text; -webkit-text-fill-color: transparent; text-shadow: 0 0 40px rgba(245,158,11,0.35); margin: 1vh 0; }
  .ov-sub { font-size: 3.1vh; color: #e5e7eb; max-width: 72vw; line-height: 1.35; }
  .ov-pills { display: flex; gap: 3vw; margin-top: 3.5vh; }
  .pill-deal { padding: 1.8vh 4vw; border-radius: 14px; font-size: 3.8vh; font-weight: 900; background: linear-gradient(180deg, #10b981, #047857); color: #fff; border: 2px solid #6ee7b7; }
  .pill-nodeal { padding: 1.8vh 4vw; border-radius: 14px; font-size: 3.8vh; font-weight: 900; background: linear-gradient(180deg, #ef4444, #991b1b); color: #fff; border: 2px solid #fca5a5; }
  .pg-wrap { display: flex; align-items: center; justify-content: center; gap: 3.5vw; width: 100%; max-width: 92vw; }
  .pg-prop { width: 14vw; height: 28vh; border-radius: 18px; background: linear-gradient(180deg, #f8fafc 0%, #cbd5e1 35%, #94a3b8 75%, #475569 100%); border: 3px solid #f59e0b; box-shadow: 0 18px 46px rgba(0,0,0,0.75), 0 0 38px rgba(245,158,11,0.28); position: relative; display: flex; align-items: center; justify-content: center; flex-shrink: 0; }
  .pg-prop::before { content: ''; position: absolute; top: -2.4vh; width: 38%; height: 2.4vh; border: 5px solid #cbd5e1; border-bottom: none; border-radius: 12px 12px 0 0; }
  .pg-prop.barrel { width: 14vw; height: 28vh; border-radius: 18px; background: linear-gradient(180deg, transparent 14%, #1c1917 14% 21%, transparent 21% 27%, #1c1917 27% 32%, transparent 32% 68%, #1c1917 68% 73%, transparent 73% 79%, #1c1917 79% 86%, transparent 86%), repeating-linear-gradient(90deg, rgba(36,12,2,0.34) 0 2px, transparent 2px 20%), linear-gradient(90deg, #3b1402 0%, #92400e 24%, #c26a1b 50%, #78350f 76%, #2a0e02 100%); overflow: visible; }
  .pg-prop.barrel::before { border-color: #d97706; background: #1c1917; }
  .pg-prop.barrel::after { content: ''; position: absolute; top: 8%; left: 16%; right: 16%; height: 8px; background: linear-gradient(90deg, #f59e0b 0 18%, transparent 18% 82%, #f59e0b 82% 100%); }
  .pg-prop-crest { position: relative; z-index: 2; background: rgba(15,23,42,0.92); border: 2px solid #f59e0b; border-radius: 14px; padding: 1.4vh 1.1vw; text-align: center; }
  .pg-prop-crest-top { font-size: 1.35vh; font-weight: 900; letter-spacing: 1.5px; color: #f59e0b; }
  .pg-prop-crest-main { font-size: 3.8vh; font-weight: 900; color: #fde047; line-height: 1.05; margin-top: 2px; }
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
  .pg-qr-card { width: 26vw; min-width: 310px; background: rgba(20,15,34,0.95); border: 3px solid #fde047; border-radius: 22px; padding: 2vh 1.6vw; box-shadow: 0 0 36px rgba(245,158,11,0.38); text-align: center; flex-shrink: 0; }
  .pg-qr-img { width: 17vh; height: 17vh; background: #fff; padding: 8px; border-radius: 12px; image-rendering: pixelated; margin: 1.2vh auto; display: block; }
  .pg-steps { text-align: left; font-size: 1.75vh; font-weight: 600; color: #f3f4f6; line-height: 1.45; margin: 1.2vh 0; }
  .pg-steps div { margin-bottom: 0.6vh; }
  .pg-count-pill { display: inline-block; padding: 0.6vh 1.4vw; border-radius: 999px; background: #064e3b; border: 2px solid #34d399; color: #a7f3d0; font-size: 1.8vh; font-weight: 900; }
  @media (max-width: 900px) { .pg-prop { display: none; } .pg-center { max-width: 92vw; } }
  .pulse { animation: pulse 1.1s infinite ease-in-out; }
  @keyframes pulse { 0%, 100% { transform: scale(1); } 50% { transform: scale(1.06); } }
  .chase-row { display: flex; gap: 2.2vw; justify-content: center; margin: 1.5vh 0; }
  .bulb { width: 2vh; height: 2vh; border-radius: 50%; background: #fde047; box-shadow: 0 0 18px #f59e0b; animation: bulbFlash 0.36s infinite alternate; }
  .bulb:nth-child(even) { background: #38bdf8; box-shadow: 0 0 18px #38bdf8; animation-delay: 0.18s; }
  @keyframes bulbFlash { from { opacity: 0.22; transform: scale(0.82); } to { opacity: 1; transform: scale(1.15); } }
  .eq-bars { display: flex; gap: 0.9vw; align-items: flex-end; justify-content: center; height: 6vh; margin-top: 2vh; }
  .eq-bar { width: 1.8vw; border-radius: 5px; background: linear-gradient(180deg, #38bdf8, #f59e0b); animation: eqBounce 0.32s infinite ease-in-out alternate; }
  .eq-bar:nth-child(2n) { animation-duration: 0.24s; background: linear-gradient(180deg, #fde047, #ec4899); }
  .eq-bar:nth-child(3n) { animation-duration: 0.41s; background: linear-gradient(180deg, #34d399, #a78bfa); }
  @keyframes eqBounce { from { height: 1.4vh; } to { height: 5.8vh; } }
  .think-prog { width: min(64vw, 820px); height: 1.8vh; background: #1f1930; border: 2px solid #4c3e6e; border-radius: 999px; overflow: hidden; margin-top: 1.4vh; }
  .think-prog-fill { height: 100%; background: linear-gradient(90deg, #38bdf8, #f59e0b, #fde047); transition: width 0.12s linear; }
  .reveal-ov { position: fixed; inset: 0; display: none; flex-direction: column; align-items: center; justify-content: center; background: rgba(6,4,13,0.92); z-index: 80; perspective: 1400px; }
  .reveal-ov.show { display: flex; }
  .bc-stage { position: relative; width: min(64vw, 760px); height: min(44vh, 380px); animation: bcZoom 0.44s cubic-bezier(.17,.89,.32,1.25) forwards; }
  .bc-base { position: absolute; inset: 0; border-radius: 22px; background: linear-gradient(180deg, #cbd5e1, #64748b 50%, #334155); border: 5px solid #f59e0b; box-shadow: 0 22px 60px rgba(0,0,0,0.85); padding: 20px; display: flex; align-items: center; justify-content: center; }
  .bc-stage.barrel .bc-base { border-radius: 22px; background: linear-gradient(90deg, #3b1402, #92400e 24%, #b45309 50%, #78350f 76%, #2a0e02); }
  .bc-velvet { width: 100%; height: 100%; border-radius: 14px; background: radial-gradient(circle at 50% 45%, rgba(253,224,71,0.45), #090d16 72%); border: 3px solid #1e293b; display: flex; align-items: center; justify-content: center; }
  .bc-stage.barrel .bc-velvet { border-radius: 14px; background: radial-gradient(circle at 50% 45%, rgba(253,224,71,0.45), #0d0604 72%); border-color: #451a03; }
  .bc-card { padding: 2.2vh 3.5vw; border-radius: 16px; border: 4px solid #60a5fa; background: linear-gradient(145deg, #1d4ed8, #0f172a); text-align: center; opacity: 0; transform: translateY(70px) scale(0.6); animation: cardPop 0.45s cubic-bezier(.17,.89,.32,1.28) 0.70s forwards; }
  .bc-card.high { border-color: #fde047; background: linear-gradient(145deg, #d97706, #7c2d12); }
  .bc-amt { font-size: 9.5vh; font-weight: 900; color: #fef9c3; text-shadow: 0 4px 14px rgba(0,0,0,0.7); }
  .bc-lbl { font-size: 2.8vh; font-weight: 700; color: #fff; margin-top: 4px; }
  .bc-lid { position: absolute; inset: 0; border-radius: 22px; background: linear-gradient(180deg, #f8fafc 0%, #cbd5e1 35%, #94a3b8 75%, #475569 100%); border: 5px solid #f59e0b; display: flex; flex-direction: column; align-items: center; justify-content: center; transform-origin: top center; backface-visibility: hidden; animation: lidFlip 0.62s cubic-bezier(.55,.05,.35,1) 0.42s forwards; box-shadow: inset 0 4px 0 #ffffff, inset 0 -8px 0 #334155; }
  .bc-lid::before { content: ''; position: absolute; top: -3.6vh; width: 30%; height: 3.6vh; border: 8px solid #e2e8f0; border-bottom: none; border-radius: 16px 16px 0 0; background: transparent; }
  .bc-stage.barrel .bc-lid { border-radius: 22px; background: linear-gradient(90deg, #451a03 0%, #92400e 22%, #d97706 46%, #9a3412 76%, #3b1402 100%); box-shadow: inset 0 28px 0 -10px #1c1917, inset 0 -28px 0 -10px #1c1917; }
  .bc-stage.barrel .bc-lid::before { border-color: #d97706; background: rgba(28,25,23,0.55); }
  .bc-lid-badge { background: rgba(17,19,32,0.92); border: 4px solid #f59e0b; border-radius: 16px; padding: 1.5vh 4vw; text-align: center; }
  .bc-lid-num { font-size: 10vh; font-weight: 900; color: #fde047; line-height: 1; }
  .bc-mood { margin-top: 3vh; padding: 1.2vh 3vw; border-radius: 999px; background: rgba(22,18,36,0.92); border: 3px solid #fde047; font-size: 3.1vh; font-weight: 900; color: #fef08a; opacity: 0; transform: scale(0.7); animation: moodPop 0.34s cubic-bezier(.17,.89,.32,1.25) 0.94s forwards; }
  @keyframes bcZoom { from { transform: scale(0.32) translateY(45px); opacity: 0.4; } to { transform: scale(1) translateY(0); opacity: 1; } }
  @keyframes lidFlip { from { transform: rotateX(0deg); } to { transform: rotateX(132deg); opacity: 0; } }
  @keyframes cardPop { to { opacity: 1; transform: translateY(-16px) scale(1); } }
  @keyframes moodPop { to { opacity: 1; transform: scale(1); } }
  .intro-ov { position: fixed; inset: 0; display: none; flex-direction: column; align-items: center; justify-content: center; background: #000; z-index: 90; overflow: hidden; opacity: 1; transition: opacity 1.1s ease-in-out; }
  .intro-ov.show { display: flex; }
  .intro-ov.fading { opacity: 0; pointer-events: none; }
  .intro-bg { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; animation: introBgZoom 12s ease-in-out infinite alternate; }
  .intro-grad { position: absolute; left: 0; right: 0; bottom: 0; height: 80%; background: linear-gradient(180deg, rgba(0,0,0,0) 0%, rgba(5,4,8,0.68) 56%, rgba(5,4,8,0.95) 100%); }
  .intro-logo { position: relative; z-index: 3; width: 81.5vw; max-width: 1566px; filter: drop-shadow(0 10px 26px rgba(0,0,0,0.78)); transform: translateY(72vh); animation: introLogoBounce 2.5s cubic-bezier(.22,1.28,.36,1) forwards; margin-bottom: 2.5vh; }
  .intro-sub { position: relative; z-index: 4; padding: 1.3vh 3vw; border-radius: 14px 14px 8px 8px; background: rgba(11,9,18,0.92); border: 2.5px solid #f3daa2; font-size: 2.8vh; font-weight: 900; color: #faeea7; opacity: 0; transform: translateY(6vh); animation: introSubFade 1.0s ease-out 0.5s forwards; margin-top: 1.2vh; }
  .intro-host { position: relative; z-index: 4; padding: 0.9vh 2.4vw; border-radius: 999px; background: rgba(18,13,29,0.88); border: 2px solid #d97706; font-size: 2.3vh; font-weight: 800; color: #fef08a; opacity: 0; transform: translateY(5vh); animation: introSubFade 0.95s ease-out 0.75s forwards; margin-top: 1.8vh; }
  .photo-card { position: relative; z-index: 4; background: rgba(11,9,20,0.9); border: 4px solid #fde047; border-radius: 26px; padding: 2.4vh 4.5vw; box-shadow: 0 0 42px rgba(245,158,11,0.42); min-width: 55vw; text-align: center; }
  .photo-win-name { font-size: 7vh; font-weight: 900; color: #fff; text-shadow: 0 4px 16px rgba(0,0,0,0.85); margin: 0.6vh 0 1.4vh; }
  .photo-amt-box { display: inline-block; background: rgba(26,16,6,0.95); border: 3px solid #f59e0b; border-radius: 20px; padding: 1.2vh 3.8vw; }
  .photo-amt { font-size: 11vh; font-weight: 900; line-height: 1.02; background: linear-gradient(180deg, #fef9c3, #fde047 45%, #f59e0b); -webkit-background-clip: text; -webkit-text-fill-color: transparent; }
  @keyframes introBgZoom { from { transform: scale(1); } to { transform: scale(1.18); } }
  @keyframes introLogoBounce { 0% { transform: translateY(72vh); } 62% { transform: translateY(0); } 78% { transform: translateY(-3.5vh); } 90% { transform: translateY(0); } 95% { transform: translateY(-1vh); } 100% { transform: translateY(0); } }
  @keyframes introSubFade { to { opacity: 1; transform: translateY(0); } }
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
      <div class="prev-offers-bar" id="prevOffersBoard"></div>
      <div class="my-case-bar">
        <span id="myCaseText">YOUR CASE: —</span>
        <span id="lastRevealText" style="color:#fbbf24;"></span>
        <span id="venueTaglineBar" style="font-size:1.75vh;font-weight:800;"></span>
      </div>
    </div>
    <div class="col" id="highCol"></div>
  </div>
</div>
<div class="overlay" id="overlay"></div>
<div class="reveal-ov" id="revealOverlay"></div>
<div class="intro-ov" id="introOverlay"></div>
<script>
let lastRevealSeq = -1;
let lastIntroSeq = -1;
let lastStateText = null;
let lastPhotoHtml = null;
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
    const brandColor = d.VenueBrandAccentHex || '#f59e0b';
    document.getElementById('brandTitle').textContent = d.WelcomeTitle || 'DEAL OR NO DEAL';
    document.getElementById('statusBanner').textContent = d.StatusBanner || '';
    const cl = document.getElementById('contestantLabel');
    const logoInline = d.VenueLogoDataUri ? `<img src="${esc(d.VenueLogoDataUri)}" style="max-height:4.2vh;max-width:11vw;vertical-align:middle;margin-right:0.8vw;" alt=""/>` : '';
    const rightTxt = d.ContestantName ? ('CONTESTANT: ' + esc(d.ContestantName) + (d.VenueName ? ` <span style="color:${esc(brandColor)};margin-left:0.8vw;">• ${esc(d.VenueName)}</span>` : '')) : `<span style="color:${esc(brandColor)};">${esc(d.VenueName || '')}</span>`;
    cl.innerHTML = logoInline + rightTxt;
    document.getElementById('myCaseText').textContent = d.ContestantCaseNumber ? ('YOUR CASE: #' + d.ContestantCaseNumber) : 'SELECT YOUR CASE';
    document.getElementById('lastRevealText').textContent = d.LastRevealBanner || '';
    const vtb = document.getElementById('venueTaglineBar');
    vtb.textContent = d.VenueTagline || '';
    vtb.style.color = brandColor;

    const prevList = d.PreviousOffers || [];
    const buildPrevChips = () => prevList.map(o => {
      const c = o.IsDealAccepted ? 'deal' : o.IsWhatIf ? 'whatif' : o.IsHighestOffer ? 'high' : '';
      return `<span class="po-chip ${c}"><span class="po-rd">${esc(o.RoundLabel)}</span><span class="po-amt">${esc(o.FormattedAmount)}</span></span>`;
    }).join('');
    const pob = document.getElementById('prevOffersBoard');
    if (prevList.length > 0) {
      pob.className = 'prev-offers-bar show';
      pob.innerHTML = `<span class="po-lbl">PREVIOUS OFFERS:</span>${buildPrevChips()}`;
    } else {
      pob.className = 'prev-offers-bar';
      pob.innerHTML = '';
    }
    const ovPrevHtml = prevList.length > 0
      ? `<div class="prev-offers-bar show" style="margin-top:2.8vh;padding:1.1vh 1.8vw;max-width:88vw;"><span class="po-lbl">PREVIOUS BANKER OFFERS:</span>${buildPrevChips()}</div>`
      : '';
    const isBarrel = !!d.IsBarrelStyle;
    const low = document.getElementById('lowCol');
    const high = document.getElementById('highCol');
    low.innerHTML = (d.LowSlots || []).map(s => `<div class="slot low ${s.IsEliminated ? 'elim' : (s.IsPendingElimination ? 'pending pulse' : '')}">${s.IsPendingElimination ? '▶ ' + esc(s.DisplayText) + ' ◀' : esc(s.DisplayText)}</div>`).join('');
    high.innerHTML = (d.HighSlots || []).map(s => `<div class="slot high ${s.IsEliminated ? 'elim' : (s.IsPendingElimination ? 'pending pulse' : '')}">${s.IsPendingElimination ? '▶ ' + esc(s.DisplayText) + ' ◀' : esc(s.DisplayText)}</div>`).join('');

    const grid = document.getElementById('casesGrid');
    grid.innerHTML = (d.Cases || []).map(c => {
      const cls = [isBarrel ? 'barrel' : '', c.IsStaged ? 'staged pulse' : c.IsContestantCase ? 'mine' : c.IsOpened ? 'opened' : ''].filter(Boolean).join(' ');
      const sub = c.IsContestantCase ? 'YOUR CASE' : c.IsOpened ? esc(c.OpenedDisplay) : '';
      return `<div class="case ${cls}"><div class="case-num"><div>${c.CaseNumber}</div>${sub ? `<div class="case-sub">${sub}</div>` : ''}</div></div>`;
    }).join('');

    const ov = document.getElementById('overlay');
    if (d.EffectiveScene === 'Blackout') {
      ov.className = 'overlay show';
      ov.style.background = '#000';
      ov.innerHTML = '';
    } else if (d.EffectiveScene === 'TitleScreen') {
      ov.className = 'overlay show';
      ov.style.background = 'radial-gradient(circle at 50% 35%, #241934 0%, #100c1c 58%, #07050a 100%)';
      const logoHero = d.VenueLogoDataUri ? `<img src="${esc(d.VenueLogoDataUri)}" style="max-height:9.5vh;max-width:24vw;margin-bottom:1.2vh;object-fit:contain;" alt=""/>` : '';
      const venueHtml = d.PreGameVenueLine ? `<div class="pg-venue" style="border-color:${esc(brandColor)};">${esc(d.PreGameVenueLine)}</div>` : '';
      const taglineHtml = d.VenueTagline ? `<div style="font-size:2vh;font-weight:800;color:${esc(brandColor)};margin-bottom:1.2vh;">${esc(d.VenueTagline)}</div>` : '';
      const editionHtml = d.PreGameEditionBadge ? `<div class="pg-edition">${esc(d.PreGameEditionBadge)}</div>` : '';
      const prizeHtml = d.PreGameTopPrizeFormatted ? `<div class="pg-prize"><div class="pg-prize-lbl">${esc(d.PreGameTopPrizeLabel || 'TOP PRIZE')}</div><div class="pg-prize-amt">${esc(d.PreGameTopPrizeFormatted)}</div></div>` : '';
      const hostHtml = d.PreGameHostLine ? `<div class="pg-host">🎙️ ${esc(d.PreGameHostLine)}</div>` : '';
      const promoHtml = d.PreGamePromoMessage ? `<div class="pg-promo">${esc(d.PreGamePromoMessage)}</div>` : '';
      const propHtml = (num) => isBarrel
        ? `<div class="pg-prop barrel"></div>`
        : `<div class="pg-prop"><div class="pg-prop-crest"><div class="pg-prop-crest-top">DEAL OR NO DEAL</div><div class="pg-prop-crest-main">${num}</div></div></div>`;
      const rightHtml = (d.JoinApplyUrl && d.JoinQrDataUri)
        ? `<div class="pg-qr-card"><div style="font-size:2vh;font-weight:900;color:#fef08a;">📱 ENTER ON YOUR PHONE!</div><div style="font-size:1.5vh;font-weight:800;color:#38bdf8;margin-top:4px;">HOW TO JOIN THE CONTESTANT DRAW</div><img class="pg-qr-img" src="${esc(d.JoinQrDataUri)}" alt="QR"/><div style="font-size:1.75vh;font-weight:900;color:#7dd3fc;">${esc(d.JoinApplyUrl)}</div><div class="pg-steps"><div><b>1.</b> Connect phone to Venue Wi-Fi</div><div><b>2.</b> Scan QR code with your phone camera</div><div><b>3.</b> Enter your name &amp; tap <b>Enter Contestant Draw!</b></div></div><div class="pg-count-pill">🎟️ ${d.DrawApplicantCount || 0} ${(d.DrawApplicantCount === 1) ? 'PLAYER' : 'PLAYERS'} ENTERED</div></div>`
        : propHtml(Number(d.TitleCaseNumber) || 26);
      ov.innerHTML = `<div class="pg-wrap">${propHtml('💼')}<div class="pg-center">${logoHero}${venueHtml}${taglineHtml}${editionHtml}<div class="pg-title-box"><div class="pg-title">${esc(d.WelcomeTitle || 'DEAL OR NO DEAL')}</div></div>${d.WelcomeSubtitle ? `<div class="pg-sub">${esc(d.WelcomeSubtitle)}</div>` : ''}${prizeHtml}${hostHtml}${promoHtml}</div>${rightHtml}</div>`;
    } else if (d.EffectiveScene === 'BankerCalling') {
      ov.className = 'overlay show';
      ov.style.background = 'rgba(10,6,18,0.93)';
      ov.innerHTML = `${d.LastRevealBanner ? `<div class="ov-sub" style="color:#38bdf8;font-weight:900;margin-bottom:2vh;">${esc(d.LastRevealBanner)}</div>` : ''}<div class="ov-badge pulse">INCOMING CALL</div><div class="ov-big pulse">📞 BANKER CALLING...</div><div class="ov-sub">${esc(d.ContestantName ? d.ContestantName + ', get ready for the Banker\'s offer!' : 'Get ready for the Banker\'s offer!')}</div>${ovPrevHtml}`;
    } else if (d.EffectiveScene === 'BankerOffer') {
      ov.className = 'overlay show';
      ov.style.background = 'rgba(10,6,18,0.93)';
      ov.innerHTML = `<div class="ov-badge">THE BANKER OFFERS</div><div class="ov-big">${esc(d.FormattedBankerOffer)}</div><div class="ov-sub">${esc(d.BankerMessage || '')}</div><div class="ov-pills"><div class="pill-deal">DEAL</div><div class="pill-nodeal">NO DEAL</div></div>${ovPrevHtml}`;
    } else if (d.EffectiveScene === 'ProveoutOffer') {
      ov.className = 'overlay show';
      ov.style.background = 'rgba(11,8,22,0.94)';
      ov.innerHTML = `<div class="ov-badge" style="color:#c4b5fd;">PROVEOUT MODE</div><div class="ov-sub" style="color:#f59e0b;font-weight:900;">IF YOU HAD SAID 'NO DEAL', THEN YOUR OFFER WOULD HAVE BEEN</div><div class="ov-big">${esc(d.FormattedBankerOffer)}</div><div class="ov-sub">${esc(d.ProveoutDealTakenText || '')}</div><div class="ov-sub" style="margin-top:1.5vh;font-weight:900;color:${esc(d.ProveoutComparisonColor || '#fde047')};">${esc(d.ProveoutComparisonText || '')}</div>${ovPrevHtml}`;
    } else if (d.EffectiveScene === 'ContestantDraw') {
      ov.className = 'overlay show';
      ov.style.background = 'radial-gradient(circle at 50% 38%, #3b1d09 0%, #160b18 58%, #060409 100%)';
      const isWinner = !!d.IsDrawWinnerSelected;
      const isSpin = !!d.IsDrawSpinning;
      const accent = d.DrawAccentHex || (isWinner ? '#34d399' : '#f59e0b');
      const badgeTxt = isWinner ? '🏆 TARGET LOCKED — NEXT CONTESTANT!' : (isSpin ? '🤖 COMPUTER ANALYZING & SHUFFLING CONTESTANTS...' : '🎟️ CONTESTANT DRAW');
      const nameTxt = d.DrawCurrentName || (d.DrawApplicantCount > 0 ? `${d.DrawApplicantCount} ${d.DrawApplicantCount === 1 ? 'PLAYER' : 'PLAYERS'} ENTERED` : 'SCAN TO ENTER!');
      const subTxt = isWinner ? 'COME ON UP TO THE STAGE & PICK YOUR CASE!' : (d.DrawSubtitle || '');
      const bulbs = '<div class="chase-row">' + '<div class="bulb"></div>'.repeat(12) + '</div>';
      const prevRow = (isSpin && d.DrawPrevName) ? `<div style="font-size:2.8vh;font-weight:700;color:#64748b;opacity:0.6;margin-bottom:0.8vh;">${esc(d.DrawPrevName)}</div>` : '';
      const nextRow = (isSpin && d.DrawNextName) ? `<div style="font-size:2.8vh;font-weight:700;color:#64748b;opacity:0.6;margin-top:0.8vh;">${esc(d.DrawNextName)}</div>` : '';
      const phaseHtml = d.DrawThinkingPhaseText ? `<div style="font-size:2.2vh;font-weight:800;color:#38bdf8;margin-bottom:1.2vh;">${esc(d.DrawThinkingPhaseText)}</div>` : '';
      const thinkMeter = isSpin ? `<div class="eq-bars">${'<div class="eq-bar"></div>'.repeat(8)}</div><div class="think-prog"><div class="think-prog-fill" style="width:${Math.min(100, Math.max(0, d.DrawProgressPercent || 0))}%;"></div></div><div style="font-family:Consolas,monospace;font-size:1.9vh;font-weight:700;color:#a5f3fc;margin-top:0.9vh;">${esc(d.DrawTelemetryText || '')}</div>` : '';
      const urlHtml = (!isWinner && !isSpin && d.JoinApplyUrl) ? `<div class="pg-host" style="margin-top:2.5vh;">📱 Join on your phone: ${esc(d.JoinApplyUrl)}</div>` : '';
      const boxBg = isWinner ? 'linear-gradient(135deg,#065f46,#047857)' : 'rgba(25,17,36,0.94)';
      ov.innerHTML = `${isSpin || isWinner ? bulbs : ''}<div class="ov-badge" style="color:${esc(accent)};">${esc(badgeTxt)}</div>${phaseHtml}<div class="pg-title-box" style="border-color:${esc(accent)};background:${boxBg};margin:1vh 0;padding:2.2vh 5vw;min-width:62vw;">${prevRow}<div class="pg-title" style="font-size:7.8vh;">${esc(nameTxt)}</div>${nextRow}</div>${thinkMeter}${subTxt ? `<div class="ov-sub" style="margin-top:1.6vh;">${esc(subTxt)}</div>` : ''}${urlHtml}${isSpin || isWinner ? bulbs : ''}`;
    } else if (d.EffectiveScene === 'FinalResult') {
      ov.className = 'overlay show';
      ov.style.background = 'radial-gradient(circle at 50% 35%, #2e200a, #07060c 82%)';
      const finBrand = (d.VenueLogoDataUri || d.VenueName)
        ? `<div style="display:flex;align-items:center;justify-content:center;gap:1.2vw;margin-bottom:1.5vh;">${d.VenueLogoDataUri ? `<img src="${esc(d.VenueLogoDataUri)}" style="max-height:7vh;max-width:18vw;object-fit:contain;" alt=""/>` : ''}${d.VenueName ? `<span style="font-size:2.8vh;font-weight:900;color:${esc(brandColor)};">${esc(d.VenueName)}</span>` : ''}</div>`
        : '';
      ov.innerHTML = `${finBrand}<div class="ov-badge">${esc(d.ResultHeadline || 'GAME OVER')}</div><div class="ov-big">${esc(d.FormattedFinalPayout || '')}</div><div class="ov-sub">${esc(d.ResultSubtext || '')}</div>${ovPrevHtml}`;
    } else if (d.EffectiveScene === 'PhotoBackdrop') {
      ov.className = 'overlay show';
      ov.style.background = '#000';
      const phVenue = (d.VenueLogoDataUri || d.VenueName)
        ? `<div style="position:relative;z-index:4;display:flex;align-items:center;justify-content:center;gap:1vw;margin-bottom:1.2vh;">${d.VenueLogoDataUri ? `<img src="${esc(d.VenueLogoDataUri)}" style="max-height:6.8vh;max-width:17vw;object-fit:contain;" alt=""/>` : ''}${d.VenueName ? `<span style="font-size:2.8vh;font-weight:900;color:${esc(brandColor)};">${esc(d.VenueName)}</span>` : ''}</div>`
        : '';
      const phHost = d.PhotoHostLine
        ? `<div style="position:relative;z-index:4;margin-top:2vh;padding:1vh 2.8vw;border-radius:999px;background:rgba(18,13,31,0.92);border:2.5px solid #f3daa2;font-size:2.6vh;font-weight:900;color:#fef08a;">${esc(d.PhotoHostLine)}</div>`
        : '';
      const phTag = d.VenueTagline
        ? `<div style="position:relative;z-index:4;margin-top:0.9vh;font-size:2vh;font-weight:800;color:${esc(brandColor)};">${esc(d.VenueTagline)}</div>`
        : '';
      const photoHtml = `<img class="intro-bg" src="/assets/opening-bg.jpg" alt=""/><div class="intro-grad"></div>${phVenue}<img src="/assets/opening-logo.png" style="position:relative;z-index:4;width:70vw;max-width:1340px;margin-bottom:2vh;filter:drop-shadow(0 8px 22px rgba(0,0,0,0.8));" alt="Deal or No Deal"/><div class="photo-card"><div style="font-size:2.4vh;font-weight:900;letter-spacing:3px;color:#fbbf24;">🏆 OFFICIAL WINNER 🏆</div><div class="photo-win-name">${esc(d.PhotoWinnerName || 'CONGRATULATIONS!')}</div><div class="photo-amt-box"><div style="font-size:2vh;font-weight:900;letter-spacing:3px;color:#fef08a;">AMOUNT WON</div><div class="photo-amt">${esc(d.PhotoAmountWon || '')}</div></div></div>${phHost}${phTag}`;
      // Only rebuild when the photo content changes, so the background zoom isn't restarted
      if (photoHtml !== lastPhotoHtml || !ov.querySelector('.photo-card')) {
        lastPhotoHtml = photoHtml;
        ov.innerHTML = photoHtml;
      }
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
        const lidTitle = 'DEAL OR NO DEAL • CASE';
        rov.innerHTML = `
          <div class="bc-stage ${isBarrel ? 'barrel' : ''}">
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
                <div style="font-size:2vh;font-weight:900;color:#f59e0b;">${lidTitle}</div>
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

    const iov = document.getElementById('introOverlay');
    if (d.IsOpeningIntroVisible && d.EffectiveScene !== 'Blackout') {
      if (d.OpeningIntroSequenceId !== lastIntroSeq) {
        lastIntroSeq = d.OpeningIntroSequenceId;
        iov.innerHTML = `<img class="intro-bg" src="/assets/opening-bg.jpg" alt=""/><div class="intro-grad"></div><img class="intro-logo" src="/assets/opening-logo.png" alt="Deal or No Deal"/>${d.OpeningIntroSubtitle ? `<div class="intro-sub">${esc(d.OpeningIntroSubtitle)}</div>` : ''}${d.OpeningIntroHostLine ? `<div class="intro-host">${esc(d.OpeningIntroHostLine)}</div>` : ''}`;
      }
      iov.className = d.IsOpeningIntroFadingOut ? 'intro-ov show fading' : 'intro-ov show';
    } else {
      iov.className = 'intro-ov';
    }
  } catch (e) { lastStateText = null; }
}
setInterval(poll, 350);
poll();
</script>
</body>
</html>
""";

    private const string ApplyHtml = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8"/>
<meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no"/>
<title>Deal or No Deal — Enter Contestant Draw</title>
<style>
  * { box-sizing: border-box; margin: 0; padding: 0; }
  html, body { min-height: 100%; background: radial-gradient(circle at 50% 18%, #361a09 0%, #140a06 58%, #070507 100%); color: #f9fafb; font-family: 'Segoe UI', system-ui, -apple-system, sans-serif; }
  .wrap { max-width: 460px; margin: 0 auto; padding: 22px 18px 40px; display: flex; flex-direction: column; align-items: center; text-align: center; }
  .venue-pill { display: none; padding: 6px 16px; border-radius: 999px; background: rgba(120,53,15,0.5); border: 1.5px solid #f59e0b; color: #fde68a; font-size: 12px; font-weight: 800; letter-spacing: 1.8px; text-transform: uppercase; margin-bottom: 10px; }
  .badge { font-size: 13px; font-weight: 900; letter-spacing: 2.5px; color: #fbbf24; margin-bottom: 10px; }
  .marquee { width: 100%; border: 3px solid #f59e0b; border-radius: 18px; padding: 16px 14px; background: linear-gradient(180deg, rgba(41,19,7,0.94), rgba(17,9,7,0.96)); box-shadow: 0 0 28px rgba(245,158,11,0.28); }
  .title { font-size: 30px; font-weight: 900; letter-spacing: 1px; color: #fde047; line-height: 1.08; }
  .prize-card { margin-top: 14px; width: 100%; border-radius: 16px; padding: 12px 16px; background: linear-gradient(135deg, #b45309, #78350f); border: 2px solid #fde047; }
  .prize-lbl { font-size: 11px; font-weight: 900; letter-spacing: 2.5px; color: #fef08a; }
  .prize-amt { font-size: 36px; font-weight: 900; color: #fff; line-height: 1.1; }
  .card { margin-top: 18px; width: 100%; background: rgba(20,18,31,0.95); border: 1.5px solid #352d4d; border-radius: 16px; padding: 20px 18px; }
  .lbl { font-size: 14px; font-weight: 700; color: #e5e7eb; margin-bottom: 10px; display: block; text-align: left; }
  input[type="text"] { width: 100%; padding: 14px 16px; font-size: 18px; font-weight: 700; border-radius: 12px; border: 2px solid #4b3f6b; background: #0e0c16; color: #fff; outline: none; }
  input[type="text"]:focus { border-color: #f59e0b; }
  .btn { margin-top: 14px; width: 100%; padding: 15px 18px; font-size: 18px; font-weight: 900; border-radius: 12px; border: 2px solid #fde047; background: linear-gradient(180deg, #f59e0b, #b45309); color: #111827; cursor: pointer; }
  .btn:disabled { opacity: 0.5; cursor: default; }
  .msg { margin-top: 12px; font-size: 14px; font-weight: 700; line-height: 1.4; }
  .msg.err { color: #fca5a5; }
  .msg.ok { color: #6ee7b7; }
  .done-box { display: none; padding: 18px 14px; border-radius: 14px; background: rgba(6,78,59,0.45); border: 2px solid #34d399; margin-top: 16px; width: 100%; }
  .done-name { font-size: 24px; font-weight: 900; color: #fef08a; margin: 6px 0; }
  .link-btn { margin-top: 12px; background: transparent; border: 1px solid #6ee7b7; color: #a7f3d0; padding: 8px 14px; border-radius: 8px; font-size: 13px; font-weight: 700; cursor: pointer; }
  .closed-box { display: none; margin-top: 18px; width: 100%; padding: 18px; border-radius: 14px; background: rgba(127,29,29,0.45); border: 2px solid #f87171; color: #fecaca; font-weight: 700; font-size: 15px; }
  .meta { margin-top: 16px; font-size: 13px; color: #9ca3af; font-weight: 600; }
</style>
</head>
<body>
<div class="wrap">
  <img id="venueLogoImg" style="display:none;max-height:72px;max-width:240px;object-fit:contain;margin-bottom:10px;" alt="Venue Logo"/>
  <div class="venue-pill" id="venuePill"></div>
  <div id="venueTaglineText" style="display:none;font-size:13px;font-weight:800;margin-bottom:8px;"></div>
  <div class="badge" id="editionBadge">💼 LIVE GAME SHOW EDITION</div>
  <div class="marquee">
    <div class="title">DEAL OR NO DEAL</div>
    <div style="font-size:13px;color:#d6d3d1;margin-top:4px;" id="hostText">Contestant Sign-Up</div>
  </div>
  <div class="prize-card" id="prizeCard">
    <div class="prize-lbl">TOP PRIZE</div>
    <div class="prize-amt" id="topPrizeText">$1,000</div>
  </div>

  <div class="closed-box" id="closedBox">🔒 Sign-ups are currently closed — watch the big screen for the Contestant Draw!</div>

  <div class="card" id="formCard">
    <label class="lbl" for="nameInput">Enter Your First &amp; Last Name</label>
    <input type="text" id="nameInput" maxlength="60" placeholder="e.g., Sarah O'Neal" autocomplete="name" />
    <button class="btn" id="submitBtn" onclick="submitEntry()">🎟️ Enter Contestant Draw!</button>
    <div class="msg" id="statusMsg"></div>
  </div>

  <div class="done-box" id="doneBox">
    <div style="font-size:28px;">💼🎟️</div>
    <div style="font-size:14px;font-weight:800;color:#6ee7b7;">YOU'RE IN THE CONTESTANT DRAW!</div>
    <div class="done-name" id="confirmedName"></div>
    <div style="font-size:13px;color:#e5e7eb;">Listen for the host and watch the screen when we shuffle &amp; draw the player!</div>
    <button class="link-btn" onclick="resetForFriend()">+ Enter Another Person</button>
  </div>

  <div class="meta" id="poolCountText"></div>
</div>
<script>
const savedKey = 'dond_entered_name';
async function loadInfo() {
  try {
    const r = await fetch('/api/apply-info', { cache: 'no-store' });
    if (!r.ok) return;
    const info = await r.json();
    const accent = info.VenueBrandColorHex || '#f59e0b';
    const logoEl = document.getElementById('venueLogoImg');
    if (info.VenueLogoDataUri) {
      logoEl.src = info.VenueLogoDataUri;
      logoEl.style.display = 'block';
    } else {
      logoEl.style.display = 'none';
    }
    const vp = document.getElementById('venuePill');
    if (info.VenueName) {
      vp.textContent = 'LIVE AT ' + info.VenueName;
      vp.style.borderColor = accent;
      vp.style.display = 'inline-block';
    } else {
      vp.style.display = 'none';
    }
    const vt = document.getElementById('venueTaglineText');
    if (info.VenueTagline) {
      vt.textContent = info.VenueTagline;
      vt.style.color = accent;
      vt.style.display = 'block';
    } else {
      vt.style.display = 'none';
    }
    if (info.HostName) {
      document.getElementById('hostText').textContent = 'Hosted by ' + info.HostName;
    }
    if (info.EditionBadge) {
      document.getElementById('editionBadge').textContent = info.EditionBadge;
    }
    if (info.TopPrize) {
      document.getElementById('topPrizeText').textContent = info.TopPrize;
    }
    document.getElementById('poolCountText').textContent =
      info.ApplicantCount > 0 ? `${info.ApplicantCount} ${info.ApplicantCount === 1 ? 'entry' : 'entries'} in the draw` : 'Be the first to enter!';

    const saved = sessionStorage.getItem(savedKey);
    if (!info.IsOpen) {
      document.getElementById('closedBox').style.display = 'block';
      document.getElementById('formCard').style.display = 'none';
      document.getElementById('doneBox').style.display = saved ? 'block' : 'none';
      if (saved) document.getElementById('confirmedName').textContent = saved;
    } else {
      document.getElementById('closedBox').style.display = 'none';
      if (saved) {
        document.getElementById('formCard').style.display = 'none';
        document.getElementById('doneBox').style.display = 'block';
        document.getElementById('confirmedName').textContent = saved;
      } else {
        document.getElementById('formCard').style.display = 'block';
        document.getElementById('doneBox').style.display = 'none';
      }
    }
  } catch (e) {}
}

async function submitEntry() {
  const input = document.getElementById('nameInput');
  const btn = document.getElementById('submitBtn');
  const msg = document.getElementById('statusMsg');
  const raw = (input.value || '').trim();
  if (raw.length < 2) {
    msg.className = 'msg err';
    msg.textContent = 'Please enter your name (at least 2 characters).';
    input.focus();
    return;
  }
  btn.disabled = true;
  msg.className = 'msg';
  msg.textContent = 'Submitting your entry...';
  try {
    const r = await fetch('/api/apply', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ name: raw })
    });
    const res = await r.json();
    if (res.Ok) {
      sessionStorage.setItem(savedKey, res.FormattedName || raw);
      input.value = '';
      msg.textContent = '';
      await loadInfo();
    } else {
      msg.className = 'msg err';
      msg.textContent = res.Message || 'Unable to submit right now.';
    }
  } catch (e) {
    msg.className = 'msg err';
    msg.textContent = 'Connection error. Make sure you are on the venue Wi-Fi.';
  } finally {
    btn.disabled = false;
  }
}

function resetForFriend() {
  sessionStorage.removeItem(savedKey);
  loadInfo();
}

document.getElementById('nameInput').addEventListener('keydown', e => {
  if (e.key === 'Enter') submitEntry();
});
loadInfo();
setInterval(loadInfo, 4000);
</script>
</body>
</html>
""";
}

public class AudienceBroadcastPayload
{
    public string EffectiveScene { get; set; } = "TitleScreen";
    public bool IsBarrelStyle { get; set; }
    public int TitleCaseNumber { get; set; } = 26;
    public string WelcomeTitle { get; set; } = "DEAL OR NO DEAL";
    public string WelcomeSubtitle { get; set; } = string.Empty;
    public bool IsVenueBrandingEnabled { get; set; } = true;
    public string VenueName { get; set; } = string.Empty;
    public string VenueTagline { get; set; } = string.Empty;
    public string VenueLogoDataUri { get; set; } = string.Empty;
    public string VenueBrandAccentHex { get; set; } = "#F59E0B";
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
    public int OpeningIntroSequenceId { get; set; }
    public bool IsOpeningIntroVisible { get; set; }
    public bool IsOpeningIntroFadingOut { get; set; }
    public string OpeningIntroSubtitle { get; set; } = string.Empty;
    public string OpeningIntroHostLine { get; set; } = string.Empty;
    public string PhotoWinnerName { get; set; } = string.Empty;
    public string PhotoAmountWon { get; set; } = string.Empty;
    public string PhotoHostLine { get; set; } = string.Empty;
    public bool IsDrawSpinning { get; set; }
    public bool IsDrawWinnerSelected { get; set; }
    public string DrawPrevName { get; set; } = string.Empty;
    public string DrawCurrentName { get; set; } = string.Empty;
    public string DrawNextName { get; set; } = string.Empty;
    public string DrawSubtitle { get; set; } = string.Empty;
    public string DrawThinkingPhaseText { get; set; } = string.Empty;
    public string DrawTelemetryText { get; set; } = string.Empty;
    public double DrawProgressPercent { get; set; }
    public string DrawAccentHex { get; set; } = "#F59E0B";
    public int DrawApplicantCount { get; set; }
    public string JoinApplyUrl { get; set; } = string.Empty;
    public string JoinQrDataUri { get; set; } = string.Empty;
    public List<BroadcastSlotDto> LowSlots { get; set; } = [];
    public List<BroadcastSlotDto> HighSlots { get; set; } = [];
    public List<BroadcastCaseDto> Cases { get; set; } = [];
    public List<BroadcastOfferDto> PreviousOffers { get; set; } = [];
}

public class BroadcastOfferDto
{
    public string RoundLabel { get; set; } = string.Empty;
    public string FormattedAmount { get; set; } = string.Empty;
    public bool IsDealAccepted { get; set; }
    public bool IsWhatIf { get; set; }
    public bool IsHighestOffer { get; set; }
}

public class BroadcastSlotDto
{
    public string DisplayText { get; set; } = string.Empty;
    public bool IsEliminated { get; set; }
    public bool IsPendingElimination { get; set; }
}

public class BroadcastCaseDto
{
    public int CaseNumber { get; set; }
    public bool IsOpened { get; set; }
    public bool IsContestantCase { get; set; }
    public bool IsStaged { get; set; }
    public string OpenedDisplay { get; set; } = string.Empty;
}
