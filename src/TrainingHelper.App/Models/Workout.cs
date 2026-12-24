using NLog;
using TrainingHelper.App.Settings;
using TrainingHelper.Common.Settings;
using TrainingHelper.Common.Sound;

namespace TrainingHelper.App.Models;

internal sealed class Workout : IAsyncDisposable
{
    public event EventHandler<WorkoutStateChangedArgs>? WorkoutStateChanged;
    public event EventHandler<bool>? CountdownInProgress;

    private CancellationTokenSource? _countdownCts;
    private readonly IPlaySound? _sound;
    private bool _pause;

    private readonly TimeSpan _countdownStart = TimeSpan.Zero;
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _maxBeepTime = TimeSpan.FromMilliseconds(200);
    private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

    public Workout(IPlaySound sound, ISettingsService<AppSettings> settingsService)
    {
        _sound = sound;
        _countdownStart = settingsService.Load().CountdownStart;
    }

    public async Task StartCountdownAsync(IEnumerable<RoundDefinition> roundDefinitions)
    {
        _countdownCts?.Cancel();
        _countdownCts?.Dispose();
        CountdownInProgress?.Invoke(this, true);
        _logger.Trace($"Countdown start.");
        _countdownCts = new CancellationTokenSource();
        await PlaySoundAsync(_sound != null ? _sound.PlayStartJingleAsync : null, _countdownCts.Token);

        int roundNumber = 1;
        foreach (var round in roundDefinitions)
        {
            for (int i = 0; i < round.Repetitions; i++)
            {
                if (!await DoIntervalAsync(round.Interval, round.Break, roundNumber, round.RoundImagesPaths))
                {
                    return;
                }
                roundNumber++;
            }
        }

        await PlaySoundAsync(_sound != null ? _sound.PlayEndJingleAsync : null, _countdownCts.Token);

        CountdownInProgress?.Invoke(this, false);
        _logger.Trace($"Countdown finished.");
        async Task<bool> DoIntervalAsync(TimeSpan workTime, TimeSpan breakTime, int currentRound, IEnumerable<string> currentImages)
        {
            if (_countdownCts.Token.IsCancellationRequested)
            {
                return false;
            }

            try
            {
                if (!await PlaySoundAsync(_sound != null ? _sound.PlayWorkJingleAsync : null, _countdownCts.Token) ||
                   !await CountdownAsync((int)workTime.TotalSeconds, true, currentRound, currentImages, _countdownCts.Token) ||
                   !await PlaySoundAsync(_sound != null ? _sound.PlayBreakJingleAsync : null, _countdownCts.Token) ||
                   !await CountdownAsync((int)breakTime.TotalSeconds, false, currentRound, Array.Empty<string>(), _countdownCts.Token))
                {
                    return false;
                }
            }
            catch (TaskCanceledException) { return false; }

            return true;
        }
    }

    public async Task StopCountdownAsync()
    {
        if (_countdownCts != null)
        {
            await _countdownCts.CancelAsync();
        }
        _pause = false;
        CountdownInProgress?.Invoke(this, false);
        _logger.Trace($"Countdown stopped.");
    }

    public void PauseResumeCountdown()
    {
        _pause = !_pause;
        if (_pause)
        {
            _logger.Trace("Countdown paused");
        }
        else
        {
            _logger.Trace($"Countdown resumed.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_countdownCts != null)
        {
            await _countdownCts.CancelAsync();
            _countdownCts.Dispose();
        }
    }

    private async Task<bool> CountdownAsync(int totalSeconds, bool work, int currentRound, IEnumerable<string> imagesPaths, CancellationToken token)
    {
        var secondsPassed = 0;
        using PeriodicTimer periodicTimer = new(_oneSecond);
        var imagesList = imagesPaths.ToList();
        try
        {
            while (await periodicTimer.WaitForNextTickAsync(token) && secondsPassed < totalSeconds)
            {
                if (_pause)
                {
                    continue;
                }
                secondsPassed++;

                WorkoutStateChanged?.Invoke(this, new(secondsPassed, totalSeconds, currentRound, work, imagesList.Count > 0 ? imagesList[secondsPassed % imagesList.Count] : string.Empty));

                if (totalSeconds - secondsPassed <= _countdownStart.TotalSeconds)
                {
                    using var oneSecondCts = new CancellationTokenSource();
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, oneSecondCts.Token);
                    oneSecondCts.CancelAfter(_maxBeepTime);
                    await PlaySoundAsync(_sound != null ? _sound.PlayCountdownJingleAsync : null, linkedCts.Token);
                }
            }
        }
        catch (OperationCanceledException) { return false; }

        return true;
    }

    private static async Task<bool> PlaySoundAsync(Func<CancellationToken, Task>? playFunction, CancellationToken ct)
    {
        try
        {
            await (playFunction != null ? playFunction(ct) : Task.CompletedTask);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error while trying to play sound");
        }

        return !ct.IsCancellationRequested;
    }

}
