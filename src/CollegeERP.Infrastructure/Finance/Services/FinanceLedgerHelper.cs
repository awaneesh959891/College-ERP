using CollegeERP.Domain.Finance;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Finance.Services;

internal static class FinanceLedgerHelper
{
    public const string CashBankAccountCode = "1010";
    public const string GatewayClearingAccountCode = "1020";
    public const string AccountsReceivableCode = "1100";
    public const string TaxPayableCode = "2100";
    public const string RefundsPayableCode = "2200";
    public const string TuitionRevenueCode = "4010";
    public const string LateFeeRevenueCode = "4020";
    public const string ConcessionExpenseCode = "5010";

    private static readonly (string Code, string Name, LedgerAccountType Type, string Description)[] DefaultChartOfAccounts =
    [
        (CashBankAccountCode, "Cash & Bank Accounts", LedgerAccountType.Asset, "Cash desk, cheque, DD, and bank transfer collections"),
        (GatewayClearingAccountCode, "Online Payment Gateway Clearing", LedgerAccountType.Asset, "Captured online gateway settlements awaiting bank sweep"),
        (AccountsReceivableCode, "Student Tuition & Fee Receivables", LedgerAccountType.Asset, "Billed student fee invoices awaiting collection"),
        (TaxPayableCode, "Output Tax Payable", LedgerAccountType.Liability, "Collected GST/VAT/education tax liabilities"),
        (RefundsPayableCode, "Student Refunds Payable", LedgerAccountType.Liability, "Approved student fee refunds"),
        (TuitionRevenueCode, "Tuition & Academic Fee Revenue", LedgerAccountType.Revenue, "Earned tuition, lab, exam, library, and campus fee revenue"),
        (LateFeeRevenueCode, "Late Payment Surcharge Revenue", LedgerAccountType.Revenue, "Overdue installment and invoice late fee surcharges"),
        (ConcessionExpenseCode, "Fee Concessions & Scholarships", LedgerAccountType.Expense, "Institutional scholarships, waivers, and fee concessions")
    ];

    public static async Task<Dictionary<string, LedgerAccount>> EnsureStandardAccountsAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.LedgerAccounts
            .Where(a => a.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var map = existing.ToDictionary(a => a.AccountCode, a => a, StringComparer.OrdinalIgnoreCase);

        foreach (var (code, name, type, description) in DefaultChartOfAccounts)
        {
            if (!map.ContainsKey(code))
            {
                var acc = LedgerAccount.Create(tenantId, code, name, type, isSystemAccount: true, description);
                dbContext.LedgerAccounts.Add(acc);
                map[code] = acc;
            }
        }

        return map;
    }

    public static async Task<LedgerJournalEntry> PostBalancedEntryAsync(
        CollegeErpDbContext dbContext,
        Guid tenantId,
        DateOnly entryDate,
        string referenceType,
        Guid? referenceId,
        string description,
        IReadOnlyList<(string AccountCode, LedgerEntryDirection Direction, decimal Amount, string? Narration)> specs,
        string postedBy,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var accounts = await EnsureStandardAccountsAsync(dbContext, tenantId, cancellationToken);
        var resolvedSpecs = new List<(Guid AccountId, LedgerEntryDirection Direction, decimal Amount, string? Narration)>();

        foreach (var (accountCode, direction, amount, narration) in specs)
        {
            if (amount <= 0m) continue;
            var acc = accounts[accountCode];
            resolvedSpecs.Add((acc.Id, direction, Math.Round(amount, 2, MidpointRounding.AwayFromZero), narration));
        }

        var seq = await dbContext.LedgerJournalEntries.IgnoreQueryFilters().CountAsync(j => j.TenantId == tenantId, cancellationToken) + 1;
        var journalNumber = $"JRN-{now:yyyyMMdd}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        var (entry, lines) = LedgerJournalEntry.CreateBalanced(
            tenantId,
            journalNumber,
            entryDate,
            referenceType,
            referenceId,
            description,
            resolvedSpecs,
            postedBy,
            now);

        dbContext.LedgerJournalEntries.Add(entry);
        dbContext.LedgerJournalLines.AddRange(lines);
        return entry;
    }
}
