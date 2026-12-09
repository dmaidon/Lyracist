// Edited on Dec 8, 2026 @ 18:00:00 -> Expose TotalSurveyCount and dynamic SurveyBankButtonText for live survey bank count
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FamilyFeud.Models;
using FamilyFeud.Services;

namespace FamilyFeud.ViewModels;

public partial class SurveyBankViewModel : ObservableObject
{
    private readonly IFamilyFeudDatabaseService _db;
    private readonly Action<FeudSurvey> _onPlaySurvey;
    private readonly Action<string> _notify;
    private readonly System.Windows.Threading.DispatcherTimer _searchDebounce;

    public ObservableCollection<string> Categories { get; } = [];
    public ObservableCollection<FeudSurvey> Surveys { get; } = [];

    [ObservableProperty] private string _selectedCategory = "All Categories";
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private FeudSurvey? _selectedSurvey;
    [ObservableProperty] private string _surveyCountLabel = "0 surveys";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SurveyBankNavLabel))]
    private int _totalSurveyCount;

    public string SurveyBankNavLabel => $"📋 Survey Bank ({TotalSurveyCount:N0})";

    // Quick Add Custom Survey fields
    [ObservableProperty] private string _newCategory = SurveySeedData.CategoryEveryday;
    [ObservableProperty] private bool _newIsAdultOnly;
    [ObservableProperty] private bool _newIsSuddenDeath;
    [ObservableProperty] private string _newQuestion = string.Empty;
    [ObservableProperty] private string _newAnswersText = string.Empty;

    public SurveyBankViewModel(
        IFamilyFeudDatabaseService db,
        Action<FeudSurvey> onPlaySurvey,
        Action<string> notify)
    {
        _db = db;
        _onPlaySurvey = onPlaySurvey;
        _notify = notify;

        _searchDebounce = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounce.Tick += (_, _) => { _searchDebounce.Stop(); Refresh(); };

        ReloadCategories();
        Refresh();
    }

    public void ReloadCategories()
    {
        Categories.Clear();
        Categories.Add("All Categories");
        foreach (var c in _db.GetCategories(includeAdultOnly: true, includeSuddenDeath: true))
        {
            Categories.Add(c);
        }
    }

    partial void OnSelectedCategoryChanged(string value) => Refresh();
    partial void OnSearchTextChanged(string value)
    {
        _searchDebounce.Stop();
        _searchDebounce.Start();
    }

    [RelayCommand]
    public void Refresh()
    {
        _searchDebounce.Stop();
        var list = _db.GetSurveys(SelectedCategory, includeAdultOnly: true, SearchText, includeSuddenDeath: true);
        Surveys.Clear();
        foreach (var s in list) Surveys.Add(s);
        SelectedSurvey ??= Surveys.FirstOrDefault();
        SurveyCountLabel = $"{Surveys.Count:N0} surveys";
        TotalSurveyCount = _db.CountSurveys();
    }

    [RelayCommand]
    private void PlaySelectedSurvey()
    {
        if (SelectedSurvey == null) return;
        _onPlaySurvey(SelectedSurvey);
    }

    [RelayCommand]
    private void AddCustomSurvey()
    {
        if (string.IsNullOrWhiteSpace(NewQuestion))
        {
            _notify("Enter a survey question first.");
            return;
        }

        bool isSuddenDeath = NewIsSuddenDeath || string.Equals(NewCategory?.Trim(), SurveySeedData.CategorySuddenDeath, StringComparison.OrdinalIgnoreCase);
        var lines = NewAnswersText
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .Take(isSuddenDeath ? 1 : 8)
            .ToList();

        int minAnswers = isSuddenDeath ? 1 : 2;
        if (lines.Count < minAnswers)
        {
            _notify(isSuddenDeath
                ? "Enter the single #1 Top Answer (e.g. 'Coffee, 75')."
                : "Enter at least 2 answers (one per line, e.g. 'Pizza, 40').");
            return;
        }

        var survey = new FeudSurvey
        {
            Category = isSuddenDeath
                ? SurveySeedData.CategorySuddenDeath
                : (string.IsNullOrWhiteSpace(NewCategory) ? SurveySeedData.CategoryEveryday : NewCategory.Trim()),
            Question = NewQuestion.Trim(),
            IsAdultOnly = NewIsAdultOnly || (NewCategory?.Contains("Adult", StringComparison.OrdinalIgnoreCase) == true),
            IsSuddenDeath = isSuddenDeath,
            IsBuiltIn = false
        };

        int defaultPts = Math.Max(5, 100 / lines.Count);
        for (int i = 0; i < lines.Count; i++)
        {
            var parts = lines[i].Split(',', 2);
            string ansText = parts[0].Trim();
            int pts = parts.Length > 1 && int.TryParse(parts[1].Trim(), out int p) ? Math.Clamp(p, 1, 100) : defaultPts;
            survey.Answers.Add(new SurveyAnswer { Rank = i + 1, AnswerText = ansText, Points = pts });
        }

        _db.SaveSurvey(survey);
        NewQuestion = string.Empty;
        NewAnswersText = string.Empty;
        ReloadCategories();
        Refresh();
        SelectedSurvey = Surveys.FirstOrDefault(s => s.Id == survey.Id);
        _notify($"Saved custom survey to '{survey.Category}'.");
    }

    [RelayCommand]
    private void DeleteSelectedSurvey()
    {
        if (SelectedSurvey == null) return;
        if (SelectedSurvey.IsBuiltIn)
        {
            _notify("Built-in surveys cannot be deleted.");
            return;
        }
        _db.DeleteSurvey(SelectedSurvey.Id);
        Refresh();
        _notify("Deleted custom survey.");
    }
}
