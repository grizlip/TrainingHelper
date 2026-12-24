using Avalonia.Controls;
using TrainingHelper.Common.Plugins;

namespace TrainingHelper.Common.Exercise;

public interface IRoundCustomConfig : IPlugin
{
    Control ConfigurationControl
    {
        get;
    }
    IAsyncEnumerable<string> GetImagesPaths(CancellationToken ct);
}
