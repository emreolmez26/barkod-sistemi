using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebPos.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiBarcodeInfrastructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_Barcode",
                table: "Products");

            migrationBuilder.AddColumn<string>(
                name: "ScannedBarcode",
                table: "StockMovements",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitMultiplier",
                table: "StockMovements",
                type: "TEXT",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScannedBarcode",
                table: "SaleItems",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitMultiplier",
                table: "SaleItems",
                type: "TEXT",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EnteredQuantity",
                table: "PurchaseItems",
                type: "TEXT",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ScannedBarcode",
                table: "PurchaseItems",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitMultiplier",
                table: "PurchaseItems",
                type: "TEXT",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BarcodeType",
                table: "ProductOnboardingEntries",
                type: "TEXT",
                maxLength: 40,
                nullable: false,
                defaultValue: "Retail");

            migrationBuilder.AddColumn<decimal>(
                name: "UnitMultiplier",
                table: "ProductOnboardingEntries",
                type: "TEXT",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: true),
                    EventType = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    EntityType = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    EntityId = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Details = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ProductBarcodes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    Barcode = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    BarcodeType = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    UnitMultiplier = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                    IsPrimary = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductBarcodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductBarcodes_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO ProductBarcodes
                    (ProductId, Barcode, BarcodeType, UnitMultiplier, IsPrimary, IsActive, Description, CreatedAt, UpdatedAt)
                SELECT
                    Id, UPPER(REPLACE(TRIM(Barcode), ' ', '')), 'Retail', 1, 1, 1,
                    'Product.Barcode migration', CreatedAt, UpdatedAt
                FROM Products
                WHERE Barcode IS NOT NULL AND TRIM(Barcode) <> '';

                UPDATE Products
                SET Barcode = UPPER(REPLACE(TRIM(Barcode), ' ', ''))
                WHERE Barcode IS NOT NULL AND TRIM(Barcode) <> '';

                UPDATE PurchaseItems
                SET EnteredQuantity = Quantity, UnitMultiplier = 1
                WHERE EnteredQuantity = 0;

                UPDATE ProductOnboardingEntries
                SET UnitMultiplier = 1, BarcodeType = 'Retail'
                WHERE UnitMultiplier <= 0 OR BarcodeType = '';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Products_Barcode",
                table: "Products",
                column: "Barcode");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityType_EntityId_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EventType_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "EventType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductBarcodes_Barcode",
                table: "ProductBarcodes",
                column: "Barcode",
                unique: true,
                filter: "\"IsActive\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ProductBarcodes_ProductId_IsPrimary",
                table: "ProductBarcodes",
                columns: new[] { "ProductId", "IsPrimary" },
                unique: true,
                filter: "\"IsPrimary\" = 1 AND \"IsActive\" = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "ProductBarcodes");

            migrationBuilder.DropIndex(
                name: "IX_Products_Barcode",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ScannedBarcode",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "UnitMultiplier",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "ScannedBarcode",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "UnitMultiplier",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "EnteredQuantity",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "ScannedBarcode",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "UnitMultiplier",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "BarcodeType",
                table: "ProductOnboardingEntries");

            migrationBuilder.DropColumn(
                name: "UnitMultiplier",
                table: "ProductOnboardingEntries");

            migrationBuilder.CreateIndex(
                name: "IX_Products_Barcode",
                table: "Products",
                column: "Barcode",
                unique: true);
        }
    }
}
