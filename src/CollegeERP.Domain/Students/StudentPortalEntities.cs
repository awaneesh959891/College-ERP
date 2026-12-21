using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Students;

public sealed class StudentTimetableEntry : AuditableEntity<Guid>, ITenantEntity
{
    private StudentTimetableEntry() { }

    public Guid TenantId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? SectionId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public string SubjectName { get; private set; } = string.Empty;
    public string FacultyName { get; private set; } = string.Empty;
    public string? RoomLabel { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string SessionType { get; private set; } = "Lecture";

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentTimetableEntry Create(
        Guid tenantId,
        Guid courseId,
        Guid? branchId,
        Guid? sectionId,
        Guid? semesterId,
        Guid? subjectId,
        string subjectName,
        string facultyName,
        string? roomLabel,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        string sessionType) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CourseId = courseId,
        BranchId = branchId,
        SectionId = sectionId,
        SemesterId = semesterId,
        SubjectId = subjectId,
        SubjectName = subjectName.Trim(),
        FacultyName = facultyName.Trim(),
        RoomLabel = string.IsNullOrWhiteSpace(roomLabel) ? null : roomLabel.Trim(),
        DayOfWeek = dayOfWeek,
        StartTime = startTime,
        EndTime = endTime,
        SessionType = string.IsNullOrWhiteSpace(sessionType) ? "Lecture" : sessionType.Trim()
    };
}

public sealed class StudentExamSchedule : AuditableEntity<Guid>, ITenantEntity
{
    private StudentExamSchedule() { }

    public Guid TenantId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public string ExamName { get; private set; } = string.Empty;
    public string SubjectName { get; private set; } = string.Empty;
    public string ExamType { get; private set; } = "End Semester";
    public DateOnly ExamDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string? HallOrRoom { get; private set; }
    public string? SeatNumber { get; private set; }
    public decimal MaxMarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentExamSchedule Create(
        Guid tenantId,
        Guid courseId,
        Guid? semesterId,
        Guid? subjectId,
        string examName,
        string subjectName,
        string examType,
        DateOnly examDate,
        TimeOnly startTime,
        TimeOnly endTime,
        string? hallOrRoom,
        string? seatNumber,
        decimal maxMarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CourseId = courseId,
        SemesterId = semesterId,
        SubjectId = subjectId,
        ExamName = examName.Trim(),
        SubjectName = subjectName.Trim(),
        ExamType = string.IsNullOrWhiteSpace(examType) ? "End Semester" : examType.Trim(),
        ExamDate = examDate,
        StartTime = startTime,
        EndTime = endTime,
        HallOrRoom = string.IsNullOrWhiteSpace(hallOrRoom) ? null : hallOrRoom.Trim(),
        SeatNumber = string.IsNullOrWhiteSpace(seatNumber) ? null : seatNumber.Trim(),
        MaxMarks = Math.Max(1m, maxMarks)
    };
}

public sealed class StudentAssignment : AuditableEntity<Guid>, ITenantEntity
{
    private StudentAssignment() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public string SubjectName { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset DueAtUtc { get; private set; }
    public decimal MaxScore { get; private set; } = 100m;
    public AssignmentSubmissionStatus Status { get; private set; } = AssignmentSubmissionStatus.Assigned;
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public string? SubmissionNotes { get; private set; }
    public decimal? Score { get; private set; }
    public string? Feedback { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentAssignment Create(
        Guid tenantId,
        Guid studentId,
        Guid? subjectId,
        string subjectName,
        string title,
        string description,
        DateTimeOffset dueAtUtc,
        decimal maxScore) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        SubjectId = subjectId,
        SubjectName = subjectName.Trim(),
        Title = title.Trim(),
        Description = description.Trim(),
        DueAtUtc = dueAtUtc,
        MaxScore = Math.Max(1m, maxScore),
        Status = AssignmentSubmissionStatus.Assigned
    };

    public void Submit(string submissionNotes, DateTimeOffset now)
    {
        if (Status == AssignmentSubmissionStatus.Graded)
        {
            throw new InvalidOperationException("Graded assignments cannot be resubmitted.");
        }

        SubmissionNotes = submissionNotes.Trim();
        SubmittedAtUtc = now;
        Status = now > DueAtUtc ? AssignmentSubmissionStatus.Late : AssignmentSubmissionStatus.Submitted;
    }

    public void Grade(decimal score, string? feedback)
    {
        Score = Math.Clamp(score, 0m, MaxScore);
        Feedback = string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
        Status = AssignmentSubmissionStatus.Graded;
    }
}

public sealed class StudentFeeItem : AuditableEntity<Guid>, ITenantEntity
{
    private StudentFeeItem() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid? AcademicYearId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public string FeeCode { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Category { get; private set; } = "Tuition";
    public decimal Amount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public DateOnly DueDate { get; private set; }
    public StudentFeeStatus Status { get; private set; } = StudentFeeStatus.Pending;

    public decimal BalanceAmount => Math.Max(0m, Amount - PaidAmount);

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentFeeItem Create(
        Guid tenantId,
        Guid studentId,
        Guid? academicYearId,
        Guid? semesterId,
        string feeCode,
        string title,
        string category,
        decimal amount,
        string currencyCode,
        DateOnly dueDate) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        FeeCode = feeCode.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        Category = string.IsNullOrWhiteSpace(category) ? "Tuition" : category.Trim(),
        Amount = Math.Max(0m, amount),
        PaidAmount = 0m,
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        DueDate = dueDate,
        Status = StudentFeeStatus.Pending
    };

    public void RecordPayment(decimal paymentAmount)
    {
        if (paymentAmount <= 0m)
        {
            throw new InvalidOperationException("Payment amount must be greater than zero.");
        }

        if (Status == StudentFeeStatus.Paid || BalanceAmount <= 0m)
        {
            throw new InvalidOperationException("Fee item is already paid in full.");
        }

        if (paymentAmount > BalanceAmount)
        {
            throw new InvalidOperationException($"Payment exceeds remaining fee balance ({BalanceAmount:0.00}).");
        }

        PaidAmount += paymentAmount;
        Status = PaidAmount >= Amount ? StudentFeeStatus.Paid : StudentFeeStatus.PartiallyPaid;
    }
}

public sealed class StudentFeePayment : AuditableEntity<Guid>, ITenantEntity
{
    private StudentFeePayment() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid FeeItemId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public string PaymentMethod { get; private set; } = "Online";
    public string TransactionReference { get; private set; } = string.Empty;
    public DateTimeOffset PaidAtUtc { get; private set; }
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentFeePayment Create(
        Guid tenantId,
        Guid studentId,
        Guid feeItemId,
        string receiptNumber,
        decimal amount,
        string currencyCode,
        string paymentMethod,
        string transactionReference,
        DateTimeOffset paidAtUtc,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        FeeItemId = feeItemId,
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant(),
        Amount = Math.Max(0m, amount),
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        PaymentMethod = paymentMethod.Trim(),
        TransactionReference = transactionReference.Trim(),
        PaidAtUtc = paidAtUtc,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };
}

public sealed class StudentLibraryLoan : AuditableEntity<Guid>, ITenantEntity
{
    private StudentLibraryLoan() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public string BookCode { get; private set; } = string.Empty;
    public string BookTitle { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public string? Isbn { get; private set; }
    public DateOnly IssuedDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public DateOnly? ReturnedDate { get; private set; }
    public LibraryLoanStatus Status { get; private set; } = LibraryLoanStatus.Issued;
    public decimal FineAmount { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentLibraryLoan Create(
        Guid tenantId,
        Guid studentId,
        string bookCode,
        string bookTitle,
        string author,
        string? isbn,
        DateOnly issuedDate,
        DateOnly dueDate) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        BookCode = bookCode.Trim().ToUpperInvariant(),
        BookTitle = bookTitle.Trim(),
        Author = author.Trim(),
        Isbn = string.IsNullOrWhiteSpace(isbn) ? null : isbn.Trim(),
        IssuedDate = issuedDate,
        DueDate = dueDate,
        Status = LibraryLoanStatus.Issued
    };

    public void MarkReturned(DateOnly returnedDate, decimal fineAmount)
    {
        ReturnedDate = returnedDate;
        FineAmount = Math.Max(0m, fineAmount);
        Status = LibraryLoanStatus.Returned;
    }
}
