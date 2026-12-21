using System.Net;
using System.Text;

namespace CollegeERP.Infrastructure.Admissions.Services;

public static class AdmissionEmailBuilder
{
    public static (string Subject, string HtmlBody, string PlainTextBody) BuildOfferLetterEmail(
        string collegeName,
        string? collegeSlug,
        string? collegeSupportEmail,
        string applicantName,
        string applicationNumber,
        string offerNumber,
        string courseName,
        string? branchName,
        string category,
        int meritRank,
        string tuitionFeeSummary,
        DateTimeOffset validUntilUtc,
        string subjectLine,
        string renderedBody,
        string clientAppBaseUrl)
    {
        var baseUrl = NormalizeBaseUrl(clientAppBaseUrl);
        var trackerUrl = $"{baseUrl}/admissions/track";
        var portalUrl = string.IsNullOrWhiteSpace(collegeSlug)
            ? $"{baseUrl}/admissions/portal"
            : $"{baseUrl}/admissions/portal/{Uri.EscapeDataString(collegeSlug.Trim())}";

        var subject = string.IsNullOrWhiteSpace(subjectLine)
            ? $"Provisional Offer of Admission ({offerNumber}) — {collegeName}"
            : $"{subjectLine} ({collegeName})";

        var encCollege = WebUtility.HtmlEncode(collegeName);
        var encApplicant = WebUtility.HtmlEncode(applicantName);
        var encAppNo = WebUtility.HtmlEncode(applicationNumber);
        var encOfferNo = WebUtility.HtmlEncode(offerNumber);
        var encCourse = WebUtility.HtmlEncode(courseName);
        var encBranch = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(branchName) ? "Core / General" : branchName);
        var encCategory = WebUtility.HtmlEncode(category);
        var encFee = WebUtility.HtmlEncode(tuitionFeeSummary);
        var validDate = validUntilUtc.ToString("dd MMM yyyy");
        var encSupport = string.IsNullOrWhiteSpace(collegeSupportEmail)
            ? "Admissions Office"
            : WebUtility.HtmlEncode(collegeSupportEmail);
        var encBodyHtml = FormatMultilineHtml(renderedBody);

        var html = new StringBuilder()
            .AppendLine("<!DOCTYPE html><html><body style=\"margin:0;padding:24px;background:#f8fafc;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;color:#0f172a;\">")
            .AppendLine("<div style=\"max-width:640px;margin:0 auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:12px;overflow:hidden;box-shadow:0 4px 16px rgba(15,23,42,0.06);\">")
            .AppendLine("  <div style=\"background:linear-gradient(135deg,#1e1b4b,#312e81);padding:24px 28px;color:#ffffff;\">")
            .AppendLine("    <div style=\"font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:#a5b4fc;\">PROVISIONAL ADMISSION OFFER</div>")
            .AppendLine($"    <h1 style=\"margin:6px 0 0;font-size:20px;font-weight:700;color:#ffffff;\">{encCollege}</h1>")
            .AppendLine("  </div>")
            .AppendLine("  <div style=\"padding:24px 28px;font-size:14px;line-height:1.6;\">")
            .AppendLine($"    <p style=\"margin-top:0;\">Dear <strong>{encApplicant}</strong>,</p>")
            .AppendLine($"    <div style=\"background:#f8fafc;border-left:3px solid #4f46e5;padding:12px 16px;border-radius:6px;margin:16px 0;\">{encBodyHtml}</div>")
            .AppendLine("    <table style=\"width:100%;border-collapse:collapse;margin:18px 0;font-size:13px;\">")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;width:38%;\">Offer Reference</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;font-weight:600;\">{encOfferNo}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Application Number</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;font-weight:600;\">{encAppNo}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Program / Course</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;font-weight:600;\">{encCourse}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Allocated Branch</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encBranch}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Quota &amp; Merit Rank</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encCategory} (Rank #{meritRank})</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Fee Summary</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encFee}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Offer Valid Until</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;font-weight:600;color:#b45309;\">{WebUtility.HtmlEncode(validDate)}</td></tr>")
            .AppendLine("    </table>")
            .AppendLine("    <div style=\"margin:22px 0;text-align:center;\">")
            .AppendLine($"      <a href=\"{WebUtility.HtmlEncode(trackerUrl)}\" style=\"display:inline-block;background:#4f46e5;color:#ffffff;text-decoration:none;font-weight:600;padding:11px 22px;border-radius:8px;\">Accept Offer &amp; Track Admission</a>")
            .AppendLine("    </div>")
            .AppendLine($"    <p style=\"font-size:12px;color:#475569;margin-bottom:4px;\">Application Tracker: <a href=\"{WebUtility.HtmlEncode(trackerUrl)}\" style=\"color:#4f46e5;\">{WebUtility.HtmlEncode(trackerUrl)}</a></p>")
            .AppendLine($"    <p style=\"font-size:12px;color:#475569;margin-top:0;\">College Admission Portal: <a href=\"{WebUtility.HtmlEncode(portalUrl)}\" style=\"color:#4f46e5;\">{WebUtility.HtmlEncode(portalUrl)}</a></p>")
            .AppendLine($"    <p style=\"font-size:12px;color:#64748b;margin-top:18px;border-top:1px solid #e2e8f0;padding-top:12px;\">Queries? Contact {encSupport}.</p>")
            .AppendLine("  </div>")
            .AppendLine("</div></body></html>")
            .ToString();

        var plain = $"""
PROVISIONAL ADMISSION OFFER — {collegeName}

Dear {applicantName},

{renderedBody}

Offer Details:
- Offer Reference: {offerNumber}
- Application Number: {applicationNumber}
- Program / Course: {courseName}
- Allocated Branch: {(string.IsNullOrWhiteSpace(branchName) ? "Core / General" : branchName)}
- Category & Merit Rank: {category} (Rank #{meritRank})
- Fee Summary: {tuitionFeeSummary}
- Offer Valid Until: {validDate}

Accept Offer & Track Application: {trackerUrl}
College Admission Portal: {portalUrl}

Support: {(string.IsNullOrWhiteSpace(collegeSupportEmail) ? "Admissions Office" : collegeSupportEmail)}
""";

        return (subject, html, plain);
    }

    public static (string Subject, string HtmlBody, string PlainTextBody) BuildEnrollmentWelcomeEmail(
        string collegeName,
        string? collegeSupportEmail,
        string applicantName,
        string studentIdNumber,
        string applicationNumber,
        string? offerNumber,
        string academicYearName,
        string courseName,
        string? branchName,
        string? sectionName,
        string category,
        DateOnly admissionDate,
        string? feeReceiptNumber,
        string? feeSummary,
        string loginEmail,
        string clientAppBaseUrl,
        string? activationUrl,
        int invitationExpiryHours)
    {
        var baseUrl = NormalizeBaseUrl(clientAppBaseUrl);
        var loginUrl = $"{baseUrl}/auth/login";
        var forgotPasswordUrl = $"{baseUrl}/auth/forgot-password";
        var studentPortalUrl = $"{baseUrl}/students/portal";

        var subject = $"Admission Confirmed & Student Portal Login ({studentIdNumber}) — {collegeName}";

        var encCollege = WebUtility.HtmlEncode(collegeName);
        var encApplicant = WebUtility.HtmlEncode(applicantName);
        var encStudentId = WebUtility.HtmlEncode(studentIdNumber);
        var encAppNo = WebUtility.HtmlEncode(applicationNumber);
        var encOfferNo = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(offerNumber) ? "Direct Enrollment" : offerNumber);
        var encYear = WebUtility.HtmlEncode(academicYearName);
        var encCourse = WebUtility.HtmlEncode(courseName);
        var encBranch = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(branchName) ? "Core / General" : branchName);
        var encSection = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(sectionName) ? "To be assigned" : sectionName);
        var encCategory = WebUtility.HtmlEncode(category);
        var encAdmDate = WebUtility.HtmlEncode(admissionDate.ToString("dd MMM yyyy"));
        var feeDisplay = !string.IsNullOrWhiteSpace(feeReceiptNumber)
            ? $"Paid (Receipt: {feeReceiptNumber})"
            : !string.IsNullOrWhiteSpace(feeSummary)
                ? feeSummary
                : "Confirmed";
        var encFeeDisplay = WebUtility.HtmlEncode(feeDisplay);
        var encLoginEmail = WebUtility.HtmlEncode(loginEmail);
        var encLoginUrl = WebUtility.HtmlEncode(loginUrl);
        var encPortalUrl = WebUtility.HtmlEncode(studentPortalUrl);
        var encSupport = string.IsNullOrWhiteSpace(collegeSupportEmail)
            ? "College Registrar / Admissions Office"
            : WebUtility.HtmlEncode(collegeSupportEmail);

        var credentialsSectionHtml = new StringBuilder();
        string credentialsSectionPlain;

        if (!string.IsNullOrWhiteSpace(activationUrl))
        {
            var encActivation = WebUtility.HtmlEncode(activationUrl);
            credentialsSectionHtml
                .AppendLine("    <div style=\"margin:20px 0;padding:18px 20px;border-radius:10px;background:#eef2ff;border:1px solid #c7d2fe;\">")
                .AppendLine("      <div style=\"font-size:12px;font-weight:700;text-transform:uppercase;letter-spacing:0.08em;color:#3730a3;margin-bottom:8px;\">Student Portal &amp; Login Credentials</div>")
                .AppendLine($"      <p style=\"margin:4px 0;font-size:13px;\"><strong>Login Email / Username:</strong> <code style=\"background:#ffffff;padding:2px 6px;border-radius:4px;\">{encLoginEmail}</code></p>")
                .AppendLine("      <p style=\"margin:4px 0;font-size:13px;\"><strong>Portal Role:</strong> Student</p>")
                .AppendLine($"      <p style=\"margin:4px 0;font-size:13px;\"><strong>Student Portal URL:</strong> <a href=\"{encPortalUrl}\" style=\"color:#4338ca;\">{encPortalUrl}</a></p>")
                .AppendLine($"      <p style=\"margin:4px 0 14px;font-size:13px;\"><strong>Sign-In URL:</strong> <a href=\"{encLoginUrl}\" style=\"color:#4338ca;\">{encLoginUrl}</a></p>")
                .AppendLine("      <div style=\"text-align:center;margin:14px 0 10px;\">")
                .AppendLine($"        <a href=\"{encActivation}\" style=\"display:inline-block;background:#4338ca;color:#ffffff;text-decoration:none;font-weight:600;padding:12px 24px;border-radius:8px;\">Activate Student Account &amp; Set Password</a>")
                .AppendLine("      </div>")
                .AppendLine($"      <p style=\"margin:10px 0 0;font-size:11px;color:#475569;\">For your security, passwords are never sent in plaintext. This activation link expires in {invitationExpiryHours} hours. Fallback link: <a href=\"{encActivation}\" style=\"color:#4338ca;word-break:break-all;\">{encActivation}</a></p>")
                .AppendLine("    </div>");

            credentialsSectionPlain = $"""
Student Portal & Login Details:
- Login Email / Username: {loginEmail}
- Portal Role: Student
- Student Portal URL: {studentPortalUrl}
- Sign-In Page: {loginUrl}
- Activate Student Account & Set Password (expires in {invitationExpiryHours} hours): {activationUrl}
""";
        }
        else
        {
            var encForgot = WebUtility.HtmlEncode(forgotPasswordUrl);
            credentialsSectionHtml
                .AppendLine("    <div style=\"margin:20px 0;padding:18px 20px;border-radius:10px;background:#eef2ff;border:1px solid #c7d2fe;\">")
                .AppendLine("      <div style=\"font-size:12px;font-weight:700;text-transform:uppercase;letter-spacing:0.08em;color:#3730a3;margin-bottom:8px;\">Student Portal &amp; Login Details</div>")
                .AppendLine($"      <p style=\"margin:4px 0;font-size:13px;\"><strong>Login Email / Username:</strong> <code style=\"background:#ffffff;padding:2px 6px;border-radius:4px;\">{encLoginEmail}</code></p>")
                .AppendLine("      <p style=\"margin:4px 0;font-size:13px;\"><strong>Portal Role:</strong> Student (linked to your existing account)</p>")
                .AppendLine($"      <p style=\"margin:4px 0;font-size:13px;\"><strong>Student Portal URL:</strong> <a href=\"{encPortalUrl}\" style=\"color:#4338ca;\">{encPortalUrl}</a></p>")
                .AppendLine($"      <p style=\"margin:4px 0 14px;font-size:13px;\"><strong>Sign-In URL:</strong> <a href=\"{encLoginUrl}\" style=\"color:#4338ca;\">{encLoginUrl}</a></p>")
                .AppendLine("      <div style=\"text-align:center;margin:14px 0 8px;\">")
                .AppendLine($"        <a href=\"{encLoginUrl}\" style=\"display:inline-block;background:#4338ca;color:#ffffff;text-decoration:none;font-weight:600;padding:12px 24px;border-radius:8px;\">Sign In to Student Portal</a>")
                .AppendLine("      </div>")
                .AppendLine($"      <p style=\"margin:8px 0 0;font-size:11px;color:#475569;text-align:center;\">Forgot your password? <a href=\"{encForgot}\" style=\"color:#4338ca;\">Reset Password</a></p>")
                .AppendLine("    </div>");

            credentialsSectionPlain = $"""
Student Portal & Login Details:
- Login Email / Username: {loginEmail}
- Portal Role: Student (linked to existing account)
- Student Portal URL: {studentPortalUrl}
- Sign-In Page: {loginUrl}
- Reset Password: {forgotPasswordUrl}
""";
        }

        var html = new StringBuilder()
            .AppendLine("<!DOCTYPE html><html><body style=\"margin:0;padding:24px;background:#f8fafc;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;color:#0f172a;\">")
            .AppendLine("<div style=\"max-width:640px;margin:0 auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:12px;overflow:hidden;box-shadow:0 4px 16px rgba(15,23,42,0.06);\">")
            .AppendLine("  <div style=\"background:linear-gradient(135deg,#064e3b,#047857);padding:24px 28px;color:#ffffff;\">")
            .AppendLine("    <div style=\"font-size:11px;font-weight:700;letter-spacing:0.12em;text-transform:uppercase;color:#a7f3d0;\">ADMISSION CONFIRMED</div>")
            .AppendLine($"    <h1 style=\"margin:6px 0 0;font-size:20px;font-weight:700;color:#ffffff;\">{encCollege}</h1>")
            .AppendLine("  </div>")
            .AppendLine("  <div style=\"padding:24px 28px;font-size:14px;line-height:1.6;\">")
            .AppendLine($"    <p style=\"margin-top:0;\">Dear <strong>{encApplicant}</strong>,</p>")
            .AppendLine($"    <p>Welcome to <strong>{encCollege}</strong>! Your admission is officially confirmed and your Student Profile has been provisioned.</p>")
            .AppendLine("    <table style=\"width:100%;border-collapse:collapse;margin:16px 0;font-size:13px;\">")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;width:38%;\">Student ID</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;font-weight:700;color:#047857;\">{encStudentId}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Application Number</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encAppNo}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Offer Reference</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encOfferNo}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Academic Year</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encYear}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Program / Course</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;font-weight:600;\">{encCourse}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Branch &amp; Section</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encBranch} &middot; {encSection}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Quota Category</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encCategory}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Admission Date</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encAdmDate}</td></tr>")
            .AppendLine($"      <tr><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;color:#64748b;\">Admission Fee</td><td style=\"padding:8px 10px;border-bottom:1px solid #e2e8f0;\">{encFeeDisplay}</td></tr>")
            .AppendLine("    </table>")
            .Append(credentialsSectionHtml)
            .AppendLine($"    <p style=\"font-size:12px;color:#64748b;margin-top:18px;border-top:1px solid #e2e8f0;padding-top:12px;\">Need assistance? Contact {encSupport}.</p>")
            .AppendLine("  </div>")
            .AppendLine("</div></body></html>")
            .ToString();

        var plain = $"""
ADMISSION CONFIRMED — {collegeName}

Dear {applicantName},

Welcome to {collegeName}! Your admission is officially confirmed.

Enrollment & Offer Summary:
- Student ID: {studentIdNumber}
- Application Number: {applicationNumber}
- Offer Reference: {(string.IsNullOrWhiteSpace(offerNumber) ? "Direct Enrollment" : offerNumber)}
- Academic Year: {academicYearName}
- Program / Course: {courseName}
- Branch: {(string.IsNullOrWhiteSpace(branchName) ? "Core / General" : branchName)}
- Assigned Section: {(string.IsNullOrWhiteSpace(sectionName) ? "To be assigned" : sectionName)}
- Category: {category}
- Admission Date: {admissionDate:dd MMM yyyy}
- Admission Fee: {feeDisplay}

{credentialsSectionPlain}

Support: {(string.IsNullOrWhiteSpace(collegeSupportEmail) ? "College Registrar / Admissions Office" : collegeSupportEmail)}
""";

        return (subject, html, plain);
    }

    private static string NormalizeBaseUrl(string? clientAppBaseUrl) =>
        string.IsNullOrWhiteSpace(clientAppBaseUrl)
            ? "http://localhost:4200"
            : clientAppBaseUrl.Trim().TrimEnd('/');

    private static string FormatMultilineHtml(string text) =>
        WebUtility.HtmlEncode(text ?? string.Empty)
            .Replace("\r\n", "<br/>", StringComparison.Ordinal)
            .Replace("\n", "<br/>", StringComparison.Ordinal);
}
