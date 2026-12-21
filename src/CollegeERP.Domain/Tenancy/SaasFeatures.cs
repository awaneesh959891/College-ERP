namespace CollegeERP.Domain.Tenancy;

public sealed record SaasFeatureDefinition(
    string Key,
    string Name,
    string Category,
    string Description,
    string MinimumTier);

public static class SaasFeatures
{
    public const string MultiCampus = "multi_campus";
    public const string CustomBranding = "custom_branding";
    public const string CustomDomain = "custom_domain";
    public const string SsoOidc = "sso_oidc";
    public const string AdvancedAnalytics = "advanced_analytics";
    public const string DataExport = "data_export";
    public const string ApiAccess = "api_access";
    public const string AuditRetention = "audit_retention";
    public const string HostelManagement = "hostel_management";
    public const string TransportManagement = "transport_management";
    public const string LibraryManagement = "library_management";
    public const string PlacementPortal = "placement_portal";
    public const string FeeOnlinePayments = "fee_online_payments";
    public const string ParentPortal = "parent_portal";
    public const string CustomWebhooks = "webhooks";
    public const string WhiteLabelBranding = "white_label_branding";
    public const string ConfigurableIntegrations = "configurable_integrations";

    public static readonly IReadOnlyList<SaasFeatureDefinition> All =
    [
        new(MultiCampus, "Multi-Campus Support", "Tenancy", "Operate multiple physical or virtual campuses under one college tenant.", "Growth"),
        new(CustomBranding, "Custom Branding & Theme", "Experience", "Customize college logo, colors, dark/light theme mode, and custom CSS tokens.", "Starter"),
        new(CustomDomain, "Custom Domain Routing", "Experience", "Serve the college portal from an institution-owned domain.", "Enterprise"),
        new(SsoOidc, "OIDC / SAML Single Sign-On", "Security", "Allow institutional identity providers (Azure AD, Google Workspace, Okta).", "Enterprise"),
        new(AdvancedAnalytics, "Executive SaaS Analytics", "Analytics", "Unlock cohort, retention, and financial trend analytics dashboards.", "Growth"),
        new(DataExport, "Tenant Data Export (ZIP)", "Compliance", "Generate downloadable tenant-isolated JSON/ZIP compliance archives.", "Starter"),
        new(ApiAccess, "Programmatic API Access", "Platform", "Integrate external SIS/LMS pipelines with tenant-scoped API endpoints.", "Growth"),
        new(AuditRetention, "Extended Audit Retention", "Compliance", "Retain immutable audit trails for multi-year accreditation compliance.", "Enterprise"),
        new(HostelManagement, "Hostel & Dormitory Module", "Operations", "Manage hostel blocks, room allocations, and warden workflows.", "Growth"),
        new(TransportManagement, "Campus Transport Fleet", "Operations", "Manage bus routes, passes, and transport coordinators.", "Growth"),
        new(LibraryManagement, "Library & Catalog System", "Academics", "Catalog books, circulation, fines, and digital holdings.", "Starter"),
        new(PlacementPortal, "Career & Placement Cell", "Outcomes", "Manage campus drives, recruiter workflows, and student placements.", "Growth"),
        new(FeeOnlinePayments, "Online Fee Collection", "Finance", "Accept digital fee payments, receipts, and ledger reconciliations.", "Growth"),
        new(ParentPortal, "Parent Guardian Portal", "Engagement", "Provide guardian visibility into attendance, grades, and fees.", "Starter"),
        new(CustomWebhooks, "Outbound Webhooks (HMAC)", "Platform", "Subscribe to real-time signed webhook events with retry and delivery logs.", "Growth"),
        new(WhiteLabelBranding, "White-Label Portal Branding", "Experience", "Remove platform badges and apply custom portal titles, favicons, and CSS variables.", "Growth"),
        new(ConfigurableIntegrations, "Configurable Integrations", "Platform", "Configure encrypted credentials for SMTP, payment gateways, SMS, and external connectors.", "Growth")
    ];

    public static readonly IReadOnlySet<string> ValidKeys =
        All.Select(f => f.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<string> StarterFeatures =>
        All.Where(f => f.MinimumTier == "Starter").Select(f => f.Key).ToArray();

    public static IReadOnlyList<string> GrowthFeatures =>
        All.Where(f => f.MinimumTier is "Starter" or "Growth").Select(f => f.Key).ToArray();

    public static IReadOnlyList<string> EnterpriseFeatures =>
        All.Select(f => f.Key).ToArray();
}
