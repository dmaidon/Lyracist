// Edited on Dec 11, 2026 @ 08:20:00 -> Document two-step Final Two reveal (open contestant's choice first, then open last remaining case)
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using Lyracist.Shared;

namespace DealOrNoDeal.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IDealDatabaseService _db;
    private readonly DealSettings _settings;
    private readonly Action<DealSettings> _onSettingsApplied;
    private readonly Action<string> _notify;
    private readonly Func<Task>? _checkForUpdatesAsync;

    public static readonly string[] BrandColorPalette =
    [
        "#F59E0B", // Classic Gold
        "#10B981", // Irish / Pub Emerald
        "#38BDF8", // Electric Blue
        "#EF4444", // Crimson Jackpot
        "#A78BFA"  // Neon Lounge Purple
    ];

    private static readonly int[] RoundingSteps = [0, 1, 5, 10];

    [ObservableProperty] private string _hostName;
    [ObservableProperty] private int _offerRoundingIndex;
    [ObservableProperty] private IReadOnlyList<string> _soundCheckLines = [];
    [ObservableProperty] private bool _enableVenueBranding;
    [ObservableProperty] private string _venueName;
    [ObservableProperty] private string _venueTagline;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVenueLogo))]
    [NotifyPropertyChangedFor(nameof(VenueLogoPreview))]
    private string _venueLogoPath;
    [ObservableProperty] private int _venueBrandColorIndex;
    [ObservableProperty] private string _welcomeTitle;
    [ObservableProperty] private string _welcomeSubtitle;
    [ObservableProperty] private bool _showPreGameBanner;
    [ObservableProperty] private string _preGameEditionBadge;
    [ObservableProperty] private string _preGameTopPrizeLabel;
    [ObservableProperty] private string _preGamePromoMessage;
    [ObservableProperty] private bool _showPreGameTopPrize;
    [ObservableProperty] private bool _showPreGameHosts;
    [ObservableProperty] private bool _showPreGameVenue;
    [ObservableProperty] private bool _allowPhoneSignIn;
    [ObservableProperty] private int _caseVisualStyleIndex;
    [ObservableProperty] private int _bankerPersonalityIndex;
    [ObservableProperty] private bool _suspenseRevealMode;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAutoBadgeRemovalSelected))]
    private int _badgeRemovalModeIndex;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BadgeAutoRemoveSecondsLabel))]
    private double _badgeAutoRemoveSeconds;
    [ObservableProperty] private bool _allowSwapAtFinalTwo;
    [ObservableProperty] private bool _dramaticProveoutOffers;
    [ObservableProperty] private bool _autoSaveInProgress;
    [ObservableProperty] private bool _enableSoundEffects;
    [ObservableProperty] private bool _enableBackgroundMusic;
    [ObservableProperty] private double _soundVolume;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RevealBackdropOpacityLabel))]
    private double _revealBackdropOpacity;
    [ObservableProperty] private bool _showExpectedValueToHost;
    [ObservableProperty] private bool _autoOpenAudienceDisplay;
    [ObservableProperty] private int _webCastPort;
    [ObservableProperty] private bool _autoCheckForUpdates;
    [ObservableProperty] private string _updateManifestUrl;

    public string RevealBackdropOpacityLabel => $"{Math.Round(RevealBackdropOpacity * 100)}%";
    public bool IsAutoBadgeRemovalSelected => BadgeRemovalModeIndex == 0;
    public string BadgeAutoRemoveSecondsLabel => $"{BadgeAutoRemoveSeconds.ToString("0.0", CultureInfo.InvariantCulture)} sec";

    public bool HasVenueLogo => !string.IsNullOrWhiteSpace(VenueLogoPath) && File.Exists(VenueLogoPath);

    public BitmapImage? VenueLogoPreview => AudienceDisplayViewModel.LoadVenueLogoAssets(VenueLogoPath).Bitmap;

    public string DatabasePath => _db.DatabasePath;

    public SettingsViewModel(
        IDealDatabaseService db,
        DealSettings settings,
        Action<DealSettings> onSettingsApplied,
        Action<string> notify,
        Func<Task>? checkForUpdatesAsync = null)
    {
        _db = db;
        _settings = settings;
        _onSettingsApplied = onSettingsApplied;
        _notify = notify;
        _checkForUpdatesAsync = checkForUpdatesAsync;

        _hostName = settings.HostName;
        _enableVenueBranding = settings.EnableVenueBranding;
        _venueName = settings.VenueName;
        _venueTagline = settings.VenueTagline;
        _venueLogoPath = settings.VenueLogoPath;
        _venueBrandColorIndex = ResolveBrandColorIndex(settings.VenueBrandColorHex);
        _welcomeTitle = settings.WelcomeTitle;
        _welcomeSubtitle = settings.WelcomeSubtitle;
        _showPreGameBanner = settings.ShowPreGameBanner;
        _preGameEditionBadge = settings.PreGameEditionBadge;
        _preGameTopPrizeLabel = settings.PreGameTopPrizeLabel;
        _preGamePromoMessage = settings.PreGamePromoMessage;
        _showPreGameTopPrize = settings.ShowPreGameTopPrize;
        _showPreGameHosts = settings.ShowPreGameHosts;
        _showPreGameVenue = settings.ShowPreGameVenue;
        _allowPhoneSignIn = settings.AllowPhoneSignIn;
        _caseVisualStyleIndex = (int)settings.CaseVisualStyle;
        _bankerPersonalityIndex = Math.Clamp((int)settings.BankerPersonality, 0, 3);
        _suspenseRevealMode = settings.SuspenseRevealMode;
        _badgeRemovalModeIndex = (int)settings.BadgeRemovalMode;
        _badgeAutoRemoveSeconds = Math.Clamp(settings.BadgeAutoRemoveSeconds <= 0 ? 2.5 : settings.BadgeAutoRemoveSeconds, 0.5, 15.0);
        _allowSwapAtFinalTwo = settings.AllowSwapAtFinalTwo;
        _dramaticProveoutOffers = settings.DramaticProveoutOffers;
        _offerRoundingIndex = Math.Max(0, Array.IndexOf(RoundingSteps, settings.OfferRoundingStep));
        _autoSaveInProgress = settings.AutoSaveInProgress;
        _enableSoundEffects = settings.EnableSoundEffects;
        _enableBackgroundMusic = settings.EnableBackgroundMusic;
        _soundVolume = settings.SoundVolume;
        _revealBackdropOpacity = Math.Clamp(settings.RevealBackdropOpacity, 0.0, 0.95);
        _showExpectedValueToHost = settings.ShowExpectedValueToHost;
        _autoOpenAudienceDisplay = settings.AutoOpenAudienceDisplay;
        _webCastPort = settings.WebCastPort;
        _autoCheckForUpdates = settings.AutoCheckForUpdates;
        _updateManifestUrl = string.IsNullOrWhiteSpace(settings.UpdateManifestUrl)
            ? AppUpdateService.DefaultDealOrNoDealManifestUrl
            : settings.UpdateManifestUrl;
    }

    public static int ResolveBrandColorIndex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return 0;
        for (int i = 0; i < BrandColorPalette.Length; i++)
        {
            if (string.Equals(BrandColorPalette[i], hex.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return 0;
    }

    [RelayCommand]
    private void BrowseVenueLogo()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select Venue Logo Image",
            Filter = "Image Files (*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif|All Files (*.*)|*.*",
            CheckFileExists = true
        };

        if (Directory.Exists(Globals.BannersDir))
        {
            dlg.InitialDirectory = Globals.BannersDir;
        }

        if (dlg.ShowDialog() == true)
        {
            VenueLogoPath = dlg.FileName;
        }
    }

    [RelayCommand]
    private void ClearVenueLogo()
    {
        VenueLogoPath = string.Empty;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _settings.HostName = string.IsNullOrWhiteSpace(HostName) ? "Guest DJ" : HostName.Trim();
        _settings.EnableVenueBranding = EnableVenueBranding;
        _settings.VenueName = VenueName?.Trim() ?? string.Empty;
        _settings.VenueTagline = VenueTagline?.Trim() ?? string.Empty;
        _settings.VenueLogoPath = VenueLogoPath?.Trim() ?? string.Empty;
        _settings.VenueBrandColorHex = BrandColorPalette[Math.Clamp(VenueBrandColorIndex, 0, BrandColorPalette.Length - 1)];
        _settings.WelcomeTitle = string.IsNullOrWhiteSpace(WelcomeTitle) ? "DEAL OR NO DEAL" : WelcomeTitle.Trim();
        _settings.WelcomeSubtitle = WelcomeSubtitle?.Trim() ?? string.Empty;
        _settings.ShowPreGameBanner = ShowPreGameBanner;
        _settings.PreGameEditionBadge = string.IsNullOrWhiteSpace(PreGameEditionBadge)
            ? "💼 LIVE GAME SHOW EDITION"
            : PreGameEditionBadge.Trim();
        _settings.PreGameTopPrizeLabel = string.IsNullOrWhiteSpace(PreGameTopPrizeLabel) ? "TOP PRIZE" : PreGameTopPrizeLabel.Trim();
        _settings.PreGamePromoMessage = PreGamePromoMessage?.Trim() ?? string.Empty;
        _settings.ShowPreGameTopPrize = ShowPreGameTopPrize;
        _settings.ShowPreGameHosts = ShowPreGameHosts;
        _settings.ShowPreGameVenue = ShowPreGameVenue;
        _settings.AllowPhoneSignIn = AllowPhoneSignIn;
        _settings.CaseVisualStyle = (CaseVisualStyle)Math.Clamp(CaseVisualStyleIndex, 0, 1);
        _settings.BankerPersonality = (BankerPersonality)Math.Clamp(BankerPersonalityIndex, 0, 3);
        _settings.SuspenseRevealMode = SuspenseRevealMode;
        _settings.BadgeRemovalMode = (BadgeRemovalMode)Math.Clamp(BadgeRemovalModeIndex, 0, 1);
        _settings.BadgeAutoRemoveSeconds = Math.Clamp(Math.Round(BadgeAutoRemoveSeconds * 2.0) / 2.0, 0.5, 15.0);
        _settings.AllowSwapAtFinalTwo = AllowSwapAtFinalTwo;
        _settings.DramaticProveoutOffers = DramaticProveoutOffers;
        _settings.OfferRoundingStep = RoundingSteps[Math.Clamp(OfferRoundingIndex, 0, RoundingSteps.Length - 1)];
        _settings.AutoSaveInProgress = AutoSaveInProgress;
        _settings.EnableSoundEffects = EnableSoundEffects;
        _settings.EnableBackgroundMusic = EnableBackgroundMusic;
        _settings.SoundVolume = Math.Clamp(SoundVolume, 0.0, 1.0);
        _settings.RevealBackdropOpacity = Math.Clamp(RevealBackdropOpacity, 0.0, 0.95);
        _settings.ShowExpectedValueToHost = ShowExpectedValueToHost;
        _settings.AutoOpenAudienceDisplay = AutoOpenAudienceDisplay;
        _settings.WebCastPort = WebCastPort is >= 1024 and <= 65535 ? WebCastPort : 8088;
        _settings.AutoCheckForUpdates = AutoCheckForUpdates;
        _settings.UpdateManifestUrl = string.IsNullOrWhiteSpace(UpdateManifestUrl)
            ? AppUpdateService.DefaultDealOrNoDealManifestUrl
            : UpdateManifestUrl.Trim();

        _db.SaveSettings(_settings);
        _onSettingsApplied(_settings);
        _notify("Settings saved to database and applied live.");
    }

    [RelayCommand]
    private async Task CheckForUpdatesNowAsync()
    {
        if (_checkForUpdatesAsync != null)
        {
            await _checkForUpdatesAsync();
        }
    }

    [RelayCommand]
    private void RunSoundCheck() => SoundCheckLines = DealSoundService.DescribeCueSources();

    [RelayCommand]
    private void OpenDataFolder()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_db.DatabasePath);
            if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
            {
                Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
            }
        }
        catch { }
    }

    [RelayCommand]
    private void OpenAiDataFolder()
    {
        try
        {
            string? baseDir = Path.GetDirectoryName(_db.DatabasePath);
            string aiDir = !string.IsNullOrWhiteSpace(baseDir)
                ? Path.Combine(baseDir, "AiData")
                : Globals.AiDataDir;
            Directory.CreateDirectory(aiDir);
            Process.Start(new ProcessStartInfo { FileName = aiDir, UseShellExecute = true });
        }
        catch { }
    }
}

public partial class HelpViewModel : ObservableObject
{
    public ObservableCollection<HelpTopic> HelpTopics { get; } = [];

    [ObservableProperty]
    private HelpTopic? _selectedTopic;

    public HelpViewModel()
    {
        HelpTopics.Add(new HelpTopic
        {
            Title = "1. Quick Start for DJs & Hosts",
            AccentColor = "#F59E0B",
            Summary = "Run a complete live Deal or No Deal game in under 60 seconds — with total control over PowerPoint.",
            Content =
                "1. Connect Your Audience Display:\n" +
                "   • Click '📺 Audience Screen' in the top bar (or open the '📺 Monitors & Casting' tab) to project the 16:9 game board to any secondary monitor, projector, Chromecast, Miracast display, or Smart TV browser.\n\n" +
                "2. Pick or Draw Your Contestant & Start a Game:\n" +
                "   • Open '🎟️ Contestants' to enter applicant names manually or start the Phone Sign-Up Portal so guests scan a QR code on their phones, then click '🎲 SHUFFLE & DRAW WINNER' and '🚀 Send Winner to Game'!\n" +
                "   • Select any saved dollar board (e.g., Classic $1M TV Show, Mulligan's Game - 26 cases ($1 - $1000), Venue Jackpot $1,000, Bar & Pub Night $100, or Quick 16-Case Blitz) in the '🎮 Game Host' tab.\n" +
                "   • Enter or confirm the Contestant's Name (required before starting a new game; auto-capitalizes properly while preserving names like McLamb, DeaR, and O'Neal) and click '🚀 New Game' — Audience Monitors & Smart TVs launch the Opening Screen Animation + theme music (with Contestant Name, Top Prize, and '🎙️ HOSTED BY ...') and hold it on screen until you click '▶ Release Opening Screen (Show Board)', which smoothly fades out both the Opening Screen and theme music onto the live Game Board!\n\n" +
                "3. Run the Show & Take Winner Photos:\n" +
                "   • Step 1: Click the Case the contestant picks as their Personal Case.\n" +
                "   • Step 2: Click cases to open each round — each case plays a 4-second animated opening sequence and returns to the Game Board with that dollar badge highlighted in gold! Choose in Settings whether the badge auto-removes after X seconds (default 2.5s) OR stays lit until you remove it manually! (Optionally check '🎭 2-Step Suspense' to spotlight first, then click again or press REVEAL CASE.)\n" +
                "   • Step 3: At the end of each round, the Banker phone rings right after the final case's dollar badge clears from the board. Review or edit the suggested offer and click '💰 SHOW OFFER ON SCREEN'.\n" +
                "   • Step 4: Click '✅ DEAL' or '❌ NO DEAL' (hit '↩ Undo' anytime on a misclick!). If play reaches the Final Two cases, choosing Keep or Swap opens ONLY the contestant's chosen case first; once that reveal finishes, a button appears ('💼 Open Last Remaining Case #...') so you can open the leftover case for the crowd! When the game finishes, click '📸 Show Winner Photo Backdrop' (or '📸 Photo' on the TV Scene bar) to showcase the Winner's Name, Amount Won, and Host Name against the golden stage light-wall for photos!"
        });

        HelpTopics.Add(new HelpTopic
        {
            Title = "2. DJ Control Advantages Over PowerPoint",
            AccentColor = "#10B981",
            Summary = "Built specifically for live hosts who need flexibility, drama, and zero mid-show panic.",
            Content =
                "• Classic Metallic OR Pub Oak Briefcase Styles & Full Broadcast Audio Suite: Choose between sleek brushed-chrome TV briefcases (default) and rustic pub-oak briefcases (charred oak staves, iron bands & brass latches — with briefcase carry handles on Audience Monitors & BrowserCast, compact handle-free tiles on your Host Console, and zero barrel wording outside Settings)! Includes authentic TV show music & SFX across every phase: 30s Opening Theme, 'Pick Your Case' cue on Opening Screen release, looping Game Background Tension Music ('🎵 BGM' toggleable anytime), Case Open SFX, Banker Phone Ring, Deal Accepted & Winner celebration music, No Deal sting, and crowd groan audio on big-money eliminations & the DJ Soundboard!\n\n" +
                "• Host Peek Mode: Toggle '👁️ Host Peek' to secretly view every unopened case's dollar amount on your Host Console — NEVER revealed on the Audience Display!\n\n" +
                "• Full Undo Stack: Accidentally clicked Case #12 instead of Case #21? Press '↩ Undo' to step cleanly backward without breaking the board.\n\n" +
                "• Optional 2-Step Suspense & Auto/Manual Dollar-Badge Removal: Leave '🎭 2-Step Suspense' unchecked for instant 1-click case opening, or check it to spotlight 'OPENING CASE #14...' with a drumroll first. In Settings, choose whether opened dollar badges on the Prize Board auto-remove after X seconds (0.5s–15s) or stay lit in Manual mode until you click '✖ Remove Dollar Badge' (or click the highlighted dollar badge directly on your Prize Board)!\n\n" +
                "• Banker Overrides, Minimum-Case Floor, Cents ($00.00) Precision, Previous Offers Strip & Mulligan's Algorithm: Banker offers calculate to exact dollars and cents ($00.00) and are strictly floored so no AI offer, -10% nudge, manual override, or Proveout offer can ever drop below the lowest case remaining on the board! Audience Monitors and Smart TV BrowserCast (/board) display a chronological 'Previous Banker Offers' strip (RD 1, RD 2, ...) across the Live Game Board, Banker Calling, Banker Offer, Proveout, and Final Result screens (highlighting the highest offer in gold, accepted DEAL offers in green, and Proveout WHAT IF offers in purple). Selecting 'Mulligan's Game - 26 cases ($1 - $1000)' automatically and exclusively locks the game to Mulligan's calibrated 9-round Banker Algorithm.\n\n" +
                "• Venue Branding Suite (Logo, Name, Tagline & Brand Color): Configure your Venue Logo image (.png/.jpg/.webp), Venue Name, Venue Tagline/Sponsor line, and Brand Accent Color (including Irish/Pub Emerald) in Settings -> Venue Branding, or uncheck 'Enable Venue Branding' anytime for unbranded private events without deleting your saved venue assets.\n\n" +
                "• Pre-Game Announcement Banner (Audience Monitors Only): Before a game starts (or anytime via the '🎬 Pre-Game' TV Scene button), Audience Monitors and Smart TVs display a themed welcome banner showcasing your Host Name(s), Venue Logo & Name, live Top Prize, Edition Badge, promo message, and (when Phone Sign-In is active) the scannable QR code & 1-2-3 phone login steps — never shown on the Host screen.\n\n" +
                "• Toggleable TV Scene Switcher & Winner Photo Backdrop: Flip the TV between Auto, Pre-Game Banner, Contestant Draw, Live Board, Banker Ringing, Offer, Result, Photo Backdrop ('📸 Photo'), or Blackout. Clicking '⬛ Blackout ON' (or any active override) a second time immediately restores the previous screen!\n\n" +
                "• Physical Case Support: Click '📄 Cheat Sheet' to copy the shuffled Case # → Dollar Value list, or swap two cases manually before play begins.\n\n" +
                "• Proveout ('What If?') Mode & Dramatic Proveout Boost: After a contestant takes a DEAL, launch Proveout Mode to open remaining cases and display 'If you had said No Deal, your offer would have been $...' after each round — see Topic #7 for how the '🎭 Dramatic Proveout Boost' toggle works!"
        });

        HelpTopics.Add(new HelpTopic
        {
            Title = "3. Customizing & Saving Dollar Amounts",
            AccentColor = "#38BDF8",
            Summary = "Configure dollar boards once and reuse them across every venue night.",
            Content =
                "• Open the '💵 Prize Boards' tab to view, create, duplicate, or edit prize boards stored in SQLite (Data\\dealornodeal.db).\n\n" +
                "• Adjustable Board Sizes: Add or remove slots in pairs from 6 up to 26 cases (12, 16, 20, and 26 are ideal for bars and events).\n\n" +
                "• Non-Cash & Bar-Tab Prizes: Each slot supports both a numeric Dollar Amount (used by the Banker AI) and an optional Custom Label (e.g., 'Free Drink', 'Bar Tab', 'VIP Table').\n\n" +
                "• One-Click Top-Prize Scaling: Enter a new top prize (e.g., $250 or $500) and click 'Scale Board' to proportionally scale every slot instantly.\n\n" +
                "• Default Board Persistence: Click '⭐ Set as Default' so your preferred dollar amounts load automatically from game to game."
        });

        HelpTopics.Add(new HelpTopic
        {
            Title = "4. Multi-Monitor & Wireless Casting",
            AccentColor = "#A78BFA",
            Summary = "Connect multiple HDMI monitors, Miracast TVs, Chromecasts, or any Smart TV browser.",
            Content =
                "• Multiple Local Monitors: Check one or more monitors in '📺 Monitors & Casting' and click 'Project to Selected'. Use '🔍 Identify Monitors' to flash Monitor 1 / 2 / 3 overlays on every screen.\n\n" +
                "• Smart TV / Tablet BrowserCast: Start the built-in Web Cast Server (default port 8088, so it never conflicts with Lyracist on 8080). Scan the QR code or open http://<your-ip>:8088/board on any Smart TV, Fire TV, iPad, or second laptop browser for a crisp native fullscreen board!\n\n" +
                "• Chromecast: Click '🔎 Scan Network' to discover Google Cast TVs on your Wi-Fi/LAN and cast the live board directly.\n\n" +
                "• Miracast / Wireless HDMI: Click 'Open Windows Cast (Win+K)' to connect a Miracast receiver; once Windows extends to it, click 'Refresh Monitors' and project directly."
        });

        HelpTopics.Add(new HelpTopic
        {
            Title = "5. Saving, Resuming & Game History",
            AccentColor = "#EC4899",
            Summary = "Never lose a game mid-round and track every payout across your venue.",
            Content =
                "• Power-Failure & Crash Auto-Recovery: Every move is atomically flushed to disk (Data\\dealornodeal_recovery.json via FlushToDisk + SQLite PRAGMA synchronous=FULL). If power cuts out mid-game, relaunching Deal or No Deal automatically detects the interrupted game and offers a 1-click Restore right where you left off!\n\n" +
                "• Auto-Save & Manual Save: Every move automatically checkpoints to SQLite (when Auto-Save is enabled), and you can click '💾 Save Game' anytime.\n\n" +
                "• Resume Mid-Game: Open '🗂️ History & Saves', pick any In-Progress game, and click '▶ Resume / Load Game' to pick up on the exact round, cases, and offers where you left off.\n\n" +
                "• Beat The Banker Stats, CSV Export & Automatic AI Telemetry (Data\\AiData): Review every completed game's contestant, payout, highest Banker offer, play-by-play log, and export everything to CSV for venue accounting. In addition, every game automatically writes live round-by-round telemetry JSON to Data\\AiData as play progresses so Banker AI offers can be calibrated over time (automatically cleaning up files older than 30 days or once read by AI).\n\n" +
                "• Automatic Software Updates (maidonww.com): Deal or No Deal checks maidonww.com quietly on startup (failing silently if the venue has no internet) and lets you check anytime from Settings or the About tab. When a newer Package Version is published, you can view What's New and perform a 1-click SHA-256-verified silent upgrade while keeping all prize boards, saved games, and settings intact."
        });

        HelpTopics.Add(new HelpTopic
        {
            Title = "6. Contestant Draw & Phone QR Sign-Ups",
            AccentColor = "#F97316",
            Summary = "Let guests enter from their phones or add names manually, then randomly draw tonight's player on the big screen.",
            Content =
                "• Host Entry, Bulk Paste & 25-Name Test Generator: Open the '🎟️ Contestants' tab to type applicant names one-by-one (press Enter), click '📋 Bulk' to paste a list of names, or click '🧪 Add 25 Test Names' to populate 25 realistic random names for testing. All entries persist in SQLite (Data\\dealornodeal.db).\n\n" +
                "• Smartphone QR Sign-Up Portal (/apply): Click '📡 Start Phone Sign-Up Server' to generate a scannable QR code for http://<your-ip>:8088/apply. Guests on the venue Wi-Fi scan the code with their phone camera and submit their name straight into the draw pool! Duplicate submissions are filtered automatically, and you can uncheck '🔓 Accepting New Phone Entries Right Now' anytime before drawing.\n\n" +
                "• 5–10 Second 'Computer Thinking' Audience Light Show: When ready, click '🎲 SHUFFLE & DRAW WINNER' — for a randomized 5–10 seconds, Audience Monitors and Smart TVs display flashing marquee chase lights, tumbling stage props, a 3-slot rolling name drum, bouncing 8-channel analyzer bars, and live RNG telemetry before locking onto a cryptographically random winner!\n\n" +
                "• 1-Click Send to Game & Redraw: Click '🚀 Send Winner to Game & Open Host Console' to load the winner's name into the Host Console (marking them drawn so future rounds draw from the remaining players), or click '🔄 No-Show — Draw Again' if they stepped away."
        });

        HelpTopics.Add(new HelpTopic
        {
            Title = "7. Proveout Mode & 'Dramatic Proveout Boost'",
            AccentColor = "#F43F5E",
            Summary = "What the '🎭 Dramatic Proveout Boost' Settings toggle actually accomplishes — and why live TV hosts love it.",
            Content =
                "1. How Proveout ('What If?') Mode Works:\n" +
                "   • Once a contestant accepts '✅ DEAL!', their real payout is 100% locked in — nothing opened afterward changes what the venue pays.\n" +
                "   • Clicking '🎬 Start Proveout Mode (What If?)' lets you play out the remaining cases round-by-round to show the crowd 'If you had said No Deal, your offer would have been $...' before revealing what was inside the player's personal case.\n\n" +
                "2. What '🎭 Dramatic Proveout Boost' Accomplishes When Checked (ON):\n" +
                "   • Zero Cost to the Venue ($0.00 Risk): Real pre-Deal Banker offers are NEVER touched by this setting. It applies strictly to hypothetical 'What If?' offers AFTER a Deal has already been accepted.\n" +
                "   • Bigger Crowd Reactions & Hype for the Next Game (When Big Money Survives): If at least one major prize (>= 50% of Top Prize — e.g., $500, $750, or $1,000 on a $1,000 board) is still unopened during Proveout, the hypothetical 'What If?' offer is nudged +18% to +25% higher. Flashing a juiced offer on the TVs gets the whole bar gasping and laughing ('OHHH, LOOK WHAT YOU LEFT ON THE TABLE!') AND excites patrons watching from the barstools to play harder in the next game!\n" +
                "   • Built-In Believability Guardrail (90% of Average Cap): A boosted 'What If?' offer is strictly capped at 90% of the remaining cases' mathematical average (Expected Value) and 95% of the highest remaining case. For example, if $90 and $750 remain (average $420), a normal ~$305 offer boosts to a dramatic yet 100% mathematically believable ~$370 — so sharp players doing mental math will never suspect it was nudged.\n" +
                "   • Honest Celebration When Big Money Gets Eliminated: If the big prizes (< 50% of Top Prize left) have been knocked out, ZERO boost is applied — giving the player an honest low 'What If?' offer and a big 'YOU BEAT THE BANKER!' celebration.\n\n" +
                "3. What Happens When Unchecked (OFF):\n" +
                "   • Unchecking '🎭 Dramatic Proveout Boost' in Settings disables the post-Deal showmanship bump so Proveout 'What If?' offers use the exact same unboosted Banker formula as live rounds.\n" +
                "   • Note: In both modes, Data\\AiData marks Proveout rounds separately ('WHAT IF') so Proveout theatrics never skew real Banker AI calibration."
        });

        SelectedTopic = HelpTopics[0];
    }
}

public partial class AboutViewModel : ObservableObject
{
    private readonly Func<Task>? _checkForUpdatesAsync;

    [ObservableProperty]
    private bool _canCheckForUpdates = true;

    [ObservableProperty]
    private string _updateStatusText = string.Empty;

    public AboutViewModel(Func<Task>? checkForUpdatesAsync = null)
    {
        _checkForUpdatesAsync = checkForUpdatesAsync;
    }

    public string AppTitle => "Deal or No Deal — Host Edition";
    public string CompanyText => $"{Globals.CompanyName}  •  Created by {Globals.AuthorName}";
    public string VersionText
    {
        get
        {
            var asm = Assembly.GetExecutingAssembly();
            string buildVersion = AppUpdateService.GetCurrentBuildVersion(asm);
            string packageVersion = AppUpdateService.GetCurrentPackageVersion(asm);
            return !string.IsNullOrWhiteSpace(packageVersion)
                ? $"Version {buildVersion}  •  Package Version {packageVersion}"
                : $"Version {buildVersion}";
        }
    }
    public string CopyrightText => Globals.Copyright;
    public string DatabaseNotice =>
        "All prize board presets, custom dollar amounts, saved in-progress games, completed history, and venue settings are stored locally in Data\\dealornodeal.db (SQLite) inside the unified Lyracist suite directory — keeping your boards and history ready from show to show.";
    public string DescriptionText =>
        "A professional WPF + FluentUI live game-show hosting console built for DJs, KJs, pubs, and live event hosts as part of the Lyracist / PAROLE Software entertainment suite. Engineered to replace brittle PowerPoint decks with full SQLite prize-board persistence, lossless game saving & resuming, intelligent Banker AI with instant DJ overrides, multi-monitor projection, Chromecast, Miracast, and Smart TV BrowserCast.";

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        if (_checkForUpdatesAsync == null || !CanCheckForUpdates) return;
        CanCheckForUpdates = false;
        UpdateStatusText = "Checking maidonww.com for updates...";
        try
        {
            await _checkForUpdatesAsync();
        }
        finally
        {
            CanCheckForUpdates = true;
        }
    }
}

public partial class MainViewModel : ObservableObject
{
    private readonly DealDisplayManager _displayManager;
    private readonly DealSettings _settings;

    public GameHostViewModel GameHostVM { get; }
    public ContestantDrawViewModel ContestantDrawVM { get; }
    public PrizeBoardEditorViewModel PrizeBoardVM { get; }
    public DisplayCastViewModel DisplayCastVM { get; }
    public HistoryViewModel HistoryVM { get; }
    public SettingsViewModel SettingsVM { get; }
    public HelpViewModel HelpVM { get; }
    public AboutViewModel AboutVM { get; }

    [ObservableProperty]
    private object _currentView;

    [ObservableProperty]
    private string _activeTabTitle = "Live Game Host Console";

    [ObservableProperty]
    private string _statusNotification = "Ready — Select a prize board and launch your show!";

    [ObservableProperty]
    private bool _isAudienceDisplayOpen;

    [ObservableProperty]
    private bool _isHostTabActive = true;

    [ObservableProperty]
    private bool _isContestantsTabActive;

    [ObservableProperty]
    private bool _isPrizeTabActive;

    [ObservableProperty]
    private bool _isDisplayTabActive;

    [ObservableProperty]
    private bool _isHistoryTabActive;

    [ObservableProperty]
    private bool _isSettingsTabActive;

    [ObservableProperty]
    private bool _isHelpTabActive;

    [ObservableProperty]
    private bool _isAboutTabActive;

    public MainViewModel(
        DealDisplayManager displayManager,
        DealSettings settings,
        GameHostViewModel gameHostVM,
        ContestantDrawViewModel contestantDrawVM,
        PrizeBoardEditorViewModel prizeBoardVM,
        DisplayCastViewModel displayCastVM,
        HistoryViewModel historyVM,
        SettingsViewModel settingsVM,
        HelpViewModel helpVM,
        AboutViewModel aboutVM)
    {
        _displayManager = displayManager;
        _settings = settings;
        GameHostVM = gameHostVM;
        ContestantDrawVM = contestantDrawVM;
        PrizeBoardVM = prizeBoardVM;
        DisplayCastVM = displayCastVM;
        HistoryVM = historyVM;
        SettingsVM = settingsVM;
        HelpVM = helpVM;
        AboutVM = aboutVM;

        _currentView = GameHostVM;
        _displayManager.DisplayStateChanged += (_, _) =>
        {
            IsAudienceDisplayOpen = _displayManager.HasActiveLocalDisplays || _displayManager.IsWebCastRunning || _displayManager.IsChromecastActive;
        };
    }

    public void Notify(string message)
    {
        StatusNotification = $"{DateTime.Now:HH:mm:ss}  •  {message}";
    }

    [RelayCommand]
    private void ToggleAudienceDisplay()
    {
        if (_displayManager.HasActiveLocalDisplays)
        {
            _displayManager.CloseAllLocalDisplays();
            Notify("Closed local Audience Display screen(s).");
        }
        else
        {
            int opened = _displayManager.OpenSelectedMonitors(_settings.SelectedMonitorDeviceNames);
            Notify(opened > 0
                ? $"Audience Display opened on {opened} {(opened == 1 ? "monitor" : "monitors")}."
                : "No monitors detected.");
        }
    }

    [RelayCommand]
    public void NavigateToHost()
    {
        ClearActiveTabs();
        IsHostTabActive = true;
        ActiveTabTitle = "Live Game Host Console";
        CurrentView = GameHostVM;
    }

    [RelayCommand]
    public void NavigateToContestants()
    {
        ClearActiveTabs();
        IsContestantsTabActive = true;
        ActiveTabTitle = "Contestant Draw & Phone Sign-Up Portal";
        ContestantDrawVM.RefreshServerState();
        CurrentView = ContestantDrawVM;
    }

    [RelayCommand]
    private void NavigateToPrizes()
    {
        ClearActiveTabs();
        IsPrizeTabActive = true;
        ActiveTabTitle = "Prize Board & Dollar Amount Editor";
        CurrentView = PrizeBoardVM;
    }

    [RelayCommand]
    private void NavigateToDisplay()
    {
        ClearActiveTabs();
        IsDisplayTabActive = true;
        ActiveTabTitle = "Multi-Monitor Projection & Wireless Casting";
        DisplayCastVM.RefreshMonitors();
        CurrentView = DisplayCastVM;
    }

    [RelayCommand]
    private void NavigateToHistory()
    {
        ClearActiveTabs();
        IsHistoryTabActive = true;
        ActiveTabTitle = "Saved Games & Played History";
        HistoryVM.Refresh();
        CurrentView = HistoryVM;
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        ClearActiveTabs();
        IsSettingsTabActive = true;
        ActiveTabTitle = "DJ, Venue & Game Settings";
        SettingsVM.AllowPhoneSignIn = _settings.AllowPhoneSignIn;
        SettingsVM.CaseVisualStyleIndex = (int)_settings.CaseVisualStyle;
        SettingsVM.EnableVenueBranding = _settings.EnableVenueBranding;
        SettingsVM.VenueBrandColorIndex = SettingsViewModel.ResolveBrandColorIndex(_settings.VenueBrandColorHex);
        CurrentView = SettingsVM;
    }

    [RelayCommand]
    private void NavigateToHelp()
    {
        ClearActiveTabs();
        IsHelpTabActive = true;
        ActiveTabTitle = "DJ & Host Guide";
        CurrentView = HelpVM;
    }

    [RelayCommand]
    private void NavigateToAbout()
    {
        ClearActiveTabs();
        IsAboutTabActive = true;
        ActiveTabTitle = "About Deal or No Deal — Host Edition";
        CurrentView = AboutVM;
    }

    private void ClearActiveTabs()
    {
        IsHostTabActive = false;
        IsContestantsTabActive = false;
        IsPrizeTabActive = false;
        IsDisplayTabActive = false;
        IsHistoryTabActive = false;
        IsSettingsTabActive = false;
        IsHelpTabActive = false;
        IsAboutTabActive = false;
    }
}
