using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Tenancy;

public sealed class College : AuditableEntity<Guid>, ITenantEntity
{
    private College()
    {
    }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? ShortName { get; private set; }
    public string? AffiliationNumber { get; private set; }
    public string? AccreditationGrade { get; private set; }
    public int? EstablishedYear { get; private set; }
    public string? WebsiteUrl { get; private set; }

    // Contact Information
    public string PrimaryContactName { get; private set; } = string.Empty;
    public string PrimaryEmail { get; private set; } = string.Empty;
    public string? SupportEmail { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? AddressLine1 { get; private set; }
    public string? AddressLine2 { get; private set; }
    public string? City { get; private set; }
    public string? State { get; private set; }
    public string? Country { get; private set; }
    public string? PostalCode { get; private set; }

    // Branding & Theme Settings
    public string PrimaryColor { get; private set; } = "#6366f1";
    public string SecondaryColor { get; private set; } = "#0ea5e9";
    public string AccentColor { get; private set; } = "#10b981";
    public string ThemeMode { get; private set; } = "system";
    public string? CustomDomain { get; private set; }
    public string? CustomCssNotes { get; private set; }
    public string? LogoStorageKey { get; private set; }
    public string? LogoFileName { get; private set; }
    public string? LogoContentType { get; private set; }

    // Academic Configuration
    public string AcademicYearStartMonth { get; private set; } = "August";
    public string CurrentAcademicYear { get; private set; } = "2026-2027";
    public AcademicSystemType AcademicSystem { get; private set; } = AcademicSystemType.Semester;
    public GradingScaleType GradingScale { get; private set; } = GradingScaleType.Cgpa10;
    public decimal MinimumAttendancePercentage { get; private set; } = 75.00m;
    public string TimeZone { get; private set; } = "Asia/Kolkata";
    public string CurrencyCode { get; private set; } = "INR";
    public string Locale { get; private set; } = "en-IN";

    // Lifecycle & Onboarding
    public CollegeStatus Status { get; private set; } = CollegeStatus.PendingApproval;
    public int OnboardingStep { get; private set; } = 1;
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? RejectedAtUtc { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset? SuspendedAtUtc { get; private set; }
    public string? SuspensionReason { get; private set; }

    public void SetTenantId(Guid tenantId)
    {
        TenantId = tenantId == Guid.Empty ? Id : tenantId;
    }

    public static College Register(
        Guid id,
        string code,
        string slug,
        string name,
        string? shortName,
        string primaryContactName,
        string primaryEmail,
        string? phoneNumber,
        string? city,
        string? state,
        string? country,
        bool startAsOnboarding)
    {
        var collegeId = id == Guid.Empty ? Guid.NewGuid() : id;
        return new College
        {
            Id = collegeId,
            TenantId = collegeId,
            Code = code.Trim().ToUpperInvariant(),
            Slug = slug.Trim().ToLowerInvariant(),
            Name = name.Trim(),
            ShortName = string.IsNullOrWhiteSpace(shortName) ? null : shortName.Trim(),
            PrimaryContactName = primaryContactName.Trim(),
            PrimaryEmail = primaryEmail.Trim().ToLowerInvariant(),
            PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
            City = string.IsNullOrWhiteSpace(city) ? null : city.Trim(),
            State = string.IsNullOrWhiteSpace(state) ? null : state.Trim(),
            Country = string.IsNullOrWhiteSpace(country) ? null : country.Trim(),
            Status = startAsOnboarding ? CollegeStatus.Onboarding : CollegeStatus.PendingApproval,
            OnboardingStep = startAsOnboarding ? 2 : 1
        };
    }

    public void UpdateProfile(
        string name,
        string? shortName,
        string? affiliationNumber,
        string? accreditationGrade,
        int? establishedYear,
        string? websiteUrl)
    {
        Name = name.Trim();
        ShortName = string.IsNullOrWhiteSpace(shortName) ? null : shortName.Trim();
        AffiliationNumber = string.IsNullOrWhiteSpace(affiliationNumber) ? null : affiliationNumber.Trim();
        AccreditationGrade = string.IsNullOrWhiteSpace(accreditationGrade) ? null : accreditationGrade.Trim();
        EstablishedYear = establishedYear;
        WebsiteUrl = string.IsNullOrWhiteSpace(websiteUrl) ? null : websiteUrl.Trim();
    }

    public void UpdateContact(
        string primaryContactName,
        string primaryEmail,
        string? supportEmail,
        string? phoneNumber,
        string? addressLine1,
        string? addressLine2,
        string? city,
        string? state,
        string? country,
        string? postalCode)
    {
        PrimaryContactName = primaryContactName.Trim();
        PrimaryEmail = primaryEmail.Trim().ToLowerInvariant();
        SupportEmail = string.IsNullOrWhiteSpace(supportEmail) ? null : supportEmail.Trim().ToLowerInvariant();
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        AddressLine1 = string.IsNullOrWhiteSpace(addressLine1) ? null : addressLine1.Trim();
        AddressLine2 = string.IsNullOrWhiteSpace(addressLine2) ? null : addressLine2.Trim();
        City = string.IsNullOrWhiteSpace(city) ? null : city.Trim();
        State = string.IsNullOrWhiteSpace(state) ? null : state.Trim();
        Country = string.IsNullOrWhiteSpace(country) ? null : country.Trim();
        PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim();
    }

    public void UpdateBranding(
        string primaryColor,
        string secondaryColor,
        string accentColor,
        string themeMode,
        string? customDomain,
        string? customCssNotes)
    {
        PrimaryColor = primaryColor.Trim();
        SecondaryColor = secondaryColor.Trim();
        AccentColor = accentColor.Trim();
        ThemeMode = string.IsNullOrWhiteSpace(themeMode) ? "system" : themeMode.Trim().ToLowerInvariant();
        CustomDomain = string.IsNullOrWhiteSpace(customDomain) ? null : customDomain.Trim().ToLowerInvariant();
        CustomCssNotes = string.IsNullOrWhiteSpace(customCssNotes) ? null : customCssNotes.Trim();
    }

    public void SetLogo(string storageKey, string fileName, string contentType)
    {
        LogoStorageKey = storageKey.Trim();
        LogoFileName = fileName.Trim();
        LogoContentType = contentType.Trim();
    }

    public void ClearLogo()
    {
        LogoStorageKey = null;
        LogoFileName = null;
        LogoContentType = null;
    }

    public void UpdateAcademicConfiguration(
        string academicYearStartMonth,
        string currentAcademicYear,
        AcademicSystemType academicSystem,
        GradingScaleType gradingScale,
        decimal minimumAttendancePercentage,
        string timeZone,
        string currencyCode,
        string locale)
    {
        AcademicYearStartMonth = academicYearStartMonth.Trim();
        CurrentAcademicYear = currentAcademicYear.Trim();
        AcademicSystem = academicSystem;
        GradingScale = gradingScale;
        MinimumAttendancePercentage = minimumAttendancePercentage;
        TimeZone = timeZone.Trim();
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Locale = locale.Trim();
    }

    public void AdvanceOnboardingStep(int step, bool markActive)
    {
        OnboardingStep = Math.Clamp(step, 1, 5);
        if (markActive && Status is CollegeStatus.Onboarding or CollegeStatus.PendingApproval)
        {
            Status = CollegeStatus.Active;
            OnboardingStep = 5;
        }
    }

    public void Approve(DateTimeOffset approvedAtUtc, string? approvedBy, bool activateImmediately)
    {
        ApprovedAtUtc = approvedAtUtc;
        ApprovedBy = approvedBy;
        RejectedAtUtc = null;
        RejectionReason = null;
        SuspendedAtUtc = null;
        SuspensionReason = null;
        Status = activateImmediately ? CollegeStatus.Active : CollegeStatus.Onboarding;
        if (activateImmediately)
        {
            OnboardingStep = 5;
        }
        else if (OnboardingStep < 2)
        {
            OnboardingStep = 2;
        }
    }

    public void Reject(DateTimeOffset rejectedAtUtc, string reason)
    {
        RejectedAtUtc = rejectedAtUtc;
        RejectionReason = reason.Trim();
        Status = CollegeStatus.Rejected;
    }

    public void Activate()
    {
        Status = CollegeStatus.Active;
        SuspendedAtUtc = null;
        SuspensionReason = null;
        OnboardingStep = Math.Max(OnboardingStep, 5);
    }

    public void Deactivate()
    {
        Status = CollegeStatus.Inactive;
    }

    public void Suspend(DateTimeOffset suspendedAtUtc, string reason)
    {
        Status = CollegeStatus.Suspended;
        SuspendedAtUtc = suspendedAtUtc;
        SuspensionReason = reason.Trim();
    }

    public void Resume()
    {
        Status = CollegeStatus.Active;
        SuspendedAtUtc = null;
        SuspensionReason = null;
    }
}
