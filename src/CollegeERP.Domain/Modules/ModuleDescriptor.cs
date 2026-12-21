namespace CollegeERP.Domain.Modules;

/// <summary>
/// Describes a bounded-context module inside the modular monolith.
/// </summary>
public interface IModuleDescriptor
{
    string Key { get; }
    string Name { get; }
    string Version { get; }
    string SchemaName { get; }
    string Description { get; }
    bool IsEnabled { get; }
}

public sealed record ModuleDescriptor(
    string Key,
    string Name,
    string Version,
    string SchemaName,
    string Description,
    bool IsEnabled = true) : IModuleDescriptor;
