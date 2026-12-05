using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations
{
    internal class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
    {
        public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
        {
            builder.ToTable("OrderStatusHistory");
            builder.HasKey(h => h.Id);

            // IMPORTANT: the Guid is created in code (BaseEntity). Without this line EF assumes a row with a
            // pre-filled key already exists, sends an UPDATE and fails with DbUpdateConcurrencyException
            // when a new history row is added to an order that is already tracked.
            builder.Property(h => h.Id).ValueGeneratedNever();

            builder.Property(h => h.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            builder.Property(h => h.ChangedAtUtc).IsRequired();
            builder.Property(h => h.Note).HasMaxLength(200);

            builder.HasIndex(h => h.OrderId);
        }
    }
}
