// Edited on Dec 21, 2026 @ 10:22:00 -> Notify host on duplicate manual/phone sign-ups and suggest first + last initial (e.g., Brenda M.)
using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FamilyFeud.Services;

namespace FamilyFeud.ViewModels;

public sealed class TeamMember
{
    public int SlotNumber { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool IsCaptain => SlotNumber == 1;
    public string RoleLabel => IsCaptain ? "👑 Captain" : $"Player {SlotNumber}";
}

public partial class TeamSelectionViewModel : ObservableObject
{
    private readonly Action<string, string> _onSendTeamsToGame;
    private readonly Action<string> _notify;
    private readonly AudienceDisplayViewModel _audienceVm;
    private readonly FeudSignUpServerService _signUpServer;
    private readonly Random _rng = new();
    private List<string> _remainingPool = [];
    private CancellationTokenSource? _drawCts;

    private static readonly string[] TestModePlayers =
    [
        "Alice", "Bob", "Carlos", "Diana", "Ethan",
        "Fiona", "George", "Hannah", "Isaac", "Julia",
        "Kevin", "Laura", "Marcus", "Nora", "Oscar",
        "Paula", "Quinn", "Rachel", "Sam", "Tessa"
    ];

    public ObservableCollection<string> ContestantPool { get; } = [];
    public ObservableCollection<TeamMember> Team1Roster { get; } = [];
    public ObservableCollection<TeamMember> Team2Roster { get; } = [];
    public ObservableCollection<string> DraftOrderLog { get; } = [];

    [ObservableProperty] private string _newContestantName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DrawButtonText))]
    private string _team1Name = "Family 1";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DrawButtonText))]
    private string _team2Name = "Family 2";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDrawNext))]
    [NotifyPropertyChangedFor(nameof(DrawButtonText))]
    private bool _hasSelectedTeams;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDrawNext))]
    private bool _isAnimatingPick;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DrawButtonText))]
    [NotifyPropertyChangedFor(nameof(IsDraftInProgress))]
    private int _currentPickStep;

    [ObservableProperty] private string _spotlightRoleLabel = "READY TO DRAFT";
    [ObservableProperty] private string _spotlightName = "—";
    [ObservableProperty] private string _spotlightAccentColor = "#FDE047";
    [ObservableProperty] private string _statusMessage = "Add at least 10 contestant names (or click Test Mode for 20 sample players).";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SignUpServerButtonText))]
    private bool _isSignUpServerRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreGameBannerButtonText))]
    private bool _isPreGameBannerVisible;

    public string SignUpServerButtonText => IsSignUpServerRunning ? "🛑 Stop Phone Sign-Up" : "📱 Start Phone Sign-Up";
    public string PreGameBannerButtonText => IsPreGameBannerVisible ? "🙈 Hide Pre-Game Banner" : "📺 Show Pre-Game Banner";

    public int PoolCount => ContestantPool.Count;
    public bool IsDraftInProgress => CurrentPickStep > 0 && CurrentPickStep < 10;
    public bool CanSelectTeams => ContestantPool.Count >= 10;
    public bool CanDrawNext => !IsAnimatingPick && !HasSelectedTeams && (CurrentPickStep > 0 || ContestantPool.Count >= 10);
    public string PoolCountText => $"{ContestantPool.Count} player{(ContestantPool.Count == 1 ? "" : "s")} in pool";

    public string DrawButtonText
    {
        get
        {
            if (IsAnimatingPick) return "🎰 Drawing...";
            if (CurrentPickStep >= 10) return "✅ Draft Complete";

            var t1 = string.IsNullOrWhiteSpace(Team1Name) ? "Family 1" : Team1Name.Trim();
            var t2 = string.IsNullOrWhiteSpace(Team2Name) ? "Family 2" : Team2Name.Trim();
            bool isTeam1 = (CurrentPickStep % 2) == 0;
            int slot = (CurrentPickStep / 2) + 1;
            string teamLabel = isTeam1 ? t1 : t2;
            string role = slot == 1 ? "👑 Captain" : $"Player {slot}";
            return $"🎲 Draw {teamLabel} — {role}";
        }
    }

    public TeamSelectionViewModel(
        AudienceDisplayViewModel audienceVm,
        FeudSignUpServerService signUpServer,
        Action<string, string> onSendTeamsToGame,
        Action<string> notify)
    {
        _audienceVm = audienceVm;
        _signUpServer = signUpServer;
        _onSendTeamsToGame = onSendTeamsToGame;
        _notify = notify;

        ContestantPool.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(PoolCount));
            OnPropertyChanged(nameof(CanSelectTeams));
            OnPropertyChanged(nameof(CanDrawNext));
            OnPropertyChanged(nameof(PoolCountText));
            _audienceVm.PreGamePoolCount = ContestantPool.Count;
        };
    }

    public (bool Added, string Message, int Count) TryAddFromPhone(string rawName)
    {
        var name = rawName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Please enter a valid name.", ContestantPool.Count);

        (bool Added, string Message, int Count) result = (false, string.Empty, 0);
        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            if (ContestantPool.Any(p => string.Equals(p, name, StringComparison.OrdinalIgnoreCase)))
            {
                StatusMessage = $"⚠️ Duplicate phone sign-up blocked: '{name}' is already in the pool (try first & last initial, ex: Brenda M.).";
                _notify(StatusMessage);
                result = (false, $"'{name}' is already signed up! Please add your last name or initial (ex: Brenda M.).", ContestantPool.Count);
                return;
            }
            ContestantPool.Add(name);
            StatusMessage = $"📱 {name} signed up from phone! ({ContestantPool.Count} in pool)";
            _notify(StatusMessage);
            result = (true, $"You're in, {name}! Watch the big screen.", ContestantPool.Count);
        });
        return result;
    }

    [RelayCommand]
    private void ToggleSignUpServer()
    {
        if (_signUpServer.IsRunning)
        {
            _signUpServer.Stop();
            IsSignUpServerRunning = false;
            IsPreGameBannerVisible = false;
            _audienceVm.IsPreGameBannerVisible = false;
            StatusMessage = "Phone sign-up server stopped.";
            _notify(StatusMessage);
        }
        else
        {
            if (_signUpServer.Start(out string error))
            {
                IsSignUpServerRunning = true;
                _audienceVm.PreGameJoinUrl = _signUpServer.JoinUrl;
                _audienceVm.PreGameQrImage = FeudSignUpServerService.GenerateQrCodeImage(_signUpServer.JoinUrl);
                _audienceVm.PreGamePoolCount = ContestantPool.Count;
                _audienceVm.IsPreGameBannerVisible = true;
                IsPreGameBannerVisible = true;
                StatusMessage = $"Phone sign-up live at {_signUpServer.JoinUrl} — QR code shown on Audience Screen!";
                _notify(StatusMessage);
            }
            else
            {
                StatusMessage = $"Could not start phone sign-up server: {error}";
                _notify(StatusMessage);
            }
        }
    }

    [RelayCommand]
    private void TogglePreGameBanner()
    {
        if (!IsSignUpServerRunning && !IsPreGameBannerVisible)
        {
            ToggleSignUpServer();
            return;
        }
        IsPreGameBannerVisible = !IsPreGameBannerVisible;
        _audienceVm.IsPreGameBannerVisible = IsPreGameBannerVisible;
        _audienceVm.PreGamePoolCount = ContestantPool.Count;
        StatusMessage = IsPreGameBannerVisible
            ? "Pre-Game Sign-Up Banner shown on Audience Screen."
            : "Pre-Game Sign-Up Banner hidden.";
        _notify(StatusMessage);
    }

    [RelayCommand]
    private void AddContestant()
    {
        var name = NewContestantName.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;

        if (ContestantPool.Any(p => string.Equals(p, name, StringComparison.OrdinalIgnoreCase)))
        {
            StatusMessage = $"⚠️ Duplicate manual entry blocked: '{name}' is already in the pool (try first & last initial, ex: Brenda M.).";
            _notify(StatusMessage);
            return;
        }

        ContestantPool.Add(name);
        NewContestantName = string.Empty;
        StatusMessage = $"Added '{name}' ({ContestantPool.Count} in pool).";
    }

    [RelayCommand]
    private void RemoveContestant(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        if (ContestantPool.Remove(name))
        {
            StatusMessage = $"Removed '{name}' ({ContestantPool.Count} in pool).";
        }
    }

    [RelayCommand]
    private void LoadTestPool()
    {
        int added = 0;
        foreach (var player in TestModePlayers)
        {
            if (!ContestantPool.Any(p => string.Equals(p, player, StringComparison.OrdinalIgnoreCase)))
            {
                ContestantPool.Add(player);
                added++;
            }
        }

        StatusMessage = added > 0
            ? $"Test Mode: added {added} sample players ({ContestantPool.Count} total in pool)."
            : "Test Mode: all 20 sample players are already in the pool.";
        _notify(StatusMessage);
    }

    [RelayCommand]
    private void ClearPool()
    {
        CancelAnimation();
        ContestantPool.Clear();
        ClearTeams();
        StatusMessage = "Contestant pool cleared.";
        _notify(StatusMessage);
    }

    [RelayCommand]
    private void ClearTeams()
    {
        CancelAnimation();
        _remainingPool.Clear();
        Team1Roster.Clear();
        Team2Roster.Clear();
        DraftOrderLog.Clear();
        CurrentPickStep = 0;
        HasSelectedTeams = false;
        SpotlightRoleLabel = "READY TO DRAFT";
        SpotlightName = "—";
        SpotlightAccentColor = "#FDE047";
        StatusMessage = ContestantPool.Count >= 10
            ? "Ready! Click the Draw button to reveal the Team 1 Captain."
            : "Add at least 10 contestant names (or click Test Mode for 20 sample players).";
    }

    [RelayCommand]
    private async Task DrawNextPlayerAsync()
    {
        if (IsAnimatingPick) return;

        if (CurrentPickStep == 0)
        {
            if (ContestantPool.Count < 10)
            {
                StatusMessage = "Need at least 10 contestants in the pool to draw 2 teams of 5.";
                _notify(StatusMessage);
                return;
            }
            _remainingPool = ContestantPool.ToList();
        }

        if (CurrentPickStep >= 10 || _remainingPool.Count == 0)
        {
            StatusMessage = "All 10 players have been drawn! Click 'Reset Draft' to draw again.";
            return;
        }

        var t1 = string.IsNullOrWhiteSpace(Team1Name) ? "Family 1" : Team1Name.Trim();
        var t2 = string.IsNullOrWhiteSpace(Team2Name) ? "Family 2" : Team2Name.Trim();

        bool isTeam1 = (CurrentPickStep % 2) == 0;
        int slot = (CurrentPickStep / 2) + 1;
        string teamLabel = isTeam1 ? t1 : t2;
        string roleText = slot == 1 ? "👑 CAPTAIN" : $"PLAYER {slot}";
        string shortRole = slot == 1 ? "Captain" : $"Player {slot}";

        SpotlightAccentColor = isTeam1 ? "#38BDF8" : "#F59E0B";
        SpotlightRoleLabel = $"DRAWING {teamLabel.ToUpperInvariant()} — {roleText}";

        // Choose the actual winner up front and remove from remaining pool
        int winnerIndex = _rng.Next(_remainingPool.Count);
        string winner = _remainingPool[winnerIndex];

        // Keep a snapshot of remaining names for the spinning animation
        var spinNames = _remainingPool.ToList();
        _remainingPool.RemoveAt(winnerIndex);

        IsAnimatingPick = true;
        OnPropertyChanged(nameof(DrawButtonText));
        _drawCts = new CancellationTokenSource();
        var token = _drawCts.Token;

        try
        {
            // Decelerating roulette spin (~1.6 seconds total)
            int[] delays = [45, 45, 50, 50, 55, 60, 65, 75, 85, 95, 110, 125, 145, 170, 200];
            foreach (var delay in delays)
            {
                token.ThrowIfCancellationRequested();
                SpotlightName = spinNames[_rng.Next(spinNames.Count)];
                await Task.Delay(delay, token);
            }

            // Lock in the revealed player
            SpotlightName = winner;
            SpotlightRoleLabel = $"{teamLabel.ToUpperInvariant()} — {roleText} SELECTED!";

            var member = new TeamMember { SlotNumber = slot, Name = winner };
            if (isTeam1)
                Team1Roster.Add(member);
            else
                Team2Roster.Add(member);

            int pickNumber = CurrentPickStep + 1;
            DraftOrderLog.Add($"{pickNumber,2}. {teamLabel} — {shortRole}: {winner}");
            CurrentPickStep = pickNumber;

            if (CurrentPickStep >= 10)
            {
                HasSelectedTeams = true;
                StatusMessage = $"Draft complete! Captains: {Team1Roster[0].Name} ({t1}) & {Team2Roster[0].Name} ({t2}).";
            }
            else
            {
                StatusMessage = $"Pick #{pickNumber}: {winner} joins {teamLabel} as {shortRole}!";
            }

            _notify(StatusMessage);
        }
        catch (OperationCanceledException)
        {
            // Draft reset or pool cleared mid-animation
        }
        finally
        {
            IsAnimatingPick = false;
            OnPropertyChanged(nameof(DrawButtonText));
            OnPropertyChanged(nameof(CanDrawNext));
            _drawCts?.Dispose();
            _drawCts = null;
        }
    }

    [RelayCommand]
    private void SendTeamsToGame()
    {
        var t1 = string.IsNullOrWhiteSpace(Team1Name) ? "Family 1" : Team1Name.Trim();
        var t2 = string.IsNullOrWhiteSpace(Team2Name) ? "Family 2" : Team2Name.Trim();
        _onSendTeamsToGame(t1, t2);
    }

    private void CancelAnimation()
    {
        try { _drawCts?.Cancel(); } catch { /* ignore */ }
    }
}
