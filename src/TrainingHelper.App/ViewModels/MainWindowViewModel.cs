using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using TrainingHelper.App.Settings;
using TrainingHelper.App.Models;
using TrainingHelper.Common.Settings;
using TrainingHelper.Common.Exercise;
using System.Collections.Generic;
using System.Threading;
using System.Linq;
using System.ComponentModel;

namespace TrainingHelper.App.ViewModels;

internal partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private TimeSpan _interval = TimeSpan.FromSeconds(5);

    [ObservableProperty]
    private TimeSpan _break = TimeSpan.FromSeconds(3);

    [ObservableProperty]
    private int _secondsPassed = 0;

    [ObservableProperty]
    private int _totalSeconds = 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveRoundCommand))]
    private int _selectedRoundIndex = 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PauseResumeCountdownCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCountdownCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddRoundCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveRoundCommand))]
    private bool _isCountdownInProgress = false;

    [ObservableProperty]
    private int _totalRounds = 1;

    [ObservableProperty]
    private int _currentRound = 1;

    [ObservableProperty]
    private bool _work = true;

    [ObservableProperty]
    private Bitmap? _photo;

    [ObservableProperty]
    private bool _showImages;

    [ObservableProperty]
    private bool _hasAudioDevices;

    [ObservableProperty]
    private ObservableCollection<string> _audioDevices = [];

    [ObservableProperty]
    private string? _selectedAudioDevice;

    [ObservableProperty]
    private ObservableCollection<RoundViewModel> _rounds = [];

    private bool IsCountdownNotInProgress() => !IsCountdownInProgress;

    private bool CanStart() => Rounds.Count > 0 && IsCountdownNotInProgress();

    private bool CanRemoveRound() => SelectedRoundIndex >= 0 && SelectedRoundIndex < Rounds.Count && IsCountdownNotInProgress();

    private readonly MainModel _model;
    private readonly AppSettings _settings;
    private readonly IEnumerable<IRoundCustomConfig> _roundCustomConfig;
    private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

    public MainWindowViewModel(MainModel model, ISettingsService<AppSettings> settingsService, IEnumerable<IRoundCustomConfig> roundCustomConfig)
    {
        _settings = settingsService.Load();
        _model = model;
        _roundCustomConfig = roundCustomConfig;
        _model.CountdownStateChanged += OnCountdownStateChanged;
        Interval = _settings.WorkTime;
        Break = _settings.BreakTime;

        AudioDevices = new ObservableCollection<string>(_model.AudioDevices);
        HasAudioDevices = AudioDevices.Count > 0;
        if (HasAudioDevices)
        {
            SelectedAudioDevice = model.SelectedAudioDevice;
        }

        Rounds.CollectionChanged += (s, e) =>
        {
            RemoveRoundCommand.NotifyCanExecuteChanged();
            StartCountdownCommand.NotifyCanExecuteChanged();
            TotalRounds = Rounds.Sum(r => r.Repetitions);
            switch (e.Action)
            {
                case System.Collections.Specialized.NotifyCollectionChangedAction.Add:
                    if (Rounds.Count == 1)
                    {
                        Rounds[0].PropertyChanged += FirstRound_PropertyChanged;
                    }
                    foreach (var r in Rounds)
                    {
                        r.PropertyChanged += RoundPropertyChanged;
                    }
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Remove:
                    if (e.OldItems?.Count > 0)
                    {
                        if (Rounds.Count == 0)
                        {
                            foreach (RoundViewModel oldItem in e.OldItems)
                            {
                                oldItem.PropertyChanged -= FirstRound_PropertyChanged;
                            }
                        }

                        foreach (RoundViewModel r in e.OldItems)
                        {
                            r.PropertyChanged -= RoundPropertyChanged;
                        }
                    }

                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Move:

                    foreach (RoundViewModel item in Rounds)
                    {
                        item.PropertyChanged -= FirstRound_PropertyChanged;
                    }
                    Rounds[0].PropertyChanged += FirstRound_PropertyChanged;
                    break;
            }
        };
    }

    partial void OnSelectedAudioDeviceChanged(string? value)
    {
        if (!string.IsNullOrEmpty(value) && AudioDevices.Contains(value))
        {
            _model.ChangeSelectedAudioDevice(value);
        }
        else
        {
            _logger.Warn($"Wrong value of requested audio device: {value}");
        }
    }

    partial void OnIntervalChanged(TimeSpan value)
    {
        TotalSeconds = (int)value.TotalSeconds;
    }

    private void OnCountdownStateChanged(object? sender, (int SecondsPassed, int TotalSeconds, int CurrentRound, bool Work, string ImagePath) e)
    {
        Work = e.Work;
        Photo?.Dispose();
        Photo = null;
        if (!string.IsNullOrEmpty(e.ImagePath))
        {
            Photo = new Bitmap(e.ImagePath);
            ShowImages = true;
        }
        else
        {
            ShowImages = false;
        }
        TotalSeconds = e.TotalSeconds;
        SecondsPassed = e.SecondsPassed;
        CurrentRound = e.CurrentRound;
    }

    [RelayCommand(CanExecute = nameof(IsCountdownNotInProgress))]
    private async Task AddRound()
    {
        Rounds.Add(new RoundViewModel(Interval, Break, true, _roundCustomConfig));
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

    [RelayCommand(CanExecute = nameof(IsCountdownInProgress))]
    private async Task StopCountdown()
    {
        await _model.StopCountdownAsync();
        UpdateGuiStateAfterStopCountdown();
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartCountdown(CancellationToken ct)
    {
        await StopCountdown();
        IsCountdownInProgress = true;

        var roundDefinitions = new List<RoundDefinition>();

        foreach (var round in Rounds)
        {
            roundDefinitions.Add(await round.GetRoundDefinitionAsync(ct));
        }
        await _model.StartCountdownAsync(roundDefinitions);
        UpdateGuiStateAfterStopCountdown();
    }

    [RelayCommand(CanExecute = nameof(IsCountdownInProgress))]
    private void PauseResumeCountdown()
    {
        _model.PauseResumeCountdown();
    }

    private void UpdateGuiStateAfterStopCountdown()
    {
        SecondsPassed = 0;
        TotalSeconds = (int)Interval.TotalSeconds;
        IsCountdownInProgress = false;
        CurrentRound = 1;
        Work = true;
        Photo?.Dispose();
        Photo = null;
    }

    private void FirstRound_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RoundViewModel.Interval))
        {
            Interval = Rounds[0].Interval;
        }
        else if (e.PropertyName == nameof(RoundViewModel.Break))
        {
            Break = Rounds[0].Break;
        }
    }

    private void RoundPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RoundViewModel.Repetitions))
        {
            TotalRounds = Rounds.Sum(r => r.Repetitions);
        }
    }
}
