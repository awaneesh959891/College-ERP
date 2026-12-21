using CollegeERP.Application.Identity.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Identity.Validators;

public sealed class CreateRoleRequestValidator : AbstractValidator<CreateRoleRequest>
{
    public CreateRoleRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Role name is required.")
            .Length(2, 64)
            .Matches("^[a-zA-Z0-9 _-]+$").WithMessage("Role name may only contain letters, numbers, spaces, hyphens, and underscores.");
        RuleFor(x => x.Description).NotEmpty().MaximumLength(256);
    }
}

public sealed class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Role name is required.")
            .Length(2, 64)
            .Matches("^[a-zA-Z0-9 _-]+$").WithMessage("Role name may only contain letters, numbers, spaces, hyphens, and underscores.");
        RuleFor(x => x.Description).NotEmpty().MaximumLength(256);
    }
}

public sealed class AssignRolePermissionsRequestValidator : AbstractValidator<AssignRolePermissionsRequest>
{
    public AssignRolePermissionsRequestValidator()
    {
        RuleFor(x => x.PermissionCodes).NotNull();
    }
}

public sealed class InviteUserRequestValidator : AbstractValidator<InviteUserRequest>
{
    public InviteUserRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.FirstName).NotEmpty().Length(2, 80);
        RuleFor(x => x.LastName).NotEmpty().Length(2, 80);
        RuleFor(x => x.RoleId).NotEmpty();
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().Length(2, 80);
        RuleFor(x => x.LastName).NotEmpty().Length(2, 80);
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
        RuleFor(x => x.JobTitle).MaximumLength(120);
    }
}

public sealed class AssignUserRolesRequestValidator : AbstractValidator<AssignUserRolesRequest>
{
    public AssignUserRolesRequestValidator()
    {
        RuleFor(x => x.RoleIds)
            .NotNull()
            .Must(ids => ids.Count > 0)
            .WithMessage("At least one role must be assigned.");
    }
}

public sealed class UserFilterRequestValidator : AbstractValidator<UserFilterRequest>
{
    public UserFilterRequestValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.SortDirection)
            .Must(dir => string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class LoginHistoryFilterRequestValidator : AbstractValidator<LoginHistoryFilterRequest>
{
    public LoginHistoryFilterRequestValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.SortDirection)
            .Must(dir => string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(dir, "desc", StringComparison.OrdinalIgnoreCase));
    }
}
