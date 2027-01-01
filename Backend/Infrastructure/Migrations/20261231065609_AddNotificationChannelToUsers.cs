using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationChannelToUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH(N'dbo.AspNetUsers', N'NotificationChannel') IS NULL
                BEGIN
                    ALTER TABLE [dbo].[AspNetUsers]
                    ADD [NotificationChannel] int NOT NULL
                        CONSTRAINT [DF_AspNetUsers_NotificationChannel] DEFAULT (0);
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH(N'dbo.AspNetUsers', N'NotificationChannel') IS NOT NULL
                    ALTER TABLE [dbo].[AspNetUsers] DROP COLUMN [NotificationChannel];
                """);
        }
    }
}
