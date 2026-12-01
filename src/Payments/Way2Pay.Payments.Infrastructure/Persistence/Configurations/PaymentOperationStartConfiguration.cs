using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Way2Pay.Payments.Domain.Payments.Operations;

namespace Way2Pay.Payments.Infrastructure.Persistence.Configurations;

internal sealed class PaymentOperationStartConfiguration : IEntityTypeConfiguration<PaymentOperationStartEntry>
{
    internal const string PrimaryKeyName = "PK_PaymentOperationStarts";

    public void Configure(EntityTypeBuilder<PaymentOperationStartEntry> builder)
    {
        builder.ToTable("PaymentOperationStarts");
        builder.HasKey(entry => new { entry.MerchantId, entry.Key }).HasName(PrimaryKeyName);
        IdempotencyKeyConfiguration.Configure(builder.Property(entry => entry.Key));
        builder.Property(entry => entry.Amount).HasPrecision(19, 4);
        builder.Property(entry => entry.Currency).HasColumnType("char(3)").IsUnicode(false).IsRequired();
        builder.HasOne<PaymentOperation>().WithMany().HasForeignKey(entry => entry.OperationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
