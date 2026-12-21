using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class AdmissionApplication : AuditableEntity<Guid>, ITenantEntity
{
    private AdmissionApplication() { }

    public Guid TenantId { get; private set; }
    public Guid AdmissionCycleId { get; private set; }
    public string ApplicationNumber { get; private set; } = string.Empty;
    public string TrackingCodeHash { get; private set; } = string.Empty;

    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public DateOnly DateOfBirth { get; private set; }
    public string Gender { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;
    public string? GuardianName { get; private set; }
    public string? GuardianPhone { get; private set; }
    public ReservationCategory Category { get; private set; }

    public string PreviousQualification { get; private set; } = string.Empty;
    public string PreviousInstitution { get; private set; } = string.Empty;
    public string? PreviousBoard { get; private set; }
    public decimal PreviousPercentage { get; private set; }
    public int PassingYear { get; private set; }

    public Guid PreferredCourseId { get; private set; }
    public Guid? PreferredBranchId { get; private set; }
    public Guid? SecondCourseId { get; private set; }
    public Guid? SecondBranchId { get; private set; }

    public string CustomFormValuesJson { get; private set; } = "{}";

    public decimal? EntranceExamScore { get; private set; }
    public decimal MeritScore { get; private set; }
    public int? MeritRank { get; private set; }

    public AdmissionStage CurrentStage { get; private set; }
    public bool? IsEligible { get; private set; }
    public string? EligibilityNotes { get; private set; }
    public string? ReviewNotes { get; private set; }
    public string? RejectionReason { get; private set; }

    public bool ApplicationFeePaid { get; private set; }
    public bool AdmissionFeePaid { get; private set; }

    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public DateTimeOffset? EnrolledAtUtc { get; private set; }
    public string? GeneratedStudentId { get; private set; }
    public Guid? AssignedSectionId { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AdmissionApplication Create(
        Guid tenantId,
        Guid admissionCycleId,
        string applicationNumber,
        string trackingCodeHash,
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        DateOnly dateOfBirth,
        string gender,
        string address,
        string city,
        string state,
        string country,
        string? guardianName,
        string? guardianPhone,
        ReservationCategory category,
        string previousQualification,
        string previousInstitution,
        string? previousBoard,
        decimal previousPercentage,
        int passingYear,
        Guid preferredCourseId,
        Guid? preferredBranchId,
        Guid? secondCourseId,
        Guid? secondBranchId,
        string customFormValuesJson,
        bool submitImmediately,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AdmissionCycleId = admissionCycleId,
        ApplicationNumber = applicationNumber.Trim().ToUpperInvariant(),
        TrackingCodeHash = trackingCodeHash,
        FirstName = firstName.Trim(),
        LastName = lastName.Trim(),
        Email = email.Trim().ToLowerInvariant(),
        PhoneNumber = phoneNumber.Trim(),
        DateOfBirth = dateOfBirth,
        Gender = gender.Trim(),
        Address = address.Trim(),
        City = city.Trim(),
        State = state.Trim(),
        Country = country.Trim(),
        GuardianName = string.IsNullOrWhiteSpace(guardianName) ? null : guardianName.Trim(),
        GuardianPhone = string.IsNullOrWhiteSpace(guardianPhone) ? null : guardianPhone.Trim(),
        Category = category,
        PreviousQualification = previousQualification.Trim(),
        PreviousInstitution = previousInstitution.Trim(),
        PreviousBoard = string.IsNullOrWhiteSpace(previousBoard) ? null : previousBoard.Trim(),
        PreviousPercentage = Math.Clamp(previousPercentage, 0m, 100m),
        PassingYear = passingYear,
        PreferredCourseId = preferredCourseId,
        PreferredBranchId = preferredBranchId,
        SecondCourseId = secondCourseId,
        SecondBranchId = secondBranchId,
        CustomFormValuesJson = string.IsNullOrWhiteSpace(customFormValuesJson) ? "{}" : customFormValuesJson,
        MeritScore = Math.Clamp(previousPercentage, 0m, 100m),
        CurrentStage = submitImmediately ? AdmissionStage.Submitted : AdmissionStage.Draft,
        SubmittedAtUtc = submitImmediately ? now : null
    };

    public void SetStage(AdmissionStage stage, string? notes = null)
    {
        CurrentStage = stage;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            ReviewNotes = notes.Trim();
        }
    }

    public void SetEligibility(bool isEligible, string? notes, bool advanceStage)
    {
        IsEligible = isEligible;
        EligibilityNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (advanceStage)
        {
            CurrentStage = isEligible ? AdmissionStage.EligibilityReview : AdmissionStage.Rejected;
            if (!isEligible)
            {
                RejectionReason = EligibilityNotes ?? "Did not meet minimum eligibility criteria.";
            }
        }
    }

    public void UpdateMerit(decimal? entranceScore, decimal meritScore, int? rank, bool moveToMeritStage = true)
    {
        if (entranceScore.HasValue)
        {
            EntranceExamScore = entranceScore.Value;
        }

        MeritScore = Math.Round(Math.Max(0m, meritScore), 2);
        MeritRank = rank;
        if (moveToMeritStage && CurrentStage is AdmissionStage.Submitted or AdmissionStage.Verification or AdmissionStage.EligibilityReview)
        {
            CurrentStage = AdmissionStage.MeritSelection;
        }
    }

    public void MarkPayment(PaymentPurpose purpose)
    {
        if (purpose == PaymentPurpose.ApplicationFee)
        {
            ApplicationFeePaid = true;
            if (CurrentStage == AdmissionStage.Draft)
            {
                CurrentStage = AdmissionStage.Submitted;
            }
        }
        else
        {
            AdmissionFeePaid = true;
            if (CurrentStage is AdmissionStage.OfferIssued or AdmissionStage.Approved or AdmissionStage.SeatAllocated)
            {
                CurrentStage = AdmissionStage.FeePaid;
            }
        }
    }

    public void Approve(DateTimeOffset now, string? notes)
    {
        ApprovedAtUtc ??= now;
        CurrentStage = AdmissionStage.Approved;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            ReviewNotes = notes.Trim();
        }
    }

    public void Reject(string reason)
    {
        CurrentStage = AdmissionStage.Rejected;
        RejectionReason = reason.Trim();
    }

    public void CompleteEnrollment(string studentIdNumber, Guid? sectionId, DateTimeOffset now)
    {
        GeneratedStudentId = studentIdNumber;
        AssignedSectionId = sectionId;
        EnrolledAtUtc = now;
        CurrentStage = AdmissionStage.Enrolled;
    }
}
