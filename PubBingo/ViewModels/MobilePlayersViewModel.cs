// Edited on Dec 20, 2026 @ 11:44:00 -> Pass verified winning card numbers to host Quick Card Verifier
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PubBingo.Services;

namespace PubBingo.ViewModels;

public sealed partial class MobilePlayerRow : ObservableObject
{
    public required string PlayerId { get; init; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(BadgeColor))] private bool _isVerifiedWinner;
    [ObservableProperty] private string _displayName = string.Empty;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ProgressText))] private int _matchedCount;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ProgressText))] private int _squaresAway = BingoCardService.UnknownAway;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(DotColor), nameof(OnlineLabel))] private bool _isOnline;
    [ObservableProperty] private string _statusNote = string.Empty;
    public string DotColor => IsOnline ? "#22C55E" : "#475569";
    public string OnlineLabel => IsOnline ? "Online" : "Away (phone idle or disconnected)";
    public string ProgressText
    {
        get
        {
            if (IsVerifiedWinner) return $"{MatchedCount} matched";
            if (SquaresAway <= 0 || SquaresAway >= BingoCardService.UnknownAway) return $"{MatchedCount} matched";
            return SquaresAway == 1 ? $"{MatchedCount} matched · 1 away" : $"{MatchedCount} matched · {SquaresAway} away";
        }
    }
    public string BadgeColor => IsVerifiedWinner ? "#F59E0B" : "#10B981";
}

public partial class MobilePlayersViewModel : ObservableObject
{
    private readonly BingoWebServerService _server;
    private readonly Action<string> _notify;
    private readonly Action<string, IReadOnlyList<int>>? _onVerifiedWinner;
    private readonly Action<bool, string, BitmapImage?>? _onQrStateChanged;
    private readonly Action? _onResetGameForFreshCards;
    private readonly Func<bool>? _confirmDealFreshCards;
    private readonly Action<string>? _onNearWin;
    private readonly Action<string>? _onLeadersChanged;
    private readonly IBingoFirewallService? _firewall;
    private readonly Func<bool>? _confirmAddFirewallRule;
    private string _lastLeaders = string.Empty;
    // Players already celebrated at "1 away" this card; cleared when their card moves away from 1.
    private readonly HashSet<string> _nearWinAlerted = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<MobilePlayerRow> Players { get; } = [];

    [ObservableProperty] private bool _isServerRunning;
    [ObservableProperty] private string _joinUrl = "Not started";
    [ObservableProperty] private BitmapImage? _qrCodeImage;
    [ObservableProperty] private int _playerCount;
    [ObservableProperty] private string _lastClaimBanner = "Waiting for players to scan the QR code and join...";
    [ObservableProperty] private string _playersNavLabel = "📱 Mobile Players";
    [ObservableProperty] private string _firewallStatus = "Firewall: not checked";
    [ObservableProperty] private string _connectionTestResult = string.Empty;
    [ObservableProperty] private bool _strictWinWindow;

    partial void OnStrictWinWindowChanged(bool value) => _server.StrictWinWindow = value;

    public MobilePlayersViewModel(
        BingoWebServerService server,
        Action<string> notify,
        Action<string, IReadOnlyList<int>>? onVerifiedWinner = null,
        Action<bool, string, BitmapImage?>? onQrStateChanged = null,
        Action? onResetGameForFreshCards = null,
        Func<bool>? confirmDealFreshCards = null,
        Action<string>? onNearWin = null,
        Action<string>? onLeadersChanged = null,
        IBingoFirewallService? firewall = null,
        Func<bool>? confirmAddFirewallRule = null)
    {
        _server = server;
        _notify = notify;
        _onVerifiedWinner = onVerifiedWinner;
        _onQrStateChanged = onQrStateChanged;
        _onResetGameForFreshCards = onResetGameForFreshCards;
        _confirmDealFreshCards = confirmDealFreshCards;
        _onNearWin = onNearWin;
        _onLeadersChanged = onLeadersChanged;
        _firewall = firewall;
        _confirmAddFirewallRule = confirmAddFirewallRule;

        _server.PlayersChanged += (_, _) => DispatchRefresh();
        _server.BingoClaimReceived += OnBingoClaimReceived;
    }

    private void OnBingoClaimReceived(object? sender, BingoClaimEventArgs e)
    {
        System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            if (e.Result.IsWinner)
            {
                LastClaimBanner = $"🏆 VERIFIED BINGO! {e.Player.DisplayName} — {e.Result.Reason}";
                _notify($"🏆 Mobile BINGO VERIFIED for {e.Player.DisplayName}!");
                var winningNumbers = e.Result.WinningLineIndices
                    .Where(idx => idx >= 0 && idx < e.Player.CardNumbers.Length && e.Player.CardNumbers[idx] > 0)
                    .Select(idx => e.Player.CardNumbers[idx])
                    .Distinct()
                    .OrderBy(n => n)
                    .ToList();
                _onVerifiedWinner?.Invoke(e.Player.DisplayName, winningNumbers);
            }
            else
            {
                LastClaimBanner = $"ℹ️ {e.Player.DisplayName} tapped BINGO early: {e.Result.Reason}";
                _notify($"{e.Player.DisplayName} checked card: {e.Result.Reason}");
            }
            RefreshPlayers();
        });
    }

    [RelayCommand]
    public void ToggleServer()
    {
        if (_server.IsRunning)
        {
            _server.Stop();
            StopPresenceTimer();
            IsServerRunning = false;
            JoinUrl = "Stopped";
            QrCodeImage = null;
            _onQrStateChanged?.Invoke(false, string.Empty, null);
            _notify("Mobile Bingo server stopped.");
        }
        else
        {
            try
            {
                _server.Start();
                IsServerRunning = true;
                StartPresenceTimer();
                _ = CheckFirewallAsync(announceIfMissing: true);
                JoinUrl = _server.JoinUrl;
                QrCodeImage = BingoWebServerService.GenerateQrCodeImage(JoinUrl);
                _onQrStateChanged?.Invoke(true, JoinUrl, QrCodeImage);
                if (!_server.IsLanAccessible && !string.IsNullOrWhiteSpace(_server.ServerWarning))
                {
                    LastClaimBanner = $"⚠️ {_server.ServerWarning}";
                    _notify($"⚠️ {_server.ServerWarning}");
                }
                else
                {
                    _notify($"Mobile Bingo server live at {JoinUrl} — players can scan the QR code!");
                }
            }
            catch (Exception ex)
            {
                _notify($"Could not start mobile server: {ex.Message}");
            }
        }
    }

    [RelayCommand]
    public void CopyJoinUrl()
    {
        if (!_server.IsRunning) return;
        try
        {
            System.Windows.Clipboard.SetText(JoinUrl);
            _notify($"Copied {JoinUrl} to clipboard.");
        }
        catch { }
    }

    [RelayCommand]
    public void DealFreshCards()
    {
        if (_confirmDealFreshCards != null && !_confirmDealFreshCards()) return;
        _onResetGameForFreshCards?.Invoke();
        _server.DealFreshCardsToAllPlayers();
        LastClaimBanner = "Fresh unique 5×5 cards dealt and board cleared — ready for the next game!";
        _notify("Dealt fresh Bingo cards and cleared the board for the next game.");
        RefreshPlayers();
    }

    [RelayCommand]
    public void ClearPlayers()
    {
        _server.ClearAllPlayers();
        LastClaimBanner = "Lobby cleared. Waiting for players to scan the QR code...";
        _notify("Cleared all mobile players.");
        RefreshPlayers();
    }

    [RelayCommand]
    public void RemovePlayer(MobilePlayerRow? row)
    {
        if (row == null) return;
        _server.RemovePlayer(row.PlayerId);
        RefreshPlayers();
    }

    public void RefreshPlayers()
    {
        var list = _server.GetPlayersSnapshot();
        var byId = Players.ToDictionary(r => r.PlayerId, StringComparer.OrdinalIgnoreCase);
        var keep = new HashSet<string>(list.Select(p => p.PlayerId), StringComparer.OrdinalIgnoreCase);

        for (int i = Players.Count - 1; i >= 0; i--)
        {
            if (!keep.Contains(Players[i].PlayerId))
            {
                _nearWinAlerted.Remove(Players[i].PlayerId);
                Players.RemoveAt(i);
            }
        }

        for (int target = 0; target < list.Count; target++)
        {
            var p = list[target];
            if (byId.TryGetValue(p.PlayerId, out var row) && Players.Contains(row))
            {
                row.DisplayName = p.DisplayName;
                row.MatchedCount = p.MatchedCount;
                row.SquaresAway = p.SquaresAway;
                row.IsOnline = p.IsOnline;
                row.IsVerifiedWinner = p.IsVerifiedWinner;
                row.StatusNote = p.StatusNote;
                int cur = Players.IndexOf(row);
                if (cur != target) Players.Move(cur, target);
            }
            else
            {
                Players.Insert(target, new MobilePlayerRow
                {
                    PlayerId = p.PlayerId,
                    DisplayName = p.DisplayName,
                    MatchedCount = p.MatchedCount,
                    SquaresAway = p.SquaresAway,
                    IsOnline = p.IsOnline,
                    IsVerifiedWinner = p.IsVerifiedWinner,
                    StatusNote = p.StatusNote
                });
            }
        }

        foreach (var row in Players)
            CheckNearWin(row);

        string leaders = BuildLeaderText();
        if (leaders != _lastLeaders)
        {
            _lastLeaders = leaders;
            _onLeadersChanged?.Invoke(leaders);
        }

        PlayerCount = Players.Count;
        PlayersNavLabel = PlayerCount > 0 ? $"📱 Players ({PlayerCount})" : "📱 Mobile Players";
    }
    // Fires once each time a player first reaches "1 square away" (sound + banner + toast for the host).
    private void CheckNearWin(MobilePlayerRow row)
    {
        if (row.IsVerifiedWinner || row.SquaresAway == 0)
            return;

        if (row.SquaresAway != 1)
        {
            _nearWinAlerted.Remove(row.PlayerId); // e.g. host undid a ball: allow a fresh alert later
            return;
        }

        if (!_nearWinAlerted.Add(row.PlayerId))
            return;

        LastClaimBanner = $"🔥 {row.DisplayName} is just 1 square away from BINGO!";
        _notify($"🔥 {row.DisplayName} is 1 square away!");
        _onNearWin?.Invoke(row.DisplayName);
    }

    // Audience-screen teaser: who is closest to winning (nobody is shown once someone has BINGO).
    private string BuildLeaderText()
    {
        if (Players.Any(p => p.IsVerifiedWinner)) return string.Empty;
        foreach (int away in new[] { 1, 2 })
        {
            var names = Players.Where(p => p.SquaresAway == away).Select(p => p.DisplayName).ToList();
            if (names.Count == 0) continue;
            string list = string.Join(", ", names.Take(3)) + (names.Count > 3 ? $" +{names.Count - 3}" : string.Empty);
            return away == 1 ? $"🔥 1 AWAY: {list}" : $"2 away: {list}";
        }
        return string.Empty;
    }

    [RelayCommand]
    public async Task CheckFirewallAsync() => await CheckFirewallAsync(false);

    private async Task CheckFirewallAsync(bool announceIfMissing)
    {
        if (_firewall == null) return;
        var state = await _firewall.GetStateAsync();
        FirewallStatus = state switch
        {
            FirewallRuleState.Present => "Firewall: ✅ rule found — phones can connect",
            FirewallRuleState.Missing => "Firewall: ⚠️ no rule — phones may not connect",
            _ => "Firewall: could not check"
        };
        if (announceIfMissing && state == FirewallRuleState.Missing)
        {
            LastClaimBanner = "⚠️ Windows Firewall has no Pub Bingo rule, so phones may not be able to connect. Click \"Allow through Firewall\".";
            _notify("⚠️ Phones may be blocked by Windows Firewall — use \"Allow through Firewall\".");
        }
    }

    [RelayCommand]
    public async Task AllowFirewallAsync()
    {
        if (_firewall == null) return;
        if (_confirmAddFirewallRule != null && !_confirmAddFirewallRule()) return;
        var (ok, message) = await _firewall.AddRuleAsync();
        _notify(message);
        if (ok) await CheckFirewallAsync(false);
        else FirewallStatus = $"Firewall: {message}";
    }

    [RelayCommand]
    public async Task TestConnectionAsync()
    {
        var (ok, message) = await _server.SelfTestAsync();
        ConnectionTestResult = (ok ? "✅ " : "❌ ") + message;
    }

    private System.Windows.Threading.DispatcherTimer? _presenceTimer;

    // Online dots depend on elapsed time, not events, so re-check every few seconds while serving.
    private void StartPresenceTimer()
    {
        if (System.Windows.Application.Current == null || _presenceTimer != null) return;
        _presenceTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _presenceTimer.Tick += (_, _) => RefreshPlayers();
        _presenceTimer.Start();
    }

    private void StopPresenceTimer()
    {
        _presenceTimer?.Stop();
        _presenceTimer = null;
    }

    private int _refreshQueued;

    // Coalesce bursts of PlayersChanged (joins, ball calls, claims) into a single UI refresh.
    private void DispatchRefresh()
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher == null) return;
        if (Interlocked.Exchange(ref _refreshQueued, 1) == 1) return;

        dispatcher.InvokeAsync(() =>
        {
            Interlocked.Exchange(ref _refreshQueued, 0);
            RefreshPlayers();
        });
    }
}
