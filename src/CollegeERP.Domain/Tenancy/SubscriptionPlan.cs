using System.Text.Json;
using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Tenancy;

public sealed class SubscriptionPlan : AuditableEntity<Guid>
{
    private SubscriptionPlan()
    {
    }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal MonthlyPrice { get; private set; }
    public decimal AnnualPrice { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public int TrialDays { get; private set; } = 14;
    public bool IsPublic { get; private set; } = true;
    public bool IsActive { get; private set; } = true;
    public int SortOrder { get; private set; }

    // Usage Limits
    public int MaxCampuses { get; private set; } = 1;
    public int MaxUsers { get; private set; } = 50;
    public int MaxStudents { get; private set; } = 1000;
    public int MaxFaculty { get; private set; } = 100;
    public int MaxStorageMb { get; private set; } = 2048;

    // JSON array of enabled SaasFeatures keys
    public string FeaturesJson { get; private set; } = "[]";

    public static SubscriptionPlan Create(
        string code,
        string name,
        string description,
        decimal monthlyPrice,
        decimal annualPrice,
        string currencyCode,
        int trialDays,
        bool isPublic,
        bool isActive,
        int sortOrder,
        int maxCampuses,
        int maxUsers,
        int maxStudents,
        int maxFaculty,
        int maxStorageMb,
        IReadOnlyCollection<string> features)
    {
        return new SubscriptionPlan
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Description = description.Trim(),
            MonthlyPrice = monthlyPrice,
            AnnualPrice = annualPrice,
            CurrencyCode = currencyCode.Trim().ToUpperInvariant(),
            TrialDays = Math.Max(0, trialDays),
            IsPublic = isPublic,
            IsActive = isActive,
            SortOrder = sortOrder,
            MaxCampuses = Math.Max(1, maxCampuses),
            MaxUsers = Math.Max(1, maxUsers),
            MaxStudents = Math.Max(1, maxStudents),
            MaxFaculty = Math.Max(1, maxFaculty),
            MaxStorageMb = Math.Max(100, maxStorageMb),
            FeaturesJson = SerializeFeatures(features)
        };
    }

    public void Update(
        string name,
        string description,
        decimal monthlyPrice,
        decimal annualPrice,
        string currencyCode,
        int trialDays,
        bool isPublic,
        bool isActive,
        int sortOrder,
        int maxCampuses,
        int maxUsers,
        int maxStudents,
        int maxFaculty,
        int maxStorageMb,
        IReadOnlyCollection<string> features)
    {
        Name = name.Trim();
        Description = description.Trim();
        MonthlyPrice = monthlyPrice;
        AnnualPrice = annualPrice;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        TrialDays = Math.Max(0, trialDays);
        IsPublic = isPublic;
        IsActive = isActive;
        SortOrder = sortOrder;
        MaxCampuses = Math.Max(1, maxCampuses);
        MaxUsers = Math.Max(1, maxUsers);
        MaxStudents = Math.Max(1, maxStudents);
        MaxFaculty = Math.Max(1, maxFaculty);
        MaxStorageMb = Math.Max(100, maxStorageMb);
        FeaturesJson = SerializeFeatures(features);
    }

    public IReadOnlyList<string> GetFeatures()
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(FeaturesJson) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static string SerializeFeatures(IReadOnlyCollection<string> features)
    {
        var normalized = features
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => f.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return JsonSerializer.Serialize(normalized);
    }
}
