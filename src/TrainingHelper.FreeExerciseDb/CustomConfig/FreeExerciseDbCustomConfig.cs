using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using NLog;
using TrainingHelper.Common.Settings;
using TrainingHelper.Common.Settings.JSON;
using TrainingHelper.FreeExerciseDb.GUI.Models;
using TrainingHelper.FreeExerciseDb.GUI.ViewModels;
using TrainingHelper.FreeExerciseDb.GUI.Views;
using TrainingHelper.FreeExerciseDb.Settings;

namespace TrainingHelper.FreeExerciseDb.CustomConfig;

internal abstract class FreeExerciseDbCustomConfig
{
    public Control ConfigurationControl => _control ?? throw new InvalidOperationException("Not initialized.");

    protected ConfigureExerciseViewModel? _configureExerciseViewModel;

    protected IConfigureExerciseModel? _model;

    protected Control? _control;

    protected ISettingsService<FreeExerciseDbConfig>? _settingsService;

    protected ILogger _logger = LogManager.GetCurrentClassLogger();

    public async IAsyncEnumerable<string> GetImagesPaths([EnumeratorCancellation] CancellationToken ct)
    {
        if (_model == null || _configureExerciseViewModel == null)
        {
            throw new InvalidOperationException("Not initialized.");
        }

        var selectedExercise = _configureExerciseViewModel.SelectedExercise;
        if (selectedExercise != null)
        {
            await foreach (var path in _model.GetExerciseImages(selectedExercise.Id, ct))
            {
                yield return path;
            }
        }
    }
    public virtual bool Deactivate() => true;

    public virtual bool Activate()
    {
        try
        {
            var assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            _settingsService = new JsonSettingsService<FreeExerciseDbConfig>(assemblyDir);

            _model = GetModel();
            _configureExerciseViewModel = new ConfigureExerciseViewModel(_model);
            _control = new ConfigureExerciseView
            {
                DataContext = _configureExerciseViewModel
            };
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error during activation of FreeExerciseDbCustomConfig.");
            return false;
        }
        return true;
    }

    protected abstract IConfigureExerciseModel GetModel();

}
