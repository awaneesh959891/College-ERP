namespace CollegeERP.Domain.Exams;

public enum ExamCategory
{
    InternalAssessment = 0,
    MidTerm = 1,
    EndSemester = 2,
    Practical = 3,
    Viva = 4,
    Supplementary = 5,
    Improvement = 6
}

public enum ExamCycleStatus
{
    Draft = 0,
    Scheduled = 1,
    InProgress = 2,
    MarksEntry = 3,
    Verified = 4,
    Published = 5,
    Closed = 6
}

public enum QuestionDifficulty
{
    Easy = 0,
    Medium = 1,
    Hard = 2
}

public enum QuestionType
{
    ShortAnswer = 0,
    LongAnswer = 1,
    MultipleChoice = 2,
    Numerical = 3,
    CaseStudy = 4,
    PracticalTask = 5
}

public enum QuestionPaperStatus
{
    Draft = 0,
    Moderated = 1,
    Approved = 2,
    Locked = 3
}

public enum MarksEntryStatus
{
    Draft = 0,
    Submitted = 1,
    Verified = 2,
    Approved = 3,
    Published = 4
}

public enum ResultOutcome
{
    Pass = 0,
    Fail = 1,
    Absent = 2,
    Withheld = 3,
    Pending = 4
}

public enum RevaluationStatus
{
    Submitted = 0,
    UnderReview = 1,
    MarksRevised = 2,
    NoChange = 3,
    Rejected = 4
}

public enum BacklogStatus
{
    Open = 0,
    RegisteredSupplementary = 1,
    Cleared = 2
}
