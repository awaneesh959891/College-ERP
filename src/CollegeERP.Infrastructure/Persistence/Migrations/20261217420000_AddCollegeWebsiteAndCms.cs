using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CollegeERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCollegeWebsiteAndCms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "cms");

            migrationBuilder.CreateTable(
                name: "WebsiteContactSubmissions",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    DepartmentInterest = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Message = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AssignedToEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ResponseNotes = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SourceIpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebsiteContactSubmissions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WebsiteContentItems",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentType = table.Column<int>(type: "int", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BodyMarkdown = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CategoryTag = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    CoverImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EventStartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EventEndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EventLocation = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: true),
                    IsFeatured = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    MetaTitle = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: true),
                    MetaDescription = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebsiteContentItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WebsiteDownloadItems",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    ExternalUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    DownloadCount = table.Column<int>(type: "int", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebsiteDownloadItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WebsiteMediaItems",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MediaType = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    AlbumName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    AltText = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    MediaUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ThumbnailUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StorageKey = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsFeatured = table.Column<bool>(type: "bit", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebsiteMediaItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WebsiteNavigationItems",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Location = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    UrlOrSlug = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    IsExternal = table.Column<bool>(type: "bit", nullable: false),
                    OpenInNewTab = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsVisible = table.Column<bool>(type: "bit", nullable: false),
                    SectionGroup = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebsiteNavigationItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WebsitePages",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BodyMarkdown = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HeroImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TemplateKey = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    MetaTitle = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: true),
                    MetaDescription = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    MetaKeywords = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ReviewedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebsitePages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WebsiteSiteConfigurations",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    SiteTitle = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Tagline = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    HeroBadge = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    HeroHeadline = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    HeroSubheadline = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    HeroCtaText = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    HeroCtaUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SecondaryCtaText = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SecondaryCtaUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    HeroImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AboutSummary = table.Column<string>(type: "nvarchar(2500)", maxLength: 2500, nullable: false),
                    VisionStatement = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: false),
                    MissionStatement = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    PrincipalMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PrincipalName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PrimaryColor = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    SecondaryColor = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    AccentColor = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    FontFamily = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ShowAdmissionsBanner = table.Column<bool>(type: "bit", nullable: false),
                    AdmissionsBannerText = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    FooterAboutText = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    ContactAddressOverride = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ContactEmailOverride = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ContactPhoneOverride = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    SocialLinksJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SeoTitleTemplate = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    MetaDescription = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    MetaKeywords = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    OgImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CanonicalBaseUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RobotsIndex = table.Column<bool>(type: "bit", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebsiteSiteConfigurations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteContactSubmissions_TenantId_Status_CreatedAtUtc",
                schema: "cms",
                table: "WebsiteContactSubmissions",
                columns: new[] { "TenantId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteContentItems_TenantId_ContentType_Status_PublishedAtUtc",
                schema: "cms",
                table: "WebsiteContentItems",
                columns: new[] { "TenantId", "ContentType", "Status", "PublishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteContentItems_TenantId_Slug",
                schema: "cms",
                table: "WebsiteContentItems",
                columns: new[] { "TenantId", "Slug" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteDownloadItems_TenantId_IsPublished_DisplayOrder",
                schema: "cms",
                table: "WebsiteDownloadItems",
                columns: new[] { "TenantId", "IsPublished", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteMediaItems_TenantId_MediaType_IsPublished_DisplayOrder",
                schema: "cms",
                table: "WebsiteMediaItems",
                columns: new[] { "TenantId", "MediaType", "IsPublished", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteNavigationItems_TenantId_Location_DisplayOrder",
                schema: "cms",
                table: "WebsiteNavigationItems",
                columns: new[] { "TenantId", "Location", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_WebsitePages_TenantId_Slug",
                schema: "cms",
                table: "WebsitePages",
                columns: new[] { "TenantId", "Slug" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_WebsitePages_TenantId_Status_DisplayOrder",
                schema: "cms",
                table: "WebsitePages",
                columns: new[] { "TenantId", "Status", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_WebsiteSiteConfigurations_TenantId",
                schema: "cms",
                table: "WebsiteSiteConfigurations",
                column: "TenantId",
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WebsiteContactSubmissions",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "WebsiteContentItems",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "WebsiteDownloadItems",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "WebsiteMediaItems",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "WebsiteNavigationItems",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "WebsitePages",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "WebsiteSiteConfigurations",
                schema: "cms");
        }
    }
}
