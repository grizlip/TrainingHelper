using TrainingHelper.Common.Exercise;
using TrainingHelper.FreeExerciseDb.GUI.Models;

namespace TrainingHelper.FreeExerciseDb.CustomConfig;

internal sealed class ApiFreeExerciseDbCustomConfig : FreeExerciseDbCustomConfig, IRoundCustomConfig, IDisposable
{
    public string Id => "ApiFreeExerciseDbCustomConfig";

    public string Description => "REST API FreeExerciseDb Custom Config";

    private HttpClient? _httpClient;

    public override bool Activate()
    {
        _httpClient = new HttpClient();
        if (!base.Activate())
        {
            _httpClient?.Dispose();
            _httpClient = null;
            return false;
        }
        return true;
    }

    public override bool Deactivate()
    {
        _httpClient?.Dispose();
        _httpClient = null;
        return base.Deactivate();
    }

    public void Dispose()
    {
        Deactivate();
    }

    protected override IConfigureExerciseModel GetModel()
    {
        var apiUrl = _settingsService?.Load().FreeExerciseDbExerciseApiUrl;
        if (string.IsNullOrEmpty(apiUrl))
        {
            throw new InvalidOperationException("API URL is not configured.");
        }
        return new ApiConfigureExerciseModel(_httpClient ?? throw new InvalidOperationException("Not initialized."), apiUrl);
    }
}
