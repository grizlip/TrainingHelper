namespace TrainingHelper.FreeExerciseDb.GUI.Models;

internal interface IConfigureExerciseModel
{
    IAsyncEnumerable<string> GetExerciseImages(string exerciseId, CancellationToken ct);
    IAsyncEnumerable<(string Name, string ExerciseId)> GetExercises(CancellationToken ct);
}
