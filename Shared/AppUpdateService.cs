// Edited on Dec 3, 2026 @ 11:37:00 -> Point default Deal or No Deal update manifest URL to https://maidonww.com/downloads/dond-version.json
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Lyracist.Shared;

public enum UpdateCheckStatus
{
    UpToDate,
    UpdateAvailable,
    Error
}

public sealed class AppUpdateManifest
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    [JsonPropertyName("buildVersion")]
    public string BuildVersion { get; set; } = string.Empty;

    [JsonPropertyName("downloadUrl")]
    public string DownloadUrl { get; set; } = string.Empty;

    [JsonPropertyName("sha256")]
    public string Sha256 { get; set; } = string.Empty;

    [JsonPropertyName("releaseNotes")]
    public string ReleaseNotes { get; set; } = string.Empty;

    [JsonPropertyName("publishedUtc")]
    public string PublishedUtc { get; set; } = string.Empty;
}

public sealed class UpdateCheckResult
{
    public UpdateCheckStatus Status { get; init; }
    public string CurrentVersion { get; init; } = string.Empty;
    public string CurrentBuildVersion { get; init; } = string.Empty;
    public AppUpdateManifest? Manifest { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
}

public sealed class AppUpdateService
{
    public const string DefaultDealOrNoDealManifestUrl = "https://maidonww.com/downloads/dond-version.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly HttpClient SharedHttp = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(10)
        };
        client.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue
        {
            NoCache = true,
            NoStore = true
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("PAROLE-Software-Updater/1.0");
        return client;
    }

    public static string GetCurrentPackageVersion(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        string? pkg = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => string.Equals(a.Key, "PackageVersion", StringComparison.OrdinalIgnoreCase))?.Value;
        if (!string.IsNullOrWhiteSpace(pkg))
        {
            return pkg.Trim();
        }

        string? infoVer = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVer))
        {
            int plusIdx = infoVer.IndexOf('+');
            return (plusIdx > 0 ? infoVer[..plusIdx] : infoVer).Trim();
        }

        return assembly.GetName().Version?.ToString() ?? "1.0.0";
    }

    public static string GetCurrentBuildVersion(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version
            ?? assembly.GetName().Version?.ToString()
            ?? "1.0.0.0";
    }

    public static bool TryParseComparableVersion(string? raw, out Version parsed)
    {
        parsed = new Version(0, 0, 0, 0);
        if (string.IsNullOrWhiteSpace(raw)) return false;

        string cleaned = raw.Trim();
        if (cleaned.StartsWith('v') || cleaned.StartsWith('V'))
        {
            cleaned = cleaned[1..];
        }

        // Strip build metadata (+sha) and prerelease suffix (-beta)
        int plusIdx = cleaned.IndexOf('+');
        if (plusIdx >= 0) cleaned = cleaned[..plusIdx];
        int dashIdx = cleaned.IndexOf('-');
        if (dashIdx >= 0) cleaned = cleaned[..dashIdx];

        if (!cleaned.Contains('.'))
        {
            cleaned += ".0";
        }

        if (!Version.TryParse(cleaned, out var v) || v == null) return false;

        parsed = new Version(
            Math.Max(0, v.Major),
            Math.Max(0, v.Minor),
            Math.Max(0, v.Build),
            Math.Max(0, v.Revision));
        return true;
    }

    public static bool IsNewerVersion(string? currentVersion, string? remoteVersion)
    {
        if (!TryParseComparableVersion(currentVersion, out var cur)) return false;
        if (!TryParseComparableVersion(remoteVersion, out var rem)) return false;
        return rem > cur;
    }

    public static bool TryParseManifest(string json, out AppUpdateManifest? manifest, out string error)
    {
        manifest = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(json))
        {
            error = "Update manifest is empty.";
            return false;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<AppUpdateManifest>(json, JsonOptions);
            if (parsed == null || string.IsNullOrWhiteSpace(parsed.Version))
            {
                error = "Update manifest is missing a valid 'version' field.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(parsed.DownloadUrl) ||
                !Uri.TryCreate(parsed.DownloadUrl, UriKind.Absolute, out var dlUri) ||
                (dlUri.Scheme != Uri.UriSchemeHttps && dlUri.Scheme != Uri.UriSchemeHttp))
            {
                error = "Update manifest is missing a valid HTTP/HTTPS 'downloadUrl'.";
                return false;
            }

            manifest = parsed;
            return true;
        }
        catch (Exception ex)
        {
            error = $"Invalid update manifest JSON: {ex.Message}";
            return false;
        }
    }

    public async Task<UpdateCheckResult> CheckForUpdateAsync(
        string manifestUrl,
        Assembly assembly,
        CancellationToken ct = default)
    {
        string currentPkg = GetCurrentPackageVersion(assembly);
        string currentBuild = GetCurrentBuildVersion(assembly);

        if (string.IsNullOrWhiteSpace(manifestUrl) ||
            !Uri.TryCreate(manifestUrl.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return new UpdateCheckResult
            {
                Status = UpdateCheckStatus.Error,
                CurrentVersion = currentPkg,
                CurrentBuildVersion = currentBuild,
                ErrorMessage = "Update Manifest URL is not a valid HTTP/HTTPS address."
            };
        }

        try
        {
            // Append cache-busting query string so web proxies/CDNs never serve a stale manifest
            string sep = string.IsNullOrEmpty(uri.Query) ? "?" : "&";
            string requestUrl = $"{uri.AbsoluteUri}{sep}_ts={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(8));

            using var response = await SharedHttp.GetAsync(requestUrl, HttpCompletionOption.ResponseContentRead, timeoutCts.Token)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.Error,
                    CurrentVersion = currentPkg,
                    CurrentBuildVersion = currentBuild,
                    ErrorMessage = $"Server returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase})."
                };
            }

            string json = await response.Content.ReadAsStringAsync(timeoutCts.Token).ConfigureAwait(false);
            if (!TryParseManifest(json, out var manifest, out string parseError) || manifest == null)
            {
                return new UpdateCheckResult
                {
                    Status = UpdateCheckStatus.Error,
                    CurrentVersion = currentPkg,
                    CurrentBuildVersion = currentBuild,
                    ErrorMessage = parseError
                };
            }

            bool isNewer = IsNewerVersion(currentPkg, manifest.Version);
            return new UpdateCheckResult
            {
                Status = isNewer ? UpdateCheckStatus.UpdateAvailable : UpdateCheckStatus.UpToDate,
                CurrentVersion = currentPkg,
                CurrentBuildVersion = currentBuild,
                Manifest = manifest
            };
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new UpdateCheckResult
            {
                Status = UpdateCheckStatus.Error,
                CurrentVersion = currentPkg,
                CurrentBuildVersion = currentBuild,
                ErrorMessage = "Timed out contacting the update server."
            };
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult
            {
                Status = UpdateCheckStatus.Error,
                CurrentVersion = currentPkg,
                CurrentBuildVersion = currentBuild,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<string> DownloadInstallerAsync(
        AppUpdateManifest manifest,
        string appFolderName,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        if (!Uri.TryCreate(manifest.DownloadUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException("Download URL must be HTTP or HTTPS.");
        }

        string safeFolder = string.IsNullOrWhiteSpace(appFolderName) ? "AppUpdates" : appFolderName.Trim();
        string updateDir = Path.Combine(Path.GetTempPath(), safeFolder);
        Directory.CreateDirectory(updateDir);

        string fileName = Path.GetFileName(uri.LocalPath);
        if (string.IsNullOrWhiteSpace(fileName) || !fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            string safeVer = string.Concat(manifest.Version.Where(ch => char.IsLetterOrDigit(ch) || ch == '.' || ch == '-'));
            fileName = $"Setup-{safeVer}.exe";
        }

        string targetPath = Path.Combine(updateDir, fileName);
        string partPath = targetPath + ".part";

        try
        {
            if (File.Exists(partPath))
            {
                File.Delete(partPath);
            }

            using var response = await SharedHttp.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            long? totalBytes = response.Content.Headers.ContentLength;
            await using (var remoteStream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
            await using (var localStream = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                byte[] buffer = new byte[81920];
                long downloaded = 0;
                int read;
                while ((read = await remoteStream.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
                {
                    await localStream.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                    downloaded += read;
                    if (totalBytes.HasValue && totalBytes.Value > 0)
                    {
                        progress?.Report(Math.Clamp(downloaded * 100.0 / totalBytes.Value, 0.0, 100.0));
                    }
                }
                await localStream.FlushAsync(ct).ConfigureAwait(false);
            }

            // Verify SHA-256 checksum when provided in manifest
            if (!string.IsNullOrWhiteSpace(manifest.Sha256))
            {
                if (!VerifyFileSha256(partPath, manifest.Sha256, out string actualHash))
                {
                    try { File.Delete(partPath); } catch { }
                    throw new InvalidDataException(
                        $"Downloaded installer failed SHA-256 verification (expected {manifest.Sha256.Trim()}, got {actualHash}).");
                }
            }

            File.Move(partPath, targetPath, overwrite: true);
            progress?.Report(100.0);
            return targetPath;
        }
        catch
        {
            try { if (File.Exists(partPath)) File.Delete(partPath); } catch { }
            throw;
        }
    }

    public static bool VerifyFileSha256(string filePath, string expectedSha256, out string actualSha256)
    {
        actualSha256 = ComputeFileSha256(filePath);
        return string.Equals(actualSha256, expectedSha256?.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static string ComputeFileSha256(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        byte[] hash = SHA256.HashData(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static void LaunchInnoInstaller(string installerPath, bool silent = true)
    {
        if (string.IsNullOrWhiteSpace(installerPath) || !File.Exists(installerPath))
        {
            throw new FileNotFoundException("Downloaded installer was not found.", installerPath);
        }

        string args = silent
            ? "/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS"
            : "/CLOSEAPPLICATIONS /RESTARTAPPLICATIONS";

        Process.Start(new ProcessStartInfo
        {
            FileName = installerPath,
            Arguments = args,
            UseShellExecute = true
        });
    }
}
