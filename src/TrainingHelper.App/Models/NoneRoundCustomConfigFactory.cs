using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using TrainingHelper.Common.Exercise;

internal class NoneRoundCustomConfigFactory : IRoundCustomConfig
{
    public string Id => string.Empty;

    public string Description => "None";

    public Control ConfigurationControl => new Control();

    public bool Activate() => true;

    public bool Deactivate() => true;

    public async IAsyncEnumerable<string> GetImagesPaths([EnumeratorCancellation] CancellationToken ct)
    {
        await Task.CompletedTask;
        yield break;
    }
}
