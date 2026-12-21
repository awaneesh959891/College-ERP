/*
  Idempotent Seed Script: Academic Structure + 4 Students + Examination & Results
  Target Database: SQL Server (CollegeErpDb)
  How to run:
    Option A (PowerShell): .\scripts\seed-academic-students-exams.ps1
    Option B (SSMS):       Open this file against CollegeErpDb and press F5.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @TargetCollegeSlug nvarchar(64) = N'gitm';

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @NowUtc datetimeoffset = SYSUTCDATETIME();
    DECLARE @SeedActor nvarchar(128) = N'seed-script';

    /* =========================================================================
       1. RESOLVE ACTIVE COLLEGE / TENANT & MAIN CAMPUS
       ========================================================================= */
    DECLARE @CollegeId uniqueidentifier;
    DECLARE @TenantId uniqueidentifier;
    DECLARE @CollegeCode nvarchar(24);
    DECLARE @CollegeName nvarchar(160);
    DECLARE @CollegeSlug nvarchar(64);

    SELECT TOP (1)
        @CollegeId = Id,
        @TenantId = TenantId,
        @CollegeCode = Code,
        @CollegeName = Name,
        @CollegeSlug = Slug
    FROM tenancy.Colleges
    WHERE IsDeleted = 0
      AND LOWER(Slug) = LOWER(@TargetCollegeSlug);

    IF @CollegeId IS NULL
    BEGIN
        SELECT TOP (1)
            @CollegeId = Id,
            @TenantId = TenantId,
            @CollegeCode = Code,
            @CollegeName = Name,
            @CollegeSlug = Slug
        FROM tenancy.Colleges
        WHERE IsDeleted = 0
        ORDER BY CreatedAtUtc ASC;
    END;

    IF @CollegeId IS NULL OR @TenantId IS NULL
    BEGIN
        THROW 50001, 'No active college found in tenancy.Colleges. Create/onboard a college first, then re-run this script.', 1;
    END;

    DECLARE @CodePrefix nvarchar(16) = UPPER(LEFT(REPLACE(REPLACE(@CollegeCode, N' ', N''), N'-', N''), 10));
    IF LEN(@CodePrefix) = 0 SET @CodePrefix = N'CLG';

    DECLARE @CampusId uniqueidentifier;
    SELECT TOP (1) @CampusId = Id
    FROM tenancy.Campuses
    WHERE CollegeId = @CollegeId
      AND IsDeleted = 0
    ORDER BY IsMainCampus DESC, CreatedAtUtc ASC;

    IF @CampusId IS NULL
    BEGIN
        SELECT TOP (1) @CampusId = Id
        FROM tenancy.Campuses
        WHERE TenantId = @TenantId AND Code = N'MAIN';

        IF @CampusId IS NOT NULL
        BEGIN
            UPDATE tenancy.Campuses
            SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
            WHERE Id = @CampusId;
        END
        ELSE
        BEGIN
            SET @CampusId = NEWID();
            INSERT INTO tenancy.Campuses
            (
                Id, TenantId, CollegeId, Code, Name, AddressLine1, City, State, Country, PostalCode,
                PhoneNumber, Email, StudentCapacity, IsMainCampus, IsActive,
                CreatedAtUtc, CreatedBy, IsDeleted
            )
            VALUES
            (
                @CampusId, @TenantId, @CollegeId, N'MAIN', @CollegeName + N' Main Campus',
                N'Sector 12, Institutional Area', N'Lucknow', N'Uttar Pradesh', N'India', N'226010',
                N'+91-522-4001200', N'campus@' + LOWER(@CollegeSlug) + N'.edu.in', 2400, 1, 1,
                @NowUtc, @SeedActor, 0
            );
        END
    END;

    /* =========================================================================
       2. ACADEMIC STRUCTURE (admin.*)
       ========================================================================= */

    -- 2.1 Building: BLK-A
    DECLARE @BuildingId uniqueidentifier;
    SELECT TOP (1) @BuildingId = Id
    FROM admin.Buildings
    WHERE TenantId = @TenantId AND Code = N'BLK-A';

    IF @BuildingId IS NOT NULL
    BEGIN
        UPDATE admin.Buildings
        SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @BuildingId AND (IsDeleted = 1 OR IsActive = 0);
    END
    ELSE
    BEGIN
        SET @BuildingId = NEWID();
        INSERT INTO admin.Buildings
        (
            Id, TenantId, CampusId, Code, Name, FloorsCount, BlockType, LocationNotes, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @BuildingId, @TenantId, @CampusId, N'BLK-A', N'Academic Block A (Engineering)',
            4, 0, N'Central Academic Quadrangle', 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 2.2 Classrooms: A-101 (Lecture Hall) & A-204 (Computer Lab)
    DECLARE @Room1Id uniqueidentifier;
    SELECT TOP (1) @Room1Id = Id
    FROM admin.Classrooms
    WHERE TenantId = @TenantId AND BuildingId = @BuildingId AND RoomNumber = N'A-101';

    IF @Room1Id IS NOT NULL
    BEGIN
        UPDATE admin.Classrooms
        SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @Room1Id AND (IsDeleted = 1 OR IsActive = 0);
    END
    ELSE
    BEGIN
        SET @Room1Id = NEWID();
        INSERT INTO admin.Classrooms
        (
            Id, TenantId, BuildingId, RoomNumber, Name, FloorNumber, RoomType, SeatingCapacity,
            HasProjector, HasSmartBoard, HasAirConditioning, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @Room1Id, @TenantId, @BuildingId, N'A-101', N'Lecture Hall A-101',
            1, 0, 60, 1, 1, 1, 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    DECLARE @Room2Id uniqueidentifier;
    SELECT TOP (1) @Room2Id = Id
    FROM admin.Classrooms
    WHERE TenantId = @TenantId AND BuildingId = @BuildingId AND RoomNumber = N'A-204';

    IF @Room2Id IS NOT NULL
    BEGIN
        UPDATE admin.Classrooms
        SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @Room2Id AND (IsDeleted = 1 OR IsActive = 0);
    END
    ELSE
    BEGIN
        SET @Room2Id = NEWID();
        INSERT INTO admin.Classrooms
        (
            Id, TenantId, BuildingId, RoomNumber, Name, FloorNumber, RoomType, SeatingCapacity,
            HasProjector, HasSmartBoard, HasAirConditioning, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @Room2Id, @TenantId, @BuildingId, N'A-204', N'Systems & Programming Lab A-204',
            2, 3, 40, 1, 0, 1, 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 2.3 Academic Year: AY2026-27
    DECLARE @AcademicYearId uniqueidentifier;
    SELECT TOP (1) @AcademicYearId = Id
    FROM admin.AcademicYears
    WHERE TenantId = @TenantId AND Code = N'AY2026-27';

    IF @AcademicYearId IS NOT NULL
    BEGIN
        UPDATE admin.AcademicYears
        SET IsDeleted = 0, IsCurrent = 1, Status = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @AcademicYearId;
    END
    ELSE
    BEGIN
        SET @AcademicYearId = NEWID();
        INSERT INTO admin.AcademicYears
        (
            Id, TenantId, Code, Name, StartDate, EndDate, IsCurrent, Status,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @AcademicYearId, @TenantId, N'AY2026-27', N'Academic Year 2026-27',
            '2026-07-01', '2027-06-30', 1, 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 2.4 Semesters: SEM1-2026 (Current/Active) & SEM2-2027 (Planned)
    DECLARE @Sem1Id uniqueidentifier;
    SELECT TOP (1) @Sem1Id = Id
    FROM admin.Semesters
    WHERE TenantId = @TenantId AND Code = N'SEM1-2026';

    IF @Sem1Id IS NOT NULL
    BEGIN
        UPDATE admin.Semesters
        SET IsDeleted = 0, IsCurrent = 1, Status = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @Sem1Id;
    END
    ELSE
    BEGIN
        SET @Sem1Id = NEWID();
        INSERT INTO admin.Semesters
        (
            Id, TenantId, AcademicYearId, Code, Name, SequenceNumber, StartDate, EndDate,
            RegistrationDeadline, ExamStartDate, IsCurrent, Status,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @Sem1Id, @TenantId, @AcademicYearId, N'SEM1-2026', N'Semester 1 (Odd 2026)',
            1, '2026-07-15', '2026-12-20', '2026-08-05', '2026-12-10', 1, 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    DECLARE @Sem2Id uniqueidentifier;
    SELECT TOP (1) @Sem2Id = Id
    FROM admin.Semesters
    WHERE TenantId = @TenantId AND Code = N'SEM2-2027';

    IF @Sem2Id IS NOT NULL
    BEGIN
        UPDATE admin.Semesters
        SET IsDeleted = 0, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @Sem2Id AND IsDeleted = 1;
    END
    ELSE
    BEGIN
        SET @Sem2Id = NEWID();
        INSERT INTO admin.Semesters
        (
            Id, TenantId, AcademicYearId, Code, Name, SequenceNumber, StartDate, EndDate,
            RegistrationDeadline, ExamStartDate, IsCurrent, Status,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @Sem2Id, @TenantId, @AcademicYearId, N'SEM2-2027', N'Semester 2 (Even 2027)',
            2, '2027-01-10', '2027-05-30', '2027-01-25', '2027-05-12', 0, 0,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 2.5 Department: Reuse existing CSE (or any active dept with Code/ShortName CSE), else insert CSE
    DECLARE @DepartmentId uniqueidentifier;
    SELECT TOP (1) @DepartmentId = Id
    FROM admin.Departments
    WHERE TenantId = @TenantId
      AND IsDeleted = 0
      AND (Code = N'CSE' OR ShortName = N'CSE')
    ORDER BY CreatedAtUtc ASC;

    IF @DepartmentId IS NULL
    BEGIN
        SELECT TOP (1) @DepartmentId = Id
        FROM admin.Departments
        WHERE TenantId = @TenantId AND Code = N'CSE';

        IF @DepartmentId IS NOT NULL
        BEGIN
            UPDATE admin.Departments
            SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
            WHERE Id = @DepartmentId;
        END
        ELSE
        BEGIN
            SET @DepartmentId = NEWID();
            INSERT INTO admin.Departments
            (
                Id, TenantId, CampusId, Code, Name, ShortName, HeadOfDepartmentName,
                Email, PhoneNumber, Description, IsActive,
                CreatedAtUtc, CreatedBy, IsDeleted
            )
            VALUES
            (
                @DepartmentId, @TenantId, @CampusId, N'CSE',
                N'Computer Science and Engineering', N'CSE', N'Dr. Rajeshwar Nair',
                N'hod.cse@' + LOWER(@CollegeSlug) + N'.edu.in', N'+91-522-4001250',
                N'Department of Computer Science and Engineering', 1,
                @NowUtc, @SeedActor, 0
            );
        END
    END;

    -- 2.6 Academic Program: BTECH
    DECLARE @ProgramId uniqueidentifier;
    SELECT TOP (1) @ProgramId = Id
    FROM admin.AcademicPrograms
    WHERE TenantId = @TenantId AND Code = N'BTECH';

    IF @ProgramId IS NOT NULL
    BEGIN
        UPDATE admin.AcademicPrograms
        SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @ProgramId AND (IsDeleted = 1 OR IsActive = 0);
    END
    ELSE
    BEGIN
        SET @ProgramId = NEWID();
        INSERT INTO admin.AcademicPrograms
        (
            Id, TenantId, DepartmentId, Code, Name, DegreeLevel, DurationYears,
            TotalSemesters, TotalCredits, Description, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @ProgramId, @TenantId, @DepartmentId, N'BTECH',
            N'Bachelor of Technology', 1, 4, 8, 160,
            N'4-year Undergraduate Engineering Programme (CBCS)', 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 2.7 Course: BTECH-CSE
    DECLARE @CourseId uniqueidentifier;
    SELECT TOP (1) @CourseId = Id
    FROM admin.Courses
    WHERE TenantId = @TenantId AND Code = N'BTECH-CSE';

    IF @CourseId IS NOT NULL
    BEGIN
        UPDATE admin.Courses
        SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @CourseId AND (IsDeleted = 1 OR IsActive = 0);
    END
    ELSE
    BEGIN
        SET @CourseId = NEWID();
        INSERT INTO admin.Courses
        (
            Id, TenantId, ProgramId, Code, Name, Description, DeliveryMode, IntakeCapacity, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @CourseId, @TenantId, @ProgramId, N'BTECH-CSE',
            N'B.Tech Computer Science & Engineering',
            N'Core computer science, algorithms, systems, and AI engineering track',
            0, 120, 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 2.8 Branch: CSE-CORE
    DECLARE @BranchId uniqueidentifier;
    SELECT TOP (1) @BranchId = Id
    FROM admin.Branches
    WHERE TenantId = @TenantId AND Code = N'CSE-CORE';

    IF @BranchId IS NOT NULL
    BEGIN
        UPDATE admin.Branches
        SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @BranchId AND (IsDeleted = 1 OR IsActive = 0);
    END
    ELSE
    BEGIN
        SET @BranchId = NEWID();
        INSERT INTO admin.Branches
        (
            Id, TenantId, CourseId, DepartmentId, Code, Name, SpecializationArea,
            IntakeCapacity, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @BranchId, @TenantId, @CourseId, @DepartmentId, N'CSE-CORE',
            N'Computer Science & Engineering (Core)', N'Software Systems & Data Structures',
            60, 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 2.9 Section: CSE-S1-A
    DECLARE @SectionId uniqueidentifier;
    SELECT TOP (1) @SectionId = Id
    FROM admin.Sections
    WHERE TenantId = @TenantId AND Code = N'CSE-S1-A';

    IF @SectionId IS NOT NULL
    BEGIN
        UPDATE admin.Sections
        SET IsDeleted = 0, IsActive = 1, UpdatedAtUtc = @NowUtc, UpdatedBy = @SeedActor
        WHERE Id = @SectionId AND (IsDeleted = 1 OR IsActive = 0);
    END
    ELSE
    BEGIN
        SET @SectionId = NEWID();
        INSERT INTO admin.Sections
        (
            Id, TenantId, BranchId, AcademicYearId, SemesterId, Code, Name,
            MaxStrength, ClassAdvisorName, DefaultClassroomId, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @SectionId, @TenantId, @BranchId, @AcademicYearId, @Sem1Id, N'CSE-S1-A',
            N'CSE Semester 1 - Section A', 60, N'Prof. Meenakshi Iyer', @Room1Id, 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 2.10 Subjects (4 Semester 1 Subjects: CS101, CS102, CS103, CS104L)
    DECLARE @Sub1Id uniqueidentifier, @Sub2Id uniqueidentifier, @Sub3Id uniqueidentifier, @Sub4Id uniqueidentifier;

    SELECT TOP (1) @Sub1Id = Id FROM admin.Subjects WHERE TenantId = @TenantId AND Code = N'CS101';
    IF @Sub1Id IS NULL
    BEGIN
        SET @Sub1Id = NEWID();
        INSERT INTO admin.Subjects
        (
            Id, TenantId, DepartmentId, BranchId, SemesterNumber, Code, Name,
            SubjectType, Credits, MaxMarks, PassingMarks, WeeklyHours, IsElective, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @Sub1Id, @TenantId, @DepartmentId, @BranchId, 1, N'CS101',
            N'Programming & Problem Solving in C', 0, 4.00, 100, 40, 4, 0, 1,
            @NowUtc, @SeedActor, 0
        );
    END
    ELSE UPDATE admin.Subjects SET IsDeleted = 0, IsActive = 1 WHERE Id = @Sub1Id AND IsDeleted = 1;

    SELECT TOP (1) @Sub2Id = Id FROM admin.Subjects WHERE TenantId = @TenantId AND Code = N'CS102';
    IF @Sub2Id IS NULL
    BEGIN
        SET @Sub2Id = NEWID();
        INSERT INTO admin.Subjects
        (
            Id, TenantId, DepartmentId, BranchId, SemesterNumber, Code, Name,
            SubjectType, Credits, MaxMarks, PassingMarks, WeeklyHours, IsElective, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @Sub2Id, @TenantId, @DepartmentId, @BranchId, 1, N'CS102',
            N'Discrete Mathematics & Logic', 0, 4.00, 100, 40, 4, 0, 1,
            @NowUtc, @SeedActor, 0
        );
    END
    ELSE UPDATE admin.Subjects SET IsDeleted = 0, IsActive = 1 WHERE Id = @Sub2Id AND IsDeleted = 1;

    SELECT TOP (1) @Sub3Id = Id FROM admin.Subjects WHERE TenantId = @TenantId AND Code = N'CS103';
    IF @Sub3Id IS NULL
    BEGIN
        SET @Sub3Id = NEWID();
        INSERT INTO admin.Subjects
        (
            Id, TenantId, DepartmentId, BranchId, SemesterNumber, Code, Name,
            SubjectType, Credits, MaxMarks, PassingMarks, WeeklyHours, IsElective, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @Sub3Id, @TenantId, @DepartmentId, @BranchId, 1, N'CS103',
            N'Digital Electronics & Computer Organization', 0, 4.00, 100, 40, 4, 0, 1,
            @NowUtc, @SeedActor, 0
        );
    END
    ELSE UPDATE admin.Subjects SET IsDeleted = 0, IsActive = 1 WHERE Id = @Sub3Id AND IsDeleted = 1;

    SELECT TOP (1) @Sub4Id = Id FROM admin.Subjects WHERE TenantId = @TenantId AND Code = N'CS104L';
    IF @Sub4Id IS NULL
    BEGIN
        SET @Sub4Id = NEWID();
        INSERT INTO admin.Subjects
        (
            Id, TenantId, DepartmentId, BranchId, SemesterNumber, Code, Name,
            SubjectType, Credits, MaxMarks, PassingMarks, WeeklyHours, IsElective, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @Sub4Id, @TenantId, @DepartmentId, @BranchId, 1, N'CS104L',
            N'Programming & Digital Systems Lab', 2, 2.00, 100, 40, 4, 0, 1,
            @NowUtc, @SeedActor, 0
        );
    END
    ELSE UPDATE admin.Subjects SET IsDeleted = 0, IsActive = 1 WHERE Id = @Sub4Id AND IsDeleted = 1;

    -- 2.11 Academic Calendar Events
    IF NOT EXISTS (SELECT 1 FROM admin.AcademicCalendarEvents WHERE TenantId = @TenantId AND AcademicYearId = @AcademicYearId AND Title = N'Semester 1 Orientation & Induction' AND IsDeleted = 0)
    BEGIN
        INSERT INTO admin.AcademicCalendarEvents
        (
            Id, TenantId, AcademicYearId, SemesterId, Title, EventType, StartDate, EndDate, Description, IsPublished,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            NEWID(), @TenantId, @AcademicYearId, @Sem1Id,
            N'Semester 1 Orientation & Induction', 0, '2026-07-15', '2026-07-17',
            N'Freshers orientation, ID card issuance, and academic advising for B.Tech 2026 batch.', 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM admin.AcademicCalendarEvents WHERE TenantId = @TenantId AND AcademicYearId = @AcademicYearId AND Title = N'End-Semester Examinations (Sem 1)' AND IsDeleted = 0)
    BEGIN
        INSERT INTO admin.AcademicCalendarEvents
        (
            Id, TenantId, AcademicYearId, SemesterId, Title, EventType, StartDate, EndDate, Description, IsPublished,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            NEWID(), @TenantId, @AcademicYearId, @Sem1Id,
            N'End-Semester Examinations (Sem 1)', 4, '2026-12-10', '2026-12-18',
            N'Theory and practical end-semester examinations for AY 2026-27 Semester 1.', 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    /* =========================================================================
       3. 4 STUDENTS + GUARDIANS + HISTORY + REGISTRATIONS + ID CARDS (sis.*)
       ========================================================================= */

    DECLARE @S1Id uniqueidentifier, @S2Id uniqueidentifier, @S3Id uniqueidentifier, @S4Id uniqueidentifier;
    DECLARE @S1Num nvarchar(40) = @CodePrefix + N'-2026-001';
    DECLARE @S2Num nvarchar(40) = @CodePrefix + N'-2026-002';
    DECLARE @S3Num nvarchar(40) = @CodePrefix + N'-2026-003';
    DECLARE @S4Num nvarchar(40) = @CodePrefix + N'-2026-004';

    -- Student 1: Aarav Sharma (SGPA 9.29, Overall 87.50%)
    SELECT TOP (1) @S1Id = Id FROM sis.Students WHERE TenantId = @TenantId AND StudentIdNumber = @S1Num;
    IF @S1Id IS NULL
    BEGIN
        SET @S1Id = NEWID();
        INSERT INTO sis.Students
        (
            Id, TenantId, StudentIdNumber, RollNumber, FirstName, LastName, Email, PhoneNumber,
            DateOfBirth, Gender, BloodGroup, Nationality, ReservationCategory,
            AddressLine1, City, State, Country, PostalCode,
            CampusId, DepartmentId, AcademicProgramId, CourseId, BranchId, AcademicYearId, CurrentSemesterId, SectionId,
            CurrentYearOfStudy, BatchLabel, AdmissionDate, ExpectedGraduationDate, EnrollmentType,
            CumulativeGpa, AttendancePercentage, TotalCreditsEarned, Status,
            IsHostelResident, HostelBlockName, HostelRoomNumber, HostelBedNumber, HostelWardenName, HostelWardenPhone, HostelFeeStatus,
            UsesTransport, CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @S1Id, @TenantId, @S1Num, N'26CSE001', N'Aarav', N'Sharma',
            N'aarav.sharma.' + LOWER(@CodePrefix) + N'@student.edu.in', N'+91-9839011001',
            '2007-04-14', 2, N'O+', N'Indian', N'General',
            N'14/220 Indira Nagar', N'Lucknow', N'Uttar Pradesh', N'India', N'226016',
            @CampusId, @DepartmentId, @ProgramId, @CourseId, @BranchId, @AcademicYearId, @Sem1Id, @SectionId,
            1, N'2026-2030', '2026-07-10', '2030-05-30', N'Regular',
            9.29, 94.50, 14.00, 0,
            1, N'Aryabhatta Hostel', N'H1-204', N'B-2', N'Mr. Vivek Tiwari', N'+91-9415022100', N'Paid',
            0, @NowUtc, @SeedActor, 0
        );
    END
    ELSE UPDATE sis.Students SET IsDeleted = 0 WHERE Id = @S1Id AND IsDeleted = 1;

    -- Student 2: Ananya Verma (SGPA 9.71, Overall 92.00%)
    SELECT TOP (1) @S2Id = Id FROM sis.Students WHERE TenantId = @TenantId AND StudentIdNumber = @S2Num;
    IF @S2Id IS NULL
    BEGIN
        SET @S2Id = NEWID();
        INSERT INTO sis.Students
        (
            Id, TenantId, StudentIdNumber, RollNumber, FirstName, LastName, Email, PhoneNumber,
            DateOfBirth, Gender, BloodGroup, Nationality, ReservationCategory,
            AddressLine1, City, State, Country, PostalCode,
            CampusId, DepartmentId, AcademicProgramId, CourseId, BranchId, AcademicYearId, CurrentSemesterId, SectionId,
            CurrentYearOfStudy, BatchLabel, AdmissionDate, ExpectedGraduationDate, EnrollmentType,
            CumulativeGpa, AttendancePercentage, TotalCreditsEarned, Status,
            IsHostelResident, UsesTransport, TransportRouteName, TransportBusNumber, TransportPickupStop, TransportPickupTime, TransportDriverName, TransportDriverPhone, TransportPassNumber,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @S2Id, @TenantId, @S2Num, N'26CSE002', N'Ananya', N'Verma',
            N'ananya.verma.' + LOWER(@CodePrefix) + N'@student.edu.in', N'+91-9839011002',
            '2007-08-22', 1, N'A+', N'Indian', N'OBC',
            N'112/45 Swaroop Nagar', N'Kanpur', N'Uttar Pradesh', N'India', N'208002',
            @CampusId, @DepartmentId, @ProgramId, @CourseId, @BranchId, @AcademicYearId, @Sem1Id, @SectionId,
            1, N'2026-2030', '2026-07-10', '2030-05-30', N'Regular',
            9.71, 96.20, 14.00, 0,
            0, 1, N'Route 03 - Gomti Nagar Express', N'UP32-ER-4410', N'Patrakarpuram Crossing', N'07:45 AM', N'Ramesh Yadav', N'+91-9415099311', N'TP-2026-002',
            @NowUtc, @SeedActor, 0
        );
    END
    ELSE UPDATE sis.Students SET IsDeleted = 0 WHERE Id = @S2Id AND IsDeleted = 1;

    -- Student 3: Rohan Singh (SGPA 7.86, Overall 74.00%)
    SELECT TOP (1) @S3Id = Id FROM sis.Students WHERE TenantId = @TenantId AND StudentIdNumber = @S3Num;
    IF @S3Id IS NULL
    BEGIN
        SET @S3Id = NEWID();
        INSERT INTO sis.Students
        (
            Id, TenantId, StudentIdNumber, RollNumber, FirstName, LastName, Email, PhoneNumber,
            DateOfBirth, Gender, BloodGroup, Nationality, ReservationCategory,
            AddressLine1, City, State, Country, PostalCode,
            CampusId, DepartmentId, AcademicProgramId, CourseId, BranchId, AcademicYearId, CurrentSemesterId, SectionId,
            CurrentYearOfStudy, BatchLabel, AdmissionDate, ExpectedGraduationDate, EnrollmentType,
            CumulativeGpa, AttendancePercentage, TotalCreditsEarned, Status,
            IsHostelResident, HostelBlockName, HostelRoomNumber, HostelBedNumber, HostelWardenName, HostelWardenPhone, HostelFeeStatus,
            UsesTransport, CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @S3Id, @TenantId, @S3Num, N'26CSE003', N'Rohan', N'Singh',
            N'rohan.singh.' + LOWER(@CodePrefix) + N'@student.edu.in', N'+91-9839011003',
            '2006-11-05', 2, N'B+', N'Indian', N'EWS',
            N'28 Civil Lines, MG Marg', N'Prayagraj', N'Uttar Pradesh', N'India', N'211001',
            @CampusId, @DepartmentId, @ProgramId, @CourseId, @BranchId, @AcademicYearId, @Sem1Id, @SectionId,
            1, N'2026-2030', '2026-07-11', '2030-05-30', N'Regular',
            7.86, 86.40, 14.00, 0,
            1, N'Aryabhatta Hostel', N'H1-208', N'B-1', N'Mr. Vivek Tiwari', N'+91-9415022100', N'Paid',
            0, @NowUtc, @SeedActor, 0
        );
    END
    ELSE UPDATE sis.Students SET IsDeleted = 0 WHERE Id = @S3Id AND IsDeleted = 1;

    -- Student 4: Priya Patel (SGPA 8.86, Overall 83.75%)
    SELECT TOP (1) @S4Id = Id FROM sis.Students WHERE TenantId = @TenantId AND StudentIdNumber = @S4Num;
    IF @S4Id IS NULL
    BEGIN
        SET @S4Id = NEWID();
        INSERT INTO sis.Students
        (
            Id, TenantId, StudentIdNumber, RollNumber, FirstName, LastName, Email, PhoneNumber,
            DateOfBirth, Gender, BloodGroup, Nationality, ReservationCategory,
            AddressLine1, City, State, Country, PostalCode,
            CampusId, DepartmentId, AcademicProgramId, CourseId, BranchId, AcademicYearId, CurrentSemesterId, SectionId,
            CurrentYearOfStudy, BatchLabel, AdmissionDate, ExpectedGraduationDate, EnrollmentType,
            CumulativeGpa, AttendancePercentage, TotalCreditsEarned, Status,
            IsHostelResident, UsesTransport, TransportRouteName, TransportBusNumber, TransportPickupStop, TransportPickupTime, TransportDriverName, TransportDriverPhone, TransportPassNumber,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @S4Id, @TenantId, @S4Num, N'26CSE004', N'Priya', N'Patel',
            N'priya.patel.' + LOWER(@CodePrefix) + N'@student.edu.in', N'+91-9839011004',
            '2007-02-19', 1, N'AB+', N'Indian', N'General',
            N'B-34/12 Ravindrapuri Extension', N'Varanasi', N'Uttar Pradesh', N'India', N'221005',
            @CampusId, @DepartmentId, @ProgramId, @CourseId, @BranchId, @AcademicYearId, @Sem1Id, @SectionId,
            1, N'2026-2030', '2026-07-11', '2030-05-30', N'Regular',
            8.86, 91.00, 14.00, 0,
            0, 1, N'Route 01 - Hazratganj Loop', N'UP32-ER-4402', N'Hazratganj Metro Gate 2', N'08:00 AM', N'Mahesh Kumar', N'+91-9415088204', N'TP-2026-004',
            @NowUtc, @SeedActor, 0
        );
    END
    ELSE UPDATE sis.Students SET IsDeleted = 0 WHERE Id = @S4Id AND IsDeleted = 1;

    -- 3.1 Guardians, Emergency Contacts, Academic History, Semester Reg, ID Cards
    DECLARE @Students TABLE (
        Idx int,
        StudentId uniqueidentifier,
        StudentNum nvarchar(40),
        FullName nvarchar(120),
        GuardianName nvarchar(120),
        GuardianRel int,
        GuardianPhone nvarchar(32),
        GuardianOcc nvarchar(120),
        SchoolName nvarchar(200),
        BoardName nvarchar(160),
        Class12Pct decimal(6,2),
        Roll12 nvarchar(64),
        Sgpa decimal(5,2),
        AttPct decimal(5,2)
    );

    INSERT INTO @Students VALUES
    (1, @S1Id, @S1Num, N'Aarav Sharma',  N'Rajesh Sharma',  0, N'+91-9839001001', N'Senior Civil Engineer',      N'City Montessori School, Lucknow',    N'ISC',  93.40, N'ISC-2026-44101', 9.29, 94.50),
    (2, @S2Id, @S2Num, N'Ananya Verma',  N'Sunita Verma',   1, N'+91-9839001002', N'Associate Professor',        N'Delhi Public School, Kanpur',      N'CBSE', 95.80, N'CBSE-2026-55210', 9.71, 96.20),
    (3, @S3Id, @S3Num, N'Rohan Singh',   N'Mahendra Singh', 0, N'+91-9839001003', N'Bank Branch Manager',        N'Boys High School, Prayagraj',      N'ISC',  84.20, N'ISC-2026-44890', 7.86, 86.40),
    (4, @S4Id, @S4Num, N'Priya Patel',   N'Kavita Patel',   1, N'+91-9839001004', N'Chartered Accountant',       N'Sunbeam Academy, Varanasi',        N'CBSE', 90.60, N'CBSE-2026-55934', 8.86, 91.00);

    INSERT INTO sis.StudentGuardians
    (
        Id, TenantId, StudentId, FullName, Relationship, PhoneNumber, Email, Occupation,
        IsPrimaryGuardian, ReceivesPortalNotifications, CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, s.StudentId, s.GuardianName, s.GuardianRel, s.GuardianPhone,
        LOWER(REPLACE(s.GuardianName, N' ', N'.')) + N'@example.in', s.GuardianOcc,
        1, 1, @NowUtc, @SeedActor, 0
    FROM @Students s
    WHERE NOT EXISTS (
        SELECT 1 FROM sis.StudentGuardians g
        WHERE g.TenantId = @TenantId AND g.StudentId = s.StudentId AND g.IsPrimaryGuardian = 1 AND g.IsDeleted = 0
    );

    INSERT INTO sis.StudentEmergencyContacts
    (
        Id, TenantId, StudentId, ContactName, Relationship, PrimaryPhone, PriorityOrder,
        CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, s.StudentId, s.GuardianName,
        CASE WHEN s.GuardianRel = 0 THEN N'Father' ELSE N'Mother' END,
        s.GuardianPhone, 1, @NowUtc, @SeedActor, 0
    FROM @Students s
    WHERE NOT EXISTS (
        SELECT 1 FROM sis.StudentEmergencyContacts e
        WHERE e.TenantId = @TenantId AND e.StudentId = s.StudentId AND e.PriorityOrder = 1 AND e.IsDeleted = 0
    );

    INSERT INTO sis.StudentAcademicHistories
    (
        Id, TenantId, StudentId, QualificationLevel, InstitutionName, BoardOrUniversity,
        PassingYear, PercentageOrGpa, GradeOrDivision, RollOrRegistrationNumber,
        CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, s.StudentId, N'Class 12 / Senior Secondary (PCM)', s.SchoolName, s.BoardName,
        2026, s.Class12Pct, N'First Division with Distinction', s.Roll12,
        @NowUtc, @SeedActor, 0
    FROM @Students s
    WHERE NOT EXISTS (
        SELECT 1 FROM sis.StudentAcademicHistories h
        WHERE h.TenantId = @TenantId AND h.StudentId = s.StudentId AND h.PassingYear = 2026 AND h.IsDeleted = 0
    );

    INSERT INTO sis.StudentSemesterRegistrations
    (
        Id, TenantId, StudentId, AcademicYearId, SemesterId, SectionId, YearOfStudy,
        Status, TotalCredits, SemesterGpa, AttendancePercentage, RegisteredAtUtc, Remarks,
        CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, s.StudentId, @AcademicYearId, @Sem1Id, @SectionId, 1,
        4, 14.00, s.Sgpa, s.AttPct, @NowUtc, N'Semester 1 completed and results published',
        @NowUtc, @SeedActor, 0
    FROM @Students s
    WHERE NOT EXISTS (
        SELECT 1 FROM sis.StudentSemesterRegistrations sr
        WHERE sr.TenantId = @TenantId AND sr.StudentId = s.StudentId AND sr.SemesterId = @Sem1Id
    );

    INSERT INTO sis.StudentIdCards
    (
        Id, TenantId, StudentId, CardNumber, QrPayload, IssuedOn, ValidUntil, Status, IssuedBy,
        CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, s.StudentId,
        @CodePrefix + N'-IDC-2026-00' + CAST(s.Idx AS nvarchar(4)),
        N'CLG-ID:' + @CodePrefix + N'|SID:' + s.StudentNum + N'|NAME:' + s.FullName,
        '2026-07-15', '2030-06-30', 0, @SeedActor,
        @NowUtc, @SeedActor, 0
    FROM @Students s
    WHERE NOT EXISTS (
        SELECT 1 FROM sis.StudentIdCards c
        WHERE c.CardNumber = @CodePrefix + N'-IDC-2026-00' + CAST(s.Idx AS nvarchar(4))
    );

    -- 3.2 Course Registrations (4 students x 4 subjects = 16 rows)
    DECLARE @StudentMarks TABLE (
        Idx int,
        StudentId uniqueidentifier,
        SubjectId uniqueidentifier,
        SubjectCode nvarchar(24),
        SubjectName nvarchar(160),
        Credits decimal(5,2),
        AttPct decimal(5,2),
        IntMarks decimal(6,2),
        ExtMarks decimal(6,2),
        PracMarks decimal(6,2),
        TotalMarks decimal(6,2),
        LetterGrade nvarchar(12),
        GradePoints decimal(5,2)
    );

    INSERT INTO @StudentMarks VALUES
    -- Aarav Sharma (SGPA 9.29)
    (1, @S1Id, @Sub1Id, N'CS101',  N'Programming & Problem Solving in C',          4.00, 95.00, 28.00, 64.00,  0.00, 92.00, N'O',  10.00),
    (1, @S1Id, @Sub2Id, N'CS102',  N'Discrete Mathematics & Logic',                 4.00, 94.00, 26.00, 60.00,  0.00, 86.00, N'A+',  9.00),
    (1, @S1Id, @Sub3Id, N'CS103',  N'Digital Electronics & Computer Organization',  4.00, 93.00, 25.00, 59.00,  0.00, 84.00, N'A+',  9.00),
    (1, @S1Id, @Sub4Id, N'CS104L', N'Programming & Digital Systems Lab',            2.00, 96.00, 27.00,  0.00, 61.00, 88.00, N'A+',  9.00),
    -- Ananya Verma (SGPA 9.71)
    (2, @S2Id, @Sub1Id, N'CS101',  N'Programming & Problem Solving in C',          4.00, 97.00, 29.00, 66.00,  0.00, 95.00, N'O',  10.00),
    (2, @S2Id, @Sub2Id, N'CS102',  N'Discrete Mathematics & Logic',                 4.00, 96.00, 28.00, 63.00,  0.00, 91.00, N'O',  10.00),
    (2, @S2Id, @Sub3Id, N'CS103',  N'Digital Electronics & Computer Organization',  4.00, 95.00, 27.00, 61.00,  0.00, 88.00, N'A+',  9.00),
    (2, @S2Id, @Sub4Id, N'CS104L', N'Programming & Digital Systems Lab',            2.00, 97.00, 29.00,  0.00, 65.00, 94.00, N'O',  10.00),
    -- Rohan Singh (SGPA 7.86)
    (3, @S3Id, @Sub1Id, N'CS101',  N'Programming & Problem Solving in C',          4.00, 86.00, 22.00, 52.00,  0.00, 74.00, N'A',   8.00),
    (3, @S3Id, @Sub2Id, N'CS102',  N'Discrete Mathematics & Logic',                 4.00, 85.00, 20.00, 48.00,  0.00, 68.00, N'B+',  7.00),
    (3, @S3Id, @Sub3Id, N'CS103',  N'Digital Electronics & Computer Organization',  4.00, 86.00, 21.00, 51.00,  0.00, 72.00, N'A',   8.00),
    (3, @S3Id, @Sub4Id, N'CS104L', N'Programming & Digital Systems Lab',            2.00, 89.00, 25.00,  0.00, 57.00, 82.00, N'A+',  9.00),
    -- Priya Patel (SGPA 8.86)
    (4, @S4Id, @Sub1Id, N'CS101',  N'Programming & Problem Solving in C',          4.00, 91.00, 25.00, 57.00,  0.00, 82.00, N'A+',  9.00),
    (4, @S4Id, @Sub2Id, N'CS102',  N'Discrete Mathematics & Logic',                 4.00, 90.00, 23.00, 55.00,  0.00, 78.00, N'A',   8.00),
    (4, @S4Id, @Sub3Id, N'CS103',  N'Digital Electronics & Computer Organization',  4.00, 91.00, 26.00, 59.00,  0.00, 85.00, N'A+',  9.00),
    (4, @S4Id, @Sub4Id, N'CS104L', N'Programming & Digital Systems Lab',            2.00, 93.00, 28.00,  0.00, 62.00, 90.00, N'O',  10.00);

    INSERT INTO sis.StudentCourseRegistrations
    (
        Id, TenantId, StudentId, AcademicYearId, SemesterId, SubjectId, SectionId, Credits, Status, IsRepeatAttempt,
        AttendancePercentage, InternalMarks, ExternalMarks, TotalMarks, LetterGrade, GradePoints, RegisteredAtUtc,
        CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, m.StudentId, @AcademicYearId, @Sem1Id, m.SubjectId, @SectionId, m.Credits, 4, 0,
        m.AttPct, m.IntMarks, (m.ExtMarks + m.PracMarks), m.TotalMarks, m.LetterGrade, m.GradePoints, @NowUtc,
        @NowUtc, @SeedActor, 0
    FROM @StudentMarks m
    WHERE NOT EXISTS (
        SELECT 1 FROM sis.StudentCourseRegistrations cr
        WHERE cr.TenantId = @TenantId AND cr.StudentId = m.StudentId AND cr.SemesterId = @Sem1Id AND cr.SubjectId = m.SubjectId
    );

    -- 3.3 Student Portal Exam Schedules (sis.StudentExamSchedules)
    IF NOT EXISTS (SELECT 1 FROM sis.StudentExamSchedules WHERE TenantId = @TenantId AND CourseId = @CourseId AND SemesterId = @Sem1Id AND SubjectId = @Sub1Id AND IsDeleted = 0)
    BEGIN
        INSERT INTO sis.StudentExamSchedules
        (
            Id, TenantId, CourseId, SemesterId, SubjectId, ExamName, SubjectName, ExamType,
            ExamDate, StartTime, EndTime, HallOrRoom, SeatNumber, MaxMarks,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (NEWID(), @TenantId, @CourseId, @Sem1Id, @Sub1Id, N'End-Semester Exam Dec 2026', N'Programming & Problem Solving in C',         N'EndSemester', '2026-12-10', '10:00:00', '13:00:00', N'A-101', N'A101-R1', 100.00, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @CourseId, @Sem1Id, @Sub2Id, N'End-Semester Exam Dec 2026', N'Discrete Mathematics & Logic',                N'EndSemester', '2026-12-12', '10:00:00', '13:00:00', N'A-101', N'A101-R1', 100.00, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @CourseId, @Sem1Id, @Sub3Id, N'End-Semester Exam Dec 2026', N'Digital Electronics & Computer Organization', N'EndSemester', '2026-12-14', '10:00:00', '13:00:00', N'A-101', N'A101-R1', 100.00, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @CourseId, @Sem1Id, @Sub4Id, N'End-Semester Exam Dec 2026', N'Programming & Digital Systems Lab',           N'Practical',   '2026-12-16', '10:00:00', '13:00:00', N'A-204', N'A204-L1', 100.00, @NowUtc, @SeedActor, 0);
    END;

    /* =========================================================================
       4. EXAMINATION & RESULTS MANAGEMENT (exams.*)
       ========================================================================= */

    -- 4.1 Grading System: CBCS-10 + 8 Grading Bands
    DECLARE @GradingSystemId uniqueidentifier;
    SELECT TOP (1) @GradingSystemId = Id
    FROM exams.GradingSystems
    WHERE TenantId = @TenantId AND Code = N'CBCS-10' AND IsDeleted = 0;

    IF @GradingSystemId IS NULL
    BEGIN
        SET @GradingSystemId = NEWID();
        INSERT INTO exams.GradingSystems
        (
            Id, TenantId, Code, Name, ScaleMaxPoints, PassingPercentage, PassingGradePoints,
            IsDefault, IsActive, Description, CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @GradingSystemId, @TenantId, N'CBCS-10', N'10-Point CBCS Grading Scale',
            10.00, 40.00, 4.00, 1, 1, N'Standard AICTE/UGC 10-point Choice Based Credit System',
            @NowUtc, @SeedActor, 0
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM exams.GradingBands WHERE TenantId = @TenantId AND GradingSystemId = @GradingSystemId AND IsDeleted = 0)
    BEGIN
        INSERT INTO exams.GradingBands
        (
            Id, TenantId, GradingSystemId, LetterGrade, MinPercentage, MaxPercentage,
            GradePoints, IsPassingGrade, PerformanceLabel, DisplayOrder,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (NEWID(), @TenantId, @GradingSystemId, N'O',  90.00, 100.00, 10.00, 1, N'Outstanding',   1, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @GradingSystemId, N'A+', 80.00,  89.99,  9.00, 1, N'Excellent',     2, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @GradingSystemId, N'A',  70.00,  79.99,  8.00, 1, N'Very Good',     3, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @GradingSystemId, N'B+', 60.00,  69.99,  7.00, 1, N'Good',          4, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @GradingSystemId, N'B',  50.00,  59.99,  6.00, 1, N'Above Average', 5, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @GradingSystemId, N'C',  45.00,  49.99,  5.00, 1, N'Average',       6, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @GradingSystemId, N'P',  40.00,  44.99,  4.00, 1, N'Pass',          7, @NowUtc, @SeedActor, 0),
        (NEWID(), @TenantId, @GradingSystemId, N'F',   0.00,  39.99,  0.00, 0, N'Fail',          8, @NowUtc, @SeedActor, 0);
    END;

    -- 4.2 Exam Type Config: ENDSEM
    DECLARE @ExamTypeId uniqueidentifier;
    SELECT TOP (1) @ExamTypeId = Id
    FROM exams.ExamTypeConfigs
    WHERE TenantId = @TenantId AND Code = N'ENDSEM' AND IsDeleted = 0;

    IF @ExamTypeId IS NULL
    BEGIN
        SET @ExamTypeId = NEWID();
        INSERT INTO exams.ExamTypeConfigs
        (
            Id, TenantId, Code, Name, Category, DefaultWeightagePercentage,
            DefaultInternalMaxMarks, DefaultExternalMaxMarks, DefaultPracticalMaxMarks,
            PassingPercentage, RequiresHallTicket, AllowsRevaluation, IsActive,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @ExamTypeId, @TenantId, N'ENDSEM', N'End-Semester Examination', 2, 100.00,
            30.00, 70.00, 0.00, 40.00, 1, 1, 1,
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 4.3 Exam Cycle: ENDSEM-2026-S1 (Status 5 = Published)
    DECLARE @ExamCycleId uniqueidentifier;
    SELECT TOP (1) @ExamCycleId = Id
    FROM exams.ExamCycles
    WHERE TenantId = @TenantId AND Code = N'ENDSEM-2026-S1' AND IsDeleted = 0;

    IF @ExamCycleId IS NULL
    BEGIN
        SET @ExamCycleId = NEWID();
        INSERT INTO exams.ExamCycles
        (
            Id, TenantId, Code, Name, AcademicYearId, SemesterId, CourseId, BranchId,
            ExamTypeConfigId, GradingSystemId, StartDate, EndDate,
            MinimumAttendanceForHallTicket, RevaluationDeadline, Status, CurrentResultVersion,
            ResultsPublishedAtUtc, ResultsPublishedBy, Notes,
            CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            @ExamCycleId, @TenantId, N'ENDSEM-2026-S1', N'End-Semester Examination Dec 2026 (Sem 1)',
            @AcademicYearId, @Sem1Id, @CourseId, @BranchId,
            @ExamTypeId, @GradingSystemId, '2026-12-10', '2026-12-18',
            75.00, '2027-01-10', 5, 1,
            @NowUtc, @SeedActor, N'Published Semester 1 results for B.Tech CSE 2026 batch.',
            @NowUtc, @SeedActor, 0
        );
    END;

    -- 4.4 Exam Schedule Slots (4 slots matching subjects)
    DECLARE @Slot1Id uniqueidentifier, @Slot2Id uniqueidentifier, @Slot3Id uniqueidentifier, @Slot4Id uniqueidentifier;

    SELECT TOP (1) @Slot1Id = Id FROM exams.ExamScheduleSlots WHERE TenantId = @TenantId AND ExamCycleId = @ExamCycleId AND SubjectId = @Sub1Id AND IsDeleted = 0;
    IF @Slot1Id IS NULL
    BEGIN
        SET @Slot1Id = NEWID();
        INSERT INTO exams.ExamScheduleSlots
        (Id, TenantId, ExamCycleId, SubjectId, SubjectCode, SubjectName, IsPracticalExam, ExamDate, StartTime, EndTime, InternalMaxMarks, ExternalMaxMarks, PracticalMaxMarks, PassingMarks, Instructions, CreatedAtUtc, CreatedBy, IsDeleted)
        VALUES (@Slot1Id, @TenantId, @ExamCycleId, @Sub1Id, N'CS101', N'Programming & Problem Solving in C', 0, '2026-12-10', '10:00:00', '13:00:00', 30.00, 70.00, 0.00, 40.00, N'Blue/black pen only; non-programmable calculator permitted.', @NowUtc, @SeedActor, 0);
    END;

    SELECT TOP (1) @Slot2Id = Id FROM exams.ExamScheduleSlots WHERE TenantId = @TenantId AND ExamCycleId = @ExamCycleId AND SubjectId = @Sub2Id AND IsDeleted = 0;
    IF @Slot2Id IS NULL
    BEGIN
        SET @Slot2Id = NEWID();
        INSERT INTO exams.ExamScheduleSlots
        (Id, TenantId, ExamCycleId, SubjectId, SubjectCode, SubjectName, IsPracticalExam, ExamDate, StartTime, EndTime, InternalMaxMarks, ExternalMaxMarks, PracticalMaxMarks, PassingMarks, Instructions, CreatedAtUtc, CreatedBy, IsDeleted)
        VALUES (@Slot2Id, @TenantId, @ExamCycleId, @Sub2Id, N'CS102', N'Discrete Mathematics & Logic', 0, '2026-12-12', '10:00:00', '13:00:00', 30.00, 70.00, 0.00, 40.00, N'Attempt all 5 sections.', @NowUtc, @SeedActor, 0);
    END;

    SELECT TOP (1) @Slot3Id = Id FROM exams.ExamScheduleSlots WHERE TenantId = @TenantId AND ExamCycleId = @ExamCycleId AND SubjectId = @Sub3Id AND IsDeleted = 0;
    IF @Slot3Id IS NULL
    BEGIN
        SET @Slot3Id = NEWID();
        INSERT INTO exams.ExamScheduleSlots
        (Id, TenantId, ExamCycleId, SubjectId, SubjectCode, SubjectName, IsPracticalExam, ExamDate, StartTime, EndTime, InternalMaxMarks, ExternalMaxMarks, PracticalMaxMarks, PassingMarks, Instructions, CreatedAtUtc, CreatedBy, IsDeleted)
        VALUES (@Slot3Id, @TenantId, @ExamCycleId, @Sub3Id, N'CS103', N'Digital Electronics & Computer Organization', 0, '2026-12-14', '10:00:00', '13:00:00', 30.00, 70.00, 0.00, 40.00, N'Neat logic circuit diagrams required.', @NowUtc, @SeedActor, 0);
    END;

    SELECT TOP (1) @Slot4Id = Id FROM exams.ExamScheduleSlots WHERE TenantId = @TenantId AND ExamCycleId = @ExamCycleId AND SubjectId = @Sub4Id AND IsDeleted = 0;
    IF @Slot4Id IS NULL
    BEGIN
        SET @Slot4Id = NEWID();
        INSERT INTO exams.ExamScheduleSlots
        (Id, TenantId, ExamCycleId, SubjectId, SubjectCode, SubjectName, IsPracticalExam, ExamDate, StartTime, EndTime, InternalMaxMarks, ExternalMaxMarks, PracticalMaxMarks, PassingMarks, Instructions, CreatedAtUtc, CreatedBy, IsDeleted)
        VALUES (@Slot4Id, @TenantId, @ExamCycleId, @Sub4Id, N'CS104L', N'Programming & Digital Systems Lab', 1, '2026-12-16', '10:00:00', '13:00:00', 30.00, 0.00, 70.00, 40.00, N'Practical lab execution + viva voce.', @NowUtc, @SeedActor, 0);
    END;

    -- 4.5 Exam Hall Allocations (Theory in A-101, Practical in A-204)
    DECLARE @Hall1Id uniqueidentifier, @Hall2Id uniqueidentifier, @Hall3Id uniqueidentifier, @Hall4Id uniqueidentifier;

    SELECT TOP (1) @Hall1Id = Id FROM exams.ExamHallAllocations WHERE TenantId = @TenantId AND ExamScheduleSlotId = @Slot1Id AND ClassroomId = @Room1Id AND IsDeleted = 0;
    IF @Hall1Id IS NULL
    BEGIN
        SET @Hall1Id = NEWID();
        INSERT INTO exams.ExamHallAllocations (Id, TenantId, ExamCycleId, ExamScheduleSlotId, ClassroomId, RoomLabel, AllocatedCapacity, Notes, CreatedAtUtc, CreatedBy, IsDeleted)
        VALUES (@Hall1Id, @TenantId, @ExamCycleId, @Slot1Id, @Room1Id, N'Lecture Hall A-101', 60, N'Block A First Floor', @NowUtc, @SeedActor, 0);
    END;

    SELECT TOP (1) @Hall2Id = Id FROM exams.ExamHallAllocations WHERE TenantId = @TenantId AND ExamScheduleSlotId = @Slot2Id AND ClassroomId = @Room1Id AND IsDeleted = 0;
    IF @Hall2Id IS NULL
    BEGIN
        SET @Hall2Id = NEWID();
        INSERT INTO exams.ExamHallAllocations (Id, TenantId, ExamCycleId, ExamScheduleSlotId, ClassroomId, RoomLabel, AllocatedCapacity, Notes, CreatedAtUtc, CreatedBy, IsDeleted)
        VALUES (@Hall2Id, @TenantId, @ExamCycleId, @Slot2Id, @Room1Id, N'Lecture Hall A-101', 60, N'Block A First Floor', @NowUtc, @SeedActor, 0);
    END;

    SELECT TOP (1) @Hall3Id = Id FROM exams.ExamHallAllocations WHERE TenantId = @TenantId AND ExamScheduleSlotId = @Slot3Id AND ClassroomId = @Room1Id AND IsDeleted = 0;
    IF @Hall3Id IS NULL
    BEGIN
        SET @Hall3Id = NEWID();
        INSERT INTO exams.ExamHallAllocations (Id, TenantId, ExamCycleId, ExamScheduleSlotId, ClassroomId, RoomLabel, AllocatedCapacity, Notes, CreatedAtUtc, CreatedBy, IsDeleted)
        VALUES (@Hall3Id, @TenantId, @ExamCycleId, @Slot3Id, @Room1Id, N'Lecture Hall A-101', 60, N'Block A First Floor', @NowUtc, @SeedActor, 0);
    END;

    SELECT TOP (1) @Hall4Id = Id FROM exams.ExamHallAllocations WHERE TenantId = @TenantId AND ExamScheduleSlotId = @Slot4Id AND ClassroomId = @Room2Id AND IsDeleted = 0;
    IF @Hall4Id IS NULL
    BEGIN
        SET @Hall4Id = NEWID();
        INSERT INTO exams.ExamHallAllocations (Id, TenantId, ExamCycleId, ExamScheduleSlotId, ClassroomId, RoomLabel, AllocatedCapacity, Notes, CreatedAtUtc, CreatedBy, IsDeleted)
        VALUES (@Hall4Id, @TenantId, @ExamCycleId, @Slot4Id, @Room2Id, N'Computer Lab A-204', 40, N'Block A Second Floor', @NowUtc, @SeedActor, 0);
    END;

    -- 4.6 Exam Seat Assignments (4 students x 4 slots = 16 rows)
    DECLARE @SlotHallMap TABLE (SubjectId uniqueidentifier, SlotId uniqueidentifier, HallId uniqueidentifier, SeatPrefix nvarchar(16));
    INSERT INTO @SlotHallMap VALUES
    (@Sub1Id, @Slot1Id, @Hall1Id, N'A101-S'),
    (@Sub2Id, @Slot2Id, @Hall2Id, N'A101-S'),
    (@Sub3Id, @Slot3Id, @Hall3Id, N'A101-S'),
    (@Sub4Id, @Slot4Id, @Hall4Id, N'A204-L');

    INSERT INTO exams.ExamSeatAssignments
    (
        Id, TenantId, ExamCycleId, ExamScheduleSlotId, HallAllocationId, StudentId,
        SeatNumber, RowNumber, ColumnNumber, IsAttendanceMarked,
        CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, @ExamCycleId, sh.SlotId, sh.HallId, s.StudentId,
        sh.SeatPrefix + N'0' + CAST(s.Idx AS nvarchar(4)), 1, s.Idx, 1,
        @NowUtc, @SeedActor, 0
    FROM @Students s
    CROSS JOIN @SlotHallMap sh
    WHERE NOT EXISTS (
        SELECT 1 FROM exams.ExamSeatAssignments sa
        WHERE sa.TenantId = @TenantId AND sa.ExamScheduleSlotId = sh.SlotId AND sa.StudentId = s.StudentId AND sa.IsDeleted = 0
    );

    -- 4.7 Exam Hall Tickets (4 eligible tickets issued 05 Dec 2026 prior to 10 Dec exams)
    DECLARE @HallTicketIssueUtc datetimeoffset = '2026-12-05T09:00:00+00:00';

    INSERT INTO exams.ExamHallTickets
    (
        Id, TenantId, ExamCycleId, StudentId, TicketNumber, AttendancePercentageAtIssue,
        IsEligible, IsRevoked, VerificationHash, IssuedAtUtc, IssuedBy,
        CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, @ExamCycleId, s.StudentId,
        @CodePrefix + N'-HT-2026-000' + CAST(s.Idx AS nvarchar(4)),
        s.AttPct, 1, 0,
        CONVERT(nvarchar(64), HASHBYTES('SHA2_256', @CodePrefix + N'|ENDSEM-2026-S1|' + s.StudentNum), 2),
        @HallTicketIssueUtc, @SeedActor, @HallTicketIssueUtc, @SeedActor, 0
    FROM @Students s
    WHERE NOT EXISTS (
        SELECT 1 FROM exams.ExamHallTickets ht
        WHERE ht.TenantId = @TenantId AND ht.ExamCycleId = @ExamCycleId AND ht.StudentId = s.StudentId AND ht.IsDeleted = 0
    );

    UPDATE exams.ExamHallTickets
    SET IssuedAtUtc = @HallTicketIssueUtc,
        CreatedAtUtc = @HallTicketIssueUtc
    WHERE TenantId = @TenantId
      AND ExamCycleId = @ExamCycleId
      AND IsDeleted = 0
      AND CreatedBy = @SeedActor
      AND IssuedAtUtc > '2026-12-09T23:59:59+00:00';

    -- 4.8 Student Exam Marks (16 locked published records)
    INSERT INTO exams.StudentExamMarks
    (
        Id, TenantId, ExamCycleId, ExamScheduleSlotId, StudentId, SubjectId, CourseRegistrationId,
        InternalMarks, PracticalMarks, ExternalMarks, GraceMarks, TotalMarks, MaxMarks, Percentage,
        LetterGrade, GradePoints, IsAbsent, Outcome, Status, IsLocked, ResultVersionNumber,
        EnteredBy, EnteredAtUtc, VerifiedBy, VerifiedAtUtc, ApprovedBy, ApprovedAtUtc, PublishedAtUtc, Remarks,
        CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, @ExamCycleId, sh.SlotId, m.StudentId, m.SubjectId, cr.Id,
        m.IntMarks, m.PracMarks, m.ExtMarks, 0.00, m.TotalMarks, 100.00, m.TotalMarks,
        m.LetterGrade, m.GradePoints, 0, 0, 4, 1, 1,
        @SeedActor, @NowUtc, @SeedActor, @NowUtc, @SeedActor, @NowUtc, @NowUtc, N'Seeded verified marks',
        @NowUtc, @SeedActor, 0
    FROM @StudentMarks m
    INNER JOIN @SlotHallMap sh ON sh.SubjectId = m.SubjectId
    LEFT JOIN sis.StudentCourseRegistrations cr
        ON cr.TenantId = @TenantId AND cr.StudentId = m.StudentId AND cr.SemesterId = @Sem1Id AND cr.SubjectId = m.SubjectId AND cr.IsDeleted = 0
    WHERE NOT EXISTS (
        SELECT 1 FROM exams.StudentExamMarks em
        WHERE em.TenantId = @TenantId AND em.ExamScheduleSlotId = sh.SlotId AND em.StudentId = m.StudentId AND em.IsDeleted = 0
    );

    -- 4.9 Student Semester Results / Grade Cards (4 records)
    INSERT INTO exams.StudentSemesterResults
    (
        Id, TenantId, ExamCycleId, StudentId, AcademicYearId, SemesterId, GradeCardNumber,
        ResultVersionNumber, IsLatestVersion, TotalCreditsAttempted, TotalCreditsEarned,
        SemesterGpa, CumulativeGpa, OverallPercentage, OverallOutcome, BacklogSubjectsCount,
        PublishedAtUtc, PublishedBy, CreatedAtUtc, CreatedBy, IsDeleted
    )
    SELECT
        NEWID(), @TenantId, @ExamCycleId, s.StudentId, @AcademicYearId, @Sem1Id,
        @CodePrefix + N'-GC-2026-000' + CAST(s.Idx AS nvarchar(4)),
        1, 1, 14.00, 14.00,
        s.Sgpa, s.Sgpa,
        CASE s.Idx WHEN 1 THEN 87.50 WHEN 2 THEN 92.00 WHEN 3 THEN 74.00 ELSE 83.75 END,
        0, 0,
        @NowUtc, @SeedActor, @NowUtc, @SeedActor, 0
    FROM @Students s
    WHERE NOT EXISTS (
        SELECT 1 FROM exams.StudentSemesterResults sr
        WHERE sr.TenantId = @TenantId AND sr.ExamCycleId = @ExamCycleId AND sr.StudentId = s.StudentId AND sr.ResultVersionNumber = 1 AND sr.IsDeleted = 0
    );

    -- 4.10 Exam Result Version Snapshot (v1)
    IF NOT EXISTS (SELECT 1 FROM exams.ExamResultVersions WHERE TenantId = @TenantId AND ExamCycleId = @ExamCycleId AND VersionNumber = 1 AND IsDeleted = 0)
    BEGIN
        INSERT INTO exams.ExamResultVersions
        (
            Id, TenantId, ExamCycleId, VersionNumber, TriggerReason,
            StudentsPublishedCount, PassCount, FailCount, AverageSgpa, SnapshotJson,
            PublishedBy, PublishedAtUtc, CreatedAtUtc, CreatedBy, IsDeleted
        )
        VALUES
        (
            NEWID(), @TenantId, @ExamCycleId, 1, N'Initial Sem 1 Result Publication (4 Students)',
            4, 4, 0, 8.93,
            N'{"cycle":"ENDSEM-2026-S1","studentsPublished":4,"passCount":4,"failCount":0,"averageSgpa":8.93}',
            @SeedActor, @NowUtc, @NowUtc, @SeedActor, 0
        );
    END;

    COMMIT TRANSACTION;

    /* =========================================================================
       5. VERIFICATION SUMMARY
       ========================================================================= */
    SELECT
        @CollegeName AS CollegeName,
        @CollegeSlug AS CollegeSlug,
        (SELECT COUNT(*) FROM admin.Departments               WHERE TenantId = @TenantId AND IsDeleted = 0) AS Departments,
        (SELECT COUNT(*) FROM admin.AcademicPrograms          WHERE TenantId = @TenantId AND IsDeleted = 0) AS Programs,
        (SELECT COUNT(*) FROM admin.Courses                   WHERE TenantId = @TenantId AND IsDeleted = 0) AS Courses,
        (SELECT COUNT(*) FROM admin.Branches                  WHERE TenantId = @TenantId AND IsDeleted = 0) AS Branches,
        (SELECT COUNT(*) FROM admin.AcademicYears             WHERE TenantId = @TenantId AND IsDeleted = 0) AS AcademicYears,
        (SELECT COUNT(*) FROM admin.Semesters                 WHERE TenantId = @TenantId AND IsDeleted = 0) AS Semesters,
        (SELECT COUNT(*) FROM admin.Sections                  WHERE TenantId = @TenantId AND IsDeleted = 0) AS Sections,
        (SELECT COUNT(*) FROM admin.Subjects                  WHERE TenantId = @TenantId AND IsDeleted = 0) AS Subjects,
        (SELECT COUNT(*) FROM admin.Classrooms                WHERE TenantId = @TenantId AND IsDeleted = 0) AS Classrooms,
        (SELECT COUNT(*) FROM sis.Students                    WHERE TenantId = @TenantId AND IsDeleted = 0) AS Students,
        (SELECT COUNT(*) FROM sis.StudentCourseRegistrations  WHERE TenantId = @TenantId AND IsDeleted = 0) AS CourseRegistrations,
        (SELECT COUNT(*) FROM sis.StudentIdCards              WHERE TenantId = @TenantId AND IsDeleted = 0) AS IdCards,
        (SELECT COUNT(*) FROM exams.ExamCycles                WHERE TenantId = @TenantId AND IsDeleted = 0) AS ExamCycles,
        (SELECT COUNT(*) FROM exams.ExamScheduleSlots         WHERE TenantId = @TenantId AND IsDeleted = 0) AS ExamSlots,
        (SELECT COUNT(*) FROM exams.ExamHallTickets           WHERE TenantId = @TenantId AND IsDeleted = 0) AS HallTickets,
        (SELECT COUNT(*) FROM exams.StudentExamMarks          WHERE TenantId = @TenantId AND IsDeleted = 0) AS PublishedMarks,
        (SELECT COUNT(*) FROM exams.StudentSemesterResults    WHERE TenantId = @TenantId AND IsDeleted = 0) AS SemesterResults;

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
