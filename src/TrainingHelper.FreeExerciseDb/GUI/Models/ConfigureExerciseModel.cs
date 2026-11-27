using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using NLog;
using TrainingHelper.Common.Settings;
using TrainingHelper.FreeExerciseDb.JSON;
using TrainingHelper.FreeExerciseDb.Settings;

namespace TrainingHelper.FreeExerciseDb.GUI.Models;

internal class ConfigureExerciseModel
{
    private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();
    private readonly Lazy<Task<ConcurrentDictionary<string, Exercise>>> _exercises;
    private readonly string _jsonExerciseFile;
    private readonly string _imagesBasePath;

    public ConfigureExerciseModel(ISettingsService<FreeExerciseDbConfig> settingsService)
    {
        _jsonExerciseFile = settingsService.Load().FreeExerciseDbExerciseJson;
        _imagesBasePath = settingsService.Load().ImagesPathBase;

        if (!File.Exists(_jsonExerciseFile))
        {
            throw new ArgumentException(nameof(_jsonExerciseFile));
        }

        _exercises = new(LoadExercisesAsync, true);
    }

    public async Task<ExerciseDetails?> GetExerciseDetailsAsync(string exerciseId, CancellationToken ct)
    {
        ExerciseDetails? result = null;
        try
        {
            var exercises = await _exercises.Value;
            ct.ThrowIfCancellationRequested();

            if (exercises.TryGetValue(exerciseId, out var exercise))
            {
                List<string> imagesPaths = GetFullPathsOfImages(exercise);
                result = new ExerciseDetails() { Name = exercise.Name, Id = exercise.Id, ImagesPaths = imagesPaths };
            }
            else
            {
                _logger.Warn($"No exercise {exerciseId} in json file");
            }
        }
        catch (InvalidOperationException ioe)
        {
            _logger.Error($"More than one exercise with name {exerciseId}", ioe);
        }
        return result;
    }

    public async Task<IEnumerable<ExerciseDetails>> GetAllExerciseDetailsAsync(CancellationToken ct)
    {
        var exercises = await _exercises.Value;
        ct.ThrowIfCancellationRequested();

        return exercises.Values
            .Select(e => new ExerciseDetails() { Name = e.Name, Id = e.Id, ImagesPaths = GetFullPathsOfImages(e) })
            .ToList();
    }

    private async Task<ConcurrentDictionary<string, Exercise>> LoadExercisesAsync()
    {
        var result = new ConcurrentDictionary<string, Exercise>();

        await using var stream = File.OpenRead(_jsonExerciseFile);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        try
        {
            await foreach (var exercise in JsonSerializer.DeserializeAsyncEnumerable<Exercise>(stream, options, CancellationToken.None))
            {
                if (exercise is not null && !string.IsNullOrEmpty(exercise.Id))
                {
                    result.TryAdd(exercise.Id, exercise);
                }
            }
        }
        catch (JsonException je)
        {
            _logger.Warn("Error deserializing exercises from JSON file", je);
        }

        return result;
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