using System.Reflection;
using TrainingHelper.Common.Exercise;
using TrainingHelper.Common.Settings;
using TrainingHelper.Common.Settings.JSON;
using TrainingHelper.FreeExerciseDb.GUI.Models;
using TrainingHelper.FreeExerciseDb.Settings;

namespace TrainingHelper.FreeExerciseDb.CustomConfig;

internal class FreeExerciseDbCustomConfigFactory : IRoundCustomConfigFactory
{
    private readonly LocalConfigureExerciseModel _model;
    private static readonly string _pluginId = "LocalFreeExerciseDbCustomConfigFactory";
    
    public string Id => _pluginId;
    public string Description => "Local FreeExerciseDb Custom Config Factory";

    public FreeExerciseDbCustomConfigFactory()
    {
        var assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        ISettingsService<FreeExerciseDbConfig> settingsService = new JsonSettingsService<FreeExerciseDbConfig>(assemblyDir);
        _model = new LocalConfigureExerciseModel(settingsService);   
    }

    public FreeExerciseDbCustomConfigFactory(ISettingsService<FreeExerciseDbConfig> settingsService)
    {
        _model = new LocalConfigureExerciseModel(settingsService);
    }

    public bool Activate() => true;

    public IRoundCustomConfig Create() => new FreeExerciseDbCustomConfig(_model);

    public bool Deactivate() => true;
}