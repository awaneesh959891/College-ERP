using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class AdmissionOfferLetter : AuditableEntity<Guid>, ITenantEntity
{
    private AdmissionOfferLetter() { }

    public Guid TenantId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public Guid SeatAllocationId { get; private set; }
    public string OfferNumber { get; private set; } = string.Empty;
    public string? TemplateCode { get; private set; }
    public string SubjectLine { get; private set; } = string.Empty;
    public string RenderedBody { get; private set; } = string.Empty;
    public string TuitionFeeSummary { get; private set; } = string.Empty;
    public DateTimeOffset ValidUntilUtc { get; private set; }
    public OfferLetterStatus Status { get; private set; }
    public DateTimeOffset IssuedAtUtc { get; private set; }
    public DateTimeOffset? RespondedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AdmissionOfferLetter Create(
        Guid tenantId,
        Guid applicationId,
        Guid seatAllocationId,
        string offerNumber,
        string? templateCode,
        string subjectLine,
        string renderedBody,
        string tuitionFeeSummary,
        DateTimeOffset validUntilUtc,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ApplicationId = applicationId,
        SeatAllocationId = seatAllocationId,
        OfferNumber = offerNumber.Trim().ToUpperInvariant(),
        TemplateCode = string.IsNullOrWhiteSpace(templateCode) ? null : templateCode.Trim().ToUpperInvariant(),
        SubjectLine = subjectLine.Trim(),
        RenderedBody = renderedBody.Trim(),
        TuitionFeeSummary = tuitionFeeSummary.Trim(),
        ValidUntilUtc = validUntilUtc,
        Status = OfferLetterStatus.Issued,
        IssuedAtUtc = now
    };

    public void Respond(bool accept, DateTimeOffset now)
    {
        Status = accept ? OfferLetterStatus.Accepted : OfferLetterStatus.Declined;
        RespondedAtUtc = now;
    }

    public void Revoke() => Status = OfferLetterStatus.Revoked;
}
