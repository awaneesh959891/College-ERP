using CollegeERP.Domain.Modules;

namespace CollegeERP.Application.Abstractions;

public interface IModuleRegistry
{
    IReadOnlyCollection<ModuleDescriptor> GetRegisteredModules();
}
