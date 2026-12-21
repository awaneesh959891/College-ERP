using CollegeERP.Domain.Exams;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Timetable;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Persistence.Seeding;

public sealed partial class DemoDataDatabaseSeeder
{
    private sealed record SeededAcademicsContext(
        Student Aarav,
        Student Maya,
        Student Sofia,
        FacultyMember Elena,
        FacultyMember Marcus,
        FacultyMember Priya,
        StudentCourseRegistration AaravCs101Reg,
        StudentCourseRegistration AaravCs204Reg,
        StudentCourseRegistration MayaCs101Reg,
        ExamCycle EndSemCycle,
        TimetableSchedule NorthstarTimetable);

    private async Task<SeededAcademicsContext> SeedStudentsFacultyTimetableAndExamsAsync(
        SeededCoreContext core,
        DateTimeOffset now,
        DateOnly today,
        CancellationToken ct)
    {
        var tenantId = core.Northstar.Id;

        using var scope = tenantExecutionScope.BeginTenantScope(tenantId);

        // 1. Students (Phase 6)
        var aarav = Student.Create(
            tenantId, "NSIT26-0001", "Aarav", null, "Sharma", "aarav.sharma@northstar.edu",
            "+1-415-555-0803", new DateOnly(2007, 11, 8), StudentGender.Male, "O+", "USA", "General",
            "901 Bayview Terrace", null, "San Jose", "California", "USA", "95110",
            core.NorthstarMainCampus.Id, core.CseDept.Id, core.BTechProg.Id, core.BTechCsCourse.Id, core.CseBranch.Id,
            core.CurrentYear.Id, core.CurrentSem1.Id, core.CseSectionA.Id,
            1, "2026-2030", today.AddDays(-10), new DateOnly(2030, 5, 30), "Regular", "CSE26-01",
            null, core.StudentAaravUser.Id, now);
        aarav.UpdatePersonalInfo(
            "Aarav", null, "Sharma", "+1-415-555-0803", null, new DateOnly(2007, 11, 8),
            StudentGender.Male, "O+", "USA", "General", "901 Bayview Terrace", null,
            "San Jose", "California", "USA", "95110", "/demo/avatar-student-1.svg");
        aarav.UpdateAcademicStanding(9.25m, 92.5m, 8.0m);

        var maya = Student.Create(
            tenantId, "NSIT26-0002", "Maya", null, "Lin", "maya.lin@northstar.edu",
            "+1-415-555-0804", new DateOnly(2008, 2, 19), StudentGender.Female, "A+", "USA", "General",
            "340 Elmwood Court", null, "Mountain View", "California", "USA", "94040",
            core.NorthstarMainCampus.Id, core.CseDept.Id, core.BTechProg.Id, core.BTechCsCourse.Id, core.CseBranch.Id,
            core.CurrentYear.Id, core.CurrentSem1.Id, core.CseSectionA.Id,
            1, "2026-2030", today.AddDays(-10), new DateOnly(2030, 5, 30), "Regular", "CSE26-02",
            null, core.StudentMayaUser.Id, now);
        maya.UpdateAcademicStanding(8.90m, 88.0m, 8.0m);

        var sofia = Student.Create(
            tenantId, "NSIT26-0003", "Sofia", null, "Alvarez", "sofia.alvarez@northstar.edu",
            "+1-415-555-0805", new DateOnly(2007, 6, 3), StudentGender.Female, "B+", "USA", "General",
            "118 Maple Grove", null, "Sunnyvale", "California", "USA", "94086",
            core.NorthstarMainCampus.Id, core.CseDept.Id, core.BTechProg.Id, core.BTechCsCourse.Id, core.CseBranch.Id,
            core.CurrentYear.Id, core.CurrentSem1.Id, core.CseSectionB.Id,
            1, "2026-2030", today.AddDays(-10), new DateOnly(2030, 5, 30), "Regular", "CSE26-03",
            null, null, now);
        sofia.UpdateAcademicStanding(8.45m, 79.0m, 8.0m);

        dbContext.Students.AddRange(aarav, maya, sofia);

        dbContext.StudentGuardians.AddRange(
            StudentGuardian.Create(tenantId, aarav.Id, "Rajesh Sharma", GuardianRelationship.Father, "+1-415-555-0811", "rajesh.sharma@northstar.edu", "Principal Systems Architect", "901 Bayview Terrace, San Jose, CA", true, true),
            StudentGuardian.Create(tenantId, maya.Id, "Wei Lin", GuardianRelationship.Mother, "+1-415-555-0812", "wei.lin@guardian.example", "Biotech Research Lead", "340 Elmwood Court, Mountain View, CA", true, true));

        dbContext.StudentEmergencyContacts.AddRange(
            StudentEmergencyContact.Create(tenantId, aarav.Id, "Rajesh Sharma", "Father", "+1-415-555-0811", null, "rajesh.sharma@northstar.edu", "901 Bayview Terrace, San Jose, CA", 1),
            StudentEmergencyContact.Create(tenantId, maya.Id, "Wei Lin", "Mother", "+1-415-555-0812", null, "wei.lin@guardian.example", "340 Elmwood Court, Mountain View, CA", 1));

        dbContext.StudentAcademicHistories.AddRange(
            StudentAcademicHistory.Create(tenantId, aarav.Id, "High School Diploma (STEM)", "Palo Alto High School", "California State Board", 2026, 96.4m, "Honors Distinction", "CA-HS-88412", "National Merit Finalist"),
            StudentAcademicHistory.Create(tenantId, maya.Id, "High School Diploma (AP STEM)", "Mountain View High", "California State Board", 2026, 94.8m, "Summa Cum Laude", "CA-HS-88490", "Robotics Olympiad Medalist"));

        var regSemAarav = StudentSemesterRegistration.Create(tenantId, aarav.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.CseSectionA.Id, 1, 8.0m, "Fall 2026 Honors Cohort", now);
        regSemAarav.UpdateStatus(RegistrationStatus.Registered, 9.25m, 92.5m, "Good academic standing");
        var regSemMaya = StudentSemesterRegistration.Create(tenantId, maya.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.CseSectionA.Id, 1, 8.0m, "Fall 2026 Honors Cohort", now);
        regSemMaya.UpdateStatus(RegistrationStatus.Registered, 8.90m, 88.0m, "Good academic standing");
        var regSemSofia = StudentSemesterRegistration.Create(tenantId, sofia.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.CseSectionB.Id, 1, 8.0m, "Fall 2026 Regular Cohort", now);
        dbContext.StudentSemesterRegistrations.AddRange(regSemAarav, regSemMaya, regSemSofia);

        var aaravCs101Reg = StudentCourseRegistration.Create(tenantId, aarav.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.Cs101.Id, core.CseSectionA.Id, 4.0m, false, now);
        aaravCs101Reg.UpdateAcademics(RegistrationStatus.Completed, 94m, 28m, 64m, "A+", 9.5m);
        var aaravCs204Reg = StudentCourseRegistration.Create(tenantId, aarav.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.Cs204.Id, core.CseSectionA.Id, 4.0m, false, now);
        aaravCs204Reg.UpdateAcademics(RegistrationStatus.Completed, 91m, 27m, 61m, "A", 9.0m);
        var mayaCs101Reg = StudentCourseRegistration.Create(tenantId, maya.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.Cs101.Id, core.CseSectionA.Id, 4.0m, false, now);
        mayaCs101Reg.UpdateAcademics(RegistrationStatus.Completed, 89m, 26m, 59m, "A", 9.0m);
        var sofiaCs101Reg = StudentCourseRegistration.Create(tenantId, sofia.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.Cs101.Id, core.CseSectionB.Id, 4.0m, false, now);
        dbContext.StudentCourseRegistrations.AddRange(aaravCs101Reg, aaravCs204Reg, mayaCs101Reg, sofiaCs101Reg);

        dbContext.StudentRequests.AddRange(
            StudentRequest.Create(tenantId, aarav.Id, "SR-2026-001", StudentRequestCategory.BonafideCertificate, StudentRequestPriority.Normal, "Bonafide Certificate for Internship Visa", "Need official bonafide enrollment letter.", now.AddDays(-3)),
            StudentRequest.Create(tenantId, maya.Id, "SR-2026-002", StudentRequestCategory.AcademicSupport, StudentRequestPriority.Normal, "GPU Cluster Research Access", "Requesting Ada Hub compute allocation for capstone.", now.AddDays(-1)));

        dbContext.StudentCommunications.Add(
            StudentCommunication.Create(tenantId, aarav.Id, CommunicationChannel.Email, "Welcome to Fall 2026 Honors Cohort", "Your timetable and LMS modules are now live.", "aarav.sharma@northstar.edu", "Dean of Academics", now.AddDays(-5)));

        // 2. Faculty (Phase 7)
        var elena = FacultyMember.Create(
            tenantId, "FAC-CSE-001", "Elena", null, "Rostova", "elena.rostova@northstar.edu",
            "+1-415-555-0301", new DateOnly(1981, 5, 14), "Female", "140 University Heights",
            "San Jose", "California", "USA", "95110", core.NorthstarMainCampus.Id, core.CseDept.Id,
            FacultyDesignation.DepartmentHead, EmploymentType.FullTime, "Distributed Algorithms & Formal Verification",
            new DateOnly(2016, 8, 1), null, 18m, "Turing Block Room 402", core.FacultyElena.Id, startActive: true);
        elena.UpdateProfile(
            "Elena", null, "Rostova", "+1-415-555-0301", null, new DateOnly(1981, 5, 14),
            "Female", "140 University Heights", "San Jose", "California", "USA", "95110",
            "Distributed Algorithms & Formal Verification", "Turing Block Room 402", "/demo/avatar-faculty-1.svg");

        var marcus = FacultyMember.Create(
            tenantId, "FAC-CSE-002", "Marcus", null, "Chen", "marcus.chen@northstar.edu",
            "+1-415-555-0302", new DateOnly(1985, 9, 22), "Male", "285 Horizon Walk",
            "Palo Alto", "California", "USA", "94301", core.NorthstarMainCampus.Id, core.CseDept.Id,
            FacultyDesignation.AssociateProfessor, EmploymentType.FullTime, "Cloud Architecture & Kubernetes Systems",
            new DateOnly(2019, 1, 10), null, 18m, "Turing Block Room 310", core.FacultyMarcus.Id, startActive: true);
        marcus.UpdateProfile(
            "Marcus", null, "Chen", "+1-415-555-0302", null, new DateOnly(1985, 9, 22),
            "Male", "285 Horizon Walk", "Palo Alto", "California", "USA", "94301",
            "Cloud Architecture & Kubernetes Systems", "Turing Block Room 310", "/demo/avatar-faculty-2.svg");

        var priya = FacultyMember.Create(
            tenantId, "FAC-ECE-003", "Priya", null, "Nair", "priya.nair@northstar.edu",
            "+1-415-555-0303", new DateOnly(1983, 12, 4), "Female", "620 Silicon Park",
            "Santa Clara", "California", "USA", "95054", core.NorthstarWestCampus.Id, core.EceDept.Id,
            FacultyDesignation.Professor, EmploymentType.FullTime, "Autonomous Robotics & Embedded Control",
            new DateOnly(2017, 7, 15), null, 16m, "Ada Innovation Hub Room 205", null, startActive: true);

        dbContext.FacultyMembers.AddRange(elena, marcus, priya);

        dbContext.FacultyQualifications.AddRange(
            FacultyQualification.Create(tenantId, elena.Id, "Ph.D.", "Computer Science", "Stanford University", "Stanford University", 2010, "Distinction", true),
            FacultyQualification.Create(tenantId, marcus.Id, "Ph.D.", "Distributed Computing", "UC Berkeley", "University of California", 2015, "Honors", true),
            FacultyQualification.Create(tenantId, priya.Id, "Ph.D.", "Robotics & Mechatronics", "Carnegie Mellon University", "CMU", 2012, "Summa Cum Laude", true));

        dbContext.FacultyEmploymentHistories.AddRange(
            FacultyEmploymentHistory.Create(tenantId, elena.Id, "Northstar Institute of Technology", "Professor & HOD (CSE)", "Computer Science & Engineering", new DateOnly(2016, 8, 1), null, true, "Department governance, PhD supervision, and core algorithms."),
            FacultyEmploymentHistory.Create(tenantId, marcus.Id, "Northstar Institute of Technology", "Associate Professor", "Computer Science & Engineering", new DateOnly(2019, 1, 10), null, true, "Cloud systems research and distributed systems track."));

        dbContext.FacultyDepartmentAssignments.AddRange(
            FacultyDepartmentAssignment.Create(tenantId, elena.Id, core.CseDept.Id, "Head of Department", true, new DateOnly(2020, 1, 1), null),
            FacultyDepartmentAssignment.Create(tenantId, marcus.Id, core.CseDept.Id, "Associate Professor", true, new DateOnly(2019, 1, 10), null),
            FacultyDepartmentAssignment.Create(tenantId, priya.Id, core.EceDept.Id, "Head of Robotics Research", true, new DateOnly(2018, 6, 1), null));

        dbContext.FacultySubjectAllocations.AddRange(
            FacultySubjectAllocation.Create(tenantId, elena.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.BTechCsCourse.Id, core.CseBranch.Id, core.Cs101.Id, core.CseSectionA.Id, 4m, true),
            FacultySubjectAllocation.Create(tenantId, marcus.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.BTechCsCourse.Id, core.CseBranch.Id, core.Cs204.Id, core.CseSectionA.Id, 4m, true),
            FacultySubjectAllocation.Create(tenantId, priya.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.MTechAiCourse.Id, core.EceBranch.Id, core.Ec102.Id, core.CseSectionB.Id, 3m, true));

        dbContext.FacultyClassAllocations.AddRange(
            FacultyClassAllocation.Create(tenantId, elena.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.CseSectionA.Id, "Class Advisor", true),
            FacultyClassAllocation.Create(tenantId, marcus.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.CseSectionB.Id, "Class Advisor", true));

        var approvedLeave = FacultyLeaveRequest.Create(tenantId, marcus.Id, "FLV-2026-001", FacultyLeaveType.Conference, today.AddDays(18), today.AddDays(20), "Keynote speaker at IEEE Cloud Symposium.");
        approvedLeave.Approve("Dr. Nandini Kulkarni", "Approved as academic duty.", now.AddDays(-2));
        var pendingLeave = FacultyLeaveRequest.Create(tenantId, priya.Id, "FLV-2026-002", FacultyLeaveType.Casual, today.AddDays(10), today.AddDays(11), "Family travel commitment.");
        dbContext.FacultyLeaveRequests.AddRange(approvedLeave, pendingLeave);

        dbContext.FacultyAnnouncements.AddRange(
            FacultyAnnouncement.Create(tenantId, core.CseDept.Id, null, "Curriculum Moderation Meeting — Friday 3 PM", "Review Fall 2026 internal assessment rubrics in Turing 402.", "Academic", "High", "Dr. Elena Rostova", true, now.AddDays(-2)),
            FacultyAnnouncement.Create(tenantId, null, null, "Annual Research Grant Submissions Open", "Faculty seed-grant proposals are due end of month.", "Research", "Normal", "Principal Office", false, now.AddDays(-1)));

        // 3. Timetable & Attendance (Phase 8)
        dbContext.AttendanceRuleConfigs.Add(
            AttendanceRuleConfig.Create(
                tenantId, null, "University Standard 75% Attendance Policy",
                75m, 80m, 65m, 10, 1.0m, 3, false, true, 15, true, true, 7, isDefault: true, isActive: true));

        var timetable = TimetableSchedule.Create(
            tenantId, "TT-FALL26-CSEA", "Fall 2026 B.Tech CSE Section A Timetable",
            core.CurrentYear.Id, core.CurrentSem1.Id, core.BTechCsCourse.Id, core.CseBranch.Id, core.CseSectionA.Id,
            new DateOnly(2026, 8, 17), new DateOnly(2026, 12, 20), "Approved weekly schedule");
        timetable.Publish("Dr. Elena Rostova", now.AddDays(-14));
        dbContext.TimetableSchedules.Add(timetable);

        var slot1 = TimetableEntry.Create(tenantId, timetable.Id, 1, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 30), TimetableSlotKind.Lecture, core.Cs101.Id, core.Cs101.Name, elena.Id, core.RoomTb101.Id, "TB-101", false, null, "Algorithms Lecture");
        var slot2 = TimetableEntry.Create(tenantId, timetable.Id, 1, DayOfWeek.Tuesday, new TimeOnly(11, 0), new TimeOnly(12, 30), TimetableSlotKind.Lecture, core.Cs204.Id, core.Cs204.Name, marcus.Id, core.RoomTb204.Id, "TB-204", false, null, "Consensus & Replication");
        var slot3 = TimetableEntry.Create(tenantId, timetable.Id, 1, DayOfWeek.Wednesday, new TimeOnly(14, 0), new TimeOnly(16, 0), TimetableSlotKind.Lab, core.Ec102.Id, core.Ec102.Name, priya.Id, core.LabAih1.Id, "AIH-LAB1", true, "Batch-A1", "Embedded Robotics Lab");
        dbContext.TimetableEntries.AddRange(slot1, slot2, slot3);

        var session1 = AttendanceRegisterSession.Create(
            tenantId, slot1.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.BTechCsCourse.Id, core.CseBranch.Id, core.CseSectionA.Id,
            core.Cs101.Id, elena.Id, core.RoomTb101.Id, today.AddDays(-2), new TimeOnly(9, 0), new TimeOnly(10, 30),
            "Balanced Search Trees & Graph Traversal", AttendanceCaptureMethod.Manual, false, "Dr. Elena Rostova", now.AddDays(-2));
        session1.UpdateCounts(2, 0, 1, 0);

        var session2 = AttendanceRegisterSession.Create(
            tenantId, slot2.Id, core.CurrentYear.Id, core.CurrentSem1.Id, core.BTechCsCourse.Id, core.CseBranch.Id, core.CseSectionA.Id,
            core.Cs204.Id, marcus.Id, core.RoomTb204.Id, today.AddDays(-1), new TimeOnly(11, 0), new TimeOnly(12, 30),
            "Raft Consensus & Log Replication", AttendanceCaptureMethod.QrCode, false, "Prof. Marcus Chen", now.AddDays(-1));
        session2.UpdateCounts(2, 1, 0, 0);
        dbContext.AttendanceRegisterSessions.AddRange(session1, session2);

        dbContext.AttendanceRegisterRecords.AddRange(
            AttendanceRegisterRecord.Create(tenantId, session1.Id, aarav.Id, aaravCs101Reg.Id, StudentSessionAttendanceStatus.Present, AttendanceCaptureMethod.Manual, now.AddDays(-2), "Dr. Elena Rostova", null, null, null, null),
            AttendanceRegisterRecord.Create(tenantId, session1.Id, maya.Id, mayaCs101Reg.Id, StudentSessionAttendanceStatus.Present, AttendanceCaptureMethod.Manual, now.AddDays(-2), "Dr. Elena Rostova", null, null, null, null),
            AttendanceRegisterRecord.Create(tenantId, session1.Id, sofia.Id, sofiaCs101Reg.Id, StudentSessionAttendanceStatus.Late, AttendanceCaptureMethod.Manual, now.AddDays(-2), "Dr. Elena Rostova", 8, null, null, "Arrived 8 min after start"),
            AttendanceRegisterRecord.Create(tenantId, session2.Id, aarav.Id, aaravCs204Reg.Id, StudentSessionAttendanceStatus.Present, AttendanceCaptureMethod.QrCode, now.AddDays(-1), "Prof. Marcus Chen", null, null, null, null),
            AttendanceRegisterRecord.Create(tenantId, session2.Id, maya.Id, null, StudentSessionAttendanceStatus.Present, AttendanceCaptureMethod.QrCode, now.AddDays(-1), "Prof. Marcus Chen", null, null, null, null),
            AttendanceRegisterRecord.Create(tenantId, session2.Id, sofia.Id, null, StudentSessionAttendanceStatus.Absent, AttendanceCaptureMethod.QrCode, now.AddDays(-1), "Prof. Marcus Chen", null, null, null, "Unexcused absence"));

        // 4. Examinations & Results (Phase 9)
        var gradingSystem = GradingSystem.Create(tenantId, "CGPA-10", "Northstar 10-Point CGPA Scale", 10m, 40m, 4m, isDefault: true, "Standard ABET-aligned 10-point university scale.");
        dbContext.GradingSystems.Add(gradingSystem);

        var bandAPlus = GradingBand.Create(tenantId, gradingSystem.Id, "A+", 90m, 100m, 10m, true, "Outstanding", 1);
        var bandA = GradingBand.Create(tenantId, gradingSystem.Id, "A", 80m, 89.99m, 9m, true, "Excellent", 2);
        var bandBPlus = GradingBand.Create(tenantId, gradingSystem.Id, "B+", 70m, 79.99m, 8m, true, "Very Good", 3);
        var bandB = GradingBand.Create(tenantId, gradingSystem.Id, "B", 60m, 69.99m, 7m, true, "Good", 4);
        var bandC = GradingBand.Create(tenantId, gradingSystem.Id, "C", 40m, 59.99m, 5m, true, "Pass", 5);
        var bandF = GradingBand.Create(tenantId, gradingSystem.Id, "F", 0m, 39.99m, 0m, false, "Fail", 6);
        var bands = new List<GradingBand> { bandAPlus, bandA, bandBPlus, bandB, bandC, bandF };
        dbContext.GradingBands.AddRange(bands);

        var midTermType = ExamTypeConfig.Create(tenantId, "MIDTERM", "Mid-Semester Assessment", ExamCategory.MidTerm, 30m, 30m, 0m, 0m, 40m, false, false);
        var endSemType = ExamTypeConfig.Create(tenantId, "ENDSEM", "End-Semester Theory & Lab Exam", ExamCategory.EndSemester, 100m, 30m, 70m, 0m, 40m, true, true);
        dbContext.ExamTypeConfigs.AddRange(midTermType, endSemType);

        var endSemCycle = ExamCycle.Create(
            tenantId, "EX-FALL26-END", "Fall 2026 End-Semester Examinations",
            core.CurrentYear.Id, core.CurrentSem1.Id, core.BTechCsCourse.Id, core.CseBranch.Id,
            endSemType.Id, gradingSystem.Id, today.AddDays(-25), today.AddDays(-12), 75m, today.AddDays(15),
            "Published Fall 2026 semester results.");
        endSemCycle.MarkPublished("Dr. Nandini Kulkarni", now.AddDays(-3));
        dbContext.ExamCycles.Add(endSemCycle);

        var examSlot1 = ExamScheduleSlot.Create(tenantId, endSemCycle.Id, core.Cs101.Id, "CS101", core.Cs101.Name, false, today.AddDays(-20), new TimeOnly(9, 30), new TimeOnly(12, 30), 30m, 70m, 0m, 40m, null, "No programmable calculators.");
        var examSlot2 = ExamScheduleSlot.Create(tenantId, endSemCycle.Id, core.Cs204.Id, "CS204", core.Cs204.Name, false, today.AddDays(-18), new TimeOnly(9, 30), new TimeOnly(12, 30), 30m, 70m, 0m, 40m, null, "Closed book examination.");
        dbContext.ExamScheduleSlots.AddRange(examSlot1, examSlot2);

        var hall1 = ExamHallAllocation.Create(tenantId, endSemCycle.Id, examSlot1.Id, core.RoomTb101.Id, "TB-101", 80, elena.Id, marcus.Id, "Main CS101 Hall");
        dbContext.ExamHallAllocations.Add(hall1);

        dbContext.ExamHallTickets.AddRange(
            ExamHallTicket.Create(tenantId, endSemCycle.Id, aarav.Id, "HT-FALL26-001", 92.5m, true, null, HashSha256Hex("HT-FALL26-001"), "Exam Controller", now.AddDays(-26)),
            ExamHallTicket.Create(tenantId, endSemCycle.Id, maya.Id, "HT-FALL26-002", 88.0m, true, null, HashSha256Hex("HT-FALL26-002"), "Exam Controller", now.AddDays(-26)));

        var markAarav1 = StudentExamMark.Create(tenantId, endSemCycle.Id, examSlot1.Id, aarav.Id, core.Cs101.Id, aaravCs101Reg.Id, 28m, 0m, 64m, 0m, 100m, false, "Dr. Elena Rostova", "Top score", now.AddDays(-8));
        markAarav1.Submit("Dr. Elena Rostova", now.AddDays(-7));
        markAarav1.Verify("Prof. Marcus Chen", now.AddDays(-6));
        markAarav1.Approve("Dr. Nandini Kulkarni", now.AddDays(-5));
        markAarav1.Publish(bands, 40m, 1, now.AddDays(-3));

        var markAarav2 = StudentExamMark.Create(tenantId, endSemCycle.Id, examSlot2.Id, aarav.Id, core.Cs204.Id, aaravCs204Reg.Id, 27m, 0m, 61m, 0m, 100m, false, "Prof. Marcus Chen", "Strong systems architecture project", now.AddDays(-8));
        markAarav2.Submit("Prof. Marcus Chen", now.AddDays(-7));
        markAarav2.Verify("Dr. Elena Rostova", now.AddDays(-6));
        markAarav2.Approve("Dr. Nandini Kulkarni", now.AddDays(-5));
        markAarav2.Publish(bands, 40m, 1, now.AddDays(-3));

        var markMaya1 = StudentExamMark.Create(tenantId, endSemCycle.Id, examSlot1.Id, maya.Id, core.Cs101.Id, mayaCs101Reg.Id, 26m, 0m, 59m, 0m, 100m, false, "Dr. Elena Rostova", null, now.AddDays(-8));
        markMaya1.Submit("Dr. Elena Rostova", now.AddDays(-7));
        markMaya1.Verify("Prof. Marcus Chen", now.AddDays(-6));
        markMaya1.Approve("Dr. Nandini Kulkarni", now.AddDays(-5));
        markMaya1.Publish(bands, 40m, 1, now.AddDays(-3));

        dbContext.StudentExamMarks.AddRange(markAarav1, markAarav2, markMaya1);

        dbContext.StudentSemesterResults.AddRange(
            StudentSemesterResult.Create(tenantId, endSemCycle.Id, aarav.Id, core.CurrentYear.Id, core.CurrentSem1.Id, "GC-FALL26-0001", 1, 8.0m, 8.0m, 9.5m, 9.25m, 90.0m, ResultOutcome.Pass, 0, "Dr. Nandini Kulkarni", now.AddDays(-3)),
            StudentSemesterResult.Create(tenantId, endSemCycle.Id, maya.Id, core.CurrentYear.Id, core.CurrentSem1.Id, "GC-FALL26-0002", 1, 8.0m, 8.0m, 9.0m, 8.90m, 85.0m, ResultOutcome.Pass, 0, "Dr. Nandini Kulkarni", now.AddDays(-3)),
            StudentSemesterResult.Create(tenantId, endSemCycle.Id, sofia.Id, core.CurrentYear.Id, core.CurrentSem1.Id, "GC-FALL26-0003", 1, 8.0m, 8.0m, 8.2m, 8.45m, 79.0m, ResultOutcome.Pass, 0, "Dr. Nandini Kulkarni", now.AddDays(-3)));

        dbContext.ExamResultVersions.Add(
            ExamResultVersion.Create(tenantId, endSemCycle.Id, 1, "Initial Fall 2026 Semester Publication", 3, 3, 0, 8.9m, "[]", "Dr. Nandini Kulkarni", now.AddDays(-3)));

        await dbContext.SaveChangesAsync(ct);

        return new SeededAcademicsContext(
            aarav, maya, sofia,
            elena, marcus, priya,
            aaravCs101Reg, aaravCs204Reg, mayaCs101Reg,
            endSemCycle, timetable);
    }
}
