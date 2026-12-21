using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Students;

public sealed class Student : AuditableEntity<Guid>, ITenantEntity
{
    private Student() { }

    public Guid TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public Guid? AdmissionApplicationId { get; private set; }

    public string StudentIdNumber { get; private set; } = string.Empty;
    public string? RollNumber { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string? MiddleName { get; private set; }
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public string? AlternatePhone { get; private set; }
    public DateOnly DateOfBirth { get; private set; }
    public StudentGender Gender { get; private set; }
    public string? BloodGroup { get; private set; }
    public string Nationality { get; private set; } = "Domestic";
    public string? ReservationCategory { get; private set; }
    public string? PhotoUrl { get; private set; }

    public string AddressLine1 { get; private set; } = string.Empty;
    public string? AddressLine2 { get; private set; }
    public string City { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;
    public string? PostalCode { get; private set; }

    public Guid? CampusId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? AcademicProgramId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid? CurrentSemesterId { get; private set; }
    public Guid? SectionId { get; private set; }

    public int CurrentYearOfStudy { get; private set; } = 1;
    public string BatchLabel { get; private set; } = string.Empty;
    public DateOnly AdmissionDate { get; private set; }
    public DateOnly? ExpectedGraduationDate { get; private set; }
    public string EnrollmentType { get; private set; } = "Regular";

    public decimal CumulativeGpa { get; private set; }
    public decimal AttendancePercentage { get; private set; } = 100m;
    public decimal TotalCreditsEarned { get; private set; }

    public StudentStatus Status { get; private set; } = StudentStatus.Active;
    public string? StatusReason { get; private set; }
    public DateTimeOffset? StatusChangedAtUtc { get; private set; }
    public DateTimeOffset? SuspendedUntilUtc { get; private set; }
    public DateOnly? WithdrawalDate { get; private set; }
    public DateOnly? AlumniGraduationDate { get; private set; }
    public string? AlumniEmail { get; private set; }
    public string? CurrentEmployer { get; private set; }
    public string? TransferredToCollegeName { get; private set; }

    // Campus Services (Hostel & Transport)
    public bool IsHostelResident { get; private set; }
    public string? HostelBlockName { get; private set; }
    public string? HostelRoomNumber { get; private set; }
    public string? HostelBedNumber { get; private set; }
    public string? HostelWardenName { get; private set; }
    public string? HostelWardenPhone { get; private set; }
    public string? HostelFeeStatus { get; private set; }

    public bool UsesTransport { get; private set; }
    public string? TransportRouteName { get; private set; }
    public string? TransportBusNumber { get; private set; }
    public string? TransportPickupStop { get; private set; }
    public string? TransportPickupTime { get; private set; }
    public string? TransportDriverName { get; private set; }
    public string? TransportDriverPhone { get; private set; }
    public string? TransportPassNumber { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public string FullName => string.IsNullOrWhiteSpace(MiddleName)
        ? $"{FirstName} {LastName}".Trim()
        : $"{FirstName} {MiddleName} {LastName}".Trim();

    public static Student Create(
        Guid tenantId,
        string studentIdNumber,
        string firstName,
        string? middleName,
        string lastName,
        string email,
        string phoneNumber,
        DateOnly dateOfBirth,
        StudentGender gender,
        string? bloodGroup,
        string nationality,
        string? reservationCategory,
        string addressLine1,
        string? addressLine2,
        string city,
        string state,
        string country,
        string? postalCode,
        Guid? campusId,
        Guid? departmentId,
        Guid? academicProgramId,
        Guid courseId,
        Guid? branchId,
        Guid academicYearId,
        Guid? currentSemesterId,
        Guid? sectionId,
        int currentYearOfStudy,
        string batchLabel,
        DateOnly admissionDate,
        DateOnly? expectedGraduationDate,
        string enrollmentType,
        string? rollNumber,
        Guid? admissionApplicationId,
        Guid? userId,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        UserId = userId,
        AdmissionApplicationId = admissionApplicationId,
        StudentIdNumber = studentIdNumber.Trim().ToUpperInvariant(),
        RollNumber = TrimOrNull(rollNumber),
        FirstName = firstName.Trim(),
        MiddleName = TrimOrNull(middleName),
        LastName = lastName.Trim(),
        Email = email.Trim().ToLowerInvariant(),
        PhoneNumber = phoneNumber.Trim(),
        DateOfBirth = dateOfBirth,
        Gender = gender,
        BloodGroup = TrimOrNull(bloodGroup),
        Nationality = string.IsNullOrWhiteSpace(nationality) ? "Domestic" : nationality.Trim(),
        ReservationCategory = TrimOrNull(reservationCategory),
        AddressLine1 = addressLine1.Trim(),
        AddressLine2 = TrimOrNull(addressLine2),
        City = city.Trim(),
        State = state.Trim(),
        Country = country.Trim(),
        PostalCode = TrimOrNull(postalCode),
        CampusId = campusId,
        DepartmentId = departmentId,
        AcademicProgramId = academicProgramId,
        CourseId = courseId,
        BranchId = branchId,
        AcademicYearId = academicYearId,
        CurrentSemesterId = currentSemesterId,
        SectionId = sectionId,
        CurrentYearOfStudy = Math.Max(1, currentYearOfStudy),
        BatchLabel = batchLabel.Trim(),
        AdmissionDate = admissionDate,
        ExpectedGraduationDate = expectedGraduationDate,
        EnrollmentType = string.IsNullOrWhiteSpace(enrollmentType) ? "Regular" : enrollmentType.Trim(),
        Status = StudentStatus.Active,
        StatusChangedAtUtc = now
    };

    public void UpdatePersonalInfo(
        string firstName,
        string? middleName,
        string lastName,
        string phoneNumber,
        string? alternatePhone,
        DateOnly dateOfBirth,
        StudentGender gender,
        string? bloodGroup,
        string nationality,
        string? reservationCategory,
        string addressLine1,
        string? addressLine2,
        string city,
        string state,
        string country,
        string? postalCode,
        string? photoUrl)
    {
        FirstName = firstName.Trim();
        MiddleName = TrimOrNull(middleName);
        LastName = lastName.Trim();
        PhoneNumber = phoneNumber.Trim();
        AlternatePhone = TrimOrNull(alternatePhone);
        DateOfBirth = dateOfBirth;
        Gender = gender;
        BloodGroup = TrimOrNull(bloodGroup);
        Nationality = string.IsNullOrWhiteSpace(nationality) ? "Domestic" : nationality.Trim();
        ReservationCategory = TrimOrNull(reservationCategory);
        AddressLine1 = addressLine1.Trim();
        AddressLine2 = TrimOrNull(addressLine2);
        City = city.Trim();
        State = state.Trim();
        Country = country.Trim();
        PostalCode = TrimOrNull(postalCode);
        PhotoUrl = TrimOrNull(photoUrl);
    }

    public void UpdateSelfServiceProfile(
        string phoneNumber,
        string? alternatePhone,
        string addressLine1,
        string? addressLine2,
        string city,
        string state,
        string country,
        string? postalCode)
    {
        PhoneNumber = phoneNumber.Trim();
        AlternatePhone = TrimOrNull(alternatePhone);
        AddressLine1 = addressLine1.Trim();
        AddressLine2 = TrimOrNull(addressLine2);
        City = city.Trim();
        State = state.Trim();
        Country = country.Trim();
        PostalCode = TrimOrNull(postalCode);
    }

    public void UpdateEnrollment(
        string? rollNumber,
        Guid? campusId,
        Guid? departmentId,
        Guid? academicProgramId,
        Guid courseId,
        Guid? branchId,
        Guid academicYearId,
        Guid? currentSemesterId,
        Guid? sectionId,
        int currentYearOfStudy,
        string batchLabel,
        DateOnly? expectedGraduationDate,
        string enrollmentType)
    {
        RollNumber = TrimOrNull(rollNumber);
        CampusId = campusId;
        DepartmentId = departmentId;
        AcademicProgramId = academicProgramId;
        CourseId = courseId;
        BranchId = branchId;
        AcademicYearId = academicYearId;
        CurrentSemesterId = currentSemesterId;
        SectionId = sectionId;
        CurrentYearOfStudy = Math.Max(1, currentYearOfStudy);
        BatchLabel = batchLabel.Trim();
        ExpectedGraduationDate = expectedGraduationDate;
        EnrollmentType = string.IsNullOrWhiteSpace(enrollmentType) ? "Regular" : enrollmentType.Trim();
    }

    public void UpdateCampusServices(
        bool isHostelResident,
        string? hostelBlockName,
        string? hostelRoomNumber,
        string? hostelBedNumber,
        string? hostelWardenName,
        string? hostelWardenPhone,
        string? hostelFeeStatus,
        bool usesTransport,
        string? transportRouteName,
        string? transportBusNumber,
        string? transportPickupStop,
        string? transportPickupTime,
        string? transportDriverName,
        string? transportDriverPhone,
        string? transportPassNumber)
    {
        IsHostelResident = isHostelResident;
        HostelBlockName = isHostelResident ? TrimOrNull(hostelBlockName) : null;
        HostelRoomNumber = isHostelResident ? TrimOrNull(hostelRoomNumber) : null;
        HostelBedNumber = isHostelResident ? TrimOrNull(hostelBedNumber) : null;
        HostelWardenName = isHostelResident ? TrimOrNull(hostelWardenName) : null;
        HostelWardenPhone = isHostelResident ? TrimOrNull(hostelWardenPhone) : null;
        HostelFeeStatus = isHostelResident ? TrimOrNull(hostelFeeStatus) : null;

        UsesTransport = usesTransport;
        TransportRouteName = usesTransport ? TrimOrNull(transportRouteName) : null;
        TransportBusNumber = usesTransport ? TrimOrNull(transportBusNumber) : null;
        TransportPickupStop = usesTransport ? TrimOrNull(transportPickupStop) : null;
        TransportPickupTime = usesTransport ? TrimOrNull(transportPickupTime) : null;
        TransportDriverName = usesTransport ? TrimOrNull(transportDriverName) : null;
        TransportDriverPhone = usesTransport ? TrimOrNull(transportDriverPhone) : null;
        TransportPassNumber = usesTransport ? TrimOrNull(transportPassNumber) : null;
    }

    public void LinkUser(Guid? userId) => UserId = userId;

    public void UpdateAcademicStanding(decimal cumulativeGpa, decimal attendancePercentage, decimal totalCreditsEarned)
    {
        CumulativeGpa = Math.Round(Math.Clamp(cumulativeGpa, 0m, 10m), 2);
        AttendancePercentage = Math.Round(Math.Clamp(attendancePercentage, 0m, 100m), 2);
        TotalCreditsEarned = Math.Max(0m, totalCreditsEarned);
    }

    public void Promote(
        Guid targetAcademicYearId,
        Guid? targetSemesterId,
        Guid? targetSectionId,
        int targetYearOfStudy,
        string? remarks,
        DateTimeOffset now)
    {
        if (Status is StudentStatus.Withdrawn or StudentStatus.TransferredOut or StudentStatus.Alumni)
        {
            throw new InvalidOperationException($"Cannot promote a student whose status is '{Status}'.");
        }

        AcademicYearId = targetAcademicYearId;
        CurrentSemesterId = targetSemesterId;
        if (targetSectionId.HasValue)
        {
            SectionId = targetSectionId;
        }
        CurrentYearOfStudy = Math.Max(1, targetYearOfStudy);
        Status = StudentStatus.Active;
        StatusReason = TrimOrNull(remarks) ?? "Promoted to next term";
        StatusChangedAtUtc = now;
    }

    public void TransferBranch(
        Guid newDepartmentId,
        Guid newCourseId,
        Guid? newBranchId,
        Guid? newSectionId,
        string reason,
        DateTimeOffset now)
    {
        if (Status is StudentStatus.Withdrawn or StudentStatus.TransferredOut or StudentStatus.Alumni)
        {
            throw new InvalidOperationException($"Cannot transfer branch for a student whose status is '{Status}'.");
        }

        DepartmentId = newDepartmentId;
        CourseId = newCourseId;
        BranchId = newBranchId;
        SectionId = newSectionId;
        StatusReason = reason.Trim();
        StatusChangedAtUtc = now;
    }

    public void TransferCollege(string destinationCollegeName, DateOnly transferDate, string reason, DateTimeOffset now)
    {
        if (Status is StudentStatus.Withdrawn or StudentStatus.TransferredOut)
        {
            throw new InvalidOperationException($"Student is already '{Status}'.");
        }

        Status = StudentStatus.TransferredOut;
        TransferredToCollegeName = destinationCollegeName.Trim();
        WithdrawalDate = transferDate;
        StatusReason = reason.Trim();
        StatusChangedAtUtc = now;
    }

    public void Suspend(string reason, DateTimeOffset? suspendedUntilUtc, DateTimeOffset now)
    {
        if (Status is StudentStatus.Withdrawn or StudentStatus.TransferredOut or StudentStatus.Alumni)
        {
            throw new InvalidOperationException($"Cannot suspend a student whose status is '{Status}'.");
        }

        Status = StudentStatus.Suspended;
        StatusReason = reason.Trim();
        SuspendedUntilUtc = suspendedUntilUtc;
        StatusChangedAtUtc = now;
    }

    public void Reinstate(string remarks, DateTimeOffset now)
    {
        if (Status is StudentStatus.TransferredOut or StudentStatus.Alumni)
        {
            throw new InvalidOperationException($"Cannot reinstate a student whose status is '{Status}'.");
        }

        Status = StudentStatus.Active;
        SuspendedUntilUtc = null;
        WithdrawalDate = null;
        StatusReason = remarks.Trim();
        StatusChangedAtUtc = now;
    }

    public void Withdraw(DateOnly withdrawalDate, string reason, DateTimeOffset now)
    {
        if (Status is StudentStatus.Withdrawn or StudentStatus.Alumni)
        {
            throw new InvalidOperationException($"Student is already '{Status}'.");
        }

        Status = StudentStatus.Withdrawn;
        WithdrawalDate = withdrawalDate;
        StatusReason = reason.Trim();
        StatusChangedAtUtc = now;
    }

    public void ConvertToAlumni(
        DateOnly graduationDate,
        string? alumniEmail,
        string? currentEmployer,
        string remarks,
        DateTimeOffset now)
    {
        if (Status is StudentStatus.Withdrawn or StudentStatus.TransferredOut)
        {
            throw new InvalidOperationException($"Cannot convert '{Status}' student to alumni.");
        }

        Status = StudentStatus.Alumni;
        AlumniGraduationDate = graduationDate;
        AlumniEmail = string.IsNullOrWhiteSpace(alumniEmail) ? Email : alumniEmail.Trim().ToLowerInvariant();
        CurrentEmployer = TrimOrNull(currentEmployer);
        StatusReason = string.IsNullOrWhiteSpace(remarks) ? "Graduated & converted to Alumni" : remarks.Trim();
        StatusChangedAtUtc = now;
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
