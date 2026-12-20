// Edited on Dec 20, 2026 @ 11:44:00 -> Pass verified winning card numbers to host Quick Card Verifier
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PubBingo.Services;

namespace PubBingo.ViewModels;

public sealed class MobilePlayerRow
{
    public required string PlayerId { get; init; }
    public required string DisplayName { get; init; }
    public required int MatchedCount { get; init; }
    public required bool IsVerifiedWinner { get; init; }
    public required string StatusNote { get; init; }
    public string BadgeColor => IsVerifiedWinner ? "#F59E0B" : "#10B981";
}

public partial class MobilePlayersViewModel : ObservableObject
{
    private readonly BingoWebServerService _server;
    private readonly Action<string> _notify;
    private readonly Action<string, IReadOnlyList<int>>? _onVerifiedWinner;
    private readonly Action<bool, string, BitmapImage?>? _onQrStateChanged;
    private readonly Action? _onResetGameForFreshCards;

    public ObservableCollection<MobilePlayerRow> Players { get; } = [];

    [ObservableProperty] private bool _isServerRunning;
    [ObservableProperty] private string _joinUrl = "Not started";
    [ObservableProperty] private BitmapImage? _qrCodeImage;
    [ObservableProperty] private int _playerCount;
    [ObservableProperty] private string _lastClaimBanner = "Waiting for players to scan the QR code and join...";
    [ObservableProperty] private string _playersNavLabel = "📱 Mobile Players";

    public MobilePlayersViewModel(
        BingoWebServerService server,
        Action<string> notify,
        Action<string, IReadOnlyList<int>>? onVerifiedWinner = null,
        Action<bool, string, BitmapImage?>? onQrStateChanged = null,
        Action? onResetGameForFreshCards = null)
    {
        _server = server;
        _notify = notify;
        _onVerifiedWinner = onVerifiedWinner;
        _onQrStateChanged = onQrStateChanged;
        _onResetGameForFreshCards = onResetGameForFreshCards;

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
        Players.Clear();
        var list = _server.GetPlayersSnapshot();
        foreach (var p in list)
        {
            Players.Add(new MobilePlayerRow
            {
                PlayerId = p.PlayerId,
                DisplayName = p.DisplayName,
                MatchedCount = p.MatchedCount,
                IsVerifiedWinner = p.IsVerifiedWinner,
                StatusNote = p.StatusNote
            });
        }
        PlayerCount = Players.Count;
        PlayersNavLabel = PlayerCount > 0 ? $"📱 Players ({PlayerCount})" : "📱 Mobile Players";
    }

    private void DispatchRefresh()
    {
        System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshPlayers);
    }
}
