using TrainingHelper.Common.Exercise;
using TrainingHelper.FreeExerciseDb.GUI.Models;

namespace TrainingHelper.FreeExerciseDb.CustomConfig;

internal sealed class LocalFreeExerciseDbCustomConfig : FreeExerciseDbCustomConfig, IRoundCustomConfig
{
    public string Id => "LocalFreeExerciseDbCustomConfig";
    public string Description => "Local FreeExerciseDb Custom Config";

    protected override IConfigureExerciseModel GetModel() => new LocalConfigureExerciseModel(_settingsService ?? throw new InvalidOperationException("Not initialized."));
}
