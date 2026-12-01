using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Way2Pay.Payments.Domain.Payments;

namespace Way2Pay.Payments.Infrastructure.Persistence.Configurations;

internal sealed class PaymentCreationConfiguration : IEntityTypeConfiguration<PaymentCreationEntry>
{
    internal const string PrimaryKeyName = "PK_PaymentCreations";

    public void Configure(EntityTypeBuilder<PaymentCreationEntry> builder)
    {
        builder.ToTable("PaymentCreations");
        builder.HasKey(entry => new { entry.MerchantId, entry.Key }).HasName(PrimaryKeyName);
        IdempotencyKeyConfiguration.Configure(builder.Property(entry => entry.Key));
        builder.Property(entry => entry.Amount).HasPrecision(19, 4);
        builder.Property(entry => entry.Currency).HasColumnType("char(3)").IsUnicode(false).IsRequired();
        builder.HasOne<Payment>().WithMany().HasForeignKey(entry => entry.PaymentId).OnDelete(DeleteBehavior.Restrict);
    }
}
