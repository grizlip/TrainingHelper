using Avalonia.Controls;

namespace TrainingHelper.Common.Exercise;

public interface IRoundCustomConfig
{
    Control ConfigurationControl { get; }
    IAsyncEnumerable<string> GetImagesPaths(CancellationToken ct);
}