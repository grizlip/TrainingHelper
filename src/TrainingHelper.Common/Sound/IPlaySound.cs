namespace TrainingHelper.Common.Sound;

public interface IPlaySound
{
    Task PlayWorkJingleAsync(CancellationToken ct);
    Task PlayBreakJingleAsync(CancellationToken ct);
    Task PlayStartJingleAsync(CancellationToken ct);
    Task PlayEndJingleAsync(CancellationToken ct);
    Task PlayCountdownJingleAsync(CancellationToken ct);
}
