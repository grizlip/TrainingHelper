using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using NLog;
using TrainingHelper.Common.Settings;
using TrainingHelper.FreeExerciseDb.JSON;
using TrainingHelper.FreeExerciseDb.Settings;

namespace TrainingHelper.FreeExerciseDb.GUI.Models;

internal sealed class LocalConfigureExerciseModel : IConfigureExerciseModel
{
    private static readonly Logger _logger = LogManager.GetCurrentClassLogger();
    private readonly string _jsonExerciseFile;
    private readonly string _imagesBasePath;

    public LocalConfigureExerciseModel(ISettingsService<FreeExerciseDbConfig> settingsService)
    {
        _jsonExerciseFile = settingsService.Load().FreeExerciseDbExerciseJson;
        _imagesBasePath = settingsService.Load().ImagesPathBase;

        if (!File.Exists(_jsonExerciseFile))
        {
            throw new ArgumentException(nameof(_jsonExerciseFile));
        }
    }

    public async IAsyncEnumerable<string> GetExerciseImages(string exerciseId, [EnumeratorCancellation] CancellationToken ct)
    {
        await using var stream = File.OpenRead(_jsonExerciseFile);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        await foreach (var exercise in JsonSerializer.DeserializeAsyncEnumerable<Exercise>(stream, options, ct))
        {
            if (exercise?.Id == exerciseId)
            {
                List<string> imagesPaths = GetFullPathsOfImages(exercise);
                foreach (var image in imagesPaths)
                {
                    yield return image;
                }
                yield break;
            }
        }
    }

    public async IAsyncEnumerable<(string Name, string ExerciseId)> GetExercises([EnumeratorCancellation] CancellationToken ct)
    {
        await using var stream = File.OpenRead(_jsonExerciseFile);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        await foreach (var exercise in JsonSerializer.DeserializeAsyncEnumerable<Exercise>(stream, options, ct))
        {
            if (exercise is not null && !string.IsNullOrEmpty(exercise.Id))
            {
                yield return (exercise.Name, exercise.Id);
            }
        }
    }

    private List<string> GetFullPathsOfImages(Exercise exercise)
    {
        var imagesPaths = new List<string>();
        foreach (var f in exercise.Images)
        {
            var imagePath = Path.Combine(_imagesBasePath, f);
            if (File.Exists(imagePath))
            {
                imagesPaths.Add(imagePath);
            }
            else
            {
                _logger.Warn($"File {imagePath} does not exists");
            }
        }

        return imagesPaths;
    }
}
