// Edited on Dec 5, 2026 @ 13:56:00 -> Animate smooth screen crossfade when Opening Screen is released by host
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using DealOrNoDeal.Services;
using DealOrNoDeal.ViewModels;
using Lyracist.Shared;

namespace DealOrNoDeal.Views;

public partial class AudienceWindow : Window, ICaptureSource
{
    private AudienceDisplayViewModel? _subscribedVm;

    public string MonitorDeviceName { get; set; } = string.Empty;

    public AudienceWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += OnWindowClosed;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_subscribedVm != null)
        {
            _subscribedVm.CaseRevealStarted -= OnCaseRevealStarted;
            _subscribedVm.CaseRevealCancelled -= OnCaseRevealCancelled;
            _subscribedVm.OpeningIntroStarted -= OnOpeningIntroStarted;
            _subscribedVm.OpeningIntroFadeOutStarted -= OnOpeningIntroFadeOutStarted;
            _subscribedVm.OpeningIntroCancelled -= OnOpeningIntroCancelled;
            _subscribedVm.PhotoBackdropActivated -= OnPhotoBackdropActivated;
            _subscribedVm = null;
        }

        if (e.NewValue is AudienceDisplayViewModel vm)
        {
            _subscribedVm = vm;
            _subscribedVm.CaseRevealStarted += OnCaseRevealStarted;
            _subscribedVm.CaseRevealCancelled += OnCaseRevealCancelled;
            _subscribedVm.OpeningIntroStarted += OnOpeningIntroStarted;
            _subscribedVm.OpeningIntroFadeOutStarted += OnOpeningIntroFadeOutStarted;
            _subscribedVm.OpeningIntroCancelled += OnOpeningIntroCancelled;
            _subscribedVm.PhotoBackdropActivated += OnPhotoBackdropActivated;
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        if (_subscribedVm != null)
        {
            _subscribedVm.CaseRevealStarted -= OnCaseRevealStarted;
            _subscribedVm.CaseRevealCancelled -= OnCaseRevealCancelled;
            _subscribedVm.OpeningIntroStarted -= OnOpeningIntroStarted;
            _subscribedVm.OpeningIntroFadeOutStarted -= OnOpeningIntroFadeOutStarted;
            _subscribedVm.OpeningIntroCancelled -= OnOpeningIntroCancelled;
            _subscribedVm.PhotoBackdropActivated -= OnPhotoBackdropActivated;
            _subscribedVm = null;
        }
        ClearAllRevealAnimations();
        ClearOpeningIntroAnimations();
        ClearPhotoBackdropAnimations();
    }

    private void OnOpeningIntroStarted(object? sender, EventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(PlayOpeningIntroAnimation);
            return;
        }

        PlayOpeningIntroAnimation();
    }

    private void OnOpeningIntroFadeOutStarted(object? sender, int fadeDurationMs)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(() => PlayOpeningIntroFadeOutAnimation(fadeDurationMs));
            return;
        }

        PlayOpeningIntroFadeOutAnimation(fadeDurationMs);
    }

    private void PlayOpeningIntroFadeOutAnimation(int fadeDurationMs)
    {
        double durSec = Math.Max(0.15, fadeDurationMs / 1000.0);
        var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };
        var fadeAnim = new DoubleAnimation(OpeningIntroOverlay.Opacity, 0.0, TimeSpan.FromSeconds(durSec))
        {
            EasingFunction = ease,
            FillBehavior = FillBehavior.HoldEnd
        };
        OpeningIntroOverlay.BeginAnimation(OpacityProperty, fadeAnim, HandoffBehavior.SnapshotAndReplace);
    }

    private void OnOpeningIntroCancelled(object? sender, EventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(ClearOpeningIntroAnimations);
            return;
        }

        ClearOpeningIntroAnimations();
    }

    private void ClearOpeningIntroAnimations()
    {
        OpeningIntroOverlay.BeginAnimation(OpacityProperty, null);
        OpeningBgScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        OpeningBgScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        OpeningPulseFlash.BeginAnimation(OpacityProperty, null);
        OpeningLogoScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        OpeningLogoScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        OpeningLogoTranslate.BeginAnimation(TranslateTransform.YProperty, null);
        OpeningSubtitlePill.BeginAnimation(OpacityProperty, null);
        OpeningSubtitleTranslate.BeginAnimation(TranslateTransform.YProperty, null);
        OpeningHostPill.BeginAnimation(OpacityProperty, null);
        OpeningHostTranslate.BeginAnimation(TranslateTransform.YProperty, null);
    }

    private void PlayOpeningIntroAnimation()
    {
        ClearOpeningIntroAnimations();

        OpeningIntroOverlay.Opacity = 1.0;
        OpeningBgScale.ScaleX = 1.0;
        OpeningBgScale.ScaleY = 1.0;
        OpeningPulseFlash.Opacity = 0.0;
        OpeningLogoScale.ScaleX = 1.0;
        OpeningLogoScale.ScaleY = 1.0;
        OpeningLogoTranslate.Y = 760.0;
        OpeningSubtitlePill.Opacity = 0.0;
        OpeningSubtitleTranslate.Y = 90.0;
        OpeningHostPill.Opacity = 0.0;
        OpeningHostTranslate.Y = 70.0;

        // 1. Logo banner flies up from bottom with PowerPoint Slide 1 bounce landing (0.00s -> 2.50s) and stays held!
        var bounce = new BounceEase { EasingMode = EasingMode.EaseOut, Bounces = 2, Bounciness = 2.3 };
        RunAnim(OpeningLogoTranslate, TranslateTransform.YProperty, 760.0, 0.0, 0.00, 2.50, bounce);

        // 2. Contestant & Top Prize pill + Host Name pill fade and float upward
        var easeOut = new CubicEase { EasingMode = EasingMode.EaseOut };
        RunAnim(OpeningSubtitlePill, OpacityProperty, 0.0, 1.0, 0.50, 1.00, easeOut);
        RunAnim(OpeningSubtitleTranslate, TranslateTransform.YProperty, 90.0, 0.0, 0.50, 1.00, easeOut);
        RunAnim(OpeningHostPill, OpacityProperty, 0.0, 1.0, 0.75, 0.95, easeOut);
        RunAnim(OpeningHostTranslate, TranslateTransform.YProperty, 70.0, 0.0, 0.75, 0.95, easeOut);

        // 3. Continuous gentle Ken Burns breathing zoom & logo presence while Opening Screen is held on Audience TV
        var bgLoopX = new DoubleAnimation(1.0, 1.20, TimeSpan.FromSeconds(12.0))
        {
            BeginTime = TimeSpan.FromSeconds(1.20),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        var bgLoopY = new DoubleAnimation(1.0, 1.20, TimeSpan.FromSeconds(12.0))
        {
            BeginTime = TimeSpan.FromSeconds(1.20),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        OpeningBgScale.BeginAnimation(ScaleTransform.ScaleXProperty, bgLoopX, HandoffBehavior.SnapshotAndReplace);
        OpeningBgScale.BeginAnimation(ScaleTransform.ScaleYProperty, bgLoopY, HandoffBehavior.SnapshotAndReplace);

        var logoBreathX = new DoubleAnimation(1.0, 1.06, TimeSpan.FromSeconds(6.0))
        {
            BeginTime = TimeSpan.FromSeconds(2.50),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        var logoBreathY = new DoubleAnimation(1.0, 1.06, TimeSpan.FromSeconds(6.0))
        {
            BeginTime = TimeSpan.FromSeconds(2.50),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        OpeningLogoScale.BeginAnimation(ScaleTransform.ScaleXProperty, logoBreathX, HandoffBehavior.SnapshotAndReplace);
        OpeningLogoScale.BeginAnimation(ScaleTransform.ScaleYProperty, logoBreathY, HandoffBehavior.SnapshotAndReplace);

        // 4. Studio spotlight pulse flash at musical climax (~4.8s), then soft ambient shimmer
        var pulseAnim = new DoubleAnimation
        {
            From = 0.0,
            To = 0.30,
            BeginTime = TimeSpan.FromSeconds(4.80),
            Duration = TimeSpan.FromSeconds(2.40),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        OpeningPulseFlash.BeginAnimation(OpacityProperty, pulseAnim, HandoffBehavior.SnapshotAndReplace);
    }

    private void OnPhotoBackdropActivated(object? sender, EventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(PlayPhotoBackdropAnimation);
            return;
        }

        PlayPhotoBackdropAnimation();
    }

    private void ClearPhotoBackdropAnimations()
    {
        PhotoBgScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        PhotoBgScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        PhotoLogoTranslate.BeginAnimation(TranslateTransform.YProperty, null);
        PhotoHeroCard.BeginAnimation(OpacityProperty, null);
        PhotoHeroScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        PhotoHeroScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        PhotoHostPill.BeginAnimation(OpacityProperty, null);
    }

    private void PlayPhotoBackdropAnimation()
    {
        ClearPhotoBackdropAnimations();

        PhotoBgScale.ScaleX = 1.0;
        PhotoBgScale.ScaleY = 1.0;
        PhotoLogoTranslate.Y = -180.0;
        PhotoHeroCard.Opacity = 0.0;
        PhotoHeroScale.ScaleX = 0.84;
        PhotoHeroScale.ScaleY = 0.84;
        PhotoHostPill.Opacity = 0.0;

        var bounce = new BounceEase { EasingMode = EasingMode.EaseOut, Bounces = 2, Bounciness = 2.4 };
        RunAnim(PhotoLogoTranslate, TranslateTransform.YProperty, -180.0, 0.0, 0.00, 1.15, bounce);

        var pop = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.28 };
        RunAnim(PhotoHeroCard, OpacityProperty, 0.0, 1.0, 0.20, 0.45, null);
        RunAnim(PhotoHeroScale, ScaleTransform.ScaleXProperty, 0.84, 1.0, 0.20, 0.55, pop);
        RunAnim(PhotoHeroScale, ScaleTransform.ScaleYProperty, 0.84, 1.0, 0.20, 0.55, pop);
        RunAnim(PhotoHostPill, OpacityProperty, 0.0, 1.0, 0.45, 0.55, new CubicEase { EasingMode = EasingMode.EaseOut });

        var bgLoopX = new DoubleAnimation(1.0, 1.16, TimeSpan.FromSeconds(14.0))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        var bgLoopY = new DoubleAnimation(1.0, 1.16, TimeSpan.FromSeconds(14.0))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        PhotoBgScale.BeginAnimation(ScaleTransform.ScaleXProperty, bgLoopX, HandoffBehavior.SnapshotAndReplace);
        PhotoBgScale.BeginAnimation(ScaleTransform.ScaleYProperty, bgLoopY, HandoffBehavior.SnapshotAndReplace);
    }

    private void OnCaseRevealStarted(object? sender, CaseRevealEventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(PlayBriefcaseOpenAnimation);
            return;
        }

        PlayBriefcaseOpenAnimation();
    }

    private void OnCaseRevealCancelled(object? sender, EventArgs e)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.InvokeAsync(ClearAllRevealAnimations);
            return;
        }

        ClearAllRevealAnimations();
    }

    private void ClearAllRevealAnimations()
    {
        CaseRevealOverlay.BeginAnimation(OpacityProperty, null);
        SpotlightHalo.BeginAnimation(OpacityProperty, null);
        HaloScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        HaloScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        BriefcaseScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        BriefcaseScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        BriefcaseTranslate.BeginAnimation(TranslateTransform.YProperty, null);

        LeftLatchTranslate.BeginAnimation(TranslateTransform.YProperty, null);
        RightLatchTranslate.BeginAnimation(TranslateTransform.YProperty, null);

        ClosedLidFront.BeginAnimation(OpacityProperty, null);
        ClosedLidScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        OpenLidInner.BeginAnimation(OpacityProperty, null);
        OpenLidScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        InteriorGlow.BeginAnimation(OpacityProperty, null);

        RevealCard.BeginAnimation(OpacityProperty, null);
        RevealCardScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        RevealCardScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        RevealCardTranslate.BeginAnimation(TranslateTransform.YProperty, null);

        MoodBanner.BeginAnimation(OpacityProperty, null);
        MoodBannerScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        MoodBannerScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
    }

    private void PlayBriefcaseOpenAnimation()
    {
        // Synchronously strip every prior HoldEnd animation clock so Case #2..#26 never inherit Case #1's Opacity=0 end state
        ClearAllRevealAnimations();

        // Set crisp t=0 baseline values
        CaseRevealOverlay.Opacity = 1.0;
        SpotlightHalo.Opacity = 0.0;
        HaloScale.ScaleX = 0.35;
        HaloScale.ScaleY = 0.35;

        BriefcaseScale.ScaleX = 0.32;
        BriefcaseScale.ScaleY = 0.32;
        BriefcaseTranslate.Y = 52;

        LeftLatchTranslate.Y = 0;
        RightLatchTranslate.Y = 0;

        ClosedLidFront.Opacity = 1.0;
        ClosedLidScale.ScaleY = 1.0;

        OpenLidInner.Opacity = 0.0;
        OpenLidScale.ScaleY = 0.02;

        InteriorGlow.Opacity = 0.0;

        RevealCard.Opacity = 0.0;
        RevealCardScale.ScaleX = 0.56;
        RevealCardScale.ScaleY = 0.56;
        RevealCardTranslate.Y = 96;

        MoodBanner.Opacity = 0.0;
        MoodBannerScale.ScaleX = 0.72;
        MoodBannerScale.ScaleY = 0.72;

        // 1. Briefcase springs into center stage (0.00s -> 0.45s)
        var zoomEase = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.32 };
        RunAnim(BriefcaseScale, ScaleTransform.ScaleXProperty, 0.32, 1.0, 0.00, 0.45, zoomEase);
        RunAnim(BriefcaseScale, ScaleTransform.ScaleYProperty, 0.32, 1.0, 0.00, 0.45, zoomEase);
        RunAnim(BriefcaseTranslate, TranslateTransform.YProperty, 52, 0, 0.00, 0.45, new CubicEase { EasingMode = EasingMode.EaseOut });

        // Spotlight halo blooms behind case
        RunAnim(SpotlightHalo, OpacityProperty, 0.0, 0.90, 0.10, 0.65, new CubicEase { EasingMode = EasingMode.EaseOut });
        RunAnim(HaloScale, ScaleTransform.ScaleXProperty, 0.35, 1.28, 0.10, 0.90, new CubicEase { EasingMode = EasingMode.EaseOut });
        RunAnim(HaloScale, ScaleTransform.ScaleYProperty, 0.35, 1.28, 0.10, 0.90, new CubicEase { EasingMode = EasingMode.EaseOut });

        // 2. Twin golden latches pop up (0.28s & 0.38s)
        var latchEase = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 };
        RunAnim(LeftLatchTranslate, TranslateTransform.YProperty, 0, -16, 0.28, 0.18, latchEase);
        RunAnim(RightLatchTranslate, TranslateTransform.YProperty, 0, -16, 0.38, 0.18, latchEase);

        // 3. Front closed aluminum lid swings upward to 90 deg (0.48s -> 0.78s)
        RunAnim(ClosedLidScale, ScaleTransform.ScaleYProperty, 1.0, 0.02, 0.48, 0.30, new CubicEase { EasingMode = EasingMode.EaseIn });
        RunAnim(ClosedLidFront, OpacityProperty, 1.0, 0.0, 0.74, 0.06, null);

        // 4. Inner open lid swings open past 90 deg (0.76s -> 1.12s)
        RunAnim(OpenLidInner, OpacityProperty, 0.0, 1.0, 0.75, 0.05, null);
        RunAnim(OpenLidScale, ScaleTransform.ScaleYProperty, 0.02, 1.0, 0.76, 0.36, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 });

        // Interior golden light beam ignites
        RunAnim(InteriorGlow, OpacityProperty, 0.0, 1.0, 0.72, 0.38, new CubicEase { EasingMode = EasingMode.EaseOut });

        // 5. Dollar Value Placard rises dramatically out of the velvet interior (0.78s -> 1.24s)
        var cardEase = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.38 };
        RunAnim(RevealCard, OpacityProperty, 0.0, 1.0, 0.78, 0.22, null);
        RunAnim(RevealCardScale, ScaleTransform.ScaleXProperty, 0.56, 1.0, 0.78, 0.46, cardEase);
        RunAnim(RevealCardScale, ScaleTransform.ScaleYProperty, 0.56, 1.0, 0.78, 0.46, cardEase);
        RunAnim(RevealCardTranslate, TranslateTransform.YProperty, 96, -24, 0.78, 0.46, cardEase);

        // 6. Crowd Reaction Mood Banner pops in below case (1.00s -> 1.34s)
        var moodEase = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };
        RunAnim(MoodBanner, OpacityProperty, 0.0, 1.0, 1.00, 0.22, null);
        RunAnim(MoodBannerScale, ScaleTransform.ScaleXProperty, 0.72, 1.0, 1.00, 0.34, moodEase);
        RunAnim(MoodBannerScale, ScaleTransform.ScaleYProperty, 0.72, 1.0, 1.00, 0.34, moodEase);

        // 7. Full-brightness hold (~2.4s) then smooth fade-out handoff back to board / Banker Calling (3.65s -> 4.05s)
        RunAnim(CaseRevealOverlay, OpacityProperty, 1.0, 0.0, 3.65, 0.40, new CubicEase { EasingMode = EasingMode.EaseIn });
    }

    private static void RunAnim(
        IAnimatable target,
        DependencyProperty property,
        double from,
        double to,
        double beginSec,
        double durationSec,
        IEasingFunction? easing)
    {
        var anim = new DoubleAnimation
        {
            From = from,
            To = to,
            BeginTime = TimeSpan.FromSeconds(beginSec),
            Duration = TimeSpan.FromSeconds(durationSec),
            EasingFunction = easing
        };
        target.BeginAnimation(property, anim, HandoffBehavior.SnapshotAndReplace);
    }

    public BitmapSource CaptureBitmap()
    {
        double width = ActualWidth;
        double height = ActualHeight;

        if (width <= 0) width = 1920;
        if (height <= 0) height = 1080;

        var rtb = new RenderTargetBitmap(
            (int)width,
            (int)height,
            96,
            96,
            PixelFormats.Pbgra32);

        rtb.Render(this);
        return rtb;
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11)
        {
            ToggleFullscreen();
        }
        else if (e.Key == Key.Escape && WindowState == WindowState.Maximized)
        {
            // Esc only leaves fullscreen; it never closes the live display (use the close button).
            WindowState = WindowState.Normal;
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnToggleFullscreenClick(object sender, RoutedEventArgs e) => ToggleFullscreen();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void ToggleFullscreen()
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
        }
        else
        {
            WindowState = WindowState.Maximized;
        }
    }
}
