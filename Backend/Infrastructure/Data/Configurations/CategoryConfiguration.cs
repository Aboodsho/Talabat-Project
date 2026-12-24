using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Data.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");
            builder.HasKey(c => c.Id);
            builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
            builder.Property(c => c.Description).HasMaxLength(500);
            builder.Property(c => c.SortOrder).HasDefaultValue(0);
            builder.HasOne(c => c.ParentCategory).WithMany()
                .HasForeignKey(c => c.ParentCategoryId).OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(c => c.ParentCategoryId);
            builder.HasIndex(c => c.SortOrder);
            builder.HasQueryFilter(c => c.DeletedAt == null);
            builder.HasIndex(c => c.Name);
            builder.Ignore(p => p.IsDeleted);


        }
    }
}

