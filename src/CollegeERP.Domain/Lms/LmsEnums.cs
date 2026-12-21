namespace CollegeERP.Domain.Lms;

public enum LmsCourseStatus
{
    Draft = 1,
    Published = 2,
    Archived = 3
}

public enum ContentAccessPolicy
{
    EnrolledStudentsOnly = 1,
    CourseCohort = 2,
    OpenTenant = 3,
    SequentialModules = 4
}

public enum LessonContentType
{
    Video = 1,
    PdfMaterial = 2,
    LectureNotes = 3,
    Mixed = 4
}

public enum LmsAssessmentKind
{
    PracticeQuiz = 1,
    GradedQuiz = 2,
    OnlineAssessment = 3
}

public enum LmsQuestionKind
{
    SingleChoice = 1,
    MultipleChoice = 2,
    TrueFalse = 3,
    ShortAnswer = 4
}

public enum LmsAssignmentStatus
{
    Draft = 1,
    Published = 2,
    Closed = 3
}

public enum LmsSubmissionStatus
{
    Submitted = 1,
    LateSubmitted = 2,
    Graded = 3,
    ReturnedForRevision = 4
}

public enum QuizAttemptStatus
{
    InProgress = 1,
    Submitted = 2,
    Graded = 3
}
