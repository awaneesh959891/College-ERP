using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Identity;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests;

public sealed class AdministrationDomainTests
{
    [Fact]
    public void AcademicEntities_ShouldNormalizeCodesAndMaintainInvariants()
    {
        var tenantId = Guid.NewGuid();
        var dept = Department.Create(tenantId, null, " cse ", "Computer Science", "CS", "Dr. Rao", "CSE@College.EDU", null, null);
        dept.Code.ShouldBe("CSE");
        dept.Email.ShouldBe("cse@college.edu");
        dept.TenantId.ShouldBe(tenantId);

        var subject = Subject.Create(tenantId, dept.Id, null, 25, " cs901 ", "Distributed Systems", SubjectType.Theory, 4m, 100, 150, 4, false);
        subject.Code.ShouldBe("CS901");
        subject.SemesterNumber.ShouldBe(16);
        subject.PassingMarks.ShouldBe(100);
    }

    [Fact]
    public void DocumentTemplate_AndCollegeNotice_ShouldTrackVersionAndPublishTimestamps()
    {
        var tenantId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var tpl = DocumentTemplate.Create(
            tenantId,
            "bonafide",
            "Bonafide Certificate",
            DocumentTemplateCategory.Certificate,
            "Cert",
            "Body",
            "StudentName",
            true);
        tpl.Code.ShouldBe("BONAFIDE");
        tpl.Version.ShouldBe(1);

        tpl.Update("Bonafide v2", DocumentTemplateCategory.Certificate, "Cert", "Updated", "StudentName,Date", true);
        tpl.Version.ShouldBe(2);

        var notice = CollegeNotice.Create(
            tenantId,
            null,
            null,
            "Exam Schedule",
            "Midterms start Monday",
            NoticeCategory.Examination,
            NoticePriority.High,
            NoticeAudience.Students,
            null,
            true,
            false,
            now);
        notice.PublishedAtUtc.ShouldBeNull();

        notice.Update(null, null, "Exam Schedule", "Midterms start Monday", NoticeCategory.Examination, NoticePriority.High, NoticeAudience.Students, null, true, true, now.AddMinutes(5));
        notice.PublishedAtUtc.ShouldBe(now.AddMinutes(5));
    }

    [Fact]
    public void WorkingDayConfig_AndAdminPermissions_ShouldRespectDefaults()
    {
        var tenantId = Guid.NewGuid();
        var nonWorking = WorkingDayConfig.Create(tenantId, null, 0, false, true, "09:00", "17:00", null);
        nonWorking.IsWorkingDay.ShouldBeFalse();
        nonWorking.IsHalfDay.ShouldBeFalse();

        var ownerPerms = Permissions.GetDefaultPermissionsForRole(SystemRoles.CollegeOwner);
        ownerPerms.ShouldContain(Permissions.Administration.StructureManage);
        ownerPerms.ShouldContain(Permissions.Administration.FacilitiesManage);
        ownerPerms.ShouldContain(Permissions.Administration.CalendarManage);
        ownerPerms.ShouldContain(Permissions.Administration.CommunicationsManage);

        var studentPerms = Permissions.GetDefaultPermissionsForRole(SystemRoles.Student);
        studentPerms.ShouldContain(Permissions.Administration.CalendarRead);
        studentPerms.ShouldNotContain(Permissions.Administration.StructureManage);
    }
}
