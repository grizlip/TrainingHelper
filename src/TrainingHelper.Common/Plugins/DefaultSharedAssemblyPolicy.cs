using System.Reflection;
using System.Runtime.Loader;

namespace TrainingHelper.Common.Plugins;

public class DefaultSharedAssemblyPolicy : ISharedAssemblyPolicy
{
    private readonly HashSet<string> _sharedNames;

    public DefaultSharedAssemblyPolicy()
    {
        _sharedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // Plugin contract
            "TrainingHelper.Common",

            // Avalonia framework
            "Avalonia",
            "Avalonia.Base",
            "Avalonia.Controls",
            "Avalonia.Desktop",
            "Avalonia.Markup",
            "Avalonia.Markup.Xaml"
        };
    }

    public bool IsShared(string assemblyName)
    {
        return _sharedNames.Contains(assemblyName);
    }

    public Assembly Resolve(AssemblyName requested)
    {
        if (requested == null)
        {
            throw new ArgumentNullException(nameof(requested));
        }
        if (requested.Name == null || !IsShared(requested.Name))
        {
            throw new InvalidOperationException($"Assembly '{requested.Name}' is not shared.");
        }

        var hostAssembly = AssemblyLoadContext.Default.LoadFromAssemblyName(requested);
        var hostName = hostAssembly.GetName();

        if (requested.Version != null && requested.Version != hostName.Version)
        {
            throw new FileLoadException($"Shared assembly version mismatch: {requested.Name}. Plugin requires {requested.Version}, host provides {hostName.Version}.");
        }

        var requestedToken = requested.GetPublicKeyToken() ?? [];
        var hostToken = hostName.GetPublicKeyToken() ?? [];

        if (!requestedToken.SequenceEqual(hostToken))
        {
            throw new FileLoadException($"Public key token mismatch for {requested.Name}.");
        }

        return hostAssembly;
    }
}

