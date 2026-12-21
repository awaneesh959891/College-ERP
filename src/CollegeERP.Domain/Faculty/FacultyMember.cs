using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Faculty;

public sealed class FacultyMember : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyMember() { }

    public Guid TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public string EmployeeCode { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string? MiddleName { get; private set; }
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public string? AlternatePhone { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public string Gender { get; private set; } = "Unspecified";
    public string? PhotoUrl { get; private set; }

    public string AddressLine1 { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;
    public string? PostalCode { get; private set; }

    public Guid? CampusId { get; private set; }
    public Guid? PrimaryDepartmentId { get; private set; }
    public FacultyDesignation Designation { get; private set; }
    public EmploymentType EmploymentType { get; private set; }
    public string? Specialization { get; private set; }
    public DateOnly JoiningDate { get; private set; }
    public DateOnly? ProbationEndDate { get; private set; }
    public DateOnly? RelievingDate { get; private set; }
    public decimal MaxWeeklyHours { get; private set; } = 18m;
    public string? OfficeLocation { get; private set; }

    public FacultyStatus Status { get; private set; } = FacultyStatus.Onboarding;
    public bool OnboardingCompleted { get; private set; }
    public string? StatusReason { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public string FullName => string.IsNullOrWhiteSpace(MiddleName)
        ? $"{FirstName} {LastName}".Trim()
        : $"{FirstName} {MiddleName} {LastName}".Trim();

    public static FacultyMember Create(
        Guid tenantId,
        string employeeCode,
        string firstName,
        string? middleName,
        string lastName,
        string email,
        string phoneNumber,
        DateOnly? dateOfBirth,
        string gender,
        string addressLine1,
        string city,
        string state,
        string country,
        string? postalCode,
        Guid? campusId,
        Guid? primaryDepartmentId,
        FacultyDesignation designation,
        EmploymentType employmentType,
        string? specialization,
        DateOnly joiningDate,
        DateOnly? probationEndDate,
        decimal maxWeeklyHours,
        string? officeLocation,
        Guid? userId,
        bool startActive) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        UserId = userId,
        EmployeeCode = employeeCode.Trim().ToUpperInvariant(),
        FirstName = firstName.Trim(),
        MiddleName = TrimOrNull(middleName),
        LastName = lastName.Trim(),
        Email = email.Trim().ToLowerInvariant(),
        PhoneNumber = phoneNumber.Trim(),
        DateOfBirth = dateOfBirth,
        Gender = string.IsNullOrWhiteSpace(gender) ? "Unspecified" : gender.Trim(),
        AddressLine1 = addressLine1.Trim(),
        City = city.Trim(),
        State = state.Trim(),
        Country = country.Trim(),
        PostalCode = TrimOrNull(postalCode),
        CampusId = campusId,
        PrimaryDepartmentId = primaryDepartmentId,
        Designation = designation,
        EmploymentType = employmentType,
        Specialization = TrimOrNull(specialization),
        JoiningDate = joiningDate,
        ProbationEndDate = probationEndDate,
        MaxWeeklyHours = Math.Clamp(maxWeeklyHours <= 0m ? 18m : maxWeeklyHours, 1m, 60m),
        OfficeLocation = TrimOrNull(officeLocation),
        Status = startActive ? FacultyStatus.Active : FacultyStatus.Onboarding,
        OnboardingCompleted = startActive
    };

    public void UpdateProfile(
        string firstName,
        string? middleName,
        string lastName,
        string phoneNumber,
        string? alternatePhone,
        DateOnly? dateOfBirth,
        string gender,
        string addressLine1,
        string city,
        string state,
        string country,
        string? postalCode,
        string? specialization,
        string? officeLocation,
        string? photoUrl)
    {
        FirstName = firstName.Trim();
        MiddleName = TrimOrNull(middleName);
        LastName = lastName.Trim();
        PhoneNumber = phoneNumber.Trim();
        AlternatePhone = TrimOrNull(alternatePhone);
        DateOfBirth = dateOfBirth;
        Gender = string.IsNullOrWhiteSpace(gender) ? Gender : gender.Trim();
        AddressLine1 = addressLine1.Trim();
        City = city.Trim();
        State = state.Trim();
        Country = country.Trim();
        PostalCode = TrimOrNull(postalCode);
        Specialization = TrimOrNull(specialization);
        OfficeLocation = TrimOrNull(officeLocation);
        PhotoUrl = TrimOrNull(photoUrl);
    }

    public void UpdateSelfServiceProfile(
        string phoneNumber,
        string? alternatePhone,
        string addressLine1,
        string city,
        string state,
        string country,
        string? postalCode,
        string? officeLocation,
        string? specialization)
    {
        PhoneNumber = phoneNumber.Trim();
        AlternatePhone = TrimOrNull(alternatePhone);
        AddressLine1 = addressLine1.Trim();
        City = city.Trim();
        State = state.Trim();
        Country = country.Trim();
        PostalCode = TrimOrNull(postalCode);
        OfficeLocation = TrimOrNull(officeLocation);
        Specialization = TrimOrNull(specialization);
    }

    public void UpdateEmployment(
        Guid? campusId,
        Guid? primaryDepartmentId,
        FacultyDesignation designation,
        EmploymentType employmentType,
        DateOnly? probationEndDate,
        decimal maxWeeklyHours)
    {
        CampusId = campusId;
        PrimaryDepartmentId = primaryDepartmentId;
        Designation = designation;
        EmploymentType = employmentType;
        ProbationEndDate = probationEndDate;
        MaxWeeklyHours = Math.Clamp(maxWeeklyHours, 1m, 60m);
    }

    public void CompleteOnboarding()
    {
        OnboardingCompleted = true;
        if (Status == FacultyStatus.Onboarding)
        {
            Status = FacultyStatus.Active;
            StatusReason = "Onboarding completed";
        }
    }

    public void ChangeStatus(FacultyStatus status, string? reason, DateOnly? relievingDate)
    {
        Status = status;
        StatusReason = TrimOrNull(reason);
        if (status is FacultyStatus.Resigned or FacultyStatus.Retired)
        {
            RelievingDate = relievingDate;
        }
        else if (status == FacultyStatus.Active)
        {
            OnboardingCompleted = true;
            RelievingDate = null;
        }
    }

    public void LinkUser(Guid? userId) => UserId = userId;

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
