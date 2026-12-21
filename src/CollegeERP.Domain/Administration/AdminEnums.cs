namespace CollegeERP.Domain.Administration;

public enum DegreeLevel
{
    Diploma = 0,
    Undergraduate = 1,
    Postgraduate = 2,
    Doctorate = 3,
    Certificate = 4
}

public enum CourseDeliveryMode
{
    FullTime = 0,
    PartTime = 1,
    Online = 2,
    Hybrid = 3
}

public enum AcademicPeriodStatus
{
    Planned = 0,
    Active = 1,
    Completed = 2,
    Archived = 3
}

public enum SubjectType
{
    Theory = 0,
    Practical = 1,
    Lab = 2,
    Elective = 3,
    Project = 4,
    Seminar = 5
}

public enum BuildingBlockType
{
    Academic = 0,
    Administrative = 1,
    Laboratory = 2,
    Library = 3,
    Hostel = 4,
    Auditorium = 5,
    Mixed = 6
}

public enum ClassroomType
{
    LectureHall = 0,
    Laboratory = 1,
    SeminarRoom = 2,
    ComputerLab = 3,
    SmartClass = 4,
    Auditorium = 5,
    Studio = 6
}

public enum HolidayType
{
    National = 0,
    Regional = 1,
    Institutional = 2,
    AcademicBreak = 3,
    ExamBreak = 4
}

public enum CalendarEventType
{
    Orientation = 0,
    ClassesStart = 1,
    ClassesEnd = 2,
    MidtermExam = 3,
    FinalExam = 4,
    Registration = 5,
    Convocation = 6,
    Workshop = 7,
    Deadline = 8,
    Other = 9
}

public enum NoticeCategory
{
    General = 0,
    Academic = 1,
    Examination = 2,
    Events = 3,
    Emergency = 4,
    Administrative = 5
}

public enum NoticePriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}

public enum NoticeAudience
{
    All = 0,
    Students = 1,
    Faculty = 2,
    Staff = 3,
    Parents = 4,
    Department = 5
}

public enum DocumentTemplateCategory
{
    Certificate = 0,
    Letter = 1,
    Notice = 2,
    IdCard = 3,
    Transcript = 4,
    Receipt = 5,
    Offer = 6
}

public enum WorkflowModule
{
    Admissions = 0,
    Leave = 1,
    FeeWaiver = 2,
    TransferCertificate = 3,
    NoticePublish = 4,
    DocumentIssue = 5,
    Custom = 6
}
