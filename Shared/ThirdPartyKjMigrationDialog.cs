// Edited on Nov 29, 2026 -> Fix OpenKJ schema, play-count totals, source dates, karaoke-only catalog, placeholder names, error reporting, background analyze/import
// Created on Nov 29, 2026 @ 07:24:00 -> Shared WPF 3rd-Party KJ Software Migration Wizard Dialog & Importer for Lyracist, KSRotation, and LyracistDbEditor
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using Lyracist.Data;
using Lyracist.Data.Models;
using Lyracist.Data.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using Color = System.Windows.Media.Color;
using ComboBox = System.Windows.Controls.ComboBox;
using Control = System.Windows.Controls.Control;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using ListBox = System.Windows.Controls.ListBox;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;

namespace Lyracist.Shared
{
    public static class ThirdPartyKjMigrationDialog
    {
        public static void ShowMigrationDialog(Window? owner, string defaultVenue = "", Action? onImportCompleted = null)
        {
            var win = new Window
            {
                Title = "📥 3rd-Party KJ Software Migration Importer (OpenKJ / Karma / CompuHost / Siglos / PCDJ / Karafun)",
                Width = 760,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                Owner = owner,
                Topmost = true,
                ShowInTaskbar = false,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                Foreground = Brushes.White
            };

            var root = new StackPanel { Margin = new Thickness(20) };

            root.Children.Add(new TextBlock
            {
                Text = "📥 Migrate Singers, History & Song Catalog from 3rd-Party KJ Software",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                Margin = new Thickness(0, 0, 0, 4)
            });

            root.Children.Add(new TextBlock
            {
                Text = "Import singer profiles, song performance history (including key changes and play counts), and song libraries from OpenKJ, Karaosoft Karma, CompuHost, Siglos Karaoke Professional, PCDJ LYRX / DEX 3 / VirtualDJ, Karafun, or CSV/TSV/JSON files.",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14)
            });

            // Row 1: Source Format & Default Venue
            var topGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var spFormat = new StackPanel();
            spFormat.Children.Add(new TextBlock { Text = "Source KJ Application / File Format:", Foreground = Brushes.White, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            var cbFormat = CreateComboBox(34);
            cbFormat.Items.Add("Auto-Detect Format (Recommended)");
            cbFormat.Items.Add("OpenKJ SQLite Database (openkj.sqlite / .db)");
            cbFormat.Items.Add("Siglos Karaoke Professional Database (siglos.db / .sqlite)");
            cbFormat.Items.Add("Karaosoft Karma Export (.xml / .csv / .txt / .karmadb)");
            cbFormat.Items.Add("CompuHost Singer / History / Catalog Export (.csv / .txt / .tsv)");
            cbFormat.Items.Add("PCDJ LYRX / DEX 3 / VirtualDJ XML (database.xml)");
            cbFormat.Items.Add("Karafun Playlist / History Export (.csv / .m3u / .m3u8)");
            cbFormat.Items.Add("Generic CSV / TSV / JSON Singer & Song File");
            cbFormat.SelectedIndex = 0;
            spFormat.Children.Add(cbFormat);
            Grid.SetColumn(spFormat, 0);
            topGrid.Children.Add(spFormat);

            var spVenue = new StackPanel();
            spVenue.Children.Add(new TextBlock { Text = "Default Venue Tag for Imported Singers (Optional):", Foreground = Brushes.White, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            var tbVenue = CreateTextBox(defaultVenue, 34);
            spVenue.Children.Add(tbVenue);
            Grid.SetColumn(spVenue, 2);
            topGrid.Children.Add(spVenue);

            root.Children.Add(topGrid);

            // Row 2: Source File Picker
            root.Children.Add(new TextBlock { Text = "Migration Source File:", Foreground = Brushes.White, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
            var fileGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var tbFilePath = CreateTextBox(string.Empty, 34);
            Grid.SetColumn(tbFilePath, 0);
            fileGrid.Children.Add(tbFilePath);

            var btnBrowse = CreateButton("📂 Browse...", 115, 34, Color.FromRgb(2, 132, 199), Color.FromRgb(56, 189, 248));
            Grid.SetColumn(btnBrowse, 2);
            fileGrid.Children.Add(btnBrowse);

            var btnAnalyze = CreateButton("🔍 Analyze File", 125, 34, Color.FromRgb(124, 58, 237), Color.FromRgb(167, 139, 250));
            Grid.SetColumn(btnAnalyze, 4);
            fileGrid.Children.Add(btnAnalyze);

            root.Children.Add(fileGrid);

            // Row 3: Import Checkboxes
            var optionsBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(22, 31, 56)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 12)
            };
            var optionsPanel = new StackPanel();

            var chkSingers = new CheckBox
            {
                Content = "Import Singers & Song Performance History (with Key changes & play counts into Data/singers.db)",
                IsChecked = true,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 6)
            };
            var chkSingleWord = new CheckBox
            {
                Content = "Preserve single-word stage names from migrated database (flag as Distinct Single Name)",
                IsChecked = true,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 6)
            };
            var chkSongs = new CheckBox
            {
                Content = "Import Song Catalog Entries (into Data/lyracist.db & FTS5 search index)",
                IsChecked = true,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 6)
            };
            var chkExistingFilesOnly = new CheckBox
            {
                Content = "Only import catalog songs whose media files currently exist on disk (prevents broken/orphaned paths)",
                IsChecked = true,
                Foreground = Brushes.White
            };

            optionsPanel.Children.Add(chkSingers);
            optionsPanel.Children.Add(chkSingleWord);
            optionsPanel.Children.Add(chkSongs);
            optionsPanel.Children.Add(chkExistingFilesOnly);
            optionsBorder.Child = optionsPanel;
            root.Children.Add(optionsBorder);

            // Row 4: Preview Summary & List
            var lblSummary = new TextBlock
            {
                Text = "Select a 3rd-party KJ database or export file above and click 'Analyze File' to preview discovered singers, history, and tracks.",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(56, 189, 248)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            };
            root.Children.Add(lblSummary);

            var lbPreview = new ListBox
            {
                Height = 165,
                Background = new SolidColorBrush(Color.FromRgb(11, 17, 32)),
                Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                BorderThickness = new Thickness(1),
                FontSize = 11.5,
                Margin = new Thickness(0, 0, 0, 14)
            };
            root.Children.Add(lbPreview);

            // Row 5: Bottom Action Buttons
            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var btnClose = CreateButton("Close", 100, 36, Color.FromRgb(51, 65, 85), Color.FromRgb(100, 116, 139));
            btnClose.Margin = new Thickness(0, 0, 12, 0);
            btnClose.Click += (_, _) => win.Close();

            var btnImport = CreateButton("📥 Execute Import", 190, 36, Color.FromRgb(16, 185, 129), Color.FromRgb(52, 211, 153));
            btnImport.IsEnabled = false;

            KjMigrationPreview? currentPreview = null;

            bool isBusy = false;

            void SetBusy(bool busy)
            {
                isBusy = busy;
                foreach (var control in new UIElement[] { cbFormat, tbVenue, tbFilePath, btnBrowse, btnAnalyze, btnClose, optionsBorder })
                {
                    control.IsEnabled = !busy;
                }
                if (busy) btnImport.IsEnabled = false;
                win.Cursor = busy ? System.Windows.Input.Cursors.Wait : null;
            }

            void DiscardPreview()
            {
                currentPreview = null;
                btnImport.IsEnabled = false;
            }

            // A preview only applies to the file and format it was built from.
            tbFilePath.TextChanged += (_, _) => DiscardPreview();
            cbFormat.SelectionChanged += (_, _) => DiscardPreview();
            win.Closing += (_, e) => e.Cancel = isBusy;

            async Task RunAnalysisAsync()
            {
                if (isBusy) return;

                string path = tbFilePath.Text.Trim();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    MessageBox.Show(win, "Please select an existing 3rd-party KJ file to analyze.", "File Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var fmt = (KjMigrationSourceFormat)Math.Clamp(cbFormat.SelectedIndex, 0, 7);
                DiscardPreview();
                SetBusy(true);
                lblSummary.Text = "⏳ Analyzing file...";

                try
                {
                    var preview = await Task.Run(() => ThirdPartyKjMigrationImporter.AnalyzeFile(path, fmt));
                    currentPreview = preview;
                    lblSummary.Text = preview.SummaryText;

                    lbPreview.Items.Clear();
                    foreach (string w in preview.Warnings)
                    {
                        lbPreview.Items.Add($"⚠️ {w}");
                    }

                    foreach (var h in preview.SingerHistoryRecords.Take(100))
                    {
                        string keyBadge = (!string.IsNullOrWhiteSpace(h.Key) && h.Key != "0") ? $" [Key: {h.Key}]" : string.Empty;
                        string countBadge = h.TimesPerformed > 1 ? $" ({h.TimesPerformed}x)" : string.Empty;
                        lbPreview.Items.Add($"🎤 {h.SingerName} — {h.SongTitle} ({h.Artist}){keyBadge}{countBadge}");
                    }

                    foreach (var s in preview.CatalogSongs.Take(100))
                    {
                        lbPreview.Items.Add($"🎵 [{s.KaraokeType}] {s.Artist} — {s.Title}  ({s.FilePath})");
                    }

                    if (preview.SingerHistoryRecords.Count == 0 && preview.CatalogSongs.Count == 0)
                    {
                        foreach (string s in preview.DistinctSingers.Take(100))
                        {
                            lbPreview.Items.Add($"👤 Singer: {s}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    lblSummary.Text = "Analysis failed.";
                    MessageBox.Show(win, $"Failed to analyze file: {ex.Message}", "Analysis Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    SetBusy(false);
                    btnImport.IsEnabled = currentPreview != null &&
                                          (currentPreview.DistinctSingers.Count > 0 ||
                                           currentPreview.SingerHistoryRecords.Count > 0 ||
                                           currentPreview.CatalogSongs.Count > 0);
                }
            }

            btnBrowse.Click += async (_, _) =>
            {
                var dlg = new OpenFileDialog
                {
                    Title = "Select 3rd-Party KJ Database or Export File (OpenKJ, Karma, CompuHost, Siglos, PCDJ, Karafun, CSV)",
                    Filter = "All Supported KJ Files (*.sqlite;*.db;*.xml;*.csv;*.tsv;*.txt;*.json;*.karmadb;*.m3u;*.m3u8)|*.sqlite;*.db;*.xml;*.csv;*.tsv;*.txt;*.json;*.karmadb;*.m3u;*.m3u8|SQLite Databases (*.sqlite;*.db)|*.sqlite;*.db|XML / PCDJ / Karma Databases (*.xml;*.karmadb)|*.xml;*.karmadb|CSV / TSV / Text Exports (*.csv;*.tsv;*.txt)|*.csv;*.tsv;*.txt|Playlists (*.m3u;*.m3u8)|*.m3u;*.m3u8|All Files (*.*)|*.*"
                };

                if (dlg.ShowDialog(win) == true)
                {
                    tbFilePath.Text = dlg.FileName;
                    await RunAnalysisAsync();
                }
            };

            btnAnalyze.Click += async (_, _) => await RunAnalysisAsync();

            btnImport.Click += async (_, _) =>
            {
                var preview = currentPreview;
                if (preview == null || isBusy) return;

                var options = new KjMigrationImportOptions
                {
                    ImportSingersAndHistory = chkSingers.IsChecked == true,
                    AllowSingleWordSingerNames = chkSingleWord.IsChecked == true,
                    ImportCatalogSongs = chkSongs.IsChecked == true,
                    OnlyImportExistingSongFilesOnDisk = chkExistingFilesOnly.IsChecked == true,
                    DefaultVenueName = tbVenue.Text.Trim()
                };

                SetBusy(true);
                lblSummary.Text = "⏳ Importing... please wait.";

                try
                {
                    var importResult = await Task.Run(() => ThirdPartyKjMigrationImporter.ExecuteImport(preview, options));
                    bool failed = importResult.Errors.Count > 0;
                    lblSummary.Text = (failed ? "⚠️ " : "✅ ") + importResult.SummaryText;

                    foreach (string err in importResult.Errors)
                    {
                        lbPreview.Items.Insert(0, $"❌ {err}");
                    }

                    onImportCompleted?.Invoke();

                    string message = failed
                        ? importResult.SummaryText + Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, importResult.Errors)
                        : importResult.SummaryText;
                    MessageBox.Show(win, message,
                        failed ? "3rd-Party KJ Migration Finished With Errors" : "3rd-Party KJ Migration Complete",
                        MessageBoxButton.OK,
                        failed ? MessageBoxImage.Warning : MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    lblSummary.Text = "Import failed.";
                    MessageBox.Show(win, $"Import failed: {ex.Message}", "Import Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    SetBusy(false);
                    btnImport.IsEnabled = currentPreview != null;
                }
            };

            btnRow.Children.Add(btnClose);
            btnRow.Children.Add(btnImport);
            root.Children.Add(btnRow);

            win.Content = root;
            win.Loaded += (_, _) =>
            {
                win.Topmost = true;
                win.Activate();
            };
            win.ShowDialog();
        }

        private static TextBox CreateTextBox(string initialText, double height)
        {
            return new TextBox
            {
                Text = initialText ?? string.Empty,
                Height = height,
                Padding = new Thickness(8, 4, 8, 4),
                VerticalContentAlignment = VerticalAlignment.Center,
                Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                Foreground = Brushes.White,
                CaretBrush = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                BorderThickness = new Thickness(1.5),
                FontSize = 12.5
            };
        }

        private static ComboBox CreateComboBox(double height)
        {
            var cb = new ComboBox
            {
                Height = height,
                Padding = new Thickness(8, 3, 8, 3),
                VerticalContentAlignment = VerticalAlignment.Center,
                Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                BorderThickness = new Thickness(1.5),
                FontSize = 12.5
            };

            var itemStyle = new Style(typeof(ComboBoxItem));
            itemStyle.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(30, 41, 59))));
            itemStyle.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 5, 8, 5)));
            cb.ItemContainerStyle = itemStyle;
            return cb;
        }

        private static Button CreateButton(string text, double width, double height, Color bg, Color border)
        {
            return new Button
            {
                Content = text,
                Width = width,
                Height = height,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Background = new SolidColorBrush(bg),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(border),
                BorderThickness = new Thickness(1.5)
            };
        }
    }
}

namespace Lyracist.Data.Services
{
    using Lyracist.Shared;
    public enum KjMigrationSourceFormat
    {
        AutoDetect = 0,
        OpenKjSqlite = 1,
        SiglosSqlite = 2,
        KarmaExport = 3,
        CompuHostExport = 4,
        PcdjVirtualDjXml = 5,
        KarafunExport = 6,
        GenericCsvTsvJson = 7
    }

    public sealed class MigratedSingerHistoryRecord
    {
        public string SingerName { get; set; } = string.Empty;
        public string SongTitle { get; set; } = string.Empty;
        public string Artist { get; set; } = string.Empty;
        public string Key { get; set; } = "0";
        public int TimesPerformed { get; set; } = 1;
        public string Venue { get; set; } = string.Empty;
        public DateTime? LastPerformedUtc { get; set; }
        public string SourceFilePath { get; set; } = string.Empty;

        /// <summary>
        /// True for saved-song or queue entries: they describe a song on a singer's list, not a performance,
        /// so they never add to the play count.
        /// </summary>
        public bool IsSavedListEntry { get; set; }
    }

    public sealed class MigratedCatalogSongRecord
    {
        public string Title { get; set; } = string.Empty;
        public string Artist { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public string Tags { get; set; } = string.Empty;
        public double DurationSeconds { get; set; }
        public bool IsKaraoke { get; set; } = true;
        public string KaraokeType { get; set; } = "ZIPCDG";
    }

    public sealed class KjMigrationPreview
    {
        public string SourceFilePath { get; set; } = string.Empty;
        public KjMigrationSourceFormat DetectedFormat { get; set; }
        public string DetectedFormatName { get; set; } = string.Empty;
        public List<string> DistinctSingers { get; set; } = [];
        public List<MigratedSingerHistoryRecord> SingerHistoryRecords { get; set; } = [];
        public List<MigratedCatalogSongRecord> CatalogSongs { get; set; } = [];
        public List<string> Warnings { get; set; } = [];
        public int SkippedNonKaraokeSongs { get; set; }

        public string SummaryText =>
            $"Detected: {DetectedFormatName} | Singers: {DistinctSingers.Count:N0} | History Songs: {SingerHistoryRecords.Count:N0} | Catalog Tracks: {CatalogSongs.Count:N0}";
    }

    public sealed class KjMigrationImportOptions
    {
        public bool ImportSingersAndHistory { get; set; } = true;
        public bool ImportCatalogSongs { get; set; } = true;
        public bool AllowSingleWordSingerNames { get; set; } = true;
        public bool OnlyImportExistingSongFilesOnDisk { get; set; } = true;
        public string DefaultVenueName { get; set; } = string.Empty;
    }

    public sealed class KjMigrationImportResult
    {
        public int SingersAddedOrUpdated { get; set; }
        public int HistoryEntriesAdded { get; set; }
        public int HistoryEntriesMerged { get; set; }
        public int CatalogSongsAdded { get; set; }
        public int CatalogSongsSkippedExistingOrMissing { get; set; }
        public List<string> Errors { get; set; } = [];

        public string SummaryText =>
            $"Imported {SingersAddedOrUpdated:N0} singer(s), {HistoryEntriesAdded:N0} new history song(s) (+{HistoryEntriesMerged:N0} merged), and {CatalogSongsAdded:N0} catalog track(s) ({CatalogSongsSkippedExistingOrMissing:N0} skipped).";
    }

    /// <summary>
    /// Parses and imports singer databases, singer song history (including key changes and play counts),
    /// and karaoke song catalogs from 3rd-party KJ applications:
    /// OpenKJ (.sqlite/.db), Siglos Karaoke Professional (.db/.sqlite), Karaosoft Karma (.xml/.csv/.txt/.karmadb),
    /// CompuHost (.csv/.txt/.tsv/.sqlite), PCDJ LYRX / DEX 3 / VirtualDJ (database.xml), Karafun (.csv/.m3u/.m3u8),
    /// and generic CSV/TSV/JSON files.
    /// </summary>
    public static class ThirdPartyKjMigrationImporter
    {
        private static readonly string[] KaraokeHints = ["karaoke", "instrumental", "singalong", "sing-along", "backing track"];
        private static readonly string[] VideoExtensions = [".mp4", ".mkv", ".avi", ".webm", ".mov", ".wmv", ".mpg", ".mpeg"];
        private static readonly string[] AudioExtensions = [".mp3", ".wav", ".flac", ".m4a", ".ogg", ".aac", ".wma"];

        public static KjMigrationPreview AnalyzeFile(string filePath, KjMigrationSourceFormat requestedFormat = KjMigrationSourceFormat.AutoDetect)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path is required.", nameof(filePath));
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Migration source file was not found.", filePath);

            var preview = new KjMigrationPreview
            {
                SourceFilePath = filePath
            };

            KjMigrationSourceFormat format = requestedFormat == KjMigrationSourceFormat.AutoDetect
                ? DetectFileFormat(filePath)
                : requestedFormat;

            preview.DetectedFormat = format;
            preview.DetectedFormatName = GetFriendlyFormatName(format);

            switch (format)
            {
                case KjMigrationSourceFormat.OpenKjSqlite:
                    ParseSqliteDatabase(filePath, preview, preferSiglos: false);
                    break;
                case KjMigrationSourceFormat.SiglosSqlite:
                    ParseSqliteDatabase(filePath, preview, preferSiglos: true);
                    break;
                case KjMigrationSourceFormat.PcdjVirtualDjXml:
                    ParsePcdjVirtualDjXml(filePath, preview);
                    break;
                case KjMigrationSourceFormat.KarmaExport:
                    ParseKarmaFile(filePath, preview);
                    break;
                case KjMigrationSourceFormat.CompuHostExport:
                    ParseCompuHostFile(filePath, preview);
                    break;
                case KjMigrationSourceFormat.KarafunExport:
                    ParseKarafunFile(filePath, preview);
                    break;
                default:
                    ParseGenericDelimitedOrJsonFile(filePath, preview);
                    break;
            }

            FinalizePreviewSingers(preview);
            return preview;
        }

        public static string GetFriendlyFormatName(KjMigrationSourceFormat format) => format switch
        {
            KjMigrationSourceFormat.OpenKjSqlite => "OpenKJ SQLite Database",
            KjMigrationSourceFormat.SiglosSqlite => "Siglos Karaoke Professional Database",
            KjMigrationSourceFormat.KarmaExport => "Karaosoft Karma Export",
            KjMigrationSourceFormat.CompuHostExport => "CompuHost Singer / Song Export",
            KjMigrationSourceFormat.PcdjVirtualDjXml => "PCDJ LYRX / DEX 3 / VirtualDJ XML",
            KjMigrationSourceFormat.KarafunExport => "Karafun Playlist / History Export",
            KjMigrationSourceFormat.GenericCsvTsvJson => "CSV / TSV / JSON Singer & Song Export",
            _ => "Auto-Detected KJ Format"
        };

        public static KjMigrationSourceFormat DetectFileFormat(string filePath)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();

            if (IsSqliteFile(filePath))
            {
                var tables = GetSqliteTableNames(filePath);
                if (tables.Any(t => t.Equals("regularsingers", StringComparison.OrdinalIgnoreCase) ||
                                    t.Equals("regularsongs", StringComparison.OrdinalIgnoreCase) ||
                                    t.Equals("dbsongs", StringComparison.OrdinalIgnoreCase) ||
                                    t.Equals("historysingers", StringComparison.OrdinalIgnoreCase)))
                {
                    return KjMigrationSourceFormat.OpenKjSqlite;
                }

                if (tables.Any(t => t.Equals("singers", StringComparison.OrdinalIgnoreCase) ||
                                    t.Equals("history", StringComparison.OrdinalIgnoreCase) ||
                                    t.Equals("songlist", StringComparison.OrdinalIgnoreCase)))
                {
                    return KjMigrationSourceFormat.SiglosSqlite;
                }

                return KjMigrationSourceFormat.OpenKjSqlite;
            }

            if (ext is ".m3u" or ".m3u8")
            {
                return KjMigrationSourceFormat.KarafunExport;
            }

            string head = ReadFileHead(filePath, 4096);
            string trimmedHead = head.TrimStart();

            if (trimmedHead.StartsWith("<", StringComparison.Ordinal))
            {
                if (trimmedHead.Contains("<VirtualDJ_Database", StringComparison.OrdinalIgnoreCase) ||
                    trimmedHead.Contains("<Song FilePath=", StringComparison.OrdinalIgnoreCase))
                {
                    return KjMigrationSourceFormat.PcdjVirtualDjXml;
                }

                return KjMigrationSourceFormat.KarmaExport;
            }

            if (trimmedHead.StartsWith("#EXTM3U", StringComparison.OrdinalIgnoreCase) ||
                trimmedHead.StartsWith("#EXTINF", StringComparison.OrdinalIgnoreCase))
            {
                return KjMigrationSourceFormat.KarafunExport;
            }

            if (ext == ".karmadb" || head.Contains("Karma", StringComparison.OrdinalIgnoreCase))
            {
                return KjMigrationSourceFormat.KarmaExport;
            }

            if (head.Contains("CompuHost", StringComparison.OrdinalIgnoreCase) ||
                head.Contains("KeyChange", StringComparison.OrdinalIgnoreCase) ||
                head.Contains("DiscID", StringComparison.OrdinalIgnoreCase))
            {
                return KjMigrationSourceFormat.CompuHostExport;
            }

            if (head.Contains("Karafun", StringComparison.OrdinalIgnoreCase))
            {
                return KjMigrationSourceFormat.KarafunExport;
            }

            return KjMigrationSourceFormat.GenericCsvTsvJson;
        }

        private static bool IsSqliteFile(string filePath)
        {
            try
            {
                Span<byte> header = stackalloc byte[16];
                using var fs = File.OpenRead(filePath);
                if (fs.Read(header) < 16) return false;
                return Encoding.ASCII.GetString(header).StartsWith("SQLite format 3", StringComparison.Ordinal);
            }
            catch
            {
                return false;
            }
        }

        private static List<string> GetSqliteTableNames(string filePath)
        {
            var tables = new List<string>();
            try
            {
                using var conn = new SqliteConnection($"Data Source={filePath};Mode=ReadOnly;Pooling=False");
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table';";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                    {
                        tables.Add(reader.GetString(0));
                    }
                }
            }
            catch
            {
                // Ignore if unreadable
            }
            return tables;
        }

        private static string ReadFileHead(string filePath, int maxChars)
        {
            try
            {
                using var sr = new StreamReader(filePath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                char[] buf = new char[maxChars];
                int read = sr.Read(buf, 0, buf.Length);
                return new string(buf, 0, Math.Max(0, read));
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void ParseSqliteDatabase(string filePath, KjMigrationPreview preview, bool preferSiglos)
        {
            using var conn = new SqliteConnection($"Data Source={filePath};Mode=ReadOnly;Pooling=False");
            conn.Open();

            var tables = new HashSet<string>(GetSqliteTableNames(filePath), StringComparer.OrdinalIgnoreCase);

            // 1. OpenKJ Schema: dbSongs, regularSingers, regularSongs, rotationSingers, queueSongs, historySingers, historySongs
            ParseOpenKjTables(conn, tables, preview);

            // 2. Siglos / CompuHost / Generic SQLite Tables (singers, history, singerhistory, songs, songlist)
            foreach (string historyTable in tables.Where(t =>
                t.Equals("history", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("singerhistory", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("singer_history", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("performed_songs", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    var cols = GetTableColumns(conn, historyTable);
                    string? singerCol = FindColumn(cols, "singer", "singername", "singer_name", "name", "performer");
                    string? titleCol = FindColumn(cols, "title", "songtitle", "song_title", "song");
                    string? artistCol = FindColumn(cols, "artist", "author");
                    string? keyCol = FindColumn(cols, "key", "keychange", "keychg", "pitch", "transpose");
                    string? countCol = FindColumn(cols, "timesperformed", "timessung", "playcount", "count");
                    string? venueCol = FindColumn(cols, "venue", "show", "location");
                    string? pathCol = FindColumn(cols, "filepath", "path", "filename", "link");
                    string? dateCol = FindColumn(cols, "lastplay", "lastplayed", "lastsung", "lastperformed", "timestamp", "datesung", "datetime", "date");

                    if (singerCol != null && titleCol != null)
                    {
                        using var cmd = conn.CreateCommand();
                        cmd.CommandText = $@"
                            SELECT {singerCol},
                                   {titleCol},
                                   {(artistCol ?? "''")},
                                   {(keyCol ?? "'0'")},
                                   {(countCol ?? "1")},
                                   {(venueCol ?? "''")},
                                   {(pathCol ?? "''")},
                                   {(dateCol ?? "''")}
                            FROM ""{historyTable}"";";
                        using var r = cmd.ExecuteReader();
                        while (r.Read())
                        {
                            string singer = r.IsDBNull(0) ? string.Empty : r.GetValue(0)?.ToString() ?? string.Empty;
                            string title = r.IsDBNull(1) ? string.Empty : r.GetValue(1)?.ToString() ?? string.Empty;
                            string artist = r.IsDBNull(2) ? string.Empty : r.GetValue(2)?.ToString() ?? string.Empty;
                            string key = r.IsDBNull(3) ? "0" : FormatKeyValue(r.GetValue(3)?.ToString());
                            int count = 1;
                            if (!r.IsDBNull(4) && int.TryParse(r.GetValue(4)?.ToString(), out int parsedCount) && parsedCount > 0)
                            {
                                count = parsedCount;
                            }
                            string venue = r.IsDBNull(5) ? string.Empty : r.GetValue(5)?.ToString() ?? string.Empty;
                            string path = r.IsDBNull(6) ? string.Empty : r.GetValue(6)?.ToString() ?? string.Empty;

                            DateTime? lastPlayed = r.IsDBNull(7) ? null : ParseSourceDate(r.GetValue(7)?.ToString());

                            AddHistoryCandidate(preview, singer, title, artist, key, count, venue, lastPlayed, path);
                        }
                    }
                    else if (preferSiglos && tables.Contains("singers") && (tables.Contains("songs") || tables.Contains("songlist")))
                    {
                        // Relational Siglos schema where history stores singer_id and song_id
                        string songTbl = tables.Contains("songs") ? "songs" : "songlist";
                        string? singerIdFk = FindColumn(cols, "singer_id", "singerid", "id_singer");
                        string? songIdFk = FindColumn(cols, "song_id", "songid", "id_song");
                        var singerCols = GetTableColumns(conn, "singers");
                        string? sIdPk = FindColumn(singerCols, "id", "singer_id", "singerid");
                        string? sNameCol = FindColumn(singerCols, "name", "singername", "singer_name");
                        var songCols = GetTableColumns(conn, songTbl);
                        string? sgIdPk = FindColumn(songCols, "id", "song_id", "songid");
                        string? sgTitleCol = FindColumn(songCols, "title", "songtitle", "name");
                        string? sgArtistCol = FindColumn(songCols, "artist", "author");

                        if (singerIdFk != null && songIdFk != null && sIdPk != null && sNameCol != null && sgIdPk != null && sgTitleCol != null)
                        {
                            using var cmd = conn.CreateCommand();
                            cmd.CommandText = $@"
                                SELECT s.{sNameCol}, sg.{sgTitleCol}, {(sgArtistCol != null ? $"sg.{sgArtistCol}" : "''")}, {(keyCol != null ? $"h.{keyCol}" : "'0'")}, {(dateCol != null ? $"h.{dateCol}" : "''")}
                                FROM ""{historyTable}"" h
                                INNER JOIN ""singers"" s ON s.{sIdPk} = h.{singerIdFk}
                                INNER JOIN ""{songTbl}"" sg ON sg.{sgIdPk} = h.{songIdFk};";
                            using var r = cmd.ExecuteReader();
                            while (r.Read())
                            {
                                string singer = r.IsDBNull(0) ? string.Empty : r.GetValue(0)?.ToString() ?? string.Empty;
                                string title = r.IsDBNull(1) ? string.Empty : r.GetValue(1)?.ToString() ?? string.Empty;
                                string artist = r.IsDBNull(2) ? string.Empty : r.GetValue(2)?.ToString() ?? string.Empty;
                                string key = r.IsDBNull(3) ? "0" : FormatKeyValue(r.GetValue(3)?.ToString());
                                DateTime? lastPlayed = r.IsDBNull(4) ? null : ParseSourceDate(r.GetValue(4)?.ToString());
                                AddHistoryCandidate(preview, singer, title, artist, key, 1, string.Empty, lastPlayed, string.Empty);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    preview.Warnings.Add($"SQLite table '{historyTable}' warning: {ex.Message}");
                }
            }

            foreach (string songTable in tables.Where(t =>
                t.Equals("songs", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("songlist", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("catalog", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    var cols = GetTableColumns(conn, songTable);
                    string? titleCol = FindColumn(cols, "title", "songtitle", "name");
                    string? artistCol = FindColumn(cols, "artist", "author");
                    string? pathCol = FindColumn(cols, "filepath", "path", "filename", "file");
                    string? genreCol = FindColumn(cols, "genre", "category");
                    string? durCol = FindColumn(cols, "duration", "length", "seconds");

                    if (titleCol != null && pathCol != null)
                    {
                        using var cmd = conn.CreateCommand();
                        cmd.CommandText = $@"
                            SELECT {titleCol},
                                   {(artistCol ?? "''")},
                                   {pathCol},
                                   {(genreCol ?? "''")},
                                   {(durCol ?? "0")}
                            FROM ""{songTable}"";";
                        using var r = cmd.ExecuteReader();
                        while (r.Read())
                        {
                            string title = r.IsDBNull(0) ? string.Empty : r.GetValue(0)?.ToString() ?? string.Empty;
                            string artist = r.IsDBNull(1) ? string.Empty : r.GetValue(1)?.ToString() ?? string.Empty;
                            string path = r.IsDBNull(2) ? string.Empty : r.GetValue(2)?.ToString() ?? string.Empty;
                            string genre = r.IsDBNull(3) ? string.Empty : r.GetValue(3)?.ToString() ?? string.Empty;
                            double dur = 0;
                            if (!r.IsDBNull(4) && double.TryParse(r.GetValue(4)?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                            {
                                dur = d > 10000 ? d / 1000.0 : d;
                            }
                            AddCatalogSongCandidate(preview, title, artist, path, genre, string.Empty, dur);
                        }
                    }
                }
                catch (Exception ex)
                {
                    preview.Warnings.Add($"SQLite song table '{songTable}' warning: {ex.Message}");
                }
            }
        }

        private static void ParseOpenKjTables(SqliteConnection conn, HashSet<string> tables, KjMigrationPreview preview)
        {
            static string Text(SqliteDataReader r, int i) => r.IsDBNull(i) ? string.Empty : (r.GetValue(i)?.ToString() ?? string.Empty).Trim();
            static string Select(string alias, string? column, string fallback) => column != null ? $"{alias}.{column}" : fallback;

            void ReadRows(string label, string sql, Action<SqliteDataReader> onRow)
            {
                try
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = sql;
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        onRow(r);
                    }
                }
                catch (Exception ex)
                {
                    preview.Warnings.Add($"OpenKJ {label} warning: {ex.Message}");
                }
            }

            string? songPk = null;
            List<string> songCols = [];
            if (tables.Contains("dbsongs"))
            {
                songCols = GetTableColumns(conn, "dbsongs");
                songPk = FindColumn(songCols, "songid", "id");

                ReadRows("dbSongs",
                    $"SELECT {Select("d", FindColumn(songCols, "title"), "''")}, {Select("d", FindColumn(songCols, "artist"), "''")}, " +
                    $"{Select("d", FindColumn(songCols, "path", "filepath", "filename"), "''")}, {Select("d", FindColumn(songCols, "duration"), "0")}, " +
                    $"{Select("d", FindColumn(songCols, "discid"), "''")} FROM dbsongs d;",
                    r =>
                    {
                        string title = Text(r, 0);
                        if (string.Equals(title, "DROP_ME", StringComparison.OrdinalIgnoreCase)) return;

                        double.TryParse(Text(r, 3), NumberStyles.Any, CultureInfo.InvariantCulture, out double dur);
                        // OpenKJ stores duration in milliseconds
                        if (dur > 10000) dur /= 1000.0;
                        AddCatalogSongCandidate(preview, title, Text(r, 1), Text(r, 2), string.Empty, Text(r, 4), dur);
                    });
            }

            if (tables.Contains("regularsingers"))
            {
                ReadRows("regularSingers", "SELECT Name FROM regularsingers;", r => AddSingerCandidate(preview, Text(r, 0)));
            }

            // Saved songs and queue entries share a shape: singer table -> link table -> dbSongs.
            void ReadSavedList(string label, string singerTable, string linkTable, string[] singerPkNames, string singerFkName, string songFkName)
            {
                if (songPk == null || !tables.Contains(singerTable) || !tables.Contains(linkTable)) return;

                var linkCols = GetTableColumns(conn, linkTable);
                string? singerPk = FindColumn(GetTableColumns(conn, singerTable), singerPkNames);
                string? singerFk = FindColumn(linkCols, singerFkName);
                string? songFk = FindColumn(linkCols, songFkName);
                if (singerPk == null || singerFk == null || songFk == null)
                {
                    preview.Warnings.Add($"OpenKJ {label} has an unrecognized column layout and was not read.");
                    return;
                }

                ReadRows(label,
                    $"SELECT s.Name, {Select("d", FindColumn(songCols, "title"), "''")}, {Select("d", FindColumn(songCols, "artist"), "''")}, " +
                    $"{Select("l", FindColumn(linkCols, "keychg"), "0")}, {Select("d", FindColumn(songCols, "path"), "''")} " +
                    $"FROM {linkTable} l INNER JOIN {singerTable} s ON s.{singerPk} = l.{singerFk} " +
                    $"INNER JOIN dbsongs d ON d.{songPk} = l.{songFk};",
                    r => AddHistoryCandidate(preview, Text(r, 0), Text(r, 1), Text(r, 2), Text(r, 3), 1, string.Empty, null, Text(r, 4), isSavedListEntry: true));
            }

            ReadSavedList("regularSongs", "regularsingers", "regularsongs", ["regsingerid", "id"], "regsingerid", "songid");
            ReadSavedList("queueSongs", "rotationsingers", "queuesongs", ["singerid", "id"], "singer", "song");

            if (tables.Contains("historysingers"))
            {
                ReadRows("historySingers", "SELECT name FROM historysingers;", r => AddSingerCandidate(preview, Text(r, 0)));

                if (tables.Contains("historysongs"))
                {
                    var cols = GetTableColumns(conn, "historysongs");
                    string? singerFk = FindColumn(cols, "historysinger");
                    if (singerFk == null)
                    {
                        preview.Warnings.Add("OpenKJ historySongs has an unrecognized column layout and was not read.");
                        return;
                    }

                    ReadRows("historySongs",
                        $"SELECT s.name, {Select("h", FindColumn(cols, "title"), "''")}, {Select("h", FindColumn(cols, "artist"), "''")}, " +
                        $"{Select("h", FindColumn(cols, "keychange"), "0")}, {Select("h", FindColumn(cols, "plays"), "1")}, " +
                        $"{Select("h", FindColumn(cols, "lastplay"), "''")}, {Select("h", FindColumn(cols, "filepath"), "''")} " +
                        $"FROM historysongs h INNER JOIN historysingers s ON s.id = h.{singerFk};",
                        r =>
                        {
                            int plays = int.TryParse(Text(r, 4), out int p) && p > 0 ? p : 1;
                            AddHistoryCandidate(preview, Text(r, 0), Text(r, 1), Text(r, 2), Text(r, 3), plays, string.Empty, ParseSourceDate(Text(r, 5)), Text(r, 6));
                        });
                }
            }
        }

        public static DateTime? ParseSourceDate(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string text = raw.Trim();
            DateTime parsed;

            if (long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long number))
            {
                // Unix time in seconds or milliseconds; other bare numbers are not dates.
                if (number is >= 631_152_000 and < 100_000_000_000) parsed = DateTimeOffset.FromUnixTimeSeconds(number).UtcDateTime;
                else if (number is >= 631_152_000_000 and < 100_000_000_000_000) parsed = DateTimeOffset.FromUnixTimeMilliseconds(number).UtcDateTime;
                else return null;
            }
            else
            {
                const DateTimeStyles styles = DateTimeStyles.AssumeLocal | DateTimeStyles.AdjustToUniversal;
                if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, styles, out parsed) &&
                    !DateTime.TryParse(text, CultureInfo.CurrentCulture, styles, out parsed))
                {
                    return null;
                }
            }

            return parsed.Year >= 1990 && parsed <= DateTime.UtcNow.AddDays(2) ? parsed : null;
        }

        private static List<string> GetTableColumns(SqliteConnection conn, string tableName)
        {
            var cols = new List<string>();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"PRAGMA table_info(\"{tableName}\");";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (!r.IsDBNull(1))
                {
                    cols.Add(r.GetString(1));
                }
            }
            return cols;
        }

        private static string? FindColumn(IEnumerable<string> columns, params string[] candidates)
        {
            foreach (string candidate in candidates)
            {
                string? match = columns.FirstOrDefault(c => c.Equals(candidate, StringComparison.OrdinalIgnoreCase));
                if (match != null) return $"\"{match}\"";
            }
            return null;
        }

        private static void ParsePcdjVirtualDjXml(string filePath, KjMigrationPreview preview)
        {
            try
            {
                var doc = XDocument.Load(filePath);
                foreach (var songElem in doc.Descendants().Where(e => e.Name.LocalName.Equals("Song", StringComparison.OrdinalIgnoreCase)))
                {
                    string path = songElem.Attribute("FilePath")?.Value?.Trim() ?? string.Empty;
                    var tagsElem = songElem.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("Tags", StringComparison.OrdinalIgnoreCase));
                    var infosElem = songElem.Elements().FirstOrDefault(e => e.Name.LocalName.Equals("Infos", StringComparison.OrdinalIgnoreCase));

                    string title = tagsElem?.Attribute("Title")?.Value?.Trim()
                                   ?? songElem.Attribute("Title")?.Value?.Trim()
                                   ?? string.Empty;
                    string artist = tagsElem?.Attribute("Author")?.Value?.Trim()
                                    ?? tagsElem?.Attribute("Artist")?.Value?.Trim()
                                    ?? songElem.Attribute("Artist")?.Value?.Trim()
                                    ?? string.Empty;
                    string genre = tagsElem?.Attribute("Genre")?.Value?.Trim() ?? string.Empty;

                    double duration = 0;
                    string? lenStr = infosElem?.Attribute("SongLength")?.Value;
                    if (!string.IsNullOrWhiteSpace(lenStr) && double.TryParse(lenStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                    {
                        duration = d;
                    }

                    if (string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(path))
                    {
                        (artist, title) = ParseArtistTitleFromFileName(Path.GetFileNameWithoutExtension(path));
                    }

                    AddCatalogSongCandidate(preview, title, artist, path, genre, "PCDJ/VDJ", duration);
                }
            }
            catch (Exception ex)
            {
                preview.Warnings.Add($"PCDJ / VirtualDJ XML parse error: {ex.Message}");
            }
        }

        private static void ParseKarmaFile(string filePath, KjMigrationPreview preview)
        {
            string head = ReadFileHead(filePath, 1024).TrimStart();
            if (head.StartsWith("<", StringComparison.Ordinal))
            {
                try
                {
                    var doc = XDocument.Load(filePath);
                    foreach (var elem in doc.Descendants())
                    {
                        string local = elem.Name.LocalName;
                        if (local.Equals("Singer", StringComparison.OrdinalIgnoreCase) ||
                            local.Equals("History", StringComparison.OrdinalIgnoreCase) ||
                            local.Equals("HistoryItem", StringComparison.OrdinalIgnoreCase) ||
                            local.Equals("SingerSong", StringComparison.OrdinalIgnoreCase) ||
                            local.Equals("Row", StringComparison.OrdinalIgnoreCase))
                        {
                            string singer = GetXmlValue(elem, "Singer", "SingerName", "Name", "Performer");
                            string title = GetXmlValue(elem, "Title", "SongTitle", "Song");
                            string artist = GetXmlValue(elem, "Artist", "Author");
                            string key = GetXmlValue(elem, "Key", "Pitch", "KeyChange", "KeyChg");
                            string path = GetXmlValue(elem, "Path", "FilePath", "File", "Filename");
                            string venue = GetXmlValue(elem, "Venue", "Location");
                            string countStr = GetXmlValue(elem, "Count", "TimesSung", "TimesPerformed");
                            int count = int.TryParse(countStr, out int c) && c > 0 ? c : 1;
                            DateTime? lastPlayed = ParseSourceDate(GetXmlValue(elem, "LastPlayed", "LastSung", "LastPerformed", "DateSung", "Date", "Timestamp"));

                            if (!string.IsNullOrWhiteSpace(singer) && !string.IsNullOrWhiteSpace(title))
                            {
                                AddHistoryCandidate(preview, singer, title, artist, FormatKeyValue(key), count, venue, lastPlayed, path);
                            }
                            else if (!string.IsNullOrWhiteSpace(singer))
                            {
                                AddSingerCandidate(preview, singer);
                            }
                        }
                        else if (local.Equals("Song", StringComparison.OrdinalIgnoreCase) ||
                                 local.Equals("Track", StringComparison.OrdinalIgnoreCase))
                        {
                            string title = GetXmlValue(elem, "Title", "SongTitle", "Song");
                            string artist = GetXmlValue(elem, "Artist", "Author");
                            string path = GetXmlValue(elem, "Path", "FilePath", "File", "Filename");
                            string genre = GetXmlValue(elem, "Genre");
                            if (!string.IsNullOrWhiteSpace(title) || !string.IsNullOrWhiteSpace(path))
                            {
                                AddCatalogSongCandidate(preview, title, artist, path, genre, "Karma", 0);
                            }
                        }
                    }
                    return;
                }
                catch (Exception ex)
                {
                    preview.Warnings.Add($"Karma XML parse warning: {ex.Message}");
                }
            }

            ParseGenericDelimitedOrJsonFile(filePath, preview);
        }

        private static string GetXmlValue(XElement elem, params string[] names)
        {
            foreach (string name in names)
            {
                var attr = elem.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (attr != null && !string.IsNullOrWhiteSpace(attr.Value))
                    return attr.Value.Trim();

                var child = elem.Elements().FirstOrDefault(e => e.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (child != null && !string.IsNullOrWhiteSpace(child.Value))
                    return child.Value.Trim();
            }
            return string.Empty;
        }

        private static void ParseCompuHostFile(string filePath, KjMigrationPreview preview)
        {
            ParseGenericDelimitedOrJsonFile(filePath, preview);
        }

        private static void ParseKarafunFile(string filePath, KjMigrationPreview preview)
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            string head = ReadFileHead(filePath, 512).TrimStart();

            if (ext is ".m3u" or ".m3u8" || head.StartsWith("#EXTM3U", StringComparison.OrdinalIgnoreCase) || head.StartsWith("#EXTINF", StringComparison.OrdinalIgnoreCase))
            {
                string? pendingTitle = null;
                string? pendingArtist = null;
                double pendingDuration = 0;

                foreach (string rawLine in File.ReadLines(filePath))
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    if (line.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
                    {
                        string payload = line["#EXTINF:".Length..];
                        int commaIdx = payload.IndexOf(',');
                        if (commaIdx >= 0)
                        {
                            string durPart = payload[..commaIdx].Trim();
                            if (double.TryParse(durPart, NumberStyles.Any, CultureInfo.InvariantCulture, out double d) && d > 0)
                            {
                                pendingDuration = d;
                            }
                            string display = payload[(commaIdx + 1)..].Trim();
                            (pendingArtist, pendingTitle) = ParseArtistTitleFromFileName(display);
                        }
                        continue;
                    }

                    if (line.StartsWith("#", StringComparison.Ordinal)) continue;

                    string path = line;
                    string title = pendingTitle ?? string.Empty;
                    string artist = pendingArtist ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        (artist, title) = ParseArtistTitleFromFileName(Path.GetFileNameWithoutExtension(path));
                    }

                    AddCatalogSongCandidate(preview, title, artist, path, string.Empty, "Karafun", pendingDuration);
                    pendingTitle = null;
                    pendingArtist = null;
                    pendingDuration = 0;
                }
                return;
            }

            ParseGenericDelimitedOrJsonFile(filePath, preview);
        }

        private static void ParseGenericDelimitedOrJsonFile(string filePath, KjMigrationPreview preview)
        {
            string head = ReadFileHead(filePath, 1024).TrimStart();
            if (head.StartsWith("[", StringComparison.Ordinal) || head.StartsWith("{", StringComparison.Ordinal))
            {
                ParseJsonMigrationFile(filePath, preview);
                return;
            }

            var lines = File.ReadAllLines(filePath)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList();
            if (lines.Count == 0) return;

            char delimiter = DetectDelimiter(lines[0]);
            var firstFields = SplitDelimitedLine(lines[0], delimiter);

            int singerIdx = FindHeaderIndex(firstFields, "singer", "singername", "singer_name", "performer", "name", "patron", "user");
            int titleIdx = FindHeaderIndex(firstFields, "title", "songtitle", "song_title", "song", "track", "trackname");
            int artistIdx = FindHeaderIndex(firstFields, "artist", "author", "band");
            int keyIdx = FindHeaderIndex(firstFields, "key", "pitch", "keychange", "keychg", "transpose", "semitones");
            int countIdx = FindHeaderIndex(firstFields, "count", "timessung", "timesperformed", "times_performed", "plays", " sung");
            int venueIdx = FindHeaderIndex(firstFields, "venue", "location", "show", "bar");
            int pathIdx = FindHeaderIndex(firstFields, "path", "filepath", "file_path", "filename", "file", "location_path");
            int genreIdx = FindHeaderIndex(firstFields, "genre", "category", "style");

            int dateIdx = FindHeaderIndex(firstFields, "lastplayed", "lastplay", "lastsung", "lastperformed", "datesung", "datetime", "timestamp", "date");

            bool hasHeader = singerIdx >= 0 || titleIdx >= 0 || artistIdx >= 0 || pathIdx >= 0;
            int startRow = hasHeader ? 1 : 0;

            if (!hasHeader)
            {
                // Positional fallback:
                // 3+ columns: Singer, Title, Artist, [Key], [Venue/Path]
                // 2 columns: Singer, Title (or Artist, Title)
                if (firstFields.Count >= 3)
                {
                    singerIdx = 0;
                    titleIdx = 1;
                    artistIdx = 2;
                    if (firstFields.Count >= 4) keyIdx = 3;
                }
                else if (firstFields.Count == 2)
                {
                    singerIdx = 0;
                    titleIdx = 1;
                }
            }

            for (int i = startRow; i < lines.Count; i++)
            {
                var cols = SplitDelimitedLine(lines[i], delimiter);
                if (cols.Count == 0) continue;

                string singer = GetCol(cols, singerIdx);
                string title = GetCol(cols, titleIdx);
                string artist = GetCol(cols, artistIdx);
                string key = FormatKeyValue(GetCol(cols, keyIdx));
                string venue = GetCol(cols, venueIdx);
                string path = GetCol(cols, pathIdx);
                string genre = GetCol(cols, genreIdx);
                int count = 1;
                if (int.TryParse(GetCol(cols, countIdx), out int parsedCount) && parsedCount > 0)
                {
                    count = parsedCount;
                }

                if (!string.IsNullOrWhiteSpace(singer) && !string.IsNullOrWhiteSpace(title))
                {
                    AddHistoryCandidate(preview, singer, title, artist, key, count, venue, ParseSourceDate(GetCol(cols, dateIdx)), path);
                }

                if (!string.IsNullOrWhiteSpace(path) && (!string.IsNullOrWhiteSpace(title) || File.Exists(path)))
                {
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        (artist, title) = ParseArtistTitleFromFileName(Path.GetFileNameWithoutExtension(path));
                    }
                    AddCatalogSongCandidate(preview, title, artist, path, genre, string.Empty, 0);
                }
                else if (string.IsNullOrWhiteSpace(singer) && !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(artist))
                {
                    // Song catalog CSV without singer column
                    AddCatalogSongCandidate(preview, title, artist, path, genre, string.Empty, 0);
                }
            }
        }

        private static void ParseJsonMigrationFile(string filePath, KjMigrationPreview preview)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(filePath));
                void InspectArray(JsonElement arr)
                {
                    foreach (var item in arr.EnumerateArray())
                    {
                        if (item.ValueKind != JsonValueKind.Object) continue;
                        string singer = GetJsonProp(item, "singer", "singerName", "name", "performer");
                        string title = GetJsonProp(item, "title", "songTitle", "song");
                        string artist = GetJsonProp(item, "artist", "author");
                        string key = FormatKeyValue(GetJsonProp(item, "key", "pitch", "keyChange", "keychg"));
                        string venue = GetJsonProp(item, "venue", "location");
                        string path = GetJsonProp(item, "filePath", "path", "file", "filename");
                        string genre = GetJsonProp(item, "genre");
                        int count = 1;
                        if (int.TryParse(GetJsonProp(item, "timesPerformed", "timesSung", "count"), out int c) && c > 0)
                        {
                            count = c;
                        }

                        if (!string.IsNullOrWhiteSpace(singer) && !string.IsNullOrWhiteSpace(title))
                        {
                            DateTime? lastPlayed = ParseSourceDate(GetJsonProp(item, "lastPlayed", "lastSung", "lastPerformed", "dateSung", "timestamp", "date"));
                            AddHistoryCandidate(preview, singer, title, artist, key, count, venue, lastPlayed, path);
                        }
                        if (!string.IsNullOrWhiteSpace(path) || (string.IsNullOrWhiteSpace(singer) && !string.IsNullOrWhiteSpace(title)))
                        {
                            AddCatalogSongCandidate(preview, title, artist, path, genre, string.Empty, 0);
                        }
                    }
                }

                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    InspectArray(doc.RootElement);
                }
                else if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            InspectArray(prop.Value);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                preview.Warnings.Add($"JSON parse error: {ex.Message}");
            }
        }

        private static string GetJsonProp(JsonElement obj, params string[] names)
        {
            foreach (var prop in obj.EnumerateObject())
            {
                if (names.Any(n => prop.Name.Equals(n, StringComparison.OrdinalIgnoreCase)))
                {
                    return prop.Value.ValueKind switch
                    {
                        JsonValueKind.String => prop.Value.GetString()?.Trim() ?? string.Empty,
                        JsonValueKind.Number => prop.Value.GetRawText(),
                        _ => string.Empty
                    };
                }
            }
            return string.Empty;
        }

        private static char DetectDelimiter(string headerLine)
        {
            int tabs = headerLine.Count(c => c == '\t');
            int commas = headerLine.Count(c => c == ',');
            int semis = headerLine.Count(c => c == ';');
            int pipes = headerLine.Count(c => c == '|');

            if (tabs >= commas && tabs >= semis && tabs > 0) return '\t';
            if (pipes > commas && pipes > semis) return '|';
            if (semis > commas) return ';';
            return ',';
        }

        private static List<string> SplitDelimitedLine(string line, char delimiter)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == delimiter && !inQuotes)
                {
                    result.Add(sb.ToString().Trim());
                    sb.Clear();
                }
                else
                {
                    sb.Append(c);
                }
            }

            result.Add(sb.ToString().Trim());
            return result;
        }

        private static int FindHeaderIndex(IReadOnlyList<string> headers, params string[] candidates)
        {
            for (int i = 0; i < headers.Count; i++)
            {
                string clean = headers[i].Trim().Trim('"').Replace(" ", "").Replace("-", "").Replace("_", "");
                foreach (string candidate in candidates)
                {
                    string cleanCand = candidate.Replace(" ", "").Replace("-", "").Replace("_", "");
                    if (clean.Equals(cleanCand, StringComparison.OrdinalIgnoreCase))
                        return i;
                }
            }
            return -1;
        }

        private static string GetCol(IReadOnlyList<string> cols, int index)
        {
            return index >= 0 && index < cols.Count ? cols[index].Trim() : string.Empty;
        }

        public static string FormatKeyValue(string? rawKey)
        {
            if (string.IsNullOrWhiteSpace(rawKey)) return "0";
            string trimmed = rawKey.Trim();
            if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int semitones))
            {
                semitones = Math.Clamp(semitones, -12, 12);
                return semitones > 0 ? $"+{semitones}" : semitones.ToString(CultureInfo.InvariantCulture);
            }
            return trimmed;
        }

        private static (string Artist, string Title) ParseArtistTitleFromFileName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return (string.Empty, string.Empty);
            string[] parts = rawName.Split(" - ", StringSplitOptions.TrimEntries);
            if (parts.Length >= 3)
            {
                // Format: DiscID - Artist - Title
                return (parts[1], string.Join(" - ", parts.Skip(2)));
            }
            if (parts.Length == 2)
            {
                return (parts[0], parts[1]);
            }
            return (string.Empty, rawName.Trim());
        }

        private static void AddHistoryCandidate(
            KjMigrationPreview preview,
            string singerName,
            string songTitle,
            string artist,
            string key,
            int timesPerformed,
            string venue,
            DateTime? timestampUtc,
            string sourceFilePath,
            bool isSavedListEntry = false)
        {
            string cleanSinger = NameFormatting.CleanSingerName(singerName);
            if (NameFormatting.IsReservedOrPlaceholderName(cleanSinger))
            {
                return;
            }

            string cleanTitle = (songTitle ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(cleanTitle) ||
                string.Equals(cleanTitle, "DROP_ME", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            preview.SingerHistoryRecords.Add(new MigratedSingerHistoryRecord
            {
                SingerName = NameFormatting.ProperCase(cleanSinger),
                SongTitle = NameFormatting.ProperCase(cleanTitle),
                Artist = NameFormatting.ProperCase((artist ?? string.Empty).Trim()),
                Key = FormatKeyValue(key),
                TimesPerformed = Math.Max(1, timesPerformed),
                Venue = (venue ?? string.Empty).Trim(),
                LastPerformedUtc = timestampUtc,
                SourceFilePath = (sourceFilePath ?? string.Empty).Trim(),
                IsSavedListEntry = isSavedListEntry
            });
        }

        private static void AddSingerCandidate(KjMigrationPreview preview, string singerName)
        {
            string cleaned = NameFormatting.CleanSingerName(singerName);
            if (!NameFormatting.IsReservedOrPlaceholderName(cleaned))
            {
                preview.DistinctSingers.Add(NameFormatting.ProperCase(cleaned));
            }
        }

        private static void AddCatalogSongCandidate(
            KjMigrationPreview preview,
            string title,
            string artist,
            string filePath,
            string genre,
            string tags,
            double durationSeconds)
        {
            string cleanTitle = (title ?? string.Empty).Trim();
            string cleanPath = (filePath ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(cleanTitle) && string.IsNullOrWhiteSpace(cleanPath))
                return;

            string? karaokeType = ClassifyKaraokeMedia(cleanPath, genre ?? string.Empty, preview.DetectedFormat);
            if (karaokeType == null)
            {
                preview.SkippedNonKaraokeSongs++;
                return;
            }

            preview.CatalogSongs.Add(new MigratedCatalogSongRecord
            {
                Title = NameFormatting.ProperCase(cleanTitle),
                Artist = NameFormatting.ProperCase((artist ?? string.Empty).Trim()),
                FilePath = cleanPath,
                Genre = (genre ?? string.Empty).Trim(),
                Tags = (tags ?? string.Empty).Trim(),
                DurationSeconds = Math.Max(0, durationSeconds),
                IsKaraoke = true,
                KaraokeType = karaokeType
            });
        }

        /// <summary>Returns the karaoke type for a catalog entry, or null when it is not a karaoke track.</summary>
        private static string? ClassifyKaraokeMedia(string path, string genre, KjMigrationSourceFormat format)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".cdg") return "MP3G";
            if (ext == ".zip") return "ZIPCDG";

            // These applications only catalog karaoke libraries. DJ software, playlists and generic
            // exports can hold a whole music collection, so their entries need evidence.
            bool karaokeOnlySource = format is KjMigrationSourceFormat.OpenKjSqlite
                or KjMigrationSourceFormat.SiglosSqlite
                or KjMigrationSourceFormat.KarmaExport
                or KjMigrationSourceFormat.CompuHostExport;
            string hints = $"{path} {genre}";
            bool saysKaraoke = KaraokeHints.Any(h => hints.Contains(h, StringComparison.OrdinalIgnoreCase));
            bool presumedKaraoke = karaokeOnlySource || saysKaraoke;

            if (VideoExtensions.Contains(ext))
            {
                return presumedKaraoke ? "MP4" : null;
            }

            if (AudioExtensions.Contains(ext))
            {
                if (File.Exists(Path.ChangeExtension(path, ".cdg"))) return "MP3G";
                // The file is here and has no graphics beside it, so it is plain audio.
                if (File.Exists(path)) return null;
                return presumedKaraoke ? "MP3G" : null;
            }

            return presumedKaraoke ? "ZIPCDG" : null;
        }

        /// <summary>
        /// Collapses repeated rows for one singer and song. Performance rows (one per play, or carrying a
        /// play count) are added together; saved-list rows never add plays.
        /// </summary>
        private static List<MigratedSingerHistoryRecord> AggregateHistory(IEnumerable<MigratedSingerHistoryRecord> records)
        {
            static string LatestKey(IEnumerable<MigratedSingerHistoryRecord> source) =>
                source.LastOrDefault(r => r.Key != "0")?.Key ?? "0";

            var merged = new List<MigratedSingerHistoryRecord>();

            foreach (var group in records.GroupBy(
                r => $"{r.SingerName}\u001f{r.SongTitle}\u001f{r.Artist}",
                StringComparer.OrdinalIgnoreCase))
            {
                // Oldest first, so the most recent key and file path win; undated rows keep file order.
                var rows = group.OrderBy(r => r.LastPerformedUtc ?? DateTime.MinValue).ToList();
                var plays = rows.Where(r => !r.IsSavedListEntry).ToList();

                string key = LatestKey(plays);
                if (key == "0") key = LatestKey(rows);

                string venues = string.Empty;
                foreach (var row in rows.Where(r => r.Venue.Length > 0))
                {
                    venues = DatabaseService.MergeVenueLists(venues, row.Venue);
                }

                var first = rows[0];
                merged.Add(new MigratedSingerHistoryRecord
                {
                    SingerName = first.SingerName,
                    SongTitle = first.SongTitle,
                    Artist = first.Artist,
                    Key = key,
                    TimesPerformed = Math.Max(1, plays.Sum(r => r.TimesPerformed)),
                    Venue = venues,
                    LastPerformedUtc = rows.Max(r => r.LastPerformedUtc),
                    SourceFilePath = rows.LastOrDefault(r => r.SourceFilePath.Length > 0)?.SourceFilePath ?? string.Empty,
                    IsSavedListEntry = plays.Count == 0
                });
            }

            return merged;
        }

        private static void FinalizePreviewSingers(KjMigrationPreview preview)
        {
            preview.SingerHistoryRecords = AggregateHistory(preview.SingerHistoryRecords);

            if (preview.SkippedNonKaraokeSongs > 0)
            {
                preview.Warnings.Add($"{preview.SkippedNonKaraokeSongs:N0} entr(ies) with no sign of being karaoke tracks (plain music or video) were left out of the song catalog.");
            }

            var distinct = new HashSet<string>(preview.DistinctSingers, StringComparer.OrdinalIgnoreCase);
            foreach (var rec in preview.SingerHistoryRecords)
            {
                if (!string.IsNullOrWhiteSpace(rec.SingerName))
                {
                    distinct.Add(rec.SingerName);
                }
            }
            preview.DistinctSingers = [.. distinct.OrderBy(s => s, StringComparer.OrdinalIgnoreCase)];
        }

        public static KjMigrationImportResult ExecuteImport(KjMigrationPreview preview, KjMigrationImportOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(preview);
            options ??= new KjMigrationImportOptions();

            var result = new KjMigrationImportResult();

            if (options.ImportSingersAndHistory && (preview.DistinctSingers.Count > 0 || preview.SingerHistoryRecords.Count > 0))
            {
                ImportSingersAndHistoryToDatabase(preview, options, result);
            }

            if (options.ImportCatalogSongs && preview.CatalogSongs.Count > 0)
            {
                ImportCatalogSongsToDatabase(preview, options, result);
            }

            return result;
        }

        private static void ImportSingersAndHistoryToDatabase(
            KjMigrationPreview preview,
            KjMigrationImportOptions options,
            KjMigrationImportResult result)
        {
            bool committed = false;
            try
            {
                LyracistDbContext.EnsureAndSyncDedicatedSingersDatabase();

                using var conn = new SqliteConnection(LyracistDbContext.GetSingersConnectionString());
                conn.Open();
                using var tx = conn.BeginTransaction();

                string defaultVenue = (options.DefaultVenueName ?? string.Empty).Trim();
                var touchedSingers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                void UpsertSingerAccount(string singerName, string venue)
                {
                    string cleaned = NameFormatting.CleanSingerName(singerName);
                    if (NameFormatting.IsReservedOrPlaceholderName(cleaned)) return;

                    bool isMultiWord = NameFormatting.IsQualifyingDatabaseSingerName(cleaned, isDistinctSingleName: false);
                    if (!isMultiWord && !options.AllowSingleWordSingerNames)
                        return;

                    string properName = NameFormatting.ProperCase(cleaned);
                    string mergedVenue = DatabaseService.MergeVenueLists(null, venue);

                    using var checkCmd = conn.CreateCommand();
                    checkCmd.Transaction = tx;
                    checkCmd.CommandText = "SELECT SingerId, Venues, IsDistinctName FROM Singers WHERE Name = $name COLLATE NOCASE LIMIT 1;";
                    checkCmd.Parameters.AddWithValue("$name", properName);

                    int? existingId = null;
                    string existingVenues = string.Empty;
                    int existingDistinct = 0;
                    using (var r = checkCmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            existingId = r.GetInt32(0);
                            existingVenues = r.IsDBNull(1) ? string.Empty : r.GetString(1);
                            existingDistinct = r.IsDBNull(2) ? 0 : r.GetInt32(2);
                        }
                    }

                    string finalVenues = DatabaseService.MergeVenueLists(existingVenues, mergedVenue);
                    int finalDistinct = (!isMultiWord && options.AllowSingleWordSingerNames) ? 1 : existingDistinct;

                    if (existingId.HasValue)
                    {
                        using var upd = conn.CreateCommand();
                        upd.Transaction = tx;
                        upd.CommandText = "UPDATE Singers SET Venues = $venues, IsDistinctName = $distinct WHERE SingerId = $id;";
                        upd.Parameters.AddWithValue("$venues", finalVenues);
                        upd.Parameters.AddWithValue("$distinct", finalDistinct);
                        upd.Parameters.AddWithValue("$id", existingId.Value);
                        upd.ExecuteNonQuery();
                    }
                    else
                    {
                        using var ins = conn.CreateCommand();
                        ins.Transaction = tx;
                        ins.CommandText = @"
                            INSERT INTO Singers (Name, JoinDate, LastSang, TotalSongsSung, Notes, Score, RatingPoints, RatingCount, AverageRating, Email, PinCode, AvatarType, AvatarSource, VocalRange, CustomTitle, AllowRecording, Venues, IsDistinctName)
                            VALUES ($name, $joinDate, NULL, 0, '', 0, 0, 0, 0.0, '', '', 'None', '', '', '', 0, $venues, $distinct);";
                        ins.Parameters.AddWithValue("$name", properName);
                        ins.Parameters.AddWithValue("$joinDate", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
                        ins.Parameters.AddWithValue("$venues", finalVenues);
                        ins.Parameters.AddWithValue("$distinct", finalDistinct);
                        ins.ExecuteNonQuery();
                    }

                    touchedSingers.Add(properName);
                }

                foreach (string singer in preview.DistinctSingers)
                {
                    UpsertSingerAccount(singer, defaultVenue);
                }

                foreach (var rec in preview.SingerHistoryRecords)
                {
                    string cleanedSinger = NameFormatting.CleanSingerName(rec.SingerName);
                    if (NameFormatting.IsReservedOrPlaceholderName(cleanedSinger)) continue;

                    bool isMultiWord = NameFormatting.IsQualifyingDatabaseSingerName(cleanedSinger, isDistinctSingleName: false);
                    if (!isMultiWord && !options.AllowSingleWordSingerNames)
                        continue;

                    string properSinger = NameFormatting.ProperCase(cleanedSinger);
                    string properTitle = NameFormatting.ProperCase(rec.SongTitle.Trim());
                    string properArtist = NameFormatting.ProperCase((rec.Artist ?? string.Empty).Trim());
                    string venue = !string.IsNullOrWhiteSpace(rec.Venue) ? rec.Venue.Trim() : defaultVenue;

                    UpsertSingerAccount(properSinger, venue);

                    using var checkHist = conn.CreateCommand();
                    checkHist.Transaction = tx;
                    checkHist.CommandText = @"
                        SELECT SingerHistoryId, Artist, Venue, TimesPerformed, Key, Timestamp
                        FROM SingerHistory
                        WHERE SingerName = $singer COLLATE NOCASE
                          AND SongTitle = $title COLLATE NOCASE
                          AND (Artist = $artist COLLATE NOCASE OR Artist = '' OR $artist = '')
                        ORDER BY CASE WHEN Artist = $artist COLLATE NOCASE THEN 0 WHEN Artist != '' THEN 1 ELSE 2 END,
                                 SingerHistoryId ASC
                        LIMIT 1;";
                    checkHist.Parameters.AddWithValue("$singer", properSinger);
                    checkHist.Parameters.AddWithValue("$title", properTitle);
                    checkHist.Parameters.AddWithValue("$artist", properArtist);

                    int? existingHistId = null;
                    string existingArtist = string.Empty;
                    string existingVenue = string.Empty;
                    int existingTimes = 1;
                    string existingKey = "0";
                    string existingTimestamp = string.Empty;

                    using (var r = checkHist.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            existingHistId = r.GetInt32(0);
                            existingArtist = r.IsDBNull(1) ? string.Empty : r.GetString(1);
                            existingVenue = r.IsDBNull(2) ? string.Empty : r.GetString(2);
                            existingTimes = r.IsDBNull(3) ? 1 : Math.Max(1, r.GetInt32(3));
                            existingKey = r.IsDBNull(4) ? "0" : r.GetString(4);
                            existingTimestamp = r.IsDBNull(5) ? string.Empty : r.GetString(5);
                        }
                    }

                    string resolvedArtist = !string.IsNullOrWhiteSpace(properArtist) ? properArtist : existingArtist;
                    string mergedVenues = DatabaseService.MergeVenueLists(existingVenue, venue);
                    string resolvedKey = (!string.IsNullOrWhiteSpace(rec.Key) && rec.Key != "0") ? rec.Key : existingKey;
                    string tsText = (rec.LastPerformedUtc ?? DateTime.UtcNow).ToString("o");

                    if (existingHistId.HasValue)
                    {
                        using var updHist = conn.CreateCommand();
                        updHist.Transaction = tx;
                        updHist.CommandText = @"
                            UPDATE SingerHistory
                            SET Artist = $artist,
                                Key = $key,
                                Venue = $venue,
                                TimesPerformed = $times,
                                Timestamp = $ts
                            WHERE SingerHistoryId = $id;";
                        updHist.Parameters.AddWithValue("$artist", resolvedArtist);
                        updHist.Parameters.AddWithValue("$key", resolvedKey);
                        updHist.Parameters.AddWithValue("$venue", mergedVenues);
                        updHist.Parameters.AddWithValue("$times", Math.Max(existingTimes, rec.TimesPerformed));
                        // Only a newer date from the source may move the last-performed time.
                        DateTime? stored = ParseSourceDate(existingTimestamp);
                        bool sourceIsNewer = rec.LastPerformedUtc.HasValue && (!stored.HasValue || rec.LastPerformedUtc > stored);
                        updHist.Parameters.AddWithValue("$ts", sourceIsNewer ? tsText : existingTimestamp);
                        updHist.Parameters.AddWithValue("$id", existingHistId.Value);
                        updHist.ExecuteNonQuery();
                        result.HistoryEntriesMerged++;
                    }
                    else
                    {
                        using var insHist = conn.CreateCommand();
                        insHist.Transaction = tx;
                        insHist.CommandText = @"
                            INSERT INTO SingerHistory (SingerName, SongTitle, Artist, Link, Source, Timestamp, Key, Tempo, Venue, TimesPerformed)
                            VALUES ($singer, $title, $artist, $link, 'Local', $ts, $key, 1.0, $venue, $times);";
                        insHist.Parameters.AddWithValue("$singer", properSinger);
                        insHist.Parameters.AddWithValue("$title", properTitle);
                        insHist.Parameters.AddWithValue("$artist", resolvedArtist);
                        insHist.Parameters.AddWithValue("$link", rec.SourceFilePath ?? string.Empty);
                        insHist.Parameters.AddWithValue("$ts", tsText);
                        insHist.Parameters.AddWithValue("$key", resolvedKey);
                        insHist.Parameters.AddWithValue("$venue", mergedVenues);
                        insHist.Parameters.AddWithValue("$times", Math.Max(1, rec.TimesPerformed));
                        insHist.ExecuteNonQuery();
                        result.HistoryEntriesAdded++;
                    }
                }

                // Recalculate TotalSongsSung for touched singers
                foreach (string singer in touchedSingers)
                {
                    using var sumCmd = conn.CreateCommand();
                    sumCmd.Transaction = tx;
                    sumCmd.CommandText = @"
                        UPDATE Singers
                        SET TotalSongsSung = COALESCE((SELECT SUM(MAX(1, TimesPerformed)) FROM SingerHistory WHERE SingerName = $name COLLATE NOCASE), 0)
                        WHERE Name = $name COLLATE NOCASE;";
                    sumCmd.Parameters.AddWithValue("$name", singer);
                    sumCmd.ExecuteNonQuery();
                }

                tx.Commit();
                committed = true;
                result.SingersAddedOrUpdated = touchedSingers.Count;

                LyracistDbContext.EnsureAndSyncDedicatedSingersDatabase();
            }
            catch (Exception ex)
            {
                // The transaction rolled back, so nothing counted above was saved.
                if (!committed)
                {
                    result.HistoryEntriesAdded = 0;
                    result.HistoryEntriesMerged = 0;
                    result.SingersAddedOrUpdated = 0;
                }
                result.Errors.Add($"Singer/history import error: {ex.Message}");
            }
        }

        private static void ImportCatalogSongsToDatabase(
            KjMigrationPreview preview,
            KjMigrationImportOptions options,
            KjMigrationImportResult result)
        {
            try
            {
                using var db = new LyracistDbContext();
                var existingPaths = new HashSet<string>(
                    db.Songs.AsNoTracking().Select(s => s.FilePath),
                    StringComparer.OrdinalIgnoreCase);

                var newSongs = new List<Song>();

                foreach (var rec in preview.CatalogSongs)
                {
                    if (string.IsNullOrWhiteSpace(rec.FilePath))
                    {
                        result.CatalogSongsSkippedExistingOrMissing++;
                        continue;
                    }

                    if (existingPaths.Contains(rec.FilePath))
                    {
                        result.CatalogSongsSkippedExistingOrMissing++;
                        continue;
                    }

                    if (options.OnlyImportExistingSongFilesOnDisk && !File.Exists(rec.FilePath))
                    {
                        result.CatalogSongsSkippedExistingOrMissing++;
                        continue;
                    }

                    existingPaths.Add(rec.FilePath);
                    newSongs.Add(new Song
                    {
                        Title = string.IsNullOrWhiteSpace(rec.Title) ? Path.GetFileNameWithoutExtension(rec.FilePath) : rec.Title,
                        Artist = rec.Artist ?? string.Empty,
                        FilePath = rec.FilePath,
                        Genre = rec.Genre ?? string.Empty,
                        Tags = rec.Tags ?? string.Empty,
                        Duration = rec.DurationSeconds,
                        IsKaraoke = rec.IsKaraoke,
                        KaraokeType = string.IsNullOrWhiteSpace(rec.KaraokeType) ? "ZIPCDG" : rec.KaraokeType,
                        DateAdded = DateTime.UtcNow,
                        NeedsRepair = string.IsNullOrWhiteSpace(rec.Artist)
                    });
                }

                if (newSongs.Count > 0)
                {
                    db.Songs.AddRange(newSongs);
                    db.SaveChanges();
                    result.CatalogSongsAdded = newSongs.Count;

                    var searchSvc = new SearchService(db);
                    searchSvc.EnsureFtsIndexSynchronized(forceCheck: true);
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Catalog song import error: {ex.Message}");
            }
        }
    }
}

