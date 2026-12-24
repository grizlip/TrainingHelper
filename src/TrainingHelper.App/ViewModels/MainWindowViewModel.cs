using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NLog;
using TrainingHelper.App.Models;
using TrainingHelper.Common.Sound;

namespace TrainingHelper.App.ViewModels;

internal sealed partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    public partial PlanViewModel PlanViewModel
    {
        get;
        set;
    }

    [ObservableProperty]
    public partial int SecondsPassed { get; set; } = 0;

    [ObservableProperty]
    public partial int TotalSeconds { get; set; } = 0;

    [ObservableProperty]
    public partial int RoundSecondsPassed { get; set; } = 0;

    [ObservableProperty]
    public partial int RoundTotalSeconds { get; set; } = 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCountdownCommand))]
    [NotifyCanExecuteChangedFor(nameof(PauseResumeCountdownCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCountdownCommand))]
    public partial bool IsCountdownInProgress { get; set; } = false;

    [ObservableProperty]
    public partial int TotalRounds { get; set; } = 0;

    [ObservableProperty]
    public partial int CurrentRound { get; set; } = 0;

    [ObservableProperty]
    public partial bool Work { get; set; } = true;

    [ObservableProperty]
    public partial Bitmap? Photo
    {
        get;
        set;
    }

    [ObservableProperty]
    public partial bool ShowImages
    {
        get;
        set;
    }

    [ObservableProperty]
    public partial bool HasAudioDevices
    {
        get;
        set;
    }

    [ObservableProperty]
    public partial ObservableCollection<string> AudioDevices { get; set; } = [];

    [ObservableProperty]
    public partial string? SelectedAudioDevice
    {
        get;
        set;
    }

    private bool CanStart() => PlanViewModel.Rounds.Count > 0 && !IsCountdownInProgress;

    private readonly Workout _workout;
    private readonly IManageSoundDevice _manageSoundDevice;

    private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

    public MainWindowViewModel(Workout workout, PlanViewModel planViewModel, IManageSoundDevice manageSoundDevice)
    {
        _manageSoundDevice = manageSoundDevice;
        PlanViewModel = planViewModel;
        PlanViewModel.Rounds.CollectionChanged += (s, e) =>
        {
            TotalRounds = PlanViewModel.Rounds.Sum(r => r.Repetitions);
            if (PlanViewModel.Rounds.Count > 0)
            {
                UpdateCurrentRound(PlanViewModel.Rounds[0].Interval, 1);
            }
            else
            {
                UpdateCurrentRound(TimeSpan.Zero, 0);
            }
            UpdateTotalSeconds();
            StartCountdownCommand.NotifyCanExecuteChanged();
        };
        PlanViewModel.RoundsChanged += (s, a) =>
        {
            TotalRounds = PlanViewModel.Rounds.Sum(r => r.Repetitions);
            UpdateCurrentRound(PlanViewModel.Rounds[0].Interval, 1);
            UpdateTotalSeconds();

        };

        _workout = workout;
        _workout.WorkoutStateChanged += OnCountdownStateChanged;
        _workout.CountdownInProgress += OnCountdownInProgress;
        RoundTotalSeconds = 0;
        RoundSecondsPassed = 0;

        AudioDevices = new ObservableCollection<string>(_manageSoundDevice.SoundDevicesNames ?? []);
        HasAudioDevices = AudioDevices.Count > 0;
        if (HasAudioDevices)
        {
            SelectedAudioDevice = _manageSoundDevice.SelectedAudioDevice;
        }
    }

    partial void OnSelectedAudioDeviceChanged(string? value)
    {
        if (!string.IsNullOrEmpty(value) && AudioDevices.Contains(value))
        {

            _logger.Trace($"Changed audio device to {value}");
            try
            {
                _manageSoundDevice?.ChangeAudioDevice(value);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"Error while trying to change audio device to {value}");
            }
        }
        else
        {
            _logger.Warn($"Wrong value of requested audio device: {value}");
        }
    }

    private void OnCountdownInProgress(object? sender, bool e)
    {
        IsCountdownInProgress = e;
    }

    private void OnCountdownStateChanged(object? sender, WorkoutStateChangedArgs e)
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
        RoundTotalSeconds = e.TotalSeconds;
        RoundSecondsPassed = e.SecondsPassed;
        CurrentRound = e.CurrentRound;
        SecondsPassed++;
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartCountdown(CancellationToken ct)
    {
        await StopCountdown();

        var roundDefinitions = new List<RoundDefinition>();

        foreach (var round in PlanViewModel.Rounds)
        {
            roundDefinitions.Add(await round.GetRoundDefinitionAsync(ct));
        }
        await _workout.StartCountdownAsync(roundDefinitions);
        UpdateGuiStateAfterStopCountdown();
    }

    [RelayCommand(CanExecute = nameof(IsCountdownInProgress))]
    private async Task StopCountdown()
    {
        await _workout.StopCountdownAsync();
        UpdateGuiStateAfterStopCountdown();
    }

    [RelayCommand(CanExecute = nameof(IsCountdownInProgress))]
    private void PauseResumeCountdown()
    {
        _workout.PauseResumeCountdown();
    }

    private void UpdateGuiStateAfterStopCountdown()
    {
        if (PlanViewModel.Rounds.Count > 0)
        {
            RoundTotalSeconds = (int)PlanViewModel.Rounds[0].Interval.TotalSeconds;
            CurrentRound = 1;
        }
        else
        {
            RoundTotalSeconds = 0;
            CurrentRound = 0;
        }
        RoundSecondsPassed = 0;
        SecondsPassed = 0;
        UpdateTotalSeconds();
        Work = true;
        Photo?.Dispose();
        Photo = null;
    }

    private void UpdateCurrentRound(TimeSpan interval, int currentRound)
    {
        RoundTotalSeconds = (int)interval.TotalSeconds;
        CurrentRound = currentRound;
    }

    private void UpdateTotalSeconds()
    {
        TotalSeconds = PlanViewModel.Rounds.Sum(round => ((int)round.Interval.TotalSeconds + (int)round.Break.TotalSeconds) * round.Repetitions);
    }
}
