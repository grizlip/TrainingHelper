using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using TrainingHelper.Common.Exercise;
using TrainingHelper.Common.Settings;
using TrainingHelper.Common.Settings.JSON;
using TrainingHelper.FreeExerciseDb.GUI.Models;
using TrainingHelper.FreeExerciseDb.GUI.ViewModels;
using TrainingHelper.FreeExerciseDb.GUI.Views;
using TrainingHelper.FreeExerciseDb.Settings;

namespace TrainingHelper.FreeExerciseDb.CustomConfig;

internal class LocalFreeExerciseDbCustomConfig : IRoundCustomConfig
{
    private static readonly string _pluginId = "LocalFreeExerciseDbCustomConfig";
    public Control ConfigurationControl { get; }
    public string Id => _pluginId;
    public string Description => "Local FreeExerciseDb Custom Config";

    private readonly ConfigureExerciseViewModel _configureExerciseViewModel ;

    private readonly IConfigureExerciseModel _model;

    public LocalFreeExerciseDbCustomConfig()
    {
        var assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        ISettingsService<FreeExerciseDbConfig> settingsService = new JsonSettingsService<FreeExerciseDbConfig>(assemblyDir);
        _model = new LocalConfigureExerciseModel(settingsService);
        _configureExerciseViewModel = new ConfigureExerciseViewModel(_model);

        ConfigurationControl = new ConfigureExerciseView
        {
            DataContext = _configureExerciseViewModel
        };
    }
    
    public bool Activate() => true;

    public bool Deactivate() => true;

    public async IAsyncEnumerable<string> GetImagesPaths( [EnumeratorCancellation] CancellationToken ct)
    {
        var selectedExercise = _configureExerciseViewModel.SelectedExercise;
        if (selectedExercise != null)
        {
            await foreach (var path in _model.GetExerciseImages(selectedExercise.Id, ct))
            {
                yield return path;
            }
        }
    }
}