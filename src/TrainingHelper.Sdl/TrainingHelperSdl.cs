using Microsoft.Extensions.DependencyInjection;
using TrainingHelper.Common.Settings;
using TrainingHelper.Common.Settings.JSON;
using TrainingHelper.Common.Sound;
using TrainingHelper.Sdl.Settings;

namespace TrainingHelper.Sdl;

public static class TrainingHelperSdl
{
    public static void AddSdlSound(this IServiceCollection collection)
    {
        var soundConfig = new JsonSettingsService<SoundConfig>();
        collection.AddSingleton<ISettingsService<SoundConfig>>(soundConfig);

        if (soundConfig.Load().SoundFiles.Count == Enum.GetValues<SoundType>().Length)
        {
            Register<Mp3Sound>(collection);
        }
        else
        {
            Register<SDLSound>(collection);
        }
    }

    private static void Register<T>(IServiceCollection collection) where T : class, IPlaySound, IManageSoundDevice
    {
        collection.AddSingleton<T>();
        collection.AddSingleton<IPlaySound>(sp => sp.GetRequiredService<T>());
        collection.AddSingleton<IManageSoundDevice>(sp => sp.GetRequiredService<T>());
    }
}
