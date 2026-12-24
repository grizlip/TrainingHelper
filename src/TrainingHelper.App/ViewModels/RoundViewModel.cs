using System.Collections.ObjectModel;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using TrainingHelper.App.Models;
using TrainingHelper.Common.Exercise;

namespace TrainingHelper.App.ViewModels;

internal sealed partial class RoundViewModel : ObservableObject
{
    [ObservableProperty]
    public partial TimeSpan Interval
    {
        get;
        set;
    }


    [ObservableProperty]
    public partial TimeSpan Break
    {
        get;
        set;
    }


    [ObservableProperty]
    public partial bool Work
    {
        get;
        set;
    }
    [ObservableProperty]
    public partial int Repetitions { get; set; } = 1;


    [ObservableProperty]
    public partial Control? CustomConfigControl
    {
        get;
        set;
    }


    [ObservableProperty]
    public partial ObservableCollection<IRoundCustomConfig> CustomRoundsConfigs { get; set; } = [];


    [ObservableProperty]
    public partial IRoundCustomConfig RoundCustomConfig
    {
        get;
        set;
    }


    public RoundViewModel(TimeSpan interval, TimeSpan breakTime, bool work, IEnumerable<IRoundCustomConfig> customRoundConfigs)
    {
        Interval = interval;
        Break = breakTime;
        Work = work;
        CustomRoundsConfigs = new ObservableCollection<IRoundCustomConfig>(customRoundConfigs)
        {
            new NoneRoundCustomConfigFactory()
        };
        RoundCustomConfig = CustomRoundsConfigs.First(item => item.Id == string.Empty);
    }

    public async Task<RoundDefinition> GetRoundDefinitionAsync(CancellationToken ct)
    {
        List<string> images = [];

        if (RoundCustomConfig != null)
        {
            await foreach (var path in RoundCustomConfig.GetImagesPaths(ct))
            {
                images.Add(path);
            }
        }

        return new RoundDefinition(Interval, Break, Work, Repetitions, images);
    }

    partial void OnRoundCustomConfigChanging(IRoundCustomConfig value)
    {
        CustomConfigControl = value.ConfigurationControl;
    }
}
