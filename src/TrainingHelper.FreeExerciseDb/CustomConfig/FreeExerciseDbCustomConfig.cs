using System.Runtime.CompilerServices;
using Avalonia.Controls;
using TrainingHelper.Common.Exercise;
using TrainingHelper.FreeExerciseDb.GUI.Models;
using TrainingHelper.FreeExerciseDb.GUI.ViewModels;
using TrainingHelper.FreeExerciseDb.GUI.Views;

namespace TrainingHelper.FreeExerciseDb.CustomConfig;

internal class FreeExerciseDbCustomConfig : IRoundCustomConfig
{
    public Control ConfigurationControl { get; }

    private readonly ConfigureExerciseViewModel _configureExerciseViewModel;

    private readonly LocalConfigureExerciseModel _model;

    public FreeExerciseDbCustomConfig(LocalConfigureExerciseModel model)
    {
        _model = model;
        _configureExerciseViewModel = new ConfigureExerciseViewModel(_model);

        ConfigurationControl = new ConfigureExerciseView
        {
            DataContext = _configureExerciseViewModel
        };
    }

    public async IAsyncEnumerable<string> GetImagesPaths([EnumeratorCancellation] CancellationToken ct)
    {
        var selectedExercise = _configureExerciseViewModel.SelectedExercise;
        if (selectedExercise != null)
        {
            var details = await _model.GetExerciseDetailsAsync(selectedExercise.Id, ct);
            if (details != null)
            {
                foreach (var path in details.ImagesPaths)
                {
                    if (ct.IsCancellationRequested)
                    {
                        break;
                    }
                    yield return path;
                }
            }
        }
    }
}
