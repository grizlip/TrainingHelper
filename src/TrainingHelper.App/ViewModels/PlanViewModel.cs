using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using TrainingHelper.App.Models;
using TrainingHelper.App.Settings;
using TrainingHelper.Common.Exercise;
using TrainingHelper.Common.Settings;

namespace TrainingHelper.App.ViewModels;

internal sealed partial class PlanViewModel : ObservableObject
{
    public event EventHandler? RoundsChanged;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveRoundCommand))]
    public partial int SelectedRoundIndex
    {
        get; set;
    }

    [ObservableProperty]
    public partial ObservableCollection<RoundViewModel> Rounds { get; set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveRoundCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddRoundCommand))]
    public partial bool CountdownNotInProgress
    {
        get; set;
    }

    private readonly AppSettings _settings;
    private readonly IEnumerable<IRoundCustomConfig> _roundCustomConfig;
    private readonly Workout _workout;
    private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

    public PlanViewModel(ISettingsService<AppSettings> settingsService, IEnumerable<IRoundCustomConfig> roundCustomConfig, Workout workout)
    {
        CountdownNotInProgress = true;
        _workout = workout;
        _workout.CountdownInProgress += (s, e) =>
        {
            CountdownNotInProgress = !e;
        };
        _settings = settingsService.Load();
        _roundCustomConfig = roundCustomConfig;

        Rounds.CollectionChanged += (s, e) =>
        {
            switch (e.Action)
            {
                case System.Collections.Specialized.NotifyCollectionChangedAction.Add:
                    foreach (var r in Rounds)
                    {
                        r.PropertyChanged += RoundPropertyChanged;
                    }
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Remove:
                    if (e.OldItems?.Count > 0)
                    {
                        foreach (RoundViewModel r in e.OldItems)
                        {
                            r.PropertyChanged -= RoundPropertyChanged;
                        }
                    }
                    break;
            }
            RemoveRoundCommand.NotifyCanExecuteChanged();
        };
    }

    [RelayCommand(CanExecute = nameof(CountdownNotInProgress))]
    private async Task AddRound()
    {
        Rounds.Add(new RoundViewModel(_settings.WorkTime, _settings.BreakTime, true, _roundCustomConfig));
    }

    [RelayCommand(CanExecute = nameof(CanRemoveRound))]
    private async Task RemoveRound()
    {
        if (Rounds.Count > 0 && SelectedRoundIndex >= 0 && SelectedRoundIndex < Rounds.Count)
        {
            Rounds.RemoveAt(SelectedRoundIndex);
        }
        else
        {
            _logger.Warn($"Can't remove round at index {SelectedRoundIndex}. Rounds count: {Rounds.Count}");
        }
    }

    private void RoundPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RoundViewModel.Interval) ||
            e.PropertyName == nameof(RoundViewModel.Break) ||
            e.PropertyName == nameof(RoundViewModel.Repetitions))
        {
            RoundsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool CanRemoveRound() => SelectedRoundIndex >= 0 && SelectedRoundIndex < Rounds.Count && CountdownNotInProgress;
}
