// Created on Dec 20, 2026 @ 14:30:00 -> Windows Firewall rule check/helper and server log file for the Pub Bingo mobile server
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Lyracist.Shared;

namespace PubBingo.Services;

public enum FirewallRuleState { Unknown, Present, Missing }

public interface IBingoFirewallService
{
    Task<FirewallRuleState> GetStateAsync();
    Task<(bool Ok, string Message)> AddRuleAsync();
}

/// <summary>
/// Checks for, and (after the host confirms and accepts the UAC prompt) creates, an inbound rule that lets
/// phones on the Wi-Fi reach the Pub Bingo web server. Only TCP ports 5075-5094 are opened.
/// </summary>
public sealed class WindowsBingoFirewallService : IBingoFirewallService
{
    public const string RuleName = "Pub Bingo Mobile Players";
    private const int FirstPort = BingoWebServerService.DefaultPort;
    private const int LastPort = BingoWebServerService.DefaultPort + BingoWebServerService.PortScanCount - 1;

    public async Task<FirewallRuleState> GetStateAsync()
    {
        try
        {
            var psi = new ProcessStartInfo("netsh", $"advfirewall firewall show rule name=\"{RuleName}\"")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc == null) return FirewallRuleState.Unknown;
            string output = await proc.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
            await proc.WaitForExitAsync().ConfigureAwait(false);
            return proc.ExitCode == 0 && output.Contains(RuleName, StringComparison.OrdinalIgnoreCase)
                ? FirewallRuleState.Present
                : FirewallRuleState.Missing;
        }
        catch
        {
            return FirewallRuleState.Unknown;
        }
    }

    public async Task<(bool Ok, string Message)> AddRuleAsync()
    {
        try
        {
            var psi = new ProcessStartInfo("netsh",
                $"advfirewall firewall add rule name=\"{RuleName}\" dir=in action=allow protocol=TCP localport={FirstPort}-{LastPort} profile=any")
            {
                UseShellExecute = true,
                Verb = "runas", // UAC prompt
                WindowStyle = ProcessWindowStyle.Hidden
            };
            using var proc = Process.Start(psi);
            if (proc == null) return (false, "Could not start the firewall tool.");
            await proc.WaitForExitAsync().ConfigureAwait(false);
            return proc.ExitCode == 0
                ? (true, $"Firewall rule added (TCP {FirstPort}-{LastPort}). Phones can now connect.")
                : (false, $"The firewall tool reported an error (exit code {proc.ExitCode}).");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return (false, "Cancelled — administrator permission was not granted.");
        }
        catch (Exception ex)
        {
            return (false, $"Could not add the firewall rule: {ex.Message}");
        }
    }
}

/// <summary>Small size-capped log file for the mobile web server (diagnostics for "phones can't connect").</summary>
public static class BingoServerLog
{
    private const long MaxBytes = 512 * 1024;
    private static readonly object Gate = new();

    public static string FilePath { get; set; } = Path.Combine(Globals.DataDir, "pubbingo_server.log");

    public static void Append(string message)
    {
        try
        {
            lock (Gate)
            {
                string? dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var info = new FileInfo(FilePath);
                if (info.Exists && info.Length > MaxBytes)
                    File.Move(FilePath, FilePath + ".old", overwrite: true);
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}{Environment.NewLine}");
            }
        }
        catch { }
    }
}