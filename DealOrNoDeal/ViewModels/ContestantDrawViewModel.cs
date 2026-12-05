// Edited on Dec 4, 2026 @ 23:22:00 -> Honor EnableVenueBranding and include VenueLogoDataUri, VenueTagline, and VenueBrandColorHex in mobile /apply portal info
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using Lyracist.Shared;

namespace DealOrNoDeal.ViewModels;

public partial class ContestantDrawViewModel : ObservableObject
{
    private static readonly string[] SampleTestNames =
    [
        "John McLamb", "Sarah O'Neal", "Marcus Vance", "Elena Rostova", "Tyler Brooks",
        "Hannah Abbott", "DeaR", "Caleb Reynolds", "Brianna Hayes", "logan mclamb",
        "Chloe Bennett", "Mason Cooper", "Zoe Alvarez", "Austin Morgan", "Savannah Reed",
        "Gavin Fletcher", "Natalie Cruz", "Brandon Sullivan", "Kayla Foster", "Derek Palmer",
        "Amber Lawson", "Trevor Garrett", "megan o'connor", "Justin Wheeler", "Rachel Hoffman",
        "Cody Delgado", "Jasmine Thornton", "Blake Jennings", "Kelsey Chambers", "Shane Mendoza",
        "Haley Pearson", "Dustin Douglas", "Courtney Barrett", "Jared Erickson", "brooke mckenzie",
        "Spencer Watts", "Vanessa Benson", "Garrett Lucas", "Paige Miles", "Travis Craig",
        "Lindsey Holt", "brendan o'brien", "Sierra Leonard", "Dalton Lowe", "Cassidy Frazier",
        "logan hale", "Miranda Sutton", "Tanner Vargas", "Mallory Powers", "colton mcdaniel"
    ];

    private readonly IDealDatabaseService _db;
    private readonly DealDisplayManager? _displayManager;
    private readonly AudienceDisplayViewModel _audienceVm;
    private readonly IDealSoundService? _sound;
    private DealSettings _settings;
    private readonly Func<string> _getTopPrizeFormatted;
    private readonly Func<bool>? _isGameActive;
    private readonly Action<string> _sendWinnerToHostConsole;
    private readonly Action<AudienceSceneMode> _setSceneOverride;
    private readonly Action<string> _notify;
    private CancellationTokenSource? _drawCts;

    public ObservableCollection<ContestantApplicant> Applicants { get; } = [];

    [ObservableProperty]
    private string _manualNameInput = string.Empty;

    [ObservableProperty]
    private string _bulkNamesInput = string.Empty;

    [ObservableProperty]
    private bool _isBulkPanelOpen;

    [ObservableProperty]
    private bool _allowPhoneSignIn = true;

    [ObservableProperty]
    private bool _isRegistrationOpen = true;

    [ObservableProperty]
    private bool _projectDrawToAudience = true;

    [ObservableProperty]
    private bool _isServerRunning;

    [ObservableProperty]
    private string _applyUrl = string.Empty;

    [ObservableProperty]
    private string _applyQrDataUri = string.Empty;

    [ObservableProperty]
    private BitmapImage? _applyQrImage;

    [ObservableProperty]
    private bool _isSpinning;

    [ObservableProperty]
    private bool _hasWinner;

    [ObservableProperty]
    private string _displayRollName = "Ready to Draw";

    [ObservableProperty]
    private string _drawStatusHeadline = "Add players or open Phone Sign-Ups, then click Shuffle & Draw Winner!";

    [ObservableProperty]
    private double _drawProgressPercent;

    [ObservableProperty]
    private string _thinkingTelemetryText = string.Empty;

    [ObservableProperty]
    private ContestantApplicant? _selectedWinner;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _eligibleCount;

    public ContestantDrawViewModel(
        IDealDatabaseService db,
        DealDisplayManager? displayManager,
        AudienceDisplayViewModel audienceVm,
        IDealSoundService? sound,
        DealSettings settings,
        Func<string> getTopPrizeFormatted,
        Action<string> sendWinnerToHostConsole,
        Action<AudienceSceneMode> setSceneOverride,
        Action<string> notify,
        Func<bool>? isGameActive = null)
    {
        _db = db;
        _displayManager = displayManager;
        _audienceVm = audienceVm;
        _sound = sound;
        _settings = settings;
        _getTopPrizeFormatted = getTopPrizeFormatted;
        _sendWinnerToHostConsole = sendWinnerToHostConsole;
        _setSceneOverride = setSceneOverride;
        _notify = notify;
        _isGameActive = isGameActive;
        _allowPhoneSignIn = settings.AllowPhoneSignIn;

        if (_displayManager != null)
        {
            _displayManager.SetApplicantCallbacks(BuildPortalInfo, HandlePhoneSubmission);
            _displayManager.DisplayStateChanged += (_, _) => RefreshServerState();
        }

        ReloadFromDatabase();
        RefreshServerState();
    }

    public static int PickRandomThinkingDurationMs() => RandomNumberGenerator.GetInt32(5000, 10001);

    /// <summary>
    /// Builds a decelerating sequence of frame delays (in ms) whose sum equals <paramref name="targetTotalMs"/>
    /// (5,000–10,000 ms), starting fast like a high-speed computer scan and slowing down with dramatic hesitation at the end.
    /// </summary>
    public static List<int> BuildThinkingStepDelays(int targetTotalMs)
    {
        int clampedTotal = Math.Clamp(targetTotalMs, 5000, 10000);
        int stepCount = Math.Clamp(clampedTotal / 145, 36, 66);

        var weights = new double[stepCount];
        double weightSum = 0;
        for (int i = 0; i < stepCount; i++)
        {
            double t = (double)i / (stepCount - 1);
            // Fast computer scan for first 60%, dramatic deceleration + final hesitation on last 40%
            double w = 1.0 + Math.Pow(t, 3.1) * 7.5;
            if (i == stepCount - 1) w *= 1.45; // suspenseful final hesitation before locking winner
            weights[i] = w;
            weightSum += w;
        }

        var delays = new List<int>(stepCount);
        int allocated = 0;
        for (int i = 0; i < stepCount; i++)
        {
            int ms = i == stepCount - 1
                ? Math.Max(120, clampedTotal - allocated)
                : Math.Max(35, (int)Math.Round(clampedTotal * (weights[i] / weightSum)));
            delays.Add(ms);
            allocated += ms;
        }

        return delays;
    }

    public void ApplySettings(DealSettings settings)
    {
        _settings = settings;
        AllowPhoneSignIn = settings.AllowPhoneSignIn;
        RefreshServerState();
    }

    partial void OnAllowPhoneSignInChanged(bool value)
    {
        if (_settings.AllowPhoneSignIn != value)
        {
            _settings.AllowPhoneSignIn = value;
            _db.SaveSettings(_settings);
        }
        SyncAudienceQrState();
    }

    partial void OnIsRegistrationOpenChanged(bool value) => SyncAudienceQrState();

    public void ReloadFromDatabase()
    {
        Applicants.Clear();
        foreach (var item in _db.GetApplicants())
        {
            AttachApplicantListener(item);
            Applicants.Add(item);
        }
        UpdateCounts();
    }

    private void AttachApplicantListener(ContestantApplicant item)
    {
        item.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ContestantApplicant.IsEligible))
            {
                _db.UpdateApplicant(item);
                UpdateCounts();
            }
        };
    }

    private void UpdateCounts()
    {
        TotalCount = Applicants.Count;
        EligibleCount = Applicants.Count(a => a.IsEligible && !a.HasWon);
        if (!IsSpinning && !HasWinner)
        {
            DisplayRollName = EligibleCount > 0
                ? $"{EligibleCount} {(EligibleCount == 1 ? "Player" : "Players")} Ready"
                : "Pool Empty";
            DrawStatusHeadline = EligibleCount > 0
                ? $"{EligibleCount} eligible {(EligibleCount == 1 ? "applicant" : "applicants")} in the Contestant Draw ({TotalCount} total)."
                : "Add names manually, click '🧪 Add 25 Test Names', or let guests scan the Phone Sign-Up QR code!";
            DrawProgressPercent = 0;
            ThinkingTelemetryText = string.Empty;
        }
        SyncAudienceQrState();
    }

    public void RefreshServerState()
    {
        IsServerRunning = _displayManager?.IsWebCastRunning ?? false;
        ApplyUrl = IsServerRunning && _displayManager != null ? _displayManager.WebCastApplyUrl : string.Empty;
        if (IsServerRunning && !string.IsNullOrWhiteSpace(ApplyUrl))
        {
            (ApplyQrImage, ApplyQrDataUri) = DealDisplayManager.GenerateQrCodeBoth(ApplyUrl);
        }
        else
        {
            ApplyQrImage = null;
            ApplyQrDataUri = string.Empty;
        }
        SyncAudienceQrState();
    }

    private void SyncAudienceQrState()
    {
        bool showQr = IsServerRunning && AllowPhoneSignIn && IsRegistrationOpen;
        _audienceVm.UpdateJoinPortalState(showQr, ApplyUrl, ApplyQrImage, EligibleCount, ApplyQrDataUri);
    }

    public ApplicantPortalInfo BuildPortalInfo()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            return dispatcher.Invoke(BuildPortalInfoCore);
        }
        return BuildPortalInfoCore();
    }

    private ApplicantPortalInfo BuildPortalInfoCore()
    {
        bool brandOn = _settings.EnableVenueBranding;
        return new ApplicantPortalInfo
        {
            IsOpen = AllowPhoneSignIn && IsRegistrationOpen,
            VenueName = brandOn ? (_settings.VenueName?.Trim() ?? string.Empty) : string.Empty,
            VenueTagline = brandOn ? (_settings.VenueTagline?.Trim() ?? string.Empty) : string.Empty,
            VenueLogoDataUri = brandOn ? AudienceDisplayViewModel.LoadVenueLogoAssets(_settings.VenueLogoPath).DataUri : string.Empty,
            VenueBrandColorHex = brandOn ? AudienceDisplayViewModel.NormalizeHexColor(_settings.VenueBrandColorHex, "#F59E0B") : "#F59E0B",
            HostName = string.IsNullOrWhiteSpace(_settings.HostName) ? "Guest DJ" : _settings.HostName.Trim(),
            EditionBadge = string.IsNullOrWhiteSpace(_settings.PreGameEditionBadge)
                ? (_settings.CaseVisualStyle == CaseVisualStyle.BourbonBarrel ? "🥃 BOURBON BARREL EDITION" : "💼 LIVE GAME SHOW EDITION")
                : _settings.PreGameEditionBadge.Trim(),
            TopPrize = _getTopPrizeFormatted(),
            ApplicantCount = EligibleCount
        };
    }

    public ApplicantSubmitResult HandlePhoneSubmission(string rawName)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            return dispatcher.Invoke(() => HandlePhoneSubmissionCore(rawName));
        }
        return HandlePhoneSubmissionCore(rawName);
    }

    private ApplicantSubmitResult HandlePhoneSubmissionCore(string rawName)
    {
        if (!AllowPhoneSignIn || !IsRegistrationOpen)
        {
            return new ApplicantSubmitResult
            {
                Ok = false,
                Message = "Sign-ups are currently closed — watch the screen for the Contestant Draw!",
                ApplicantCount = EligibleCount
            };
        }

        string trimmed = rawName?.Trim() ?? string.Empty;
        if (trimmed.Length < 2)
        {
            return new ApplicantSubmitResult
            {
                Ok = false,
                Message = "Please enter your name (at least 2 characters).",
                ApplicantCount = EligibleCount
            };
        }

        var added = _db.AddApplicant(trimmed, "Phone", out bool alreadyExists);
        if (added == null)
        {
            return new ApplicantSubmitResult
            {
                Ok = false,
                Message = "Please enter a valid name.",
                ApplicantCount = EligibleCount
            };
        }

        if (!alreadyExists)
        {
            AttachApplicantListener(added);
            Applicants.Add(added);
            UpdateCounts();
            _sound?.PlayCaseSelect();
            _notify($"📱 Phone entry added: {added.Name} ({EligibleCount} in draw pool)");
        }

        return new ApplicantSubmitResult
        {
            Ok = true,
            AlreadyEntered = alreadyExists,
            FormattedName = added.Name,
            Message = alreadyExists
                ? $"You're already entered in the draw, {added.Name}!"
                : $"You're entered in the draw, {added.Name}!",
            ApplicantCount = EligibleCount
        };
    }

    [RelayCommand]
    public void AddApplicant()
    {
        string raw = ManualNameInput?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(raw)) return;

        var added = _db.AddApplicant(raw, "Host", out bool alreadyExists);
        if (added == null) return;

        ManualNameInput = string.Empty;

        if (alreadyExists)
        {
            var existing = Applicants.FirstOrDefault(a => a.Id == added.Id);
            if (existing != null && (!existing.IsEligible || existing.HasWon))
            {
                existing.HasWon = false;
                existing.IsEligible = true; // AttachApplicantListener saves and UpdateCounts
                _notify($"Re-enabled '{existing.Name}' in the Contestant Draw.");
            }
            else
            {
                _notify($"'{added.Name}' is already in the draw pool.");
            }
            return;
        }

        AttachApplicantListener(added);
        Applicants.Add(added);
        UpdateCounts();
        _notify($"Added '{added.Name}' to the Contestant Draw ({EligibleCount} eligible).");
    }

    [RelayCommand]
    private void ToggleBulkPanel()
    {
        IsBulkPanelOpen = !IsBulkPanelOpen;
    }

    [RelayCommand]
    public void AddBulkNames()
    {
        if (string.IsNullOrWhiteSpace(BulkNamesInput)) return;

        string[] parts = BulkNamesInput
            .Split(['\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        int addedCount = 0;
        foreach (string p in parts)
        {
            if (p.Length < 2) continue;
            var added = _db.AddApplicant(p, "Host", out bool exists);
            if (added != null && !exists)
            {
                AttachApplicantListener(added);
                Applicants.Add(added);
                addedCount++;
            }
        }

        BulkNamesInput = string.Empty;
        IsBulkPanelOpen = false;
        UpdateCounts();
        _notify($"Added {addedCount} {(addedCount == 1 ? "applicant" : "applicants")} to the Contestant Draw.");
    }

    [RelayCommand]
    public void PopulateTestApplicants()
    {
        PopulateRandomTestApplicants(25);
    }

    public int PopulateRandomTestApplicants(int targetToAdd = 25)
    {
        if (IsSpinning) return 0;

        var pool = SampleTestNames.ToList();
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        int addedCount = 0;
        int fallbackIndex = 1;

        foreach (string candidate in pool)
        {
            if (addedCount >= targetToAdd) break;
            string source = (addedCount % 3 == 0) ? "Host" : "Phone";
            var added = _db.AddApplicant(candidate, source, out bool exists);
            if (added != null && !exists)
            {
                AttachApplicantListener(added);
                Applicants.Add(added);
                addedCount++;
            }
        }

        while (addedCount < targetToAdd)
        {
            string extraName = $"Test Player {TotalCount + fallbackIndex++}";
            var added = _db.AddApplicant(extraName, "Phone", out bool exists);
            if (added != null && !exists)
            {
                AttachApplicantListener(added);
                Applicants.Add(added);
                addedCount++;
            }
        }

        UpdateCounts();
        _sound?.PlayCaseSelect();
        _notify($"🧪 Populated {addedCount} random test contestants ({EligibleCount} eligible in draw pool).");
        return addedCount;
    }

    [RelayCommand]
    private void StartOrToggleServer()
    {
        if (_displayManager == null) return;

        if (_displayManager.IsWebCastRunning)
        {
            _displayManager.StopWebCast();
            RefreshServerState();
            _notify("Stopped Phone Sign-Up / WebCast server.");
            return;
        }

        int port = _settings.WebCastPort is >= 1024 and <= 65535 ? _settings.WebCastPort : 8088;
        if (_displayManager.StartWebCast(port))
        {
            if (!AllowPhoneSignIn)
            {
                AllowPhoneSignIn = true;
            }
            IsRegistrationOpen = true;
            RefreshServerState();

            // Ensure Audience Display is open (when a 2nd monitor exists) and immediately display the Pre-Game Announcement screen with QR & phone instructions!
            _displayManager.EnsureAudienceOpenIfSecondaryMonitorExists(_settings.SelectedMonitorDeviceNames);
            if (!(_isGameActive?.Invoke() ?? false))
            {
                _setSceneOverride(AudienceSceneMode.TitleScreen);
            }

            _notify($"📱 Phone Sign-Up live at {ApplyUrl} — QR code & instructions now shown on Audience Screen!");
        }
        else
        {
            _notify($"Could not start server on port {port}. Check Settings -> WebCast Port.");
        }
    }

    [RelayCommand]
    private void CopyApplyUrl()
    {
        if (string.IsNullOrWhiteSpace(ApplyUrl)) return;
        try
        {
            Clipboard.SetText(ApplyUrl);
            _notify($"Copied {ApplyUrl} to clipboard.");
        }
        catch { }
    }

    [RelayCommand]
    private void ShowDrawOnAudience()
    {
        _setSceneOverride(AudienceSceneMode.ContestantDraw);
        SyncAudienceQrState();
        _displayManager?.EnsureAudienceOpenIfSecondaryMonitorExists(_settings.SelectedMonitorDeviceNames);
        _notify("Showing Contestant Draw & Phone QR screen on Audience Displays.");
    }

    [RelayCommand]
    private void ShufflePoolInPlace()
    {
        var list = Applicants.ToList();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        Applicants.Clear();
        foreach (var item in list) Applicants.Add(item);
    }

    public void ShufflePool()
    {
        if (Applicants.Count <= 1 || IsSpinning) return;
        ShufflePoolInPlace();
        _sound?.PlayCaseSelect();
        _notify($"Shuffled {Applicants.Count} names in the Contestant Draw.");
    }

    [RelayCommand]
    public async Task ShuffleAndDrawWinnerAsync()
    {
        await RunDrawAsync(animate: true);
    }

    public ContestantApplicant? DrawWinnerImmediate()
    {
        var eligible = Applicants.Where(a => a.IsEligible && !a.HasWon).ToList();
        if (eligible.Count == 0) return null;

        var winner = eligible[RandomNumberGenerator.GetInt32(eligible.Count)];
        SelectedWinner = winner;
        HasWinner = true;
        IsSpinning = false;
        DrawProgressPercent = 100;
        DisplayRollName = winner.Name;
        ThinkingTelemetryText = "TARGET LOCKED • ENTROPY VERIFIED";
        DrawStatusHeadline = $"🏆 WINNER SELECTED: {winner.Name}!";
        _audienceVm.UpdateContestantDrawFrame(
            isSpinning: false,
            isWinnerSelected: true,
            displayName: winner.Name,
            subtitle: "COME ON UP TO THE STAGE & PICK YOUR CASE!",
            eligibleCount: EligibleCount,
            progressPercent: 100,
            phaseText: "🏆 CONTESTANT LOCKED IN!",
            telemetryText: "CRYPTOGRAPHIC RNG VERIFIED  •  100%");
        return winner;
    }

    private static string DescribeThinkingStage(double pct, int poolSize)
    {
        if (pct < 22) return $"⚡ INITIALIZING CONTESTANT DRAW RNG  •  MIXING {poolSize} TICKETS...";
        if (pct < 48) return "🛰️ SCANNING ELIGIBLE CROWD ENTRIES & LUCK MATRIX...";
        if (pct < 74) return "🧮 FILTERING RANDOM ENTROPY & NARROWING CONTENDERS...";
        if (pct < 92) return "🔍 CALIBRATING FINAL CONTESTANT LOCK...";
        return "🔥 ALMOST THERE... LOCKING ON TONIGHT'S CONTESTANT!";
    }

    private async Task RunDrawAsync(bool animate)
    {
        if (IsSpinning) return;

        var eligible = Applicants.Where(a => a.IsEligible && !a.HasWon).ToList();
        if (eligible.Count == 0)
        {
            _notify("No eligible applicants in the draw pool! Add names or click '🧪 Add 25 Test Names' first.");
            return;
        }

        if (!animate)
        {
            DrawWinnerImmediate();
            return;
        }

        CancelActiveDraw();
        var cts = new CancellationTokenSource();
        _drawCts = cts;
        var token = cts.Token;

        // Cryptographic shuffle + unbiased winner pick + randomized 5.0s–10.0s computer thinking duration
        ShufflePoolInPlace();
        eligible = Applicants.Where(a => a.IsEligible && !a.HasWon).ToList();
        int winnerIndex = RandomNumberGenerator.GetInt32(eligible.Count);
        var winner = eligible[winnerIndex];

        int totalThinkingMs = PickRandomThinkingDurationMs();
        var stepDelays = BuildThinkingStepDelays(totalThinkingMs);
        int totalSteps = stepDelays.Count;

        IsSpinning = true;
        HasWinner = false;
        SelectedWinner = null;
        DrawProgressPercent = 0;

        if (ProjectDrawToAudience)
        {
            _setSceneOverride(AudienceSceneMode.ContestantDraw);
        }

        _sound?.PlaySuspenseDrumroll();
        _notify($"🤖 Computer thinking ({totalThinkingMs / 1000.0:F1}s random cycle across {eligible.Count} contestants)...");

        try
        {
            int elapsedMs = 0;
            int rollingCursor = RandomNumberGenerator.GetInt32(eligible.Count);
            bool playedMidDrumroll = false;

            for (int step = 0; step < totalSteps; step++)
            {
                token.ThrowIfCancellationRequested();

                double pct = Math.Clamp(elapsedMs * 100.0 / totalThinkingMs, 2.0, 99.0);
                string phaseText = DescribeThinkingStage(pct, eligible.Count);

                // Advance rolling drum cursor so 3-slot barrel window visibly scrolls through names
                rollingCursor = (rollingCursor + 1 + (step < totalSteps / 2 ? RandomNumberGenerator.GetInt32(Math.Max(1, eligible.Count / 2)) : 0)) % eligible.Count;
                if (step == totalSteps - 1 && eligible.Count > 1 && rollingCursor == winnerIndex)
                {
                    rollingCursor = (winnerIndex + eligible.Count - 1) % eligible.Count;
                }

                string currName = eligible[rollingCursor].Name;
                string prevName = eligible.Count > 1 ? eligible[(rollingCursor + eligible.Count - 1) % eligible.Count].Name : "💼 DEAL OR NO DEAL";
                string nextName = eligible.Count > 1 ? eligible[(rollingCursor + 1) % eligible.Count].Name : "💼 DEAL OR NO DEAL";

                uint fakeSeed = (uint)RandomNumberGenerator.GetInt32(0x1000, 0xFFFF);
                string telemetry = $"RNG SEED 0x{fakeSeed:X4}  •  COMPUTING {pct:F0}%  •  CANDIDATE #{rollingCursor + 1}/{eligible.Count}";

                DisplayRollName = currName;
                DrawProgressPercent = pct;
                ThinkingTelemetryText = telemetry;
                DrawStatusHeadline = phaseText;

                _audienceVm.UpdateContestantDrawFrame(
                    isSpinning: true,
                    isWinnerSelected: false,
                    displayName: currName,
                    subtitle: $"Computer evaluating {eligible.Count} {(eligible.Count == 1 ? "player" : "players")} in the Contestant Draw...",
                    eligibleCount: eligible.Count,
                    prevName: prevName,
                    nextName: nextName,
                    progressPercent: pct,
                    phaseText: phaseText,
                    telemetryText: telemetry,
                    tickIndex: step);

                if (step % 2 == 0 || step >= totalSteps - 10)
                {
                    _sound?.PlayCaseSelect();
                }

                if (!playedMidDrumroll && totalThinkingMs >= 6800 && elapsedMs >= totalThinkingMs / 2)
                {
                    playedMidDrumroll = true;
                    _sound?.PlaySuspenseDrumroll();
                }

                int delayMs = stepDelays[step];
                await Task.Delay(delayMs, token);
                elapsedMs += delayMs;
            }

            // Final lock onto the winning contestant!
            IsSpinning = false;
            HasWinner = true;
            SelectedWinner = winner;
            DrawProgressPercent = 100;
            DisplayRollName = winner.Name;
            ThinkingTelemetryText = $"TARGET LOCKED  •  {totalThinkingMs / 1000.0:F1}s SCAN COMPLETE";
            DrawStatusHeadline = $"🏆 WINNER SELECTED: {winner.Name}! Click 'Send Winner to Game' when they reach the stage.";

            _audienceVm.UpdateContestantDrawFrame(
                isSpinning: false,
                isWinnerSelected: true,
                displayName: winner.Name,
                subtitle: "COME ON UP TO THE STAGE & PICK YOUR CASE!",
                eligibleCount: eligible.Count,
                progressPercent: 100,
                phaseText: "🏆 CONTESTANT LOCKED IN!",
                telemetryText: $"VERIFIED WINNER  •  POOL OF {eligible.Count}");

            _sound?.PlayGrandWinner();
            _notify($"🏆 Drawn Contestant: {winner.Name}!");
        }
        catch (OperationCanceledException)
        {
            IsSpinning = false;
            UpdateCounts();
        }
    }

    public void CancelActiveDraw()
    {
        if (_drawCts != null)
        {
            try { _drawCts.Cancel(); } catch { }
            _drawCts.Dispose();
            _drawCts = null;
        }
        IsSpinning = false;
    }

    [RelayCommand]
    public void SendWinnerToGame()
    {
        if (SelectedWinner == null) return;

        var winner = SelectedWinner;
        winner.HasWon = true;
        winner.IsEligible = false;
        _db.UpdateApplicant(winner);

        HasWinner = false;
        SelectedWinner = null;
        UpdateCounts();

        _setSceneOverride(AudienceSceneMode.Auto);
        _sendWinnerToHostConsole(winner.Name);
        _notify($"🚀 Loaded '{winner.Name}' into Game Host Console — click New Game to start!");
    }

    [RelayCommand]
    private async Task RedrawNoShowAsync()
    {
        if (SelectedWinner != null)
        {
            string skippedName = SelectedWinner.Name;
            SelectedWinner.IsEligible = false;
            _db.UpdateApplicant(SelectedWinner);
            SelectedWinner = null;
            HasWinner = false;
            UpdateCounts();
            _notify($"Marked '{skippedName}' as no-show and redrawing...");
        }

        await RunDrawAsync(animate: true);
    }

    [RelayCommand]
    public void DeleteApplicant(ContestantApplicant? applicant)
    {
        if (applicant == null) return;
        _db.DeleteApplicant(applicant.Id);
        Applicants.Remove(applicant);
        if (SelectedWinner?.Id == applicant.Id)
        {
            SelectedWinner = null;
            HasWinner = false;
        }
        UpdateCounts();
        _notify($"Removed '{applicant.Name}' from the draw pool.");
    }

    [RelayCommand]
    public void ResetAllEligibility()
    {
        foreach (var a in Applicants)
        {
            a.HasWon = false;
            a.IsEligible = true; // AttachApplicantListener saves when IsEligible changes
        }
        SelectedWinner = null;
        HasWinner = false;
        UpdateCounts();
        _notify("All applicants marked eligible for the next draw.");
    }

    [RelayCommand]
    private void ClearAllApplicants()
    {
        if (Applicants.Count == 0) return;

        if (Application.Current != null &&
            MessageBox.Show(
                $"Clear all {Applicants.Count} applicant names from the draw pool?",
                "Deal or No Deal — Clear Contestant Pool",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        CancelActiveDraw();
        _db.ClearApplicants(drawnWinnersOnly: false);
        Applicants.Clear();
        SelectedWinner = null;
        HasWinner = false;
        UpdateCounts();
        _notify("Cleared all applicants from the Contestant Draw.");
    }
}
