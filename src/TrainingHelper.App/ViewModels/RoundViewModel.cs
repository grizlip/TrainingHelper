using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using TrainingHelper.App.Models;
using TrainingHelper.Common.Exercise;

namespace TrainingHelper.App.ViewModels;

internal partial class RoundViewModel : ObservableObject
{
    [ObservableProperty]
    private TimeSpan _interval;

    [ObservableProperty]
    private TimeSpan _break;

    [ObservableProperty]
    private bool _work;

    [ObservableProperty]
    private int _repetitions = 1;

    [ObservableProperty]
    private Control? _customConfigControl;

    [ObservableProperty]
    private ObservableCollection<IRoundCustomConfig> _customRoundsConfigs = [];

    [ObservableProperty]
    private IRoundCustomConfig _roundCustomConfig;

    public RoundViewModel(TimeSpan interval, TimeSpan breakTime, bool work, IEnumerable<IRoundCustomConfig> customRoundConfigs)
    {
        _interval = interval;
        _break = breakTime;
        _work = work;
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

        return new RoundDefinition()
        {
            Break = Break,
            Interval = Interval,
            Work = Work,
            Repetitions = Repetitions,
            RoundImagesPaths = images
        };
    }

    partial void OnRoundCustomConfigChanging(IRoundCustomConfig value)
    {
        CustomConfigControl = value.ConfigurationControl;
    }
}
