using CollegeERP.Application.Website.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Website.Validators;

internal static class WebsiteValidationRules
{
    private static readonly string[] WorkflowActions = ["SubmitForReview", "Publish", "RejectToDraft", "Archive"];

    public static bool BeSafeUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return true;
        }

        var trimmed = url.Trim();
        if (trimmed.StartsWith('/') || trimmed.StartsWith('#'))
        {
            return !trimmed.Contains("javascript:", StringComparison.OrdinalIgnoreCase);
        }

        return Uri.TryCreate(trimmed, UriKind.Absolute, out var parsed)
            && (parsed.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
                || parsed.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase));
    }

    public static bool BeHexColor(string? color)
    {
        if (string.IsNullOrWhiteSpace(color)) return false;
        var s = color.Trim();
        if (s.Length != 7 || s[0] != '#') return false;
        for (var i = 1; i < 7; i++)
        {
            if (!Uri.IsHexDigit(s[i])) return false;
        }
        return true;
    }

    public static bool BeAllowedWorkflowAction(string? action)
        => !string.IsNullOrWhiteSpace(action)
           && WorkflowActions.Contains(action.Trim(), StringComparer.OrdinalIgnoreCase);
}

public sealed class UpdateWebsiteSiteConfigRequestValidator : AbstractValidator<UpdateWebsiteSiteConfigRequest>
{
    public UpdateWebsiteSiteConfigRequestValidator()
    {
        RuleFor(x => x.SiteTitle).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Tagline).NotEmpty().MaximumLength(240);
        RuleFor(x => x.HeroBadge).NotEmpty().MaximumLength(80);
        RuleFor(x => x.HeroHeadline).NotEmpty().MaximumLength(220);
        RuleFor(x => x.HeroSubheadline).NotEmpty().MaximumLength(600);
        RuleFor(x => x.HeroCtaText).NotEmpty().MaximumLength(60);
        RuleFor(x => x.HeroCtaUrl).NotEmpty().MaximumLength(300).Must(WebsiteValidationRules.BeSafeUrl)
            .WithMessage("Primary CTA URL must be a safe http/https URL or relative route.");
        RuleFor(x => x.SecondaryCtaText).NotEmpty().MaximumLength(60);
        RuleFor(x => x.SecondaryCtaUrl).NotEmpty().MaximumLength(300).Must(WebsiteValidationRules.BeSafeUrl)
            .WithMessage("Secondary CTA URL must be a safe http/https URL, relative route, or section anchor.");
        RuleFor(x => x.HeroImageUrl).MaximumLength(500).Must(WebsiteValidationRules.BeSafeUrl)
            .WithMessage("Hero image URL must be http/https or a relative path.");
        RuleFor(x => x.AboutSummary).NotEmpty().MaximumLength(2500);
        RuleFor(x => x.VisionStatement).NotEmpty().MaximumLength(1200);
        RuleFor(x => x.MissionStatement).NotEmpty().MaximumLength(1500);
        RuleFor(x => x.PrincipalName).MaximumLength(120);
        RuleFor(x => x.PrincipalMessage).MaximumLength(2000);
        RuleFor(x => x.PrimaryColor).Must(WebsiteValidationRules.BeHexColor).WithMessage("Primary color must be a #RRGGBB hex value.");
        RuleFor(x => x.SecondaryColor).Must(WebsiteValidationRules.BeHexColor).WithMessage("Secondary color must be a #RRGGBB hex value.");
        RuleFor(x => x.AccentColor).Must(WebsiteValidationRules.BeHexColor).WithMessage("Accent color must be a #RRGGBB hex value.");
        RuleFor(x => x.FontFamily).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ContactEmailOverride).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.ContactEmailOverride));
        RuleFor(x => x.MetaDescription).NotEmpty().MaximumLength(320);
        RuleFor(x => x.MetaKeywords).MaximumLength(320);
        RuleFor(x => x.OgImageUrl).MaximumLength(500).Must(WebsiteValidationRules.BeSafeUrl);
        RuleFor(x => x.CanonicalBaseUrl).MaximumLength(300).Must(WebsiteValidationRules.BeSafeUrl);
    }
}

public sealed class UpsertWebsiteNavigationRequestValidator : AbstractValidator<UpsertWebsiteNavigationRequest>
{
    public UpsertWebsiteNavigationRequestValidator()
    {
        RuleFor(x => x.Location).IsInEnum();
        RuleFor(x => x.Label).NotEmpty().MaximumLength(80);
        RuleFor(x => x.UrlOrSlug).NotEmpty().MaximumLength(300).Must(WebsiteValidationRules.BeSafeUrl)
            .WithMessage("Navigation target must be a safe http/https URL, relative route, or section anchor.");
        RuleFor(x => x.DisplayOrder).InclusiveBetween(0, 500);
        RuleFor(x => x.SectionGroup).MaximumLength(60);
    }
}

public sealed class UpsertWebsitePageRequestValidator : AbstractValidator<UpsertWebsitePageRequest>
{
    public UpsertWebsitePageRequestValidator()
    {
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Summary).NotEmpty().MaximumLength(500);
        RuleFor(x => x.BodyMarkdown).NotEmpty().MaximumLength(20000);
        RuleFor(x => x.HeroImageUrl).MaximumLength(500).Must(WebsiteValidationRules.BeSafeUrl);
        RuleFor(x => x.TemplateKey).NotEmpty().MaximumLength(40);
        RuleFor(x => x.DisplayOrder).InclusiveBetween(0, 500);
        RuleFor(x => x.MetaTitle).MaximumLength(180);
        RuleFor(x => x.MetaDescription).MaximumLength(320);
        RuleFor(x => x.MetaKeywords).MaximumLength(320);
    }
}

public sealed class UpsertWebsiteContentRequestValidator : AbstractValidator<UpsertWebsiteContentRequest>
{
    public UpsertWebsiteContentRequestValidator()
    {
        RuleFor(x => x.ContentType).IsInEnum();
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Summary).NotEmpty().MaximumLength(500);
        RuleFor(x => x.BodyMarkdown).NotEmpty().MaximumLength(20000);
        RuleFor(x => x.CategoryTag).MaximumLength(60);
        RuleFor(x => x.CoverImageUrl).MaximumLength(500).Must(WebsiteValidationRules.BeSafeUrl);
        RuleFor(x => x.EventLocation).MaximumLength(180);
        RuleFor(x => x.MetaTitle).MaximumLength(180);
        RuleFor(x => x.MetaDescription).MaximumLength(320);
    }
}

public sealed class ContentWorkflowTransitionRequestValidator : AbstractValidator<ContentWorkflowTransitionRequest>
{
    public ContentWorkflowTransitionRequestValidator()
    {
        RuleFor(x => x.Action)
            .Must(WebsiteValidationRules.BeAllowedWorkflowAction)
            .WithMessage("Action must be SubmitForReview, Publish, RejectToDraft, or Archive.");
        RuleFor(x => x.Notes).MaximumLength(600);
    }
}

public sealed class UpsertWebsiteMediaRequestValidator : AbstractValidator<UpsertWebsiteMediaRequest>
{
    public UpsertWebsiteMediaRequestValidator()
    {
        RuleFor(x => x.MediaType).IsInEnum();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).MaximumLength(600);
        RuleFor(x => x.AlbumName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.AltText).NotEmpty().MaximumLength(240);
        RuleFor(x => x.MediaUrl).MaximumLength(500).Must(WebsiteValidationRules.BeSafeUrl);
        RuleFor(x => x.ThumbnailUrl).MaximumLength(500).Must(WebsiteValidationRules.BeSafeUrl);
        RuleFor(x => x.DisplayOrder).InclusiveBetween(0, 500);
    }
}

public sealed class UpsertWebsiteDownloadRequestValidator : AbstractValidator<UpsertWebsiteDownloadRequest>
{
    public UpsertWebsiteDownloadRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Description).MaximumLength(600);
        RuleFor(x => x.FileName).MaximumLength(180);
        RuleFor(x => x.ExternalUrl).MaximumLength(500).Must(WebsiteValidationRules.BeSafeUrl);
        RuleFor(x => x.DisplayOrder).InclusiveBetween(0, 500);
    }
}

public sealed class UpdateContactSubmissionRequestValidator : AbstractValidator<UpdateContactSubmissionRequest>
{
    public UpdateContactSubmissionRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.AssignedToEmail).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.AssignedToEmail));
        RuleFor(x => x.ResponseNotes).MaximumLength(1500);
    }
}

public sealed class SubmitContactFormRequestValidator : AbstractValidator<SubmitContactFormRequest>
{
    public SubmitContactFormRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MinimumLength(2).MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.PhoneNumber).MaximumLength(30);
        RuleFor(x => x.Subject).NotEmpty().MinimumLength(3).MaximumLength(180);
        RuleFor(x => x.DepartmentInterest).MaximumLength(120);
        RuleFor(x => x.Message).NotEmpty().MinimumLength(10).MaximumLength(3000);
    }
}
