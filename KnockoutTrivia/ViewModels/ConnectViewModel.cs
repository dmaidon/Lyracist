// Edited on Dec 15, 2026 @ 07:25:50 -> Call GC.SuppressFinalize in ConnectViewModel.Dispose (CA1816)
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KnockoutTrivia.Models;
using KnockoutTrivia.Services;
using Lyracist.Shared;

namespace KnockoutTrivia.ViewModels;

public partial class ConnectViewModel : ViewModelBase, IDisposable
{
    private readonly IGameStateService _gameStateService;
    private readonly IKnockoutWebServer _webServer;
    private readonly HashSet<KnockoutPlayer> _subscribedPlayers = [];
    private bool _disposed;

    [ObservableProperty]
    private string _wifiSsid = string.Empty;

    [ObservableProperty]
    private string _wifiPassword = string.Empty;

    [ObservableProperty]
    private string _wifiPasswordDisplay = "No Password Required";

    [ObservableProperty]
    private string _connectUrl = "http://127.0.0.1:8088";

    [ObservableProperty]
    private BitmapSource? _wifiQrCodeImage;

    [ObservableProperty]
    private BitmapSource? _qrCodeImage;

    [ObservableProperty]
    private string _venueName = "Knockout Arena";

    [ObservableProperty]
    private int _connectedPlayersCount;

    [ObservableProperty]
    private string _statusMessage = "Ready for players to connect";

    public ObservableCollection<KnockoutPlayer> Players => _gameStateService.Players;

    public event EventHandler? PushToAudienceRequested;
    public event EventHandler? GameStartRequested;

    public ConnectViewModel(
        IGameStateService gameStateService,
        IKnockoutWebServer webServer)
    {
        _gameStateService = gameStateService;
        _webServer = webServer;

        foreach (var player in _gameStateService.Players)
        {
            SubscribePlayer(player);
        }

        _gameStateService.Players.CollectionChanged += OnPlayersCollectionChanged;

        InitializeNetwork();
    }

    private void SubscribePlayer(KnockoutPlayer player)
    {
        if (_subscribedPlayers.Add(player))
        {
            player.PropertyChanged += OnPlayerPropertyChanged;
        }
    }

    private void UnsubscribePlayer(KnockoutPlayer player)
    {
        if (_subscribedPlayers.Remove(player))
        {
            player.PropertyChanged -= OnPlayerPropertyChanged;
        }
    }

    private void OnPlayersCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (var p in _subscribedPlayers.ToList())
            {
                p.PropertyChanged -= OnPlayerPropertyChanged;
            }
            _subscribedPlayers.Clear();

            foreach (var p in _gameStateService.Players)
            {
                SubscribePlayer(p);
            }
        }
        else
        {
            if (e.OldItems != null)
            {
                foreach (KnockoutPlayer p in e.OldItems)
                {
                    UnsubscribePlayer(p);
                }
            }

            if (e.NewItems != null)
            {
                foreach (KnockoutPlayer p in e.NewItems)
                {
                    SubscribePlayer(p);
                }
            }
        }

        UpdatePlayerCount();
    }

    private void OnPlayerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KnockoutPlayer.IsConnected))
        {
            UpdatePlayerCount();
        }
    }

    public void InitializeNetwork()
    {
        VenueName = _gameStateService.Settings.VenueName;

        // Detect or load saved SSID
        string? detectedSsid = WifiHelper.GetConnectedSsid();
        string effectiveSsid = !string.IsNullOrWhiteSpace(_gameStateService.Settings.WifiSsid)
            ? _gameStateService.Settings.WifiSsid
            : (detectedSsid ?? "Venue Wi-Fi");

        WifiSsid = effectiveSsid;

        // Load password from settings or store
        string savedPwd = !string.IsNullOrWhiteSpace(_gameStateService.Settings.WifiPassword)
            ? _gameStateService.Settings.WifiPassword
            : WifiPasswordStore.GetPasswordForSsid(effectiveSsid);

        WifiPassword = savedPwd;
        WifiPasswordDisplay = string.IsNullOrWhiteSpace(savedPwd) ? "No Password Required" : savedPwd;

        ConnectUrl = _webServer.ConnectUrl;

        GenerateQrCodes();
        UpdatePlayerCount();
    }

    private void UpdatePlayerCount()
    {
        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.InvokeAsync(UpdatePlayerCount);
            return;
        }

        ConnectedPlayersCount = _gameStateService.GetPlayersSnapshot().Count(p => p.IsConnected);
    }

    public void UpdateWifiCredentials(string ssid, string password)
    {
        WifiSsid = string.IsNullOrWhiteSpace(ssid) ? (WifiHelper.GetConnectedSsid() ?? "Venue Wi-Fi") : ssid.Trim();
        WifiPassword = password.Trim();
        WifiPasswordDisplay = string.IsNullOrWhiteSpace(WifiPassword) ? "No Password Required" : WifiPassword;

        // Persist to store & settings
        WifiPasswordStore.SetPasswordForSsid(WifiSsid, WifiPassword);
        _gameStateService.Settings.WifiSsid = WifiSsid;
        _gameStateService.Settings.WifiPassword = WifiPassword;

        GenerateQrCodes();
        StatusMessage = "Wi-Fi credentials updated";
    }

    public void GenerateQrCodes()
    {
        // 1. Generate Game URL QR Code (Dark Green modules on White)
        try
        {
            ConnectUrl = _webServer.ConnectUrl;
            using var generator = new QRCoder.QRCodeGenerator();
            using var data = generator.CreateQrCode(ConnectUrl, QRCoder.QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new QRCoder.PngByteQRCode(data);
            byte[] bytes = qrCode.GetGraphic(20, [6, 78, 59, 255], [255, 255, 255, 255]); // Dark green (#064E3B) modules on white

            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            QrCodeImage = image;
        }
        catch (Exception ex)
        {
            Globals.LogError("KnockoutTrivia", "Failed to generate Game QR", ex);
            QrCodeImage = null;
        }

        // 2. Generate Wi-Fi QR Code (Dark Purple modules on White)
        try
        {
            string payload = WifiHelper.BuildWifiQrPayload(WifiSsid, WifiPassword);

            using var generator = new QRCoder.QRCodeGenerator();
            using var data = generator.CreateQrCode(payload, QRCoder.QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new QRCoder.PngByteQRCode(data);
            byte[] bytes = qrCode.GetGraphic(20, [76, 29, 149, 255], [255, 255, 255, 255]); // Dark purple (#4C1D95) modules on white

            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            WifiQrCodeImage = image;
        }
        catch (Exception ex)
        {
            Globals.LogError("KnockoutTrivia", "Failed to generate Wi-Fi QR", ex);
            WifiQrCodeImage = null;
        }
    }

    [RelayCommand]
    private void RefreshConnection()
    {
        _webServer.RefreshNetworkAddress();
        InitializeNetwork();
        StatusMessage = "Connection & QR codes refreshed";
    }

    [RelayCommand]
    private void CopyUrl()
    {
        try
        {
            Clipboard.SetText(ConnectUrl);
            StatusMessage = "Game URL copied to clipboard!";
        }
        catch { }
    }

    [RelayCommand]
    private void StartGame()
    {
        _gameStateService.StartGame();
        GameStartRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void PushToAudience()
    {
        PushToAudienceRequested?.Invoke(this, EventArgs.Empty);
        StatusMessage = "Connect Screen sent to Audience Display";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _gameStateService.Players.CollectionChanged -= OnPlayersCollectionChanged;
        foreach (var p in _subscribedPlayers.ToList())
        {
            p.PropertyChanged -= OnPlayerPropertyChanged;
        }
        _subscribedPlayers.Clear();
        GC.SuppressFinalize(this);
    }
}
