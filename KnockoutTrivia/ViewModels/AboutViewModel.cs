// Edited on Dec 3, 2026 @ 08:57:00 -> Display full 4-part version and Package Version on About page
using System;
using System.Linq;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;

namespace KnockoutTrivia.ViewModels;

public partial class AboutViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _appName = "Knockout Trivia";

    [ObservableProperty]
    private string _company = "PAROLE Software";

    [ObservableProperty]
    private string _author = "Dennis N. Maidon";

    [ObservableProperty]
    private string _version = "26.8.27.1";

    [ObservableProperty]
    private string _copyright = $"Copyright © {DateTime.UtcNow.Year} PAROLE Software - Licensed under GPL-3.0-or-later.";

    [ObservableProperty]
    private string _description = "A premium bar-friendly elimination game module and integral component of the professional Lyracist Suite. Features high-energy tournament elimination, shield token armor, 5-block streak meters, Scaryoke-style rotary Super Streak target wheels, multi-monitor audience projection, and 16:9 auto-scaling game-show presentation.";

    [ObservableProperty]
    private string _databaseNotice = "Fully compatible with the Lyracist Suite shared SQLite trivia database and category pack ecosystem, maintaining isolated game sessions, logs, and token tracking.";

    public AboutViewModel()
    {
        var asm = Assembly.GetExecutingAssembly();
        string buildVersion = asm.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version
            ?? asm.GetName().Version?.ToString()
            ?? "1.0.0.0";
        string? packageVersion = asm.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => string.Equals(a.Key, "PackageVersion", StringComparison.OrdinalIgnoreCase))?.Value;
        Version = !string.IsNullOrWhiteSpace(packageVersion)
            ? $"{buildVersion}  •  Package Version {packageVersion}"
            : buildVersion;
    }
}
