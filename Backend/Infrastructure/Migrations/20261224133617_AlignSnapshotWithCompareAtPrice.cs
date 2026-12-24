using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AlignSnapshotWithCompareAtPrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AddCompareAtPrice is already represented by the preceding migration.
            // This migration records the current model in the snapshot without
            // trying to add the same column a second time.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The preceding AddCompareAtPrice migration owns this column.
        }
    }
}
