using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NasijGradProject.Infrastructure.Persistence.Write.Migrations
{
    /// <inheritdoc />
    public partial class ErdSchemaAlignment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FactoryName",
                schema: "write",
                table: "Factories",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "ExperienceYears",
                schema: "write",
                table: "Designers",
                newName: "Experience");

            migrationBuilder.AddColumn<string>(
                name: "ContactInformation",
                schema: "write",
                table: "Factories",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Location",
                schema: "write",
                table: "Factories",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestId",
                schema: "write",
                table: "Designs",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                schema: "write",
                table: "Designs",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "DesignFiles",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FilePath = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignFiles_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "write",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DesignRequests",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ProductCategory = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Budget = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignRequests_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "write",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DesignReviews",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewType = table.Column<int>(type: "integer", nullable: false),
                    Decision = table.Column<int>(type: "integer", nullable: false),
                    Comments = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RequestedChanges = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignReviews_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "write",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ManufacturingCapabilities",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FactoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturingCapabilities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ManufacturingCapabilities_Factories_FactoryId",
                        column: x => x.FactoryId,
                        principalSchema: "write",
                        principalTable: "Factories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Materials",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Composition = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Color = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Supplier = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Availability = table.Column<int>(type: "integer", nullable: false),
                    PhysicalProperties = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Materials", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Measurements",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Height = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Weight = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Chest = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Waist = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Hip = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    ShoulderWidth = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Inseam = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    SleeveLength = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Measurements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Measurements_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "write",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OrderDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpectedDeliveryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Orders_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "write",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PortfolioItems",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    FilePath = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PortfolioItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PortfolioItems_Designers_DesignerId",
                        column: x => x.DesignerId,
                        principalSchema: "write",
                        principalTable: "Designers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DesignMaterials",
                schema: "write",
                columns: table => new
                {
                    DesignId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignMaterials", x => new { x.DesignId, x.MaterialId });
                    table.ForeignKey(
                        name: "FK_DesignMaterials_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "write",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DesignMaterials_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "write",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Quotations",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    FactoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    LeadTime = table.Column<int>(type: "integer", nullable: false),
                    EstimatedDeliveryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quotations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Quotations_Factories_FactoryId",
                        column: x => x.FactoryId,
                        principalSchema: "write",
                        principalTable: "Factories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Quotations_Orders_OrderId",
                        column: x => x.OrderId,
                        principalSchema: "write",
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuotationMaterials",
                schema: "write",
                columns: table => new
                {
                    QuotationId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotationMaterials", x => new { x.QuotationId, x.MaterialId });
                    table.ForeignKey(
                        name: "FK_QuotationMaterials_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalSchema: "write",
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuotationMaterials_Quotations_QuotationId",
                        column: x => x.QuotationId,
                        principalSchema: "write",
                        principalTable: "Quotations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Designs_RequestId",
                schema: "write",
                table: "Designs",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_DesignFiles_DesignId",
                schema: "write",
                table: "DesignFiles",
                column: "DesignId");

            migrationBuilder.CreateIndex(
                name: "IX_DesignMaterials_MaterialId",
                schema: "write",
                table: "DesignMaterials",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_DesignRequests_CustomerId",
                schema: "write",
                table: "DesignRequests",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_DesignReviews_DesignId",
                schema: "write",
                table: "DesignReviews",
                column: "DesignId");

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturingCapabilities_FactoryId",
                schema: "write",
                table: "ManufacturingCapabilities",
                column: "FactoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Materials_Name",
                schema: "write",
                table: "Materials",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Measurements_CustomerId",
                schema: "write",
                table: "Measurements",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CustomerId",
                schema: "write",
                table: "Orders",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_OrderDate",
                schema: "write",
                table: "Orders",
                column: "OrderDate");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioItems_DesignerId",
                schema: "write",
                table: "PortfolioItems",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_PortfolioItems_ItemNumber",
                schema: "write",
                table: "PortfolioItems",
                column: "ItemNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuotationMaterials_MaterialId",
                schema: "write",
                table: "QuotationMaterials",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_FactoryId",
                schema: "write",
                table: "Quotations",
                column: "FactoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_OrderId",
                schema: "write",
                table: "Quotations",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_Status",
                schema: "write",
                table: "Quotations",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_Designs_DesignRequests_RequestId",
                schema: "write",
                table: "Designs",
                column: "RequestId",
                principalSchema: "write",
                principalTable: "DesignRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Designs_Designers_DesignerId",
                schema: "write",
                table: "Designs",
                column: "DesignerId",
                principalSchema: "write",
                principalTable: "Designers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Data backfill: move the legacy per-customer body measurements into the
            // new Measurements table before the legacy columns are dropped.
            migrationBuilder.Sql("""
                INSERT INTO write."Measurements"
                    ("Id", "CustomerId", "Label", "Height", "Weight", "Chest", "Waist", "Hip",
                     "ShoulderWidth", "Inseam", "SleeveLength", "Unit", "CreatedAtUtc", "UpdatedAtUtc")
                SELECT gen_random_uuid(), c."Id", 'Default', NULL, NULL,
                       c."Chest", c."Waist", c."Hips", c."ShoulderWidth", c."Inseam", c."SleeveLength",
                       'cm', now(), c."MeasurementsUpdatedAtUtc"
                FROM write."Customers" c
                WHERE (c."Chest" IS NOT NULL OR c."Waist" IS NOT NULL OR c."Hips" IS NOT NULL
                       OR c."ShoulderWidth" IS NOT NULL OR c."Inseam" IS NOT NULL
                       OR c."SleeveLength" IS NOT NULL OR c."MeasurementsUpdatedAtUtc" IS NOT NULL)
                  AND NOT EXISTS (
                      SELECT 1 FROM write."Measurements" m
                      WHERE m."CustomerId" = c."Id" AND m."Label" = 'Default');

                UPDATE write."Factories" AS f
                SET "Location" = COALESCE(
                        NULLIF(f."Location", ''),
                        NULLIF(concat_ws(', ', NULLIF(f."City", ''), NULLIF(f."Country", '')), '')),
                    "ContactInformation" = COALESCE(
                        NULLIF(f."ContactInformation", ''),
                        NULLIF(u."Email", ''))
                FROM write."UserAccounts" AS u
                WHERE u."Id" = f."Id";

                UPDATE write."Designs"
                SET "Version" = 1
                WHERE "Version" IS NULL OR "Version" = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Designs_DesignRequests_RequestId",
                schema: "write",
                table: "Designs");

            migrationBuilder.DropForeignKey(
                name: "FK_Designs_Designers_DesignerId",
                schema: "write",
                table: "Designs");

            migrationBuilder.DropTable(
                name: "DesignFiles",
                schema: "write");

            migrationBuilder.DropTable(
                name: "DesignMaterials",
                schema: "write");

            migrationBuilder.DropTable(
                name: "DesignRequests",
                schema: "write");

            migrationBuilder.DropTable(
                name: "DesignReviews",
                schema: "write");

            migrationBuilder.DropTable(
                name: "ManufacturingCapabilities",
                schema: "write");

            // Before dropping Measurements, write the 'Default' label rows back to
            // the legacy customer columns so a subsequent Down() on CatchUp can still
            // see the data.  Only the first 'Default' row per customer is used.
            migrationBuilder.Sql("""
                UPDATE write."Customers" AS c
                SET "Chest"         = m."Chest",
                    "Hips"          = m."Hip",
                    "Waist"         = m."Waist",
                    "ShoulderWidth" = m."ShoulderWidth",
                    "Inseam"        = m."Inseam",
                    "SleeveLength"  = m."SleeveLength",
                    "MeasurementsUpdatedAtUtc" = m."UpdatedAtUtc"
                FROM (
                    SELECT DISTINCT ON ("CustomerId")
                           "CustomerId", "Chest", "Hip", "Waist", "ShoulderWidth",
                           "Inseam", "SleeveLength", "UpdatedAtUtc"
                    FROM write."Measurements"
                    WHERE "Label" = 'Default'
                    ORDER BY "CustomerId", "CreatedAtUtc"
                ) AS m
                WHERE c."Id" = m."CustomerId";
                """);

            migrationBuilder.DropTable(
                name: "Measurements",
                schema: "write");

            migrationBuilder.DropTable(
                name: "PortfolioItems",
                schema: "write");

            migrationBuilder.DropTable(
                name: "QuotationMaterials",
                schema: "write");

            migrationBuilder.DropTable(
                name: "Materials",
                schema: "write");

            migrationBuilder.DropTable(
                name: "Quotations",
                schema: "write");

            migrationBuilder.DropTable(
                name: "Orders",
                schema: "write");

            migrationBuilder.DropIndex(
                name: "IX_Designs_RequestId",
                schema: "write",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "ContactInformation",
                schema: "write",
                table: "Factories");

            migrationBuilder.DropColumn(
                name: "Location",
                schema: "write",
                table: "Factories");

            migrationBuilder.DropColumn(
                name: "RequestId",
                schema: "write",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "write",
                table: "Designs");

            migrationBuilder.RenameColumn(
                name: "Name",
                schema: "write",
                table: "Factories",
                newName: "FactoryName");

            migrationBuilder.RenameColumn(
                name: "Experience",
                schema: "write",
                table: "Designers",
                newName: "ExperienceYears");
        }
    }
}
