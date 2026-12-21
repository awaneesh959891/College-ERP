using CollegeERP.Domain.Website;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Website;

internal sealed class WebsiteSiteConfigurationEntityConfiguration : IEntityTypeConfiguration<WebsiteSiteConfiguration>
{
    public void Configure(EntityTypeBuilder<WebsiteSiteConfiguration> builder)
    {
        builder.ToTable("WebsiteSiteConfigurations", "cms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SiteTitle).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Tagline).HasMaxLength(240).IsRequired();
        builder.Property(x => x.HeroBadge).HasMaxLength(80).IsRequired();
        builder.Property(x => x.HeroHeadline).HasMaxLength(220).IsRequired();
        builder.Property(x => x.HeroSubheadline).HasMaxLength(600).IsRequired();
        builder.Property(x => x.HeroCtaText).HasMaxLength(60).IsRequired();
        builder.Property(x => x.HeroCtaUrl).HasMaxLength(300).IsRequired();
        builder.Property(x => x.SecondaryCtaText).HasMaxLength(60).IsRequired();
        builder.Property(x => x.SecondaryCtaUrl).HasMaxLength(300).IsRequired();
        builder.Property(x => x.HeroImageUrl).HasMaxLength(500);
        builder.Property(x => x.AboutSummary).HasMaxLength(2500).IsRequired();
        builder.Property(x => x.VisionStatement).HasMaxLength(1200).IsRequired();
        builder.Property(x => x.MissionStatement).HasMaxLength(1500).IsRequired();
        builder.Property(x => x.PrincipalMessage).HasMaxLength(2000);
        builder.Property(x => x.PrincipalName).HasMaxLength(120);
        builder.Property(x => x.PrimaryColor).HasMaxLength(16).IsRequired();
        builder.Property(x => x.SecondaryColor).HasMaxLength(16).IsRequired();
        builder.Property(x => x.AccentColor).HasMaxLength(16).IsRequired();
        builder.Property(x => x.FontFamily).HasMaxLength(80).IsRequired();
        builder.Property(x => x.AdmissionsBannerText).HasMaxLength(400);
        builder.Property(x => x.FooterAboutText).HasMaxLength(600);
        builder.Property(x => x.ContactAddressOverride).HasMaxLength(300);
        builder.Property(x => x.ContactEmailOverride).HasMaxLength(200);
        builder.Property(x => x.ContactPhoneOverride).HasMaxLength(40);
        builder.Property(x => x.SocialLinksJson).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.SeoTitleTemplate).HasMaxLength(180).IsRequired();
        builder.Property(x => x.MetaDescription).HasMaxLength(320).IsRequired();
        builder.Property(x => x.MetaKeywords).HasMaxLength(320).IsRequired();
        builder.Property(x => x.OgImageUrl).HasMaxLength(500);
        builder.Property(x => x.CanonicalBaseUrl).HasMaxLength(300);
        builder.Property(x => x.PublishedBy).HasMaxLength(256);

        builder.HasIndex(x => x.TenantId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class WebsiteNavigationItemConfiguration : IEntityTypeConfiguration<WebsiteNavigationItem>
{
    public void Configure(EntityTypeBuilder<WebsiteNavigationItem> builder)
    {
        builder.ToTable("WebsiteNavigationItems", "cms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Label).HasMaxLength(80).IsRequired();
        builder.Property(x => x.UrlOrSlug).HasMaxLength(300).IsRequired();
        builder.Property(x => x.SectionGroup).HasMaxLength(60);

        builder.HasIndex(x => new { x.TenantId, x.Location, x.DisplayOrder });
    }
}

internal sealed class WebsitePageConfiguration : IEntityTypeConfiguration<WebsitePage>
{
    public void Configure(EntityTypeBuilder<WebsitePage> builder)
    {
        builder.ToTable("WebsitePages", "cms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Slug).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(500).IsRequired();
        builder.Property(x => x.BodyMarkdown).IsRequired();
        builder.Property(x => x.HeroImageUrl).HasMaxLength(500);
        builder.Property(x => x.TemplateKey).HasMaxLength(40).IsRequired();
        builder.Property(x => x.MetaTitle).HasMaxLength(180);
        builder.Property(x => x.MetaDescription).HasMaxLength(320);
        builder.Property(x => x.MetaKeywords).HasMaxLength(320);
        builder.Property(x => x.PublishedBy).HasMaxLength(256);
        builder.Property(x => x.ReviewedBy).HasMaxLength(256);
        builder.Property(x => x.ReviewNotes).HasMaxLength(600);

        builder.HasIndex(x => new { x.TenantId, x.Slug })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status, x.DisplayOrder });
    }
}

internal sealed class WebsiteContentItemConfiguration : IEntityTypeConfiguration<WebsiteContentItem>
{
    public void Configure(EntityTypeBuilder<WebsiteContentItem> builder)
    {
        builder.ToTable("WebsiteContentItems", "cms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Slug).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(500).IsRequired();
        builder.Property(x => x.BodyMarkdown).IsRequired();
        builder.Property(x => x.CategoryTag).HasMaxLength(60);
        builder.Property(x => x.CoverImageUrl).HasMaxLength(500);
        builder.Property(x => x.EventLocation).HasMaxLength(180);
        builder.Property(x => x.MetaTitle).HasMaxLength(180);
        builder.Property(x => x.MetaDescription).HasMaxLength(320);
        builder.Property(x => x.PublishedBy).HasMaxLength(256);
        builder.Property(x => x.ReviewedBy).HasMaxLength(256);
        builder.Property(x => x.ReviewNotes).HasMaxLength(600);

        builder.HasIndex(x => new { x.TenantId, x.Slug })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.ContentType, x.Status, x.PublishedAtUtc });
    }
}

internal sealed class WebsiteMediaItemConfiguration : IEntityTypeConfiguration<WebsiteMediaItem>
{
    public void Configure(EntityTypeBuilder<WebsiteMediaItem> builder)
    {
        builder.ToTable("WebsiteMediaItems", "cms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(600);
        builder.Property(x => x.AlbumName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.AltText).HasMaxLength(240).IsRequired();
        builder.Property(x => x.MediaUrl).HasMaxLength(500);
        builder.Property(x => x.ThumbnailUrl).HasMaxLength(500);
        builder.Property(x => x.StorageKey).HasMaxLength(320);
        builder.Property(x => x.FileName).HasMaxLength(200);
        builder.Property(x => x.ContentType).HasMaxLength(120);

        builder.HasIndex(x => new { x.TenantId, x.MediaType, x.IsPublished, x.DisplayOrder });
    }
}

internal sealed class WebsiteDownloadItemConfiguration : IEntityTypeConfiguration<WebsiteDownloadItem>
{
    public void Configure(EntityTypeBuilder<WebsiteDownloadItem> builder)
    {
        builder.ToTable("WebsiteDownloadItems", "cms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(600);
        builder.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(320);
        builder.Property(x => x.ExternalUrl).HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.IsPublished, x.DisplayOrder });
    }
}

internal sealed class WebsiteContactSubmissionConfiguration : IEntityTypeConfiguration<WebsiteContactSubmission>
{
    public void Configure(EntityTypeBuilder<WebsiteContactSubmission> builder)
    {
        builder.ToTable("WebsiteContactSubmissions", "cms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FullName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(40);
        builder.Property(x => x.Subject).HasMaxLength(180).IsRequired();
        builder.Property(x => x.DepartmentInterest).HasMaxLength(120);
        builder.Property(x => x.Message).HasMaxLength(3000).IsRequired();
        builder.Property(x => x.AssignedToEmail).HasMaxLength(200);
        builder.Property(x => x.ResponseNotes).HasMaxLength(1500);
        builder.Property(x => x.SourceIpAddress).HasMaxLength(64);

        builder.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAtUtc });
    }
}
