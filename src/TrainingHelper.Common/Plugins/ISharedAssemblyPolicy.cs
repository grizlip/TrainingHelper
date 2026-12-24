using System.Reflection;

namespace TrainingHelper.Common.Plugins;

public interface ISharedAssemblyPolicy
{
    bool IsShared(string assemblyName);
    Assembly Resolve(AssemblyName requested);
}
