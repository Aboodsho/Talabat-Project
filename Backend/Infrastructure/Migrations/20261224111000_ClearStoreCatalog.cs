using Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261224111000_ClearStoreCatalog")]
public partial class ClearStoreCatalog : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [Products]
            SET [IsActive] = 0,
                [DeletedAt] = SYSUTCDATETIME()
            WHERE [DeletedAt] IS NULL;

            UPDATE [Categories]
            SET [DeletedAt] = SYSUTCDATETIME()
            WHERE [DeletedAt] IS NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // The migration preserves historical rows but intentionally does not
        // restore a catalog automatically when rolled back.
    }
}
