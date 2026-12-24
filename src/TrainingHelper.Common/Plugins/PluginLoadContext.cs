using System.Reflection;
using System.Runtime.Loader;
using NLog;

namespace TrainingHelper.Common.Plugins;

internal sealed class PluginLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;
    private readonly ISharedAssemblyPolicy _sharedPolicy;
    private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

    public PluginLoadContext(string pluginPath, ISharedAssemblyPolicy sharedPolicy)
        : base(name: Path.GetFileNameWithoutExtension(pluginPath), isCollectible: false)
    {
        _resolver = new AssemblyDependencyResolver(pluginPath);
        _sharedPolicy = sharedPolicy;
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var name = assemblyName.Name;

        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        //Resolve explicitly shared assemblies from the host.
        if (_sharedPolicy.IsShared(name))
        {
            return _sharedPolicy.Resolve(assemblyName);
        }

        //Resolve plugin-private dependencies.
        var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);

        if (assemblyPath != null)
        {
            return LoadFromAssemblyPath(assemblyPath);
        }

        //Let the runtime perform normal fallback resolution.
        return null;
    }

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var libraryPath = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);

        if (libraryPath != null)
        {
            return LoadUnmanagedDllFromPath(libraryPath);
        }

        _logger.Warn($"Unmanaged DLL {unmanagedDllName} not found in plugin path.");

        return IntPtr.Zero;
    }
}
