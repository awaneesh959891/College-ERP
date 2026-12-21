using CollegeERP.Domain.Campus;
using CollegeERP.Domain.Finance;
using CollegeERP.Domain.Hr;
using CollegeERP.Domain.Lms;
using CollegeERP.Domain.Placement;
using CollegeERP.Domain.Students;
using DomainOfferStatus = CollegeERP.Domain.Placement.OfferLetterStatus;

namespace CollegeERP.Infrastructure.Persistence.Seeding;

public sealed partial class DemoDataDatabaseSeeder
{
    private async Task SeedFinanceLmsCampusHrAndPlacementAsync(
        SeededCoreContext core,
        SeededAcademicsContext academics,
        DateTimeOffset now,
        DateOnly today,
        CancellationToken ct)
    {
        var tenantId = core.Northstar.Id;
        using var scope = tenantExecutionScope.BeginTenantScope(tenantId);

        // 0. Populate Student Portal quick-projection tables (Phase 6 Student Portal)
        dbContext.StudentTimetableEntries.AddRange(
            StudentTimetableEntry.Create(tenantId, core.BTechCsCourse.Id, core.CseBranch.Id, core.CseSectionA.Id, core.CurrentSem1.Id, core.Cs101.Id, core.Cs101.Name, "Dr. Elena Rostova", "TB-101", DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 30), "Lecture"),
            StudentTimetableEntry.Create(tenantId, core.BTechCsCourse.Id, core.CseBranch.Id, core.CseSectionA.Id, core.CurrentSem1.Id, core.Cs204.Id, core.Cs204.Name, "Prof. Marcus Chen", "TB-204", DayOfWeek.Tuesday, new TimeOnly(11, 0), new TimeOnly(12, 30), "Lecture"),
            StudentTimetableEntry.Create(tenantId, core.BTechCsCourse.Id, core.CseBranch.Id, core.CseSectionA.Id, core.CurrentSem1.Id, core.Ec102.Id, core.Ec102.Name, "Dr. Priya Nair", "AIH-LAB1", DayOfWeek.Wednesday, new TimeOnly(14, 0), new TimeOnly(16, 0), "Lab"));

        dbContext.StudentExamSchedules.AddRange(
            StudentExamSchedule.Create(tenantId, core.BTechCsCourse.Id, core.CurrentSem1.Id, core.Cs101.Id, "Fall 2026 End-Semester", core.Cs101.Name, "End Semester", today.AddDays(10), new TimeOnly(9, 30), new TimeOnly(12, 30), "TB-101", "A-12", 100m),
            StudentExamSchedule.Create(tenantId, core.BTechCsCourse.Id, core.CurrentSem1.Id, core.Cs204.Id, "Fall 2026 End-Semester", core.Cs204.Name, "End Semester", today.AddDays(13), new TimeOnly(9, 30), new TimeOnly(12, 30), "TB-204", "A-12", 100m));

        var stAssign1 = StudentAssignment.Create(tenantId, academics.Aarav.Id, core.Cs101.Id, core.Cs101.Name, "B+ Tree Indexing Benchmark", "Implement and benchmark B+ tree insertions in C# or Rust.", now.AddDays(5), 100m);
        var stAssign2 = StudentAssignment.Create(tenantId, academics.Aarav.Id, core.Cs204.Id, core.Cs204.Name, "Raft Leader Election Simulation", "Simulate leader failover across 5 Raft nodes.", now.AddDays(-2), 100m);
        stAssign2.Submit("Submitted full Raft cluster state-machine test suite.", now.AddDays(-3));
        stAssign2.Grade(94m, "Clean quorum handling and clear trace logs.");
        dbContext.StudentAssignments.AddRange(stAssign1, stAssign2);

        // 1. Finance Management (Phase 10)
        var taxConfig = TaxConfiguration.Create(tenantId, "EDU-SVC-0", "Educational Services Standard Rate (0%)", 0m, TaxCalculationMode.Exclusive, "EDU-TAX-EXEMPT", isDefault: true, "Standard tuition tax exemption.");
        dbContext.TaxConfigurations.Add(taxConfig);

        var tuitionStructure = FeeStructure.Create(
            tenantId, "FEE-BTECH-FALL26", "B.Tech CSE Fall 2026 Tuition & Lab Package",
            core.BTechCsCourse.Id, core.CseBranch.Id, core.CurrentYear.Id, core.CurrentSem1.Id,
            "USD", 30, 5, LateFeeRuleType.FlatOnce, 50m, 250m, "Standard undergraduate semester tuition.");
        var hostelFeeStructure = FeeStructure.Create(
            tenantId, "FEE-CAMPUS-FALL26", "Residential Campus & Shuttle Package",
            core.BTechCsCourse.Id, null, core.CurrentYear.Id, core.CurrentSem1.Id,
            "USD", 15, 3, LateFeeRuleType.FlatOnce, 25m, 100m, "Hostel and shuttle facilities.");
        dbContext.FeeStructures.AddRange(tuitionStructure, hostelFeeStructure);

        dbContext.FeeStructureLines.AddRange(
            FeeStructureLine.Create(tenantId, tuitionStructure.Id, "TUITION", "Semester Tuition Fee", FeeComponentCategory.Tuition, 5500m, taxConfig.Id, false, 1),
            FeeStructureLine.Create(tenantId, tuitionStructure.Id, "CLOUDLAB", "Cloud & Robotics Lab Access", FeeComponentCategory.Laboratory, 500m, taxConfig.Id, false, 2),
            FeeStructureLine.Create(tenantId, hostelFeeStructure.Id, "HOSTEL", "Residential Hall Lodging", FeeComponentCategory.Hostel, 1200m, taxConfig.Id, false, 1));

        var sfiAarav = StudentFeeItem.Create(tenantId, academics.Aarav.Id, core.CurrentYear.Id, core.CurrentSem1.Id, "FEE-FALL26-NSIT01", "Fall 2026 Semester Tuition & Lab", "Tuition", 6000m, "USD", today.AddDays(-5));
        sfiAarav.RecordPayment(6000m);
        var sfiMaya = StudentFeeItem.Create(tenantId, academics.Maya.Id, core.CurrentYear.Id, core.CurrentSem1.Id, "FEE-FALL26-NSIT02", "Fall 2026 Semester Tuition & Lab", "Tuition", 6000m, "USD", today.AddDays(10));
        sfiMaya.RecordPayment(3000m);
        var sfiSofia = StudentFeeItem.Create(tenantId, academics.Sofia.Id, core.CurrentYear.Id, core.CurrentSem1.Id, "FEE-FALL26-NSIT03", "Fall 2026 Semester Tuition & Lab", "Tuition", 6000m, "USD", today.AddDays(15));
        dbContext.StudentFeeItems.AddRange(sfiAarav, sfiMaya, sfiSofia);

        dbContext.StudentFeePayments.AddRange(
            StudentFeePayment.Create(tenantId, academics.Aarav.Id, sfiAarav.Id, "RCPT-2026-0001", 6000m, "USD", "Bank Transfer", "TXN-WIRE-90811", now.AddDays(-8), "Full semester tuition settled"),
            StudentFeePayment.Create(tenantId, academics.Maya.Id, sfiMaya.Id, "RCPT-2026-0002", 3000m, "USD", "Hosted Checkout", "TXN-CHK-90842", now.AddDays(-4), "First installment"));

        var assignAarav = StudentFeeAssignment.Create(tenantId, academics.Aarav.Id, tuitionStructure.Id, null, core.CurrentYear.Id, core.CurrentSem1.Id, "FA-FALL26-001", "USD", 6000m, 0m, 0m, today.AddDays(-20), today.AddDays(-5), sfiAarav.Id, "Fall 2026 B.Tech Tuition");
        var assignMaya = StudentFeeAssignment.Create(tenantId, academics.Maya.Id, tuitionStructure.Id, null, core.CurrentYear.Id, core.CurrentSem1.Id, "FA-FALL26-002", "USD", 6000m, 0m, 0m, today.AddDays(-20), today.AddDays(10), sfiMaya.Id, "Fall 2026 B.Tech Tuition");
        var assignSofia = StudentFeeAssignment.Create(tenantId, academics.Sofia.Id, tuitionStructure.Id, null, core.CurrentYear.Id, core.CurrentSem1.Id, "FA-FALL26-003", "USD", 6000m, 0m, 500m, today.AddDays(-20), today.AddDays(15), sfiSofia.Id, "Merit scholarship $500 applied");
        dbContext.StudentFeeAssignments.AddRange(assignAarav, assignMaya, assignSofia);

        var invAarav = FeeInvoice.Create(tenantId, academics.Aarav.Id, assignAarav.Id, "INV-2026-0001", "USD", today.AddDays(-20), today.AddDays(-5), 6000m, 0m, 0m, "901 Bayview Terrace, San Jose, CA", "Paid in full");
        invAarav.ApplyPayment(6000m, today);
        var invMaya = FeeInvoice.Create(tenantId, academics.Maya.Id, assignMaya.Id, "INV-2026-0002", "USD", today.AddDays(-20), today.AddDays(10), 6000m, 0m, 0m, "340 Elmwood Court, Mountain View, CA", "Installment 1 paid");
        invMaya.ApplyPayment(3000m, today);
        var invSofia = FeeInvoice.Create(tenantId, academics.Sofia.Id, assignSofia.Id, "INV-2026-0003", "USD", today.AddDays(-20), today.AddDays(15), 6000m, 0m, 500m, "118 Maple Grove, Sunnyvale, CA", "Pending payment");
        dbContext.FeeInvoices.AddRange(invAarav, invMaya, invSofia);

        dbContext.FeeInvoiceLines.AddRange(
            FeeInvoiceLine.Create(tenantId, invAarav.Id, "TUITION", "Semester Tuition Fee", FeeComponentCategory.Tuition, 5500m, 0m, 0m, 5500m),
            FeeInvoiceLine.Create(tenantId, invAarav.Id, "CLOUDLAB", "Cloud & Robotics Lab Access", FeeComponentCategory.Laboratory, 500m, 0m, 0m, 500m),
            FeeInvoiceLine.Create(tenantId, invMaya.Id, "TUITION", "Semester Tuition & Lab", FeeComponentCategory.Tuition, 6000m, 0m, 0m, 6000m),
            FeeInvoiceLine.Create(tenantId, invSofia.Id, "TUITION", "Semester Tuition & Lab", FeeComponentCategory.Tuition, 6000m, 0m, 0m, 6000m));

        var payAarav = FinancePayment.CreateOffline(
            tenantId, academics.Aarav.Id, invAarav.Id, null, "PAY-2026-0001", "seed-pay-aarav-01",
            PaymentChannel.BankTransfer, "WIRE-90811", "ACH Wire Transfer", 6000m, "USD",
            now.AddDays(-8), verifyImmediately: true, "RCPT-2026-0001", HashSha256Hex("RCPT-2026-0001"),
            "Dr. Vikram Deshmukh", "Settled via university bank desk");
        var payMaya = FinancePayment.CreateOffline(
            tenantId, academics.Maya.Id, invMaya.Id, null, "PAY-2026-0002", "seed-pay-maya-01",
            PaymentChannel.Upi, "CHK-90842", "Instant Bank Transfer", 3000m, "USD",
            now.AddDays(-4), verifyImmediately: true, "RCPT-2026-0002", HashSha256Hex("RCPT-2026-0002"),
            "Dr. Vikram Deshmukh", "First installment verified");
        dbContext.FinancePayments.AddRange(payAarav, payMaya);

        var cashAcct = LedgerAccount.Create(tenantId, "1010", "Operating Bank & Cash Clearing", LedgerAccountType.Asset, true, "Primary tuition bank settlement");
        var arAcct = LedgerAccount.Create(tenantId, "1200", "Student Accounts Receivable", LedgerAccountType.Asset, true, "Outstanding student fees");
        var tuitionRevAcct = LedgerAccount.Create(tenantId, "4010", "Undergraduate Tuition Revenue", LedgerAccountType.Revenue, true, "Academic fee revenue");
        dbContext.LedgerAccounts.AddRange(cashAcct, arAcct, tuitionRevAcct);

        var (journalEntry, journalLines) = LedgerJournalEntry.CreateBalanced(
            tenantId, "JRN-2026-0001", today.AddDays(-8), "FinancePayment", payAarav.Id,
            "Tuition receipt settlement for INV-2026-0001 (Aarav Sharma)",
            [
                (cashAcct.Id, LedgerEntryDirection.Debit, 6000m, "Bank deposit received"),
                (tuitionRevAcct.Id, LedgerEntryDirection.Credit, 6000m, "Fall 2026 tuition recognized")
            ],
            "System Finance", now.AddDays(-8));
        dbContext.LedgerJournalEntries.Add(journalEntry);
        dbContext.LedgerJournalLines.AddRange(journalLines);

        // 2. LMS (Phase 11)
        var lmsCs101 = LmsCourse.Create(
            tenantId, "LMS-CS101", "Data Structures & Algorithms", "Honors CS Core Track",
            "Master asymptotic complexity, trees, graphs, dynamic programming, and storage engines.",
            core.CurrentYear.Id, core.CurrentSem1.Id, core.BTechCsCourse.Id, core.Cs101.Id,
            academics.Elena.Id, "Dr. Elena Rostova", ContentAccessPolicy.EnrolledStudentsOnly, false, 80m, 50m, true, "blue");
        lmsCs101.Publish(now.AddDays(-18));

        var lmsCs204 = LmsCourse.Create(
            tenantId, "LMS-CS204", "Cloud & Distributed Systems", "Production Consensus & Kubernetes",
            "Design fault-tolerant microservices, Raft consensus, distributed transactions, and observability.",
            core.CurrentYear.Id, core.CurrentSem1.Id, core.BTechCsCourse.Id, core.Cs204.Id,
            academics.Marcus.Id, "Prof. Marcus Chen", ContentAccessPolicy.EnrolledStudentsOnly, false, 80m, 50m, true, "indigo");
        lmsCs204.Publish(now.AddDays(-16));
        dbContext.LmsCourses.AddRange(lmsCs101, lmsCs204);

        var mod1 = LmsLearningModule.Create(tenantId, lmsCs101.Id, "Module 1: Balanced Trees & Indexing", "AVL, Red-Black, and B+ Tree internals.", 1, true, null);
        var mod2 = LmsLearningModule.Create(tenantId, lmsCs204.Id, "Module 1: Consensus & Distributed State", "Leader election, quorums, and Raft safety.", 1, true, null);
        dbContext.LmsLearningModules.AddRange(mod1, mod2);

        var lesson1 = LmsLesson.Create(tenantId, lmsCs101.Id, mod1.Id, "Asymptotic Analysis & Recurrence Relations", LessonContentType.LectureNotes, "Master theorem and amortized analysis.", null, "# Asymptotic Analysis\n\nUnderstand **O(log n)** vs **O(n log n)** tradeoffs in real storage engines.", null, 40, 1, true, true);
        var lesson2 = LmsLesson.Create(tenantId, lmsCs101.Id, mod1.Id, "B+ Tree Page Splits Walkthrough", LessonContentType.Video, "Step-by-step visualization of leaf and internal node splits.", "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ForBiggerBlazes.mp4", "## Lab Notes\nFollow page fan-out sizing benchmarks.", null, 28, 2, true, false);
        var lesson3 = LmsLesson.Create(tenantId, lmsCs204.Id, mod2.Id, "Raft Consensus Algorithm Deep Dive", LessonContentType.LectureNotes, "Terms, RequestVote RPC, and AppendEntries consistency.", null, "# Raft Consensus\n\nSafety property: at most one leader can be elected in a given term.", null, 45, 1, true, true);
        dbContext.LmsLessons.AddRange(lesson1, lesson2, lesson3);

        var lmsAssign1 = LmsAssignment.Create(tenantId, lmsCs101.Id, mod1.Id, "Implement In-Memory B+ Tree", "Submit benchmark timings for 100k random keys.", now.AddDays(7), 100m, true, 10m);
        var lmsAssign2 = LmsAssignment.Create(tenantId, lmsCs204.Id, mod2.Id, "Raft State Machine Simulator", "Demonstrate log replication under network partition.", now.AddDays(-1), 100m, true, 5m);
        dbContext.LmsAssignments.AddRange(lmsAssign1, lmsAssign2);

        var sub1 = LmsAssignmentSubmission.Create(tenantId, lmsAssign2.Id, lmsCs204.Id, academics.Aarav.Id, "Implemented 5-node Raft cluster with randomized election timeouts and full unit tests.", lmsAssign2.DueAtUtc, now.AddDays(-2));
        sub1.Grade(95m, 100m, 5m, "Excellent fault-injection test coverage.", false, "Prof. Marcus Chen", now.AddDays(-1));
        dbContext.LmsAssignmentSubmissions.Add(sub1);

        var q1 = LmsQuestionBankItem.Create(tenantId, core.Cs101.Id, lmsCs101.Id, "Trees", "What is the worst-case lookup complexity of a balanced B+ Tree with N keys?", LmsQuestionKind.SingleChoice, "[{\"key\":\"A\",\"label\":\"O(1)\"},{\"key\":\"B\",\"label\":\"O(log N)\"},{\"key\":\"C\",\"label\":\"O(N)\"}]", "[\"B\"]", "Balanced multi-way search trees guarantee logarithmic height.", 5m, "Medium");
        var q2 = LmsQuestionBankItem.Create(tenantId, core.Cs101.Id, lmsCs101.Id, "Complexity", "All B+ Tree data records reside in leaf nodes.", LmsQuestionKind.TrueFalse, "[{\"key\":\"T\",\"label\":\"True\"},{\"key\":\"F\",\"label\":\"False\"}]", "[\"T\"]", "Internal nodes hold routing keys; leaf nodes store linked records.", 5m, "Easy");
        dbContext.LmsQuestionBankItems.AddRange(q1, q2);

        var quiz1 = LmsQuiz.Create(tenantId, lmsCs101.Id, mod1.Id, "Module 1 Checkpoint Quiz", LmsAssessmentKind.GradedQuiz, "Answer all questions within 20 minutes.", 20, 60m, 2, false, true, true, now.AddDays(-10), now.AddDays(20));
        dbContext.LmsQuizzes.Add(quiz1);
        dbContext.LmsQuizQuestions.AddRange(
            LmsQuizQuestion.Create(tenantId, quiz1.Id, q1.Id, 5m, 1),
            LmsQuizQuestion.Create(tenantId, quiz1.Id, q2.Id, 5m, 2));

        var enrAarav1 = LmsCourseEnrollment.Create(tenantId, lmsCs101.Id, academics.Aarav.Id, now.AddDays(-14));
        enrAarav1.UpdateProgress(1, 2, now.AddDays(-1));
        enrAarav1.UpdateAssessmentScores(95m, 90m);
        var enrMaya1 = LmsCourseEnrollment.Create(tenantId, lmsCs101.Id, academics.Maya.Id, now.AddDays(-14));
        enrMaya1.UpdateProgress(2, 2, now.AddDays(-1));
        enrMaya1.UpdateAssessmentScores(88m, 92m);
        var enrAarav2 = LmsCourseEnrollment.Create(tenantId, lmsCs204.Id, academics.Aarav.Id, now.AddDays(-12));
        enrAarav2.UpdateProgress(1, 1, now.AddDays(-1));
        dbContext.LmsCourseEnrollments.AddRange(enrAarav1, enrMaya1, enrAarav2);

        dbContext.LmsCourseAnnouncements.AddRange(
            LmsCourseAnnouncement.Create(tenantId, lmsCs101.Id, "Lab Office Hours Moved to Wednesday 4 PM", "Bring your B+ Tree profiler output for live review.", "Dr. Elena Rostova", true, now.AddDays(-2)),
            LmsCourseAnnouncement.Create(tenantId, lmsCs204.Id, "Kubernetes Sandbox Clusters Provisioned", "Check your course portal for namespace credentials.", "Prof. Marcus Chen", false, now.AddDays(-1)));

        var thread1 = LmsDiscussionThread.Create(tenantId, lmsCs101.Id, mod1.Id, "Choosing optimal B+ Tree node fan-out?", "How should we size internal node fan-out for NVMe 4KB pages?", "Aarav Sharma", "aarav.sharma@northstar.edu", false, true, now.AddDays(-3));
        thread1.RecordReply(now.AddDays(-2));
        var thread2 = LmsDiscussionThread.Create(tenantId, lmsCs204.Id, mod2.Id, "Handling split-brain during symmetric partitions", "Remember Raft guarantees at most one leader per term via majority quorums.", "Prof. Marcus Chen", "marcus.chen@northstar.edu", true, false, now.AddDays(-2));
        dbContext.LmsDiscussionThreads.AddRange(thread1, thread2);
        dbContext.LmsDiscussionReplies.Add(
            LmsDiscussionReply.Create(tenantId, thread1.Id, "Match node size to an integer multiple of OS/SSD page size (4KB or 16KB) to minimize read amplification.", "Dr. Elena Rostova", "elena.rostova@northstar.edu", true, now.AddDays(-2)));

        // 3. Campus Operations: Library, Hostel, Transport (Phase 12)
        var book1 = LibraryBook.Create(tenantId, "978-0-262-04630-5", "Introduction to Algorithms (4th Ed.)", "Thomas H. Cormen", "MIT Press", 2022, "Computer Science", "CS-Rack-A1", 1.50m, 14, 2);
        var book2 = LibraryBook.Create(tenantId, "978-1-449-37332-0", "Designing Data-Intensive Applications", "Martin Kleppmann", "O'Reilly Media", 2017, "Distributed Systems", "CS-Rack-B4", 1.50m, 14, 2);
        var book3 = LibraryBook.Create(tenantId, "978-0-13-468599-1", "Effective Modern Software Architecture", "Joshua Bloch", "Addison-Wesley", 2021, "Software Engineering", "CS-Rack-C2", 1.50m, 14, 2);
        dbContext.LibraryBooks.AddRange(book1, book2, book3);

        var copy1 = LibraryBookCopy.Create(tenantId, book1.Id, "ACC-2026-001", "LIB-NS-0001", "Fine");
        copy1.MarkIssued();
        var copy2 = LibraryBookCopy.Create(tenantId, book2.Id, "ACC-2026-002", "LIB-NS-0002", "New");
        copy2.MarkIssued();
        var copy3 = LibraryBookCopy.Create(tenantId, book3.Id, "ACC-2026-003", "LIB-NS-0003", "Fine");
        dbContext.LibraryBookCopies.AddRange(copy1, copy2, copy3);

        var stLoanAarav = StudentLibraryLoan.Create(tenantId, academics.Aarav.Id, "LIB-NS-0001", book1.Title, book1.Author, book1.Isbn, today.AddDays(-5), today.AddDays(9));
        var stLoanMaya = StudentLibraryLoan.Create(tenantId, academics.Maya.Id, "LIB-NS-0002", book2.Title, book2.Author, book2.Isbn, today.AddDays(-3), today.AddDays(11));
        dbContext.StudentLibraryLoans.AddRange(stLoanAarav, stLoanMaya);

        dbContext.LibraryBookIssues.AddRange(
            LibraryBookIssue.Create(tenantId, book1.Id, copy1.Id, academics.Aarav.Id, "ISS-2026-001", today.AddDays(-5), today.AddDays(9), "Central Librarian", stLoanAarav.Id, "CS101 reference copy"),
            LibraryBookIssue.Create(tenantId, book2.Id, copy2.Id, academics.Maya.Id, "ISS-2026-002", today.AddDays(-3), today.AddDays(11), "Central Librarian", stLoanMaya.Id, "CS204 reference copy"));

        var hostelA = HostelBuilding.Create(tenantId, core.NorthstarMainCampus.Id, "HST-AUR", "Aurora Scholars Residence", HostelGenderPolicy.CoEd, 4, "Mr. David Kim", "+1-415-555-0601");
        var hostelB = HostelBuilding.Create(tenantId, core.NorthstarWestCampus.Id, "HST-ZEN", "Zenith Graduate Hall", HostelGenderPolicy.CoEd, 3, "Ms. Sandra Lopez", "+1-415-555-0602");
        dbContext.HostelBuildings.AddRange(hostelA, hostelB);

        var hRoom1 = HostelRoom.Create(tenantId, hostelA.Id, "A-204", 2, HostelRoomType.Double, 2, 650m, true);
        var hRoom2 = HostelRoom.Create(tenantId, hostelA.Id, "A-205", 2, HostelRoomType.Double, 2, 650m, true);
        var hRoom3 = HostelRoom.Create(tenantId, hostelB.Id, "Z-102", 1, HostelRoomType.Single, 1, 850m, true);
        dbContext.HostelRooms.AddRange(hRoom1, hRoom2, hRoom3);

        var bed1 = HostelBed.Create(tenantId, hostelA.Id, hRoom1.Id, "A-204-B1");
        bed1.AssignStudent(academics.Aarav.Id);
        var bed2 = HostelBed.Create(tenantId, hostelA.Id, hRoom2.Id, "A-205-B1");
        bed2.AssignStudent(academics.Maya.Id);
        var bed3 = HostelBed.Create(tenantId, hostelB.Id, hRoom3.Id, "Z-102-B1");
        dbContext.HostelBeds.AddRange(bed1, bed2, bed3);

        dbContext.HostelAllocations.AddRange(
            HostelAllocation.Create(tenantId, academics.Aarav.Id, hostelA.Id, hRoom1.Id, bed1.Id, "HA-2026-001", today.AddDays(-20), 650m, null, "Fall 2026 Semester Room"),
            HostelAllocation.Create(tenantId, academics.Maya.Id, hostelA.Id, hRoom2.Id, bed2.Id, "HA-2026-002", today.AddDays(-20), 650m, null, "Fall 2026 Semester Room"));

        dbContext.HostelVisitorLogs.Add(
            HostelVisitorLog.Create(tenantId, hostelA.Id, academics.Aarav.Id, "Rajesh Sharma", "Father", "+1-415-555-0811", "Family weekend visit", now.AddHours(-3), "Mr. David Kim"));
        dbContext.HostelComplaints.Add(
            HostelComplaint.Create(tenantId, hostelA.Id, hRoom1.Id, academics.Aarav.Id, "HCMP-2026-001", "Maintenance", "Desk lamp dimmer flickering", "LED study lamp switch needs replacement."));

        var driver1 = TransportDriver.Create(tenantId, "DRV-001", "Carlos Mendez", "+1-415-555-0701", "CA-CDL-99281", today.AddYears(3));
        var driver2 = TransportDriver.Create(tenantId, "DRV-002", "Robert Taylor", "+1-415-555-0702", "CA-CDL-99304", today.AddYears(2));
        dbContext.TransportDrivers.AddRange(driver1, driver2);

        var bus1 = TransportVehicle.Create(tenantId, "CA-NSIT-101", "BUS-101", "BYD K9 Electric Campus Coach", 45, driver1.Id, "GPS-NS-101");
        var bus2 = TransportVehicle.Create(tenantId, "CA-NSIT-102", "BUS-102", "Mercedes Sprinter Express", 28, driver2.Id, "GPS-NS-102");
        dbContext.TransportVehicles.AddRange(bus1, bus2);

        var route1 = TransportRoute.Create(tenantId, "RT-SILICON", "Silicon Valley Main Express", bus1.Id, driver1.Id, "Palo Alto Transit Center", "Northstar Main Innovation Campus", 120m);
        var route2 = TransportRoute.Create(tenantId, "RT-WEST", "Santa Clara Innovation Loop", bus2.Id, driver2.Id, "Santa Clara Station", "Ada Innovation Hub", 110m);
        dbContext.TransportRoutes.AddRange(route1, route2);

        var stop1 = TransportStop.Create(tenantId, route1.Id, "Palo Alto Caltrain Plaza", 1, new TimeOnly(7, 45), new TimeOnly(17, 30), 14.5m, null);
        var stop2 = TransportStop.Create(tenantId, route1.Id, "Mountain View Civic Hub", 2, new TimeOnly(8, 5), new TimeOnly(17, 50), 9.2m, null);
        var stop3 = TransportStop.Create(tenantId, route2.Id, "Santa Clara Quad", 1, new TimeOnly(8, 10), new TimeOnly(17, 40), 6.0m, null);
        dbContext.TransportStops.AddRange(stop1, stop2, stop3);

        dbContext.TransportStudentAssignments.AddRange(
            TransportStudentAssignment.Create(tenantId, academics.Aarav.Id, route1.Id, stop1.Id, "TRN-PASS-001", today.AddDays(-20), 120m, null),
            TransportStudentAssignment.Create(tenantId, academics.Maya.Id, route1.Id, stop2.Id, "TRN-PASS-002", today.AddDays(-20), 120m, null));

        dbContext.TransportVehicleMaintenances.Add(
            TransportVehicleMaintenance.Create(tenantId, bus1.Id, "Preventive EV Battery & Brake Inspection", "Bay Area Fleet EV Care", today.AddDays(12), 480m, "Scheduled 10,000-mile check"));

        // Update Aarav's student profile campus summary so Student Portal shows Hostel + Transport immediately
        academics.Aarav.UpdateCampusServices(
            true, hostelA.Name, "A-204", "A-204-B1", "Mr. David Kim", "+1-415-555-0601", "Paid",
            true, route1.Name, bus1.VehicleCode, stop1.StopName, "07:45 AM", driver1.FullName, driver1.PhoneNumber, "TRN-PASS-001");

        // 4. HR & Placement (Phase 13)
        var desProf = HrDesignation.Create(tenantId, "PROF-HOD", "Professor & Department Chair", "L5", 9000m, 14000m);
        var desAssoc = HrDesignation.Create(tenantId, "ASSOC-PROF", "Associate Professor", "L4", 7000m, 11000m);
        var desAdmin = HrDesignation.Create(tenantId, "REG-OPS", "Academic Registrar & Operations Lead", "L3", 5000m, 8000m);
        dbContext.HrDesignations.AddRange(desProf, desAssoc, desAdmin);

        var salStruct = HrSalaryStructure.Create(tenantId, "SAL-FAC-2026", "Faculty & Academic Leadership Structure", "Base + Housing & Research Allowance");
        dbContext.HrSalaryStructures.Add(salStruct);
        dbContext.HrSalaryComponents.AddRange(
            HrSalaryComponent.Create(tenantId, salStruct.Id, "Academic Research Allowance", SalaryComponentKind.Earning, SalaryComponentValueType.PercentageOfBase, 15m, true, 1),
            HrSalaryComponent.Create(tenantId, salStruct.Id, "Health & Wellness Plan", SalaryComponentKind.Deduction, SalaryComponentValueType.FixedAmount, 220m, false, 2));

        var empElena = HrEmployee.Create(tenantId, "EMP-001", "Elena", "Rostova", "elena.rostova@northstar.edu", "+1-415-555-0301", new DateOnly(2016, 8, 1), HrEmploymentType.FullTime, core.CseDept.Id, desProf.Id, null, salStruct.Id, 11000m, 151800m, "USD", "First Republic Bank", "****4419", "US-TIN-XX19", core.FacultyElena.Id, academics.Elena.Id);
        empElena.CompleteOnboarding(now.AddYears(-1));
        var empMarcus = HrEmployee.Create(tenantId, "EMP-002", "Marcus", "Chen", "marcus.chen@northstar.edu", "+1-415-555-0302", new DateOnly(2019, 1, 10), HrEmploymentType.FullTime, core.CseDept.Id, desAssoc.Id, empElena.Id, salStruct.Id, 8800m, 121440m, "USD", "Silicon Valley Bank", "****8821", "US-TIN-XX21", core.FacultyMarcus.Id, academics.Marcus.Id);
        empMarcus.CompleteOnboarding(now.AddYears(-1));
        var empPrincipal = HrEmployee.Create(tenantId, "EMP-003", "Nandini", "Kulkarni", "principal@northstar.edu", "+1-415-555-0199", new DateOnly(2015, 6, 1), HrEmploymentType.FullTime, null, desAdmin.Id, null, salStruct.Id, 13000m, 179400m, "USD", "First Republic Bank", "****1104", "US-TIN-XX04", core.Principal.Id, null);
        empPrincipal.CompleteOnboarding(now.AddYears(-1));
        dbContext.HrEmployees.AddRange(empElena, empMarcus, empPrincipal);

        var lpAnnual = HrLeavePolicy.Create(tenantId, "LP-ANNUAL", "Annual Paid Academic Leave", 24m, 10m, true, 1, null);
        var lpConf = HrLeavePolicy.Create(tenantId, "LP-CONF", "Academic Conference & Sabbatical Duty", 12m, 0m, true, 1, null);
        dbContext.HrLeavePolicies.AddRange(lpAnnual, lpConf);

        var hrLeave1 = HrLeaveRequest.Create(tenantId, empMarcus.Id, lpConf.Id, "HRLV-2026-001", today.AddDays(18), today.AddDays(20), "Presenting paper at IEEE Cloud.", 1);
        hrLeave1.ApproveStep("Dr. Nandini Kulkarni", now.AddDays(-2), "Approved");
        var hrLeave2 = HrLeaveRequest.Create(tenantId, empElena.Id, lpAnnual.Id, "HRLV-2026-002", today.AddDays(25), today.AddDays(26), "Personal family break.", 1);
        dbContext.HrLeaveRequests.AddRange(hrLeave1, hrLeave2);

        dbContext.HrPayrollConfigurations.Add(HrPayrollConfiguration.Create(tenantId, "USD", PayrollPayFrequency.Monthly, 30, 28, true));

        var payrollRun = HrPayrollRun.Create(tenantId, "PAYRUN-2026-11", now.Year, now.Month == 1 ? 12 : now.Month - 1, "USD", 2, 22770m, 440m, 1200m, 22330m, now.AddDays(-12));
        payrollRun.Approve("Dr. Vikram Deshmukh", now.AddDays(-11));
        payrollRun.MarkPaid(now.AddDays(-10));
        dbContext.HrPayrollRuns.Add(payrollRun);

        dbContext.HrPayslips.AddRange(
            HrPayslip.Create(tenantId, "PS-2026-001", payrollRun.Id, empElena.Id, 30m, 0m, 11000m, 12650m, 0m, 0m, 220m, 650m, 12430m, "[{\"name\":\"Base\",\"amount\":11000},{\"name\":\"Research Allowance\",\"amount\":1650}]", "[{\"name\":\"Health Plan\",\"amount\":220}]", "[]"),
            HrPayslip.Create(tenantId, "PS-2026-002", payrollRun.Id, empMarcus.Id, 30m, 0m, 8800m, 10120m, 0m, 0m, 220m, 550m, 9900m, "[{\"name\":\"Base\",\"amount\":8800},{\"name\":\"Research Allowance\",\"amount\":1320}]", "[{\"name\":\"Health Plan\",\"amount\":220}]", "[]"));

        // Placement
        var compAcme = PlacementCompany.Create(tenantId, "ACME-CLD", "Acme Cloud Systems", "Enterprise Cloud Infrastructure", "https://acme-cloud.example", "San Francisco, CA", CompanyTier.Dream, "Leading distributed database and Kubernetes platform.");
        var compHelios = PlacementCompany.Create(tenantId, "HELIOS-AI", "Helios AI Labs", "Applied Artificial Intelligence", "https://helios-ai.example", "Palo Alto, CA", CompanyTier.Tier1, "Frontier multimodal foundation model engineering.");
        var compVertex = PlacementCompany.Create(tenantId, "VERTEX-FIN", "Vertex FinTech Corp", "Financial Technology", "https://vertex-fin.example", "New York, NY", CompanyTier.Tier1, "High-throughput settlement and risk systems.");
        dbContext.PlacementCompanies.AddRange(compAcme, compHelios, compVertex);

        var rec1 = PlacementRecruiter.Create(tenantId, compAcme.Id, "Sophia Martinez", "University Talent Partner", "sophia.m@acme-cloud.example", "+1-415-555-0911", true);
        var rec2 = PlacementRecruiter.Create(tenantId, compHelios.Id, "Ethan Brooks", "Engineering Hiring Lead", "ethan@helios-ai.example", "+1-650-555-0922", true);
        dbContext.PlacementRecruiters.AddRange(rec1, rec2);

        var drive1 = PlacementDrive.Create(tenantId, "DRV-2026-ACME", compAcme.Id, rec1.Id, core.CurrentYear.Id, "2026 Distributed Systems Engineer Intake", "Systems Software Engineer", OpportunityType.FullTime, "San Francisco, CA (Hybrid)", 135000m, 165000m, "USD", now.AddDays(25), now.AddDays(30), "Resume Screening,Systems Coding,Architecture Interview", 7.5m, 0, null, 1, false, "Full-time graduate engineering cohort.");
        var drive2 = PlacementDrive.Create(tenantId, "DRV-2026-HELIOS", compHelios.Id, rec2.Id, core.CurrentYear.Id, "Helios AI Research Residency & Internship", "AI Platform Intern", OpportunityType.InternshipToPrePlacement, "Palo Alto, CA", 95000m, 120000m, "USD", now.AddDays(35), now.AddDays(40), "Portfolio Review,ML Systems Round,Hiring Manager", 8.0m, 0, null, 1, false, "Summer 2027 paid research internship with PPO.");
        dbContext.PlacementDrives.AddRange(drive1, drive2);

        var pApp1 = PlacementApplication.Create(tenantId, "PL-APP-2026-001", drive1.Id, academics.Aarav.Id, null, 9.25m, 0, now.AddDays(-6));
        pApp1.AdvanceStage("Selected", PlacementApplicationStatus.Selected, "Strong distributed systems design round.");
        var pApp2 = PlacementApplication.Create(tenantId, "PL-APP-2026-002", drive2.Id, academics.Maya.Id, null, 8.90m, 0, now.AddDays(-4));
        pApp2.AdvanceStage("Interviewing", PlacementApplicationStatus.Interviewing, "Cleared coding & ML portfolio screen.");
        dbContext.PlacementApplications.AddRange(pApp1, pApp2);

        dbContext.PlacementInterviewSchedules.Add(
            PlacementInterviewSchedule.Create(tenantId, drive2.Id, pApp2.Id, "ML Systems Architecture Panel", 2, now.AddDays(3), now.AddDays(3).AddHours(1), InterviewMode.VideoCall, "https://meet.northstar.edu/helios-round2", "Ethan Brooks, Dr. Elena Rostova"));

        var pOffer1 = PlacementOfferLetter.Create(tenantId, "PL-OFR-2026-001", drive1.Id, pApp1.Id, compAcme.Id, academics.Aarav.Id, "Systems Software Engineer", 155000m, "USD", today.AddMonths(8), now.AddDays(-2), today.AddDays(20), "Includes $20k sign-on equity grant.");
        pOffer1.Respond(true, now.AddDays(-1), "Excited to join Acme Cloud Systems!");
        var pOffer2 = PlacementOfferLetter.Create(tenantId, "PL-OFR-2026-002", drive2.Id, pApp2.Id, compHelios.Id, academics.Maya.Id, "AI Platform Intern (PPO Track)", 110000m, "USD", today.AddMonths(7), now.AddDays(-1), today.AddDays(14), "Summer 2027 internship offer.");
        dbContext.PlacementOfferLetters.AddRange(pOffer1, pOffer2);

        dbContext.AlumniPlacementRecords.AddRange(
            AlumniPlacementRecord.Create(tenantId, academics.Aarav.Id, 2026, "Acme Cloud Systems", "Systems Software Engineer", "San Francisco, CA", 155000m, "USD", today.AddMonths(-6), true, false, null, "https://linkedin.com/in/aarav-sharma-nsit", "Placement Cell"),
            AlumniPlacementRecord.Create(tenantId, academics.Maya.Id, 2026, "Helios AI Labs", "AI Infrastructure Resident", "Palo Alto, CA", 128000m, "USD", today.AddMonths(-4), true, false, null, "https://linkedin.com/in/maya-lin-nsit", "Placement Cell"));

        await dbContext.SaveChangesAsync(ct);
    }
}
