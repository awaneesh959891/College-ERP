using CollegeERP.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Finance;

internal sealed class TaxConfigurationConfiguration : IEntityTypeConfiguration<TaxConfiguration>
{
    public void Configure(EntityTypeBuilder<TaxConfiguration> builder)
    {
        builder.ToTable("TaxConfigurations", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.RatePercent).HasPrecision(5, 2);
        builder.Property(x => x.RegistrationNumber).HasMaxLength(64);
        builder.Property(x => x.Description).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class FeeStructureConfiguration : IEntityTypeConfiguration<FeeStructure>
{
    public void Configure(EntityTypeBuilder<FeeStructure> builder)
    {
        builder.ToTable("FeeStructures", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.LateFeeValue).HasPrecision(18, 2);
        builder.Property(x => x.LateFeeMaxCap).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.CourseId, x.SemesterId });
    }
}

internal sealed class FeeStructureLineConfiguration : IEntityTypeConfiguration<FeeStructureLine>
{
    public void Configure(EntityTypeBuilder<FeeStructureLine> builder)
    {
        builder.ToTable("FeeStructureLines", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ComponentCode).HasMaxLength(32).IsRequired();
        builder.Property(x => x.ComponentName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.TenantId, x.FeeStructureId, x.ComponentCode }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<FeeStructure>()
            .WithMany()
            .HasForeignKey(x => x.FeeStructureId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<TaxConfiguration>()
            .WithMany()
            .HasForeignKey(x => x.TaxConfigurationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class InstallmentPlanTemplateConfiguration : IEntityTypeConfiguration<InstallmentPlanTemplate>
{
    public void Configure(EntityTypeBuilder<InstallmentPlanTemplate> builder)
    {
        builder.ToTable("InstallmentPlanTemplates", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.SplitPercentagesCsv).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class ConcessionScholarshipSchemeConfiguration : IEntityTypeConfiguration<ConcessionScholarshipScheme>
{
    public void Configure(EntityTypeBuilder<ConcessionScholarshipScheme> builder)
    {
        builder.ToTable("ConcessionScholarshipSchemes", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.DiscountValue).HasPrecision(18, 2);
        builder.Property(x => x.MaxCapAmount).HasPrecision(18, 2);
        builder.Property(x => x.SponsorName).HasMaxLength(160);
        builder.Property(x => x.Description).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class StudentFeeAssignmentConfiguration : IEntityTypeConfiguration<StudentFeeAssignment>
{
    public void Configure(EntityTypeBuilder<StudentFeeAssignment> builder)
    {
        builder.ToTable("StudentFeeAssignments", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AssignmentCode).HasMaxLength(48).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.GrossAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.ConcessionAmount).HasPrecision(18, 2);
        builder.Property(x => x.LateFeeAmount).HasPrecision(18, 2);
        builder.Property(x => x.NetPayableAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.RefundedAmount).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.AssignmentCode }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.FeeStructureId }).HasFilter("[IsDeleted] = 0");

        builder.HasOne<FeeStructure>()
            .WithMany()
            .HasForeignKey(x => x.FeeStructureId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<InstallmentPlanTemplate>()
            .WithMany()
            .HasForeignKey(x => x.InstallmentPlanTemplateId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class StudentConcessionAwardConfiguration : IEntityTypeConfiguration<StudentConcessionAward>
{
    public void Configure(EntityTypeBuilder<StudentConcessionAward> builder)
    {
        builder.ToTable("StudentConcessionAwards", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SchemeName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.AwardedBy).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Justification).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.StudentFeeAssignmentId });

        builder.HasOne<StudentFeeAssignment>()
            .WithMany()
            .HasForeignKey(x => x.StudentFeeAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ConcessionScholarshipScheme>()
            .WithMany()
            .HasForeignKey(x => x.SchemeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class FeeInvoiceConfiguration : IEntityTypeConfiguration<FeeInvoice>
{
    public void Configure(EntityTypeBuilder<FeeInvoice> builder)
    {
        builder.ToTable("FeeInvoices", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InvoiceNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.SubTotal).HasPrecision(18, 2);
        builder.Property(x => x.TaxTotal).HasPrecision(18, 2);
        builder.Property(x => x.DiscountTotal).HasPrecision(18, 2);
        builder.Property(x => x.LateFeeTotal).HasPrecision(18, 2);
        builder.Property(x => x.GrandTotal).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.RefundedAmount).HasPrecision(18, 2);
        builder.Property(x => x.BillingAddress).HasMaxLength(256);
        builder.Property(x => x.Notes).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.InvoiceNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.StudentId, x.Status });

        builder.HasOne<StudentFeeAssignment>()
            .WithMany()
            .HasForeignKey(x => x.StudentFeeAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class FeeInvoiceLineConfiguration : IEntityTypeConfiguration<FeeInvoiceLine>
{
    public void Configure(EntityTypeBuilder<FeeInvoiceLine> builder)
    {
        builder.ToTable("FeeInvoiceLines", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ComponentCode).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(160).IsRequired();
        builder.Property(x => x.BaseAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxRatePercent).HasPrecision(5, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.TenantId, x.FeeInvoiceId });

        builder.HasOne<FeeInvoice>()
            .WithMany()
            .HasForeignKey(x => x.FeeInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class FeeInstallmentConfiguration : IEntityTypeConfiguration<FeeInstallment>
{
    public void Configure(EntityTypeBuilder<FeeInstallment> builder)
    {
        builder.ToTable("FeeInstallments", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(128).IsRequired();
        builder.Property(x => x.ScheduledAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.LateFeeAmount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.TenantId, x.FeeInvoiceId, x.SequenceNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<FeeInvoice>()
            .WithMany()
            .HasForeignKey(x => x.FeeInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class FinancePaymentConfiguration : IEntityTypeConfiguration<FinancePayment>
{
    public void Configure(EntityTypeBuilder<FinancePayment> builder)
    {
        builder.ToTable("FinancePayments", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PaymentNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(x => x.ProviderName).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ProviderOrderId).HasMaxLength(128);
        builder.Property(x => x.ProviderTransactionId).HasMaxLength(128);
        builder.Property(x => x.PaymentMethodSummary).HasMaxLength(128);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.RefundedAmount).HasPrecision(18, 2);
        builder.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.ReceiptNumber).HasMaxLength(48);
        builder.Property(x => x.VerificationHash).HasMaxLength(128);
        builder.Property(x => x.VerifiedBy).HasMaxLength(160);
        builder.Property(x => x.Notes).HasMaxLength(512);

        builder.HasIndex(x => new { x.TenantId, x.PaymentNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.ReceiptNumber }).IsUnique().HasFilter("[IsDeleted] = 0 AND [ReceiptNumber] IS NOT NULL");
        builder.HasIndex(x => new { x.ProviderName, x.ProviderOrderId });

        builder.HasOne<FeeInvoice>()
            .WithMany()
            .HasForeignKey(x => x.FeeInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<FeeInstallment>()
            .WithMany()
            .HasForeignKey(x => x.FeeInstallmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentWebhookEventConfiguration : IEntityTypeConfiguration<PaymentWebhookEvent>
{
    public void Configure(EntityTypeBuilder<PaymentWebhookEvent> builder)
    {
        builder.ToTable("PaymentWebhookEvents", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ProviderName).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ExternalEventId).HasMaxLength(128).IsRequired();
        builder.Property(x => x.EventType).HasMaxLength(64).IsRequired();
        builder.Property(x => x.PayloadHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.ProcessingStatus).HasMaxLength(48).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(512);
        builder.HasIndex(x => new { x.ProviderName, x.ExternalEventId }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class PaymentRefundConfiguration : IEntityTypeConfiguration<PaymentRefund>
{
    public void Configure(EntityTypeBuilder<PaymentRefund> builder)
    {
        builder.ToTable("PaymentRefunds", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RefundNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Reason).HasMaxLength(512).IsRequired();
        builder.Property(x => x.RequestedBy).HasMaxLength(160).IsRequired();
        builder.Property(x => x.ReviewedBy).HasMaxLength(160);
        builder.Property(x => x.ReviewerNotes).HasMaxLength(512);
        builder.Property(x => x.ProviderRefundReference).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.RefundNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<FinancePayment>()
            .WithMany()
            .HasForeignKey(x => x.FinancePaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LedgerAccountConfiguration : IEntityTypeConfiguration<LedgerAccount>
{
    public void Configure(EntityTypeBuilder<LedgerAccount> builder)
    {
        builder.ToTable("LedgerAccounts", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AccountCode).HasMaxLength(24).IsRequired();
        builder.Property(x => x.AccountName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.AccountCode }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class LedgerJournalEntryConfiguration : IEntityTypeConfiguration<LedgerJournalEntry>
{
    public void Configure(EntityTypeBuilder<LedgerJournalEntry> builder)
    {
        builder.ToTable("LedgerJournalEntries", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.JournalNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.ReferenceType).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300).IsRequired();
        builder.Property(x => x.TotalDebit).HasPrecision(18, 2);
        builder.Property(x => x.TotalCredit).HasPrecision(18, 2);
        builder.Property(x => x.PostedBy).HasMaxLength(160).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.JournalNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.EntryDate });
    }
}

internal sealed class LedgerJournalLineConfiguration : IEntityTypeConfiguration<LedgerJournalLine>
{
    public void Configure(EntityTypeBuilder<LedgerJournalLine> builder)
    {
        builder.ToTable("LedgerJournalLines", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Narration).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.LedgerJournalEntryId });

        builder.HasOne<LedgerJournalEntry>()
            .WithMany()
            .HasForeignKey(x => x.LedgerJournalEntryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LedgerAccount>()
            .WithMany()
            .HasForeignKey(x => x.LedgerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class FeeReminderLogConfiguration : IEntityTypeConfiguration<FeeReminderLog>
{
    public void Configure(EntityTypeBuilder<FeeReminderLog> builder)
    {
        builder.ToTable("FeeReminderLogs", "finance");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DueAmount).HasPrecision(18, 2);
        builder.Property(x => x.Subject).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.SentBy).HasMaxLength(160).IsRequired();
        builder.Property(x => x.DeliveryStatus).HasMaxLength(48).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.FeeInvoiceId, x.SentAtUtc });
    }
}
