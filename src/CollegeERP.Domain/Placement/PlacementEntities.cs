using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Placement;

public sealed class PlacementCompany : AuditableEntity<Guid>, ITenantEntity
{
    private PlacementCompany() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Industry { get; private set; } = "Technology";
    public string? WebsiteUrl { get; private set; }
    public string? HeadquartersCity { get; private set; }
    public CompanyTier Tier { get; private set; } = CompanyTier.Tier1;
    public CompanyStatus Status { get; private set; } = CompanyStatus.Approved;
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static PlacementCompany Create(
        Guid tenantId,
        string code,
        string name,
        string industry,
        string? websiteUrl,
        string? headquartersCity,
        CompanyTier tier,
        string? description) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Industry = string.IsNullOrWhiteSpace(industry) ? "Technology" : industry.Trim(),
        WebsiteUrl = string.IsNullOrWhiteSpace(websiteUrl) ? null : websiteUrl.Trim(),
        HeadquartersCity = string.IsNullOrWhiteSpace(headquartersCity) ? null : headquartersCity.Trim(),
        Tier = tier,
        Status = CompanyStatus.Approved,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
    };

    public void SetStatus(CompanyStatus status) => Status = status;
}

public sealed class PlacementRecruiter : AuditableEntity<Guid>, ITenantEntity
{
    private PlacementRecruiter() { }

    public Guid TenantId { get; private set; }
    public Guid CompanyId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Designation { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public bool IsPrimaryContact { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static PlacementRecruiter Create(
        Guid tenantId,
        Guid companyId,
        string fullName,
        string designation,
        string email,
        string phoneNumber,
        bool isPrimaryContact) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CompanyId = companyId,
        FullName = fullName.Trim(),
        Designation = string.IsNullOrWhiteSpace(designation) ? "Campus Recruiter" : designation.Trim(),
        Email = email.Trim().ToLowerInvariant(),
        PhoneNumber = phoneNumber.Trim(),
        IsPrimaryContact = isPrimaryContact,
        IsActive = true
    };
}

public sealed class PlacementDrive : AuditableEntity<Guid>, ITenantEntity
{
    private PlacementDrive() { }

    public Guid TenantId { get; private set; }
    public string DriveCode { get; private set; } = string.Empty;
    public Guid CompanyId { get; private set; }
    public Guid? RecruiterId { get; private set; }
    public Guid? AcademicYearId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string JobRole { get; private set; } = string.Empty;
    public OpportunityType OpportunityType { get; private set; } = OpportunityType.FullTime;
    public string Location { get; private set; } = string.Empty;
    public decimal PackageCtcMin { get; private set; }
    public decimal PackageCtcMax { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public DateTimeOffset ApplicationDeadlineUtc { get; private set; }
    public DateTimeOffset? DriveDateUtc { get; private set; }
    public PlacementDriveStatus Status { get; private set; } = PlacementDriveStatus.Open;
    public string SelectionStagesCsv { get; private set; } = "Resume Screening,Online Test,Technical Interview,HR Interview";

    // Eligibility criteria
    public decimal MinimumCgpa { get; private set; }
    public int MaxActiveBacklogs { get; private set; }
    public string? AllowedBranchIdsCsv { get; private set; }
    public int? MinimumYearOfStudy { get; private set; }
    public bool AllowAlumni { get; private set; }
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static PlacementDrive Create(
        Guid tenantId,
        string driveCode,
        Guid companyId,
        Guid? recruiterId,
        Guid? academicYearId,
        string title,
        string jobRole,
        OpportunityType opportunityType,
        string location,
        decimal packageCtcMin,
        decimal packageCtcMax,
        string currencyCode,
        DateTimeOffset applicationDeadlineUtc,
        DateTimeOffset? driveDateUtc,
        string? selectionStagesCsv,
        decimal minimumCgpa,
        int maxActiveBacklogs,
        string? allowedBranchIdsCsv,
        int? minimumYearOfStudy,
        bool allowAlumni,
        string? description) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        DriveCode = driveCode.Trim().ToUpperInvariant(),
        CompanyId = companyId,
        RecruiterId = recruiterId,
        AcademicYearId = academicYearId,
        Title = title.Trim(),
        JobRole = jobRole.Trim(),
        OpportunityType = opportunityType,
        Location = string.IsNullOrWhiteSpace(location) ? "Campus / Remote" : location.Trim(),
        PackageCtcMin = Math.Max(0m, Math.Round(packageCtcMin, 2, MidpointRounding.AwayFromZero)),
        PackageCtcMax = Math.Max(Math.Max(0m, packageCtcMin), Math.Round(packageCtcMax, 2, MidpointRounding.AwayFromZero)),
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        ApplicationDeadlineUtc = applicationDeadlineUtc,
        DriveDateUtc = driveDateUtc,
        Status = PlacementDriveStatus.Open,
        SelectionStagesCsv = string.IsNullOrWhiteSpace(selectionStagesCsv)
            ? "Resume Screening,Technical Interview,HR Interview"
            : selectionStagesCsv.Trim(),
        MinimumCgpa = Math.Clamp(Math.Round(minimumCgpa, 2, MidpointRounding.AwayFromZero), 0m, 10m),
        MaxActiveBacklogs = Math.Clamp(maxActiveBacklogs, 0, 20),
        AllowedBranchIdsCsv = string.IsNullOrWhiteSpace(allowedBranchIdsCsv) ? null : allowedBranchIdsCsv.Trim(),
        MinimumYearOfStudy = minimumYearOfStudy,
        AllowAlumni = allowAlumni,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
    };

    public void SetStatus(PlacementDriveStatus status) => Status = status;
}

public sealed class StudentResume : AuditableEntity<Guid>, ITenantEntity
{
    private StudentResume() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = "application/pdf";
    public long SizeBytes { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public string? SkillsCsv { get; private set; }
    public string? PortfolioUrl { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsVerified { get; private set; }
    public string? VerifiedBy { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentResume Create(
        Guid tenantId,
        Guid studentId,
        string title,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey,
        string? skillsCsv,
        string? portfolioUrl,
        bool isDefault) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        Title = title.Trim(),
        FileName = fileName.Trim(),
        ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/pdf" : contentType.Trim(),
        SizeBytes = Math.Max(0, sizeBytes),
        StorageKey = storageKey,
        SkillsCsv = string.IsNullOrWhiteSpace(skillsCsv) ? null : skillsCsv.Trim(),
        PortfolioUrl = string.IsNullOrWhiteSpace(portfolioUrl) ? null : portfolioUrl.Trim(),
        IsDefault = isDefault,
        IsVerified = false
    };

    public void SetDefault(bool isDefault) => IsDefault = isDefault;
    public void Verify(string actor)
    {
        IsVerified = true;
        VerifiedBy = actor.Trim();
    }
}

public sealed class PlacementApplication : AuditableEntity<Guid>, ITenantEntity
{
    private PlacementApplication() { }

    public Guid TenantId { get; private set; }
    public string ApplicationNumber { get; private set; } = string.Empty;
    public Guid PlacementDriveId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid? StudentResumeId { get; private set; }
    public string CurrentStage { get; private set; } = "Applied";
    public PlacementApplicationStatus Status { get; private set; } = PlacementApplicationStatus.Applied;
    public decimal StudentCgpaSnapshot { get; private set; }
    public int ActiveBacklogsSnapshot { get; private set; }
    public string? StageNotes { get; private set; }
    public DateTimeOffset AppliedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static PlacementApplication Create(
        Guid tenantId,
        string applicationNumber,
        Guid placementDriveId,
        Guid studentId,
        Guid? studentResumeId,
        decimal cgpaSnapshot,
        int activeBacklogsSnapshot,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ApplicationNumber = applicationNumber.Trim().ToUpperInvariant(),
        PlacementDriveId = placementDriveId,
        StudentId = studentId,
        StudentResumeId = studentResumeId,
        CurrentStage = "Applied",
        Status = PlacementApplicationStatus.Applied,
        StudentCgpaSnapshot = cgpaSnapshot,
        ActiveBacklogsSnapshot = activeBacklogsSnapshot,
        AppliedAtUtc = now
    };

    public void AdvanceStage(string stageName, PlacementApplicationStatus status, string? notes)
    {
        if (Status == PlacementApplicationStatus.Withdrawn)
        {
            throw new InvalidOperationException("Withdrawn applications cannot be updated.");
        }

        if (!string.IsNullOrWhiteSpace(stageName))
        {
            CurrentStage = stageName.Trim();
        }
        Status = status;
        StageNotes = string.IsNullOrWhiteSpace(notes) ? StageNotes : notes.Trim();
    }

    public void Withdraw()
    {
        if (Status == PlacementApplicationStatus.Selected)
        {
            throw new InvalidOperationException("Selected applications cannot be withdrawn once offered.");
        }

        Status = PlacementApplicationStatus.Withdrawn;
    }
}

public sealed class PlacementInterviewSchedule : AuditableEntity<Guid>, ITenantEntity
{
    private PlacementInterviewSchedule() { }

    public Guid TenantId { get; private set; }
    public Guid PlacementDriveId { get; private set; }
    public Guid PlacementApplicationId { get; private set; }
    public string RoundName { get; private set; } = string.Empty;
    public int RoundNumber { get; private set; } = 1;
    public DateTimeOffset ScheduledStartUtc { get; private set; }
    public DateTimeOffset ScheduledEndUtc { get; private set; }
    public InterviewMode Mode { get; private set; } = InterviewMode.VideoCall;
    public string LocationOrMeetingLink { get; private set; } = string.Empty;
    public string PanelMembers { get; private set; } = string.Empty;
    public InterviewStatus Status { get; private set; } = InterviewStatus.Scheduled;
    public InterviewOutcome Outcome { get; private set; } = InterviewOutcome.Pending;
    public decimal? FeedbackScore { get; private set; }
    public string? FeedbackNotes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static PlacementInterviewSchedule Create(
        Guid tenantId,
        Guid driveId,
        Guid applicationId,
        string roundName,
        int roundNumber,
        DateTimeOffset scheduledStartUtc,
        DateTimeOffset scheduledEndUtc,
        InterviewMode mode,
        string locationOrMeetingLink,
        string panelMembers) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        PlacementDriveId = driveId,
        PlacementApplicationId = applicationId,
        RoundName = roundName.Trim(),
        RoundNumber = Math.Clamp(roundNumber, 1, 15),
        ScheduledStartUtc = scheduledStartUtc,
        ScheduledEndUtc = scheduledEndUtc <= scheduledStartUtc ? scheduledStartUtc.AddMinutes(45) : scheduledEndUtc,
        Mode = mode,
        LocationOrMeetingLink = locationOrMeetingLink.Trim(),
        PanelMembers = panelMembers.Trim(),
        Status = InterviewStatus.Scheduled,
        Outcome = InterviewOutcome.Pending
    };

    public void RecordOutcome(InterviewOutcome outcome, decimal? score, string? feedbackNotes)
    {
        Status = InterviewStatus.Completed;
        Outcome = outcome;
        FeedbackScore = score;
        FeedbackNotes = string.IsNullOrWhiteSpace(feedbackNotes) ? null : feedbackNotes.Trim();
    }
}

public sealed class PlacementOfferLetter : AuditableEntity<Guid>, ITenantEntity
{
    private PlacementOfferLetter() { }

    public Guid TenantId { get; private set; }
    public string OfferNumber { get; private set; } = string.Empty;
    public Guid PlacementDriveId { get; private set; }
    public Guid PlacementApplicationId { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid StudentId { get; private set; }
    public string JobTitle { get; private set; } = string.Empty;
    public decimal AnnualPackageCtc { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public DateOnly? JoiningDate { get; private set; }
    public DateTimeOffset OfferIssuedAtUtc { get; private set; }
    public DateOnly? AcceptanceDeadlineDate { get; private set; }
    public OfferLetterStatus Status { get; private set; } = OfferLetterStatus.Issued;
    public DateTimeOffset? StudentResponseAtUtc { get; private set; }
    public string? OfferDocumentStorageKey { get; private set; }
    public string? OfferDocumentFileName { get; private set; }
    public string? OfferDocumentContentType { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static PlacementOfferLetter Create(
        Guid tenantId,
        string offerNumber,
        Guid driveId,
        Guid applicationId,
        Guid companyId,
        Guid studentId,
        string jobTitle,
        decimal annualPackageCtc,
        string currencyCode,
        DateOnly? joiningDate,
        DateTimeOffset issuedAtUtc,
        DateOnly? acceptanceDeadlineDate,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        OfferNumber = offerNumber.Trim().ToUpperInvariant(),
        PlacementDriveId = driveId,
        PlacementApplicationId = applicationId,
        CompanyId = companyId,
        StudentId = studentId,
        JobTitle = jobTitle.Trim(),
        AnnualPackageCtc = Math.Max(0m, Math.Round(annualPackageCtc, 2, MidpointRounding.AwayFromZero)),
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        JoiningDate = joiningDate,
        OfferIssuedAtUtc = issuedAtUtc,
        AcceptanceDeadlineDate = acceptanceDeadlineDate,
        Status = OfferLetterStatus.Issued,
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public void AttachDocument(string storageKey, string fileName, string contentType)
    {
        OfferDocumentStorageKey = storageKey;
        OfferDocumentFileName = fileName.Trim();
        OfferDocumentContentType = string.IsNullOrWhiteSpace(contentType) ? "application/pdf" : contentType.Trim();
    }

    public void Respond(bool accept, DateTimeOffset now, string? remarks)
    {
        if (Status != OfferLetterStatus.Issued)
        {
            throw new InvalidOperationException($"Offer letter in '{Status}' status cannot be responded to.");
        }

        Status = accept ? OfferLetterStatus.Accepted : OfferLetterStatus.Declined;
        StudentResponseAtUtc = now;
        if (!string.IsNullOrWhiteSpace(remarks))
        {
            Remarks = remarks.Trim();
        }
    }
}

public sealed class StudentInternship : AuditableEntity<Guid>, ITenantEntity
{
    private StudentInternship() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid? CompanyId { get; private set; }
    public string CompanyName { get; private set; } = string.Empty;
    public string RoleTitle { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public decimal MonthlyStipend { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public string? FacultyMentorName { get; private set; }
    public string? IndustrySupervisorName { get; private set; }
    public InternshipStatus Status { get; private set; } = InternshipStatus.Active;
    public string? EvaluationRemarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentInternship Create(
        Guid tenantId,
        Guid studentId,
        Guid? companyId,
        string companyName,
        string roleTitle,
        DateOnly startDate,
        DateOnly? endDate,
        decimal monthlyStipend,
        string currencyCode,
        string? facultyMentorName,
        string? industrySupervisorName) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        CompanyId = companyId,
        CompanyName = companyName.Trim(),
        RoleTitle = roleTitle.Trim(),
        StartDate = startDate,
        EndDate = endDate,
        MonthlyStipend = Math.Max(0m, Math.Round(monthlyStipend, 2, MidpointRounding.AwayFromZero)),
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        FacultyMentorName = string.IsNullOrWhiteSpace(facultyMentorName) ? null : facultyMentorName.Trim(),
        IndustrySupervisorName = string.IsNullOrWhiteSpace(industrySupervisorName) ? null : industrySupervisorName.Trim(),
        Status = InternshipStatus.Active
    };

    public void UpdateStatus(InternshipStatus status, DateOnly? endDate, string? evaluationRemarks)
    {
        Status = status;
        if (endDate.HasValue) EndDate = endDate;
        if (!string.IsNullOrWhiteSpace(evaluationRemarks)) EvaluationRemarks = evaluationRemarks.Trim();
    }
}

public sealed class AlumniPlacementRecord : AuditableEntity<Guid>, ITenantEntity
{
    private AlumniPlacementRecord() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public int GraduationYear { get; private set; }
    public string CompanyName { get; private set; } = string.Empty;
    public string JobTitle { get; private set; } = string.Empty;
    public string? Location { get; private set; }
    public decimal? AnnualPackage { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public DateOnly EmploymentStartDate { get; private set; }
    public bool IsCurrentRole { get; private set; } = true;
    public bool IsHigherStudies { get; private set; }
    public string? InstitutionName { get; private set; }
    public string? LinkedInUrl { get; private set; }
    public string? VerifiedBy { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AlumniPlacementRecord Create(
        Guid tenantId,
        Guid studentId,
        int graduationYear,
        string companyName,
        string jobTitle,
        string? location,
        decimal? annualPackage,
        string currencyCode,
        DateOnly employmentStartDate,
        bool isCurrentRole,
        bool isHigherStudies,
        string? institutionName,
        string? linkedInUrl,
        string? verifiedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        GraduationYear = graduationYear,
        CompanyName = companyName.Trim(),
        JobTitle = jobTitle.Trim(),
        Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim(),
        AnnualPackage = annualPackage.HasValue ? Math.Max(0m, Math.Round(annualPackage.Value, 2, MidpointRounding.AwayFromZero)) : null,
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        EmploymentStartDate = employmentStartDate,
        IsCurrentRole = isCurrentRole,
        IsHigherStudies = isHigherStudies,
        InstitutionName = string.IsNullOrWhiteSpace(institutionName) ? null : institutionName.Trim(),
        LinkedInUrl = string.IsNullOrWhiteSpace(linkedInUrl) ? null : linkedInUrl.Trim(),
        VerifiedBy = string.IsNullOrWhiteSpace(verifiedBy) ? null : verifiedBy.Trim()
    };
}
