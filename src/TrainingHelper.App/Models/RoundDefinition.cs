namespace TrainingHelper.App.Models;

internal sealed record RoundDefinition(TimeSpan Interval, TimeSpan Break, bool Work, int Repetitions, IEnumerable<string> RoundImagesPaths);
