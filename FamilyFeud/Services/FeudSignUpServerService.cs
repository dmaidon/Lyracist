// Edited on Dec 21, 2026 @ 10:22:00 -> Suggest first & last name or last initial (e.g., Brenda M.) on mobile sign-up page
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Windows.Media.Imaging;
using QRCoder;

namespace FamilyFeud.Services;

public sealed class FeudSignUpServerService : IDisposable
{
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private readonly int _port;
    private readonly Func<string, (bool Added, string Message, int Count)> _onSignUp;
    private readonly Func<int> _getPoolCount;
    private readonly Func<(string VenueName, string HostName)> _getShowInfo;

    public bool IsRunning { get; private set; }
    public string JoinUrl { get; private set; } = string.Empty;
    public int Port => _port;

    public FeudSignUpServerService(
        int port,
        Func<string, (bool Added, string Message, int Count)> onSignUp,
        Func<int> getPoolCount,
        Func<(string VenueName, string HostName)> getShowInfo)
    {
        _port = port;
        _onSignUp = onSignUp;
        _getPoolCount = getPoolCount;
        _getShowInfo = getShowInfo;
    }

    public bool Start(out string errorMessage)
    {
        if (IsRunning)
        {
            errorMessage = string.Empty;
            return true;
        }

        try
        {
            _listener = new TcpListener(IPAddress.Any, _port);
            _listener.Start();
            _cts = new CancellationTokenSource();
            IsRunning = true;

            string ip = GetLocalIpAddress();
            JoinUrl = $"http://{ip}:{_port}/";
            _ = Task.Run(() => AcceptLoopAsync(_cts.Token));

            errorMessage = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            Stop();
            return false;
        }
    }

    public void Stop()
    {
        IsRunning = false;
        try { _cts?.Cancel(); } catch { /* ignore */ }
        try { _listener?.Stop(); } catch { /* ignore */ }
        _cts?.Dispose();
        _cts = null;
        _listener = null;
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

    private async Task AcceptLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested && _listener != null)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(token);
                _ = Task.Run(() => HandleClientAsync(client, token), token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                if (token.IsCancellationRequested) break;
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken token)
    {
        using (client)
        {
            try
            {
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;
                using var stream = client.GetStream();

                // Read HTTP headers
                var headerBytes = new List<byte>(1024);
                var buf = new byte[1];
                while (!token.IsCancellationRequested && headerBytes.Count < 16384)
                {
                    int read = await stream.ReadAsync(buf.AsMemory(0, 1), token);
                    if (read == 0) return;
                    headerBytes.Add(buf[0]);
                    int n = headerBytes.Count;
                    if (n >= 4 &&
                        headerBytes[n - 4] == '\r' && headerBytes[n - 3] == '\n' &&
                        headerBytes[n - 2] == '\r' && headerBytes[n - 1] == '\n')
                        break;
                }

                string headerText = Encoding.UTF8.GetString(headerBytes.ToArray());
                var lines = headerText.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length == 0) return;

                var requestParts = lines[0].Split(' ');
                if (requestParts.Length < 2) return;

                string method = requestParts[0].ToUpperInvariant();
                string path = requestParts[1].Split('?')[0];

                int contentLength = 0;
                foreach (var line in lines.Skip(1))
                {
                    if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase) &&
                        int.TryParse(line[15..].Trim(), out int len))
                    {
                        contentLength = Math.Clamp(len, 0, 8192);
                    }
                }

                string body = string.Empty;
                if (contentLength > 0)
                {
                    var bodyBuf = new byte[contentLength];
                    int totalRead = 0;
                    while (totalRead < contentLength)
                    {
                        int r = await stream.ReadAsync(bodyBuf.AsMemory(totalRead, contentLength - totalRead), token);
                        if (r == 0) break;
                        totalRead += r;
                    }
                    body = Encoding.UTF8.GetString(bodyBuf, 0, totalRead);
                }

                if (method == "GET" && (path == "/" || path == "/join" || path == "/index.html"))
                {
                    var (venue, host) = _getShowInfo();
                    int count = _getPoolCount();
                    await WriteResponseAsync(stream, "200 OK", "text/html; charset=utf-8", BuildSignUpHtml(venue, host, count), token);
                }
                else if (method == "GET" && path == "/api/status")
                {
                    var (venue, host) = _getShowInfo();
                    var payload = JsonSerializer.Serialize(new { count = _getPoolCount(), venueName = venue, hostName = host });
                    await WriteResponseAsync(stream, "200 OK", "application/json", payload, token);
                }
                else if (method == "POST" && path == "/api/signup")
                {
                    string name = string.Empty;
                    try
                    {
                        using var doc = JsonDocument.Parse(body);
                        if (doc.RootElement.TryGetProperty("name", out var nameEl))
                            name = nameEl.GetString() ?? string.Empty;
                    }
                    catch { /* invalid json */ }

                    name = name.Trim();
                    if (name.Length < 1 || name.Length > 40)
                    {
                        var err = JsonSerializer.Serialize(new { ok = false, added = false, message = "Please enter your name (1–40 characters).", count = _getPoolCount() });
                        await WriteResponseAsync(stream, "400 Bad Request", "application/json", err, token);
                        return;
                    }

                    var (added, message, count) = _onSignUp(name);
                    var resp = JsonSerializer.Serialize(new { ok = true, added, name, message, count });
                    await WriteResponseAsync(stream, "200 OK", "application/json", resp, token);
                }
                else
                {
                    await WriteResponseAsync(stream, "404 Not Found", "text/plain", "Not Found", token);
                }
            }
            catch
            {
                // Ignore transient socket disconnects
            }
        }
    }

    private static async Task WriteResponseAsync(NetworkStream stream, string status, string contentType, string content, CancellationToken token)
    {
        byte[] bodyBytes = Encoding.UTF8.GetBytes(content);
        string headers =
            $"HTTP/1.1 {status}\r\n" +
            $"Content-Type: {contentType}\r\n" +
            $"Content-Length: {bodyBytes.Length}\r\n" +
            "Cache-Control: no-store\r\n" +
            "Connection: close\r\n\r\n";
        byte[] headerBytes = Encoding.UTF8.GetBytes(headers);
        await stream.WriteAsync(headerBytes, token);
        await stream.WriteAsync(bodyBytes, token);
    }

    private static string BuildSignUpHtml(string venueName, string hostName, int poolCount)
    {
        string safeVenue = WebUtility.HtmlEncode(venueName);
        string safeHost = WebUtility.HtmlEncode(hostName);
        return $$"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1" />
          <title>Family Feud — Player Sign-Up</title>
          <style>
            * { box-sizing: border-box; }
            body {
              margin: 0; font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
              background: radial-gradient(circle at top, #1e3a8a, #070b1e 70%);
              color: #fff; min-height: 100vh; display: flex; align-items: center; justify-content: center; padding: 20px;
            }
            .card {
              width: 100%; max-width: 420px; background: rgba(17, 28, 68, 0.96);
              border: 2px solid #f59e0b; border-radius: 18px; padding: 28px 24px;
              box-shadow: 0 20px 50px rgba(0,0,0,0.55); text-align: center;
            }
            .badge {
              display: inline-block; background: #f59e0b; color: #0b0a0e; font-weight: 900;
              font-size: 12px; letter-spacing: 1px; padding: 4px 12px; border-radius: 999px; margin-bottom: 10px;
            }
            h1 { margin: 0 0 6px; font-size: 30px; color: #fde047; letter-spacing: 0.5px; }
            .sub { margin: 0 0 20px; color: #93c5fd; font-size: 14px; }
            input {
              width: 100%; padding: 14px 16px; border-radius: 10px; border: 2px solid #3b82f6;
              background: #070b1e; color: #fff; font-size: 18px; outline: none; margin-bottom: 14px;
            }
            input:focus { border-color: #fde047; }
            button {
              width: 100%; padding: 14px; border-radius: 10px; border: none;
              background: linear-gradient(135deg, #f59e0b, #eab308); color: #0b0a0e;
              font-size: 17px; font-weight: 900; cursor: pointer;
            }
            button:disabled { opacity: 0.6; }
            #msg { margin-top: 16px; font-size: 15px; font-weight: 700; min-height: 24px; }
            .ok { color: #34d399; }
            .warn { color: #fbbf24; }
            .err { color: #f87171; }
            .count { margin-top: 18px; font-size: 13px; color: #cbd5e1; }
          </style>
        </head>
        <body>
          <div class="card">
            <div class="badge">{{safeVenue}}</div>
            <h1>FAMILY FEUD</h1>
            <p class="sub">Hosted by {{safeHost}} • Enter your name to join the player pool!</p>
            <p style="margin:-10px 0 16px; color:#fde047; font-size:13px; font-weight:600;">Tip: Use your first &amp; last name or last initial (ex: <strong>Brenda M.</strong>) to avoid duplicates.</p>
            <form id="f">
              <input id="name" type="text" maxlength="40" placeholder="Your Name (ex: Brenda M.)" autocomplete="name" required />
              <button id="btn" type="submit">JOIN THE GAME</button>
            </form>
            <div id="msg"></div>
            <div class="count" id="count">Players in pool: {{poolCount}}</div>
          </div>
          <script>
            const form = document.getElementById('f');
            const input = document.getElementById('name');
            const btn = document.getElementById('btn');
            const msg = document.getElementById('msg');
            const count = document.getElementById('count');
            form.addEventListener('submit', async (e) => {
              e.preventDefault();
              const name = input.value.trim();
              if (!name) return;
              btn.disabled = true;
              msg.className = '';
              msg.textContent = 'Submitting...';
              try {
                const res = await fetch('/api/signup', {
                  method: 'POST',
                  headers: { 'Content-Type': 'application/json' },
                  body: JSON.stringify({ name })
                });
                const data = await res.json();
                if (data.ok) {
                  msg.className = data.added ? 'ok' : 'warn';
                  msg.textContent = data.message;
                  if (data.added) input.value = '';
                } else {
                  msg.className = 'err';
                  msg.textContent = data.message || 'Could not add name.';
                }
                if (typeof data.count === 'number') count.textContent = 'Players in pool: ' + data.count;
              } catch {
                msg.className = 'err';
                msg.textContent = 'Connection error. Please try again.';
              } finally {
                btn.disabled = false;
              }
            });
          </script>
        </body>
        </html>
        """;
    }

    private static string GetLocalIpAddress()
    {
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up ||
                    ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                    continue;

                var props = ni.GetIPProperties();
                foreach (var ua in props.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork &&
                        !IPAddress.IsLoopback(ua.Address))
                    {
                        return ua.Address.ToString();
                    }
                }
            }
        }
        catch { /* fallback below */ }
        return "127.0.0.1";
    }

    public void Dispose()
    {
        Stop();
    }
}
