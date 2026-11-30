using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using TrainingHelper.FreeExerciseDb.GUI.Models;

namespace TrainingHelper.FreeExerciseDb.GUI.ViewModels;

internal record ExerciseId(string Name, string Id);

internal partial class ConfigureExerciseViewModel : ObservableObject
{
    private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

    [ObservableProperty]
    private ObservableCollection<ExerciseId> _exerciseIds = new ObservableCollection<ExerciseId>();

    [ObservableProperty]
    private ExerciseId? _selectedExercise = null;

    [ObservableProperty]
    private ObservableCollection<Bitmap> _images = new ObservableCollection<Bitmap>();

    private readonly LocalConfigureExerciseModel _model;

    public ConfigureExerciseViewModel(LocalConfigureExerciseModel model)
    {
        _model = model;
    }

    partial void OnSelectedExerciseChanged(ExerciseId? value)
    {
        foreach (var bitmap in Images)
        {
            bitmap.Dispose();
        }

        Images.Clear();

        if (value != null)
        {
            LoadImagesCommand.Execute(value);
        }

    }

    [RelayCommand]
    private async Task LoadImages(ExerciseId exerciseId, CancellationToken ct)
    {
        await foreach (var path in _model.GetExerciseImages(exerciseId.Id, ct))
        {
            if (File.Exists(path))
            {
                _logger.Trace($"Adding {path} image");
                Images.Add(new Bitmap(path));
            }
            else
            {
                _logger.Warn($"File {path} does not exists");
            }
        }
    }

    [RelayCommand]
    private async Task Loaded(CancellationToken ct)
    {
        await foreach(var exercise in _model.GetExercises(ct))
        {
            ExerciseIds.Add(new(exercise.Name, exercise.ExerciseId));    
        }
    }
}
