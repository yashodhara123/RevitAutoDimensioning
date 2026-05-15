using System.Collections.ObjectModel;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitAutoDimensioningTool.Factories;
using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    // Revit context (valid for the modal dialog's lifetime — shown from ExternalCommand.Execute())
    private readonly UIDocument _uiDocument;
    private readonly Document _document;

    // Services
    private readonly IViewValidationService _viewValidation;
    private readonly IElementCollectionService _elementCollection;
    private readonly IDimensionCreationService _dimensionCreation;
    private readonly IConfigurationService _configuration;
    private readonly DimensionStrategyFactory _strategyFactory;
    private readonly ILoggerService _logger;

    // Observable state
    [ObservableProperty] private CategoryOption? _selectedCategory;
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private string _statusMessage = "Ready";
    [ObservableProperty] private int _successCount;
    [ObservableProperty] private int _failCount;

    public bool IsInputEnabled => !IsRunning;

    public ObservableCollection<CategoryOption> Categories { get; } = new();
    public ObservableCollection<LogEntry> Logs { get; } = new();
    public DimensionSettingsViewModel Settings { get; }

    public MainViewModel(
        UIDocument uiDocument,
        IViewValidationService viewValidation,
        IElementCollectionService elementCollection,
        IDimensionCreationService dimensionCreation,
        IConfigurationService configuration,
        DimensionStrategyFactory strategyFactory,
        ILoggerService logger)
    {
        _uiDocument = uiDocument;
        _document = uiDocument.Document;
        _viewValidation = viewValidation;
        _elementCollection = elementCollection;
        _dimensionCreation = dimensionCreation;
        _configuration = configuration;
        _strategyFactory = strategyFactory;
        _logger = logger;

        Settings = new DimensionSettingsViewModel(_configuration.Load());

        _logger.LogAdded += (_, entry) =>
        {
            if (System.Windows.Application.Current?.Dispatcher?.CheckAccess() == false)
                System.Windows.Application.Current.Dispatcher.Invoke(() => Logs.Add(entry));
            else
                Logs.Add(entry);
        };

        PopulateCategories();
    }

    private void PopulateCategories()
    {
        var categoryMap = new Dictionary<BuiltInCategory, string>
        {
            [BuiltInCategory.OST_Walls]   = "Walls",
            [BuiltInCategory.OST_Doors]   = "Doors",
            [BuiltInCategory.OST_Windows] = "Windows",
        };

        foreach (var kvp in categoryMap)
        {
            if (_strategyFactory.SupportedCategories.Contains(kvp.Key))
                Categories.Add(new CategoryOption { Category = kvp.Key, DisplayName = kvp.Value });
        }

        SelectedCategory = Categories.FirstOrDefault();
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private void RunDimensioning()
    {
        if (SelectedCategory is null) return;

        IsRunning = true;
        StatusMessage = "Running…";
        SuccessCount = 0;
        FailCount = 0;

        try
        {
            var view = _uiDocument.ActiveView;

            if (!_viewValidation.IsSupported(view))
            {
                _logger.LogError(_viewValidation.GetValidationMessage(view));
                StatusMessage = "Unsupported view type.";
                return;
            }

            var strategy = _strategyFactory.GetStrategy(SelectedCategory.Category);
            if (strategy is null)
            {
                _logger.LogError($"No strategy registered for '{SelectedCategory.DisplayName}'.");
                StatusMessage = "No strategy available.";
                return;
            }

            var elements = _elementCollection.CollectByCategory(_document, view, SelectedCategory.Category);
            if (elements.Count == 0)
            {
                _logger.LogWarning($"No visible elements found for '{SelectedCategory.DisplayName}'.");
                StatusMessage = "No elements found.";
                return;
            }

            var dimensionData = strategy.BuildDimensionData(_document, elements, view, Settings.ToModel());
            if (dimensionData.Count == 0)
            {
                _logger.LogWarning("Strategy produced no dimension data.");
                StatusMessage = "Nothing to dimension.";
                return;
            }

            var results = _dimensionCreation.CreateDimensions(_document, view, dimensionData);

            SuccessCount = results.Count(r => r.Success);
            FailCount    = results.Count(r => !r.Success);

            _configuration.Save(Settings.ToModel());

            StatusMessage = $"Done — {SuccessCount} created, {FailCount} failed.";
            _logger.LogInfo(StatusMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError("Unexpected error during dimensioning.", ex);
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsRunning = false;
        }
    }

    private bool CanRun() => !IsRunning && SelectedCategory is not null;

    [RelayCommand]
    private void ClearLogs()
    {
        Logs.Clear();
        _logger.Clear();
    }

    partial void OnIsRunningChanged(bool value)
    {
        RunDimensioningCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsInputEnabled));
    }

    partial void OnSelectedCategoryChanged(CategoryOption? value) =>
        RunDimensioningCommand.NotifyCanExecuteChanged();
}
