using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingOrderTrackingColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH(N'dbo.Orders', N'Carrier') IS NULL
                    ALTER TABLE [dbo].[Orders] ADD [Carrier] nvarchar(50) NULL;

                IF COL_LENGTH(N'dbo.Orders', N'TrackingNumber') IS NULL
                    ALTER TABLE [dbo].[Orders] ADD [TrackingNumber] nvarchar(100) NULL;

                IF OBJECT_ID(N'dbo.OrderStatusHistory', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[OrderStatusHistory]
                    (
                        [Id] uniqueidentifier NOT NULL,
                        [ChangedAtUtc] datetime2 NOT NULL,
                        [CreatedAt] datetime2 NOT NULL,
                        [Note] nvarchar(max) NULL,
                        [OrderId] uniqueidentifier NOT NULL,
                        [Status] nvarchar(30) NOT NULL,
                        [UpdatedAt] datetime2 NULL,
                        CONSTRAINT [PK_OrderStatusHistory] PRIMARY KEY ([Id]),
                        CONSTRAINT [FK_OrderStatusHistory_Orders_OrderId]
                            FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([Id]) ON DELETE CASCADE
                    );
                END;

                IF OBJECT_ID(N'dbo.OrderStatusHistory', N'U') IS NOT NULL
                   AND NOT EXISTS
                   (
                       SELECT 1 FROM sys.indexes
                       WHERE [name] = N'IX_OrderStatusHistory_OrderId'
                         AND [object_id] = OBJECT_ID(N'dbo.OrderStatusHistory')
                   )
                    CREATE INDEX [IX_OrderStatusHistory_OrderId]
                        ON [dbo].[OrderStatusHistory] ([OrderId]);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'dbo.OrderStatusHistory', N'U') IS NOT NULL
                    DROP TABLE [dbo].[OrderStatusHistory];

                IF COL_LENGTH(N'dbo.Orders', N'Carrier') IS NOT NULL
                    ALTER TABLE [dbo].[Orders] DROP COLUMN [Carrier];

                IF COL_LENGTH(N'dbo.Orders', N'TrackingNumber') IS NOT NULL
                    ALTER TABLE [dbo].[Orders] DROP COLUMN [TrackingNumber];
                """);
        }
    }
}
