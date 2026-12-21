using CollegeERP.Application.Abstractions;
using CollegeERP.Domain.Modules;

namespace CollegeERP.Application.System;

public sealed class ModuleRegistry : IModuleRegistry
{
    private readonly IReadOnlyCollection<ModuleDescriptor> _modules;

    public ModuleRegistry(IEnumerable<ModuleDescriptor> modules)
    {
        _modules = modules.ToList().AsReadOnly();
    }

    public IReadOnlyCollection<ModuleDescriptor> GetRegisteredModules() => _modules;
}
