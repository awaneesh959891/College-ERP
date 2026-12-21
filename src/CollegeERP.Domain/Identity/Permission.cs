using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Identity;

public sealed class Permission : Entity<Guid>
{
    private Permission()
    {
    }

    private Permission(
        Guid id,
        string code,
        string module,
        string name,
        string description,
        RoleScope scope) : base(id)
    {
        Code = code;
        Module = module;
        Name = name;
        Description = description;
        Scope = scope;
    }

    public string Code { get; private set; } = string.Empty;
    public string Module { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public RoleScope Scope { get; private set; }

    public static Permission Create(string code, string module, string name, string description, RoleScope scope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(module);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new Permission(
            Guid.NewGuid(),
            code.Trim(),
            module.Trim(),
            name.Trim(),
            description.Trim(),
            scope);
    }
}
