using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations
{
    internal class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
    {
        public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
        {
            builder.ToTable("OrderStatusHistory");
            builder.HasKey(history => history.Id);
            builder.Property(history => history.Id).ValueGeneratedNever();
            builder.Property(history => history.CreatedAt).IsRequired();
            builder.Property(history => history.UpdatedAt).IsRequired(false);
            builder.Property(history => history.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            builder.Property(history => history.ChangedAtUtc).IsRequired();
            builder.Property(history => history.Note);
        }
    }
}
