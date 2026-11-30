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
    private async Task LoadImages(ExerciseId exerciseId)
    {
        var details = await _model.GetExerciseDetailsAsync(exerciseId.Id, CancellationToken.None);
        if (details?.ImagesPaths != null)
        {
            foreach (var path in details.ImagesPaths)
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
        else
        {
            _logger.Warn($"No images found for exercise {exerciseId}");
        }
    }

    [RelayCommand]
    private async Task Loaded()
    {
        var exerciseDetails = await _model.GetAllExerciseDetailsAsync(CancellationToken.None);

        foreach (var a in exerciseDetails)
        {
            ExerciseIds.Add(new(a.Name, a.Id));
        }
    }
}
