using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations
{
    public class UserAddressConfiguration : IEntityTypeConfiguration<UserAddress>
    {
        public void Configure(EntityTypeBuilder<UserAddress> builder)
        {
            builder.ToTable("UserAddresses");

            builder.HasKey(a => a.Id);
            builder.Property(a => a.Id).ValueGeneratedNever();
            builder.Property(a => a.CreatedAt).IsRequired();

            builder.Property(a => a.UserId).IsRequired();
            builder.Property(a => a.Label).IsRequired().HasMaxLength(50);
            builder.Property(a => a.Street).IsRequired().HasMaxLength(200);
            builder.Property(a => a.City).IsRequired().HasMaxLength(100);
            builder.Property(a => a.State).HasMaxLength(100);
            builder.Property(a => a.PostalCode).HasMaxLength(20);
            builder.Property(a => a.Country).IsRequired().HasMaxLength(100);
            builder.Property(a => a.IsDefault).IsRequired();

            // "list my addresses" is the main query
            // Indexes on the SAME column must have explicit, different names,
            // otherwise EF merges them into one index.
            builder.HasIndex(a => a.UserId, "IX_UserAddresses_UserId");

            // The DATABASE guarantees at most ONE default address per user,
            // even if two requests race (the code check alone cannot promise that).
            builder.HasIndex(a => a.UserId, "UX_UserAddresses_UserId_Default")
                   .IsUnique()
                   .HasFilter("[IsDefault] = 1");

            // No FK to AspNetUsers on purpose: Domain must not know ApplicationUser (same as Reviews.CustomerId).
        }
    }
}
