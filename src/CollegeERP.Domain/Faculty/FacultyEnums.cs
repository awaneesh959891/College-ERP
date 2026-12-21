namespace CollegeERP.Domain.Faculty;

public enum FacultyStatus
{
    Onboarding = 0,
    Active = 1,
    OnLeave = 2,
    Sabbatical = 3,
    Suspended = 4,
    Resigned = 5,
    Retired = 6
}

public enum EmploymentType
{
    FullTime = 0,
    PartTime = 1,
    Visiting = 2,
    Adjunct = 3,
    Contract = 4,
    Emeritus = 5
}

public enum FacultyDesignation
{
    Professor = 0,
    AssociateProfessor = 1,
    AssistantProfessor = 2,
    SeniorLecturer = 3,
    Lecturer = 4,
    LabInstructor = 5,
    DepartmentHead = 6,
    Dean = 7
}

public enum FacultyDocumentStatus
{
    Pending = 0,
    Verified = 1,
    Rejected = 2,
    Expired = 3
}

public enum FacultyAttendanceStatus
{
    Present = 0,
    Absent = 1,
    Late = 2,
    HalfDay = 3,
    OnLeave = 4,
    OnDuty = 5
}

public enum FacultyLeaveType
{
    Casual = 0,
    Sick = 1,
    Earned = 2,
    MaternityPaternity = 3,
    AcademicDuty = 4,
    Conference = 5,
    Sabbatical = 6,
    Unpaid = 7
}

public enum LeaveRequestStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3
}

public enum SubstitutionStatus
{
    Requested = 0,
    Assigned = 1,
    Accepted = 2,
    Declined = 3,
    Completed = 4,
    Cancelled = 5
}

public enum ExamDutyRole
{
    Invigilator = 0,
    ChiefSuperintendent = 1,
    PaperSetter = 2,
    Evaluator = 3,
    ExternalExaminer = 4,
    PracticalExaminer = 5
}

public enum PerformanceRecordType
{
    AnnualAppraisal = 0,
    TeachingAudit = 1,
    ResearchPublication = 2,
    GrantAward = 3,
    PeerObservation = 4,
    Commendation = 5,
    AdvisoryNote = 6
}

public enum PerformanceReviewStatus
{
    Draft = 0,
    Submitted = 1,
    Acknowledged = 2,
    Finalized = 3
}

public enum StudentSessionAttendanceStatus
{
    Present = 0,
    Absent = 1,
    Late = 2,
    Excused = 3
}
