using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Tenancy;

public sealed class Campus : AuditableEntity<Guid>, ITenantEntity
{
    private Campus()
    {
    }

    public Guid TenantId { get; private set; }
    public Guid CollegeId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? AddressLine1 { get; private set; }
    public string? City { get; private set; }
    public string? State { get; private set; }
    public string? Country { get; private set; }
    public string? PostalCode { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }
    public int? StudentCapacity { get; private set; }
    public bool IsMainCampus { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId)
    {
        TenantId = tenantId;
        CollegeId = tenantId;
    }

    public static Campus Create(
        Guid tenantId,
        string code,
        string name,
        string? addressLine1,
        string? city,
        string? state,
        string? country,
        string? postalCode,
        string? phoneNumber,
        string? email,
        int? studentCapacity,
        bool isMainCampus)
    {
        return new Campus
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CollegeId = tenantId,
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            AddressLine1 = string.IsNullOrWhiteSpace(addressLine1) ? null : addressLine1.Trim(),
            City = string.IsNullOrWhiteSpace(city) ? null : city.Trim(),
            State = string.IsNullOrWhiteSpace(state) ? null : state.Trim(),
            Country = string.IsNullOrWhiteSpace(country) ? null : country.Trim(),
            PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
            StudentCapacity = studentCapacity,
            IsMainCampus = isMainCampus,
            IsActive = true
        };
    }

    public void Update(
        string name,
        string? addressLine1,
        string? city,
        string? state,
        string? country,
        string? postalCode,
        string? phoneNumber,
        string? email,
        int? studentCapacity,
        bool isMainCampus,
        bool isActive)
    {
        Name = name.Trim();
        AddressLine1 = string.IsNullOrWhiteSpace(addressLine1) ? null : addressLine1.Trim();
        City = string.IsNullOrWhiteSpace(city) ? null : city.Trim();
        State = string.IsNullOrWhiteSpace(state) ? null : state.Trim();
        Country = string.IsNullOrWhiteSpace(country) ? null : country.Trim();
        PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim();
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        StudentCapacity = studentCapacity;
        IsMainCampus = isMainCampus;
        IsActive = isActive;
    }

    public void SetMainCampus(bool isMain)
    {
        IsMainCampus = isMain;
    }
}
