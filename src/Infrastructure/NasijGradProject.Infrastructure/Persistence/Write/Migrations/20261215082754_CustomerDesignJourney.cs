using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NasijGradProject.Infrastructure.Persistence.Write.Migrations
{
    /// <inheritdoc />
    public partial class CustomerDesignJourney : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Attachments",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Purpose = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Attachments_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "write",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DesignCatalogOptions",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Garment = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SubKey = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Key = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    NameEn = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    NameAr = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignCatalogOptions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DesignDrafts",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CurrentStep = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    BriefJson = table.Column<string>(type: "jsonb", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignDrafts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignDrafts_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "write",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DesignerAvailabilities",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Garment = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignerAvailabilities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignerAvailabilities_Designers_DesignerId",
                        column: x => x.DesignerId,
                        principalSchema: "write",
                        principalTable: "Designers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IdempotencyRecords",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Scope = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    StatusCode = table.Column<int>(type: "integer", nullable: false),
                    ResponseJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IdempotencyRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MeasurementProfiles",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Method = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Unit = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Garment = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Chest = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Waist = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Shoulder = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Arm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Hips = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Height = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MeasurementProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MeasurementProfiles_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "write",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JourneyRequests",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DraftId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    BriefSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    MeasurementSnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    DeadlineDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BudgetPiasters = table.Column<int>(type: "integer", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JourneyRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JourneyRequests_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "write",
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JourneyRequests_DesignDrafts_DraftId",
                        column: x => x.DraftId,
                        principalSchema: "write",
                        principalTable: "DesignDrafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttachmentReferences",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AttachmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    DraftId = table.Column<Guid>(type: "uuid", nullable: true),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentReferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttachmentReferences_Attachments_AttachmentId",
                        column: x => x.AttachmentId,
                        principalSchema: "write",
                        principalTable: "Attachments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttachmentReferences_DesignDrafts_DraftId",
                        column: x => x.DraftId,
                        principalSchema: "write",
                        principalTable: "DesignDrafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttachmentReferences_JourneyRequests_RequestId",
                        column: x => x.RequestId,
                        principalSchema: "write",
                        principalTable: "JourneyRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JourneyRequestEvents",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorRole = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ToStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JourneyRequestEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JourneyRequestEvents_JourneyRequests_RequestId",
                        column: x => x.RequestId,
                        principalSchema: "write",
                        principalTable: "JourneyRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentReferences_AttachmentId_DraftId",
                schema: "write",
                table: "AttachmentReferences",
                columns: new[] { "AttachmentId", "DraftId" },
                unique: true,
                filter: "\"DraftId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentReferences_AttachmentId_RequestId",
                schema: "write",
                table: "AttachmentReferences",
                columns: new[] { "AttachmentId", "RequestId" },
                unique: true,
                filter: "\"RequestId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentReferences_DraftId",
                schema: "write",
                table: "AttachmentReferences",
                column: "DraftId");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentReferences_RequestId",
                schema: "write",
                table: "AttachmentReferences",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_CustomerId_Purpose_Status",
                schema: "write",
                table: "Attachments",
                columns: new[] { "CustomerId", "Purpose", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignCatalogOptions_Garment_Category_SubKey_Key",
                schema: "write",
                table: "DesignCatalogOptions",
                columns: new[] { "Garment", "Category", "SubKey", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesignDrafts_CustomerId_Status",
                schema: "write",
                table: "DesignDrafts",
                columns: new[] { "CustomerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignerAvailabilities_DesignerId_Garment",
                schema: "write",
                table: "DesignerAvailabilities",
                columns: new[] { "DesignerId", "Garment" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IdempotencyRecords_CustomerId_Scope_Key",
                schema: "write",
                table: "IdempotencyRecords",
                columns: new[] { "CustomerId", "Scope", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JourneyRequestEvents_RequestId_CreatedAtUtc",
                schema: "write",
                table: "JourneyRequestEvents",
                columns: new[] { "RequestId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_JourneyRequests_CustomerId_Status",
                schema: "write",
                table: "JourneyRequests",
                columns: new[] { "CustomerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_JourneyRequests_DesignerId_Status",
                schema: "write",
                table: "JourneyRequests",
                columns: new[] { "DesignerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_JourneyRequests_DraftId",
                schema: "write",
                table: "JourneyRequests",
                column: "DraftId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MeasurementProfiles_CustomerId",
                schema: "write",
                table: "MeasurementProfiles",
                column: "CustomerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttachmentReferences",
                schema: "write");

            migrationBuilder.DropTable(
                name: "DesignCatalogOptions",
                schema: "write");

            migrationBuilder.DropTable(
                name: "DesignerAvailabilities",
                schema: "write");

            migrationBuilder.DropTable(
                name: "IdempotencyRecords",
                schema: "write");

            migrationBuilder.DropTable(
                name: "JourneyRequestEvents",
                schema: "write");

            migrationBuilder.DropTable(
                name: "MeasurementProfiles",
                schema: "write");

            migrationBuilder.DropTable(
                name: "Attachments",
                schema: "write");

            migrationBuilder.DropTable(
                name: "JourneyRequests",
                schema: "write");

            migrationBuilder.DropTable(
                name: "DesignDrafts",
                schema: "write");
        }
    }
}
