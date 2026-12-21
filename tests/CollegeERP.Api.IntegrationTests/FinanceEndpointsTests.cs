using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Finance.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Finance;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class FinanceEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public FinanceEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndFinance_TaxesFeesIdempotencyHmacWebhooksRefundsAndBalancedLedger_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("fin10.super@collegeerp.edu", "PhaseTen", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "FINA", "fin-alpha", "Finance Alpha College", "FAC",
                "Alpha Owner", "owner.fin10a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.fin10a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "FINB", "fin-beta", "Finance Beta College", "FBC",
                "Beta Owner", "owner.fin10b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.fin10b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var clientA = await ActivateAndLoginTenantUserAsync("owner.fin10a@alpha.edu", "AlphaStrong!2026");
        var clientB = await ActivateAndLoginTenantUserAsync("owner.fin10b@beta.edu", "BetaStrong!2026");

        // Setup Campus, Academic Structure, and Student
        var campusA = collegeA.Campuses.First();
        var building = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/buildings",
            new UpsertBuildingRequest(null, campusA.Id, "FB-1", "Finance Block", 2, BuildingBlockType.Academic, null),
            JsonOptions)).Content.ReadFromJsonAsync<BuildingDto>(JsonOptions))!;

        var room = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "FH-101", "Room 101", 1, ClassroomType.LectureHall, 60, false, false, true),
            JsonOptions)).Content.ReadFromJsonAsync<ClassroomDto>(JsonOptions))!;

        var ay = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "AY 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var sem = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, ay.Id, "SEM-1", "Semester 1", 1, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), null, null, true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        var dept = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, campusA.Id, "CSE", "Computer Science", "CS", "Dr. Hopper", null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;

        var prog = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "BTECH", "B.Tech", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        var course = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "BTCS", "B.Tech CS", null, CourseDeliveryMode.FullTime, 120),
            JsonOptions)).Content.ReadFromJsonAsync<CourseDto>(JsonOptions))!;

        var branch = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/branches",
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSFIN", "Core Computing", "CC", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var section = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, ay.Id, sem.Id, "SEC-A", "Section A", 60, "Dr. Hopper", room.Id),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;

        var student = (await (await clientA.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "FIN-101", "Grace", null, "Murray", "grace.murray@alpha.edu", "555-7701",
                new DateOnly(2006, 4, 15), StudentGender.Female, "O+", "Domestic", "General",
                "42 Billing Ave", null, "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, prog.Id, course.Id, branch.Id, ay.Id, sem.Id, section.Id,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        // 1. Configure Tax (10% Exclusive), Fee Structure (1000 tuition + 200 lab w/ 10% tax = 1220 total), Installment Plan (50/50), and Scholarship ($220 Fixed Waiver)
        var tax = (await (await clientA.PostAsJsonAsync(
            "/api/v1/finance/taxes",
            new UpsertTaxConfigurationRequest(null, null, "EDUTAX10", "Education Service Tax 10%", 10m, TaxCalculationMode.Exclusive, "TAX-REG-01", true, null),
            JsonOptions)).Content.ReadFromJsonAsync<TaxConfigurationDto>(JsonOptions))!;
        tax.RatePercent.ShouldBe(10m);

        var feeStruct = (await (await clientA.PostAsJsonAsync(
            "/api/v1/finance/fee-structures",
            new UpsertFeeStructureRequest(
                null, null, "BTCS-S1", "B.Tech CS Sem 1 Fees", course.Id, branch.Id, ay.Id, sem.Id,
                "USD", 30, 5, LateFeeRuleType.FlatOnce, 50m, 100m, "Standard Sem 1", true,
                [
                    new FeeStructureLineInput("TUITION", "Semester Tuition", FeeComponentCategory.Tuition, 1000m, null, false, 1),
                    new FeeStructureLineInput("LABFEE", "Computing Lab Fee", FeeComponentCategory.Laboratory, 200m, tax.Id, false, 2)
                ]),
            JsonOptions)).Content.ReadFromJsonAsync<FeeStructureDto>(JsonOptions))!;
        feeStruct.TotalBaseAmount.ShouldBe(1200m);
        feeStruct.EstimatedTaxAmount.ShouldBe(20m);
        feeStruct.TotalScheduledAmount.ShouldBe(1220m);

        var instPlan = (await (await clientA.PostAsJsonAsync(
            "/api/v1/finance/installment-plans",
            new UpsertInstallmentPlanRequest(null, null, "HALF-2", "50/50 Two Installments", 2, 45, "50,50", true, null),
            JsonOptions)).Content.ReadFromJsonAsync<InstallmentPlanTemplateDto>(JsonOptions))!;

        var scholarship = (await (await clientA.PostAsJsonAsync(
            "/api/v1/finance/concession-schemes",
            new UpsertConcessionSchemeRequest(
                null, null, "MERIT-220", "Merit Grant $220", ConcessionOrScholarshipKind.Scholarship,
                DiscountType.FixedAmount, 220m, null, "Dean Trust", false, null),
            JsonOptions)).Content.ReadFromJsonAsync<ConcessionScholarshipSchemeDto>(JsonOptions))!;

        // 2. Assign Fee to Student -> Generates 1220 Invoice, 2 Installments, SIS StudentFeeItem, & Balanced Ledger
        var assignRes = await clientA.PostAsJsonAsync(
            "/api/v1/finance/assignments",
            new AssignStudentFeeRequest(null, student.Id, feeStruct.Id, instPlan.Id, null, null, null, "Sem 1 Fee Billing"));
        assignRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var assignment = (await assignRes.Content.ReadFromJsonAsync<StudentFeeAssignmentDto>(JsonOptions))!;
        assignment.NetPayableAmount.ShouldBe(1220m);
        assignment.InvoiceId.ShouldNotBeNull();

        // Tenant Isolation Check: Tenant B must NOT see Tenant A's invoice
        var tenantBDetail = await clientB.GetAsync($"/api/v1/finance/invoices/{assignment.InvoiceId}");
        tenantBDetail.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // 3. Award Scholarship ($220) -> Net balance drops to 1000.00
        var awardRes = await clientA.PostAsJsonAsync(
            $"/api/v1/finance/assignments/{assignment.Id}/concessions",
            new AwardConcessionRequest(null, scholarship.Id, "Top entrance rank"));
        awardRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var award = (await awardRes.Content.ReadFromJsonAsync<StudentConcessionAwardDto>(JsonOptions))!;
        award.DiscountAmount.ShouldBe(220m);

        var invoiceAfterAward = await clientA.GetFromJsonAsync<FeeInvoiceDetailDto>($"/api/v1/finance/invoices/{assignment.InvoiceId}", JsonOptions);
        invoiceAfterAward!.Invoice.GrandTotal.ShouldBe(1000m);
        invoiceAfterAward.Installments.Count.ShouldBe(2);

        // 4. Record Offline Payment ($400, PendingVerification) with IdempotencyKey & Verify Replay Idempotency
        var offIdem = "IDEM-OFFLINE-400";
        var offReq = new RecordOfflinePaymentRequest(
            null, assignment.InvoiceId.Value, null, PaymentChannel.BankTransfer, 400m,
            offIdem, "NEFT-884422", "NEFT Bank Desk", null, VerifyImmediately: false, "Batch UTR");

        var offRes1 = await clientA.PostAsJsonAsync("/api/v1/finance/payments/offline", offReq);
        offRes1.StatusCode.ShouldBe(HttpStatusCode.Created);
        var offPay1 = (await offRes1.Content.ReadFromJsonAsync<FinancePaymentDto>(JsonOptions))!;
        offPay1.Status.ShouldBe(PaymentStatus.PendingVerification);

        var offRes2 = await clientA.PostAsJsonAsync("/api/v1/finance/payments/offline", offReq);
        offRes2.StatusCode.ShouldBe(HttpStatusCode.Created);
        var offPay2 = (await offRes2.Content.ReadFromJsonAsync<FinancePaymentDto>(JsonOptions))!;
        offPay2.Id.ShouldBe(offPay1.Id);

        // Verify offline payment -> Generates receipt + SHA-256 hash + drops balance to 600.00
        var verifyRes = await clientA.PostAsJsonAsync(
            $"/api/v1/finance/payments/{offPay1.Id}/verify",
            new VerifyOfflinePaymentRequest(null, "Cleared in bank statement"));
        verifyRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var verifiedPay = (await verifyRes.Content.ReadFromJsonAsync<FinancePaymentDto>(JsonOptions))!;
        verifiedPay.Status.ShouldBe(PaymentStatus.Verified);
        verifiedPay.ReceiptNumber.ShouldNotBeNullOrWhiteSpace();
        verifiedPay.VerificationHash.ShouldNotBeNullOrWhiteSpace();

        // 5. Initiate Online Hosted Checkout ($600 remaining) -> Test Invalid HMAC Rejected (403) + Valid HMAC Webhook Idempotency
        var onlineSession = (await (await clientA.PostAsJsonAsync(
            "/api/v1/finance/payments/online/initiate",
            new InitiateOnlinePaymentRequest(null, assignment.InvoiceId.Value, null, 600m, "IDEM-ONLINE-600", "HostedCheckout", null, "Final settlement"),
            JsonOptions)).Content.ReadFromJsonAsync<OnlineCheckoutSessionDto>(JsonOptions))!;
        onlineSession.ReturnedFromIdempotencyCache.ShouldBeFalse();
        onlineSession.ProviderOrderId.ShouldNotBeNullOrWhiteSpace();

        var webhookBody = JsonSerializer.Serialize(new PaymentWebhookPayloadDto(
            "EVT-FIN10-600",
            "payment.captured",
            onlineSession.ProviderOrderId,
            "GW-TXN-998877",
            600m,
            "USD",
            "Hosted UPI Checkout",
            null), JsonOptions);

        using var badWebhookReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/finance/webhooks/HostedCheckout")
        {
            Content = new StringContent(webhookBody, Encoding.UTF8, "application/json")
        };
        badWebhookReq.Headers.Add("X-Payment-Signature", "0000deadbeef");
        badWebhookReq.Headers.Add("X-Payment-Timestamp", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
        var badWebhookRes = await clientA.SendAsync(badWebhookReq);
        badWebhookRes.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var validSig = ComputeHmacSha256(CustomWebApplicationFactory.TestWebhookSecret, $"{timestamp}.{webhookBody}");

        using var goodWebhookReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/finance/webhooks/HostedCheckout")
        {
            Content = new StringContent(webhookBody, Encoding.UTF8, "application/json")
        };
        goodWebhookReq.Headers.Add("X-Payment-Signature", validSig);
        goodWebhookReq.Headers.Add("X-Payment-Timestamp", timestamp);
        var goodWebhookRes = await clientA.SendAsync(goodWebhookReq);
        goodWebhookRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var hookResult1 = (await goodWebhookRes.Content.ReadFromJsonAsync<WebhookProcessingResultDto>(JsonOptions))!;
        hookResult1.Status.ShouldBe("Captured");
        hookResult1.DuplicateIgnored.ShouldBeFalse();
        hookResult1.ReceiptNumber.ShouldNotBeNullOrWhiteSpace();

        // Replay identical webhook -> DuplicateIgnored = true
        using var replayWebhookReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/finance/webhooks/HostedCheckout")
        {
            Content = new StringContent(webhookBody, Encoding.UTF8, "application/json")
        };
        replayWebhookReq.Headers.Add("X-Payment-Signature", validSig);
        replayWebhookReq.Headers.Add("X-Payment-Timestamp", timestamp);
        var replayWebhookRes = await clientA.SendAsync(replayWebhookReq);
        replayWebhookRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var hookResult2 = (await replayWebhookRes.Content.ReadFromJsonAsync<WebhookProcessingResultDto>(JsonOptions))!;
        hookResult2.DuplicateIgnored.ShouldBeTrue();

        var invoicePaid = await clientA.GetFromJsonAsync<FeeInvoiceDetailDto>($"/api/v1/finance/invoices/{assignment.InvoiceId}", JsonOptions);
        invoicePaid!.Invoice.Status.ShouldBe(InvoiceStatus.Paid);
        invoicePaid.Invoice.BalanceAmount.ShouldBe(0m);

        // Receipt Check
        var receipt = await clientA.GetFromJsonAsync<PaymentReceiptDto>($"/api/v1/finance/payments/{onlineSession.Payment.Id}/receipt", JsonOptions);
        receipt!.Amount.ShouldBe(600m);

        // 6. Submit Refund ($100) -> Approve -> Verify Refunded Balance & Balanced Trial Balance
        var refundSubmitRes = await clientA.PostAsJsonAsync(
            "/api/v1/finance/refunds",
            new RefundRequestCommand(null, onlineSession.Payment.Id, 100m, "Lab caution fee partial refund"));
        refundSubmitRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var refundDto = (await refundSubmitRes.Content.ReadFromJsonAsync<PaymentRefundDto>(JsonOptions))!;

        var refundApproveRes = await clientA.PostAsJsonAsync(
            $"/api/v1/finance/refunds/{refundDto.Id}/review",
            new ReviewRefundRequestCommand(null, true, "Approved by Accounts"));
        refundApproveRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var refundProcessed = (await refundApproveRes.Content.ReadFromJsonAsync<PaymentRefundDto>(JsonOptions))!;
        refundProcessed.Status.ShouldBe(RefundStatus.Processed);
        refundProcessed.ProviderRefundReference.ShouldNotBeNullOrWhiteSpace();

        // 7. Run Reconciliation, Send Fee Reminder, Check Balanced Trial Balance, Dashboard, and Exports
        var recon = await (await clientA.PostAsJsonAsync(
            "/api/v1/finance/reconciliation/run",
            new RunReconciliationRequest(null, "HostedCheckout"),
            JsonOptions)).Content.ReadFromJsonAsync<PaymentReconciliationSummaryDto>(JsonOptions);
        recon!.MatchedCount.ShouldBeGreaterThanOrEqualTo(1);

        var reminders = await (await clientA.PostAsJsonAsync(
            "/api/v1/finance/reminders/send",
            new SendFeeRemindersRequest(null, [assignment.InvoiceId.Value], ReminderChannel.Both, "Fee Notice", "Kindly review balance"),
            JsonOptions)).Content.ReadFromJsonAsync<List<FeeReminderLogDto>>(JsonOptions);
        reminders!.Count.ShouldBe(1);

        var trialBalance = await clientA.GetFromJsonAsync<TrialBalanceDto>("/api/v1/finance/ledger/trial-balance", JsonOptions);
        trialBalance!.IsBalanced.ShouldBeTrue();
        trialBalance.TotalDebit.ShouldBeGreaterThan(0m);
        trialBalance.TotalDebit.ShouldBe(trialBalance.TotalCredit);

        var dashboard = await clientA.GetFromJsonAsync<FinanceDashboardDto>("/api/v1/finance/dashboard", JsonOptions);
        dashboard!.TotalBilledAmount.ShouldBe(1000m);
        dashboard.TotalCollectedNet.ShouldBe(900m);
        dashboard.TotalOutstandingAmount.ShouldBe(100m);

        var xlsxRes = await clientA.GetAsync("/api/v1/finance/exports/accounting?format=xlsx");
        xlsxRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        xlsxRes.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        var csvRes = await clientA.GetAsync("/api/v1/finance/exports/accounting?format=csv");
        csvRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        csvRes.Content.Headers.ContentType!.MediaType.ShouldBe("text/csv");
    }

    private static string ComputeHmacSha256(string secret, string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
    }

    private async Task<HttpClient> ActivateAndLoginTenantUserAsync(string email, string password)
    {
        var token = string.Empty;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var inv = await db.UserInvitations.IgnoreQueryFilters()
                .Where(i => i.Email == email && i.AcceptedAtUtc == null && i.RevokedAtUtc == null)
                .OrderByDescending(i => i.CreatedAtUtc)
                .FirstAsync();

            var rawToken = Guid.NewGuid().ToString("N");
            var hash = CollegeERP.Infrastructure.Identity.Services.IdentityHelpers.HashToken(rawToken);
            typeof(UserInvitation).GetProperty(nameof(UserInvitation.TokenHash))!.SetValue(inv, hash);
            await db.SaveChangesAsync();
            token = rawToken;
        }

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(client);

        var acceptRes = await client.PostAsJsonAsync(
            "/api/v1/auth/accept-invitation",
            new AcceptInvitationRequest(token, "User", "Account", password));
        acceptRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var loginRes = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, password, false));
        loginRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        await RefreshCsrfHeaderAsync(client);
        return client;
    }

    private static async Task RefreshCsrfHeaderAsync(HttpClient client)
    {
        var resp = await client.GetAsync("/api/v1/auth/csrf-token");
        resp.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        if (resp.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var cookie in setCookies)
            {
                if (cookie.StartsWith("XSRF-TOKEN=", StringComparison.OrdinalIgnoreCase))
                {
                    var raw = cookie.Split(';')[0]["XSRF-TOKEN=".Length..];
                    var token = Uri.UnescapeDataString(raw);
                    client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
                    client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
                    return;
                }
            }
        }
    }
}
