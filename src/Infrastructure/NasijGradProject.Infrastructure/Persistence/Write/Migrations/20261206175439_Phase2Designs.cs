using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NasijGradProject.Infrastructure.Persistence.Write.Migrations
{
    /// <inheritdoc />
    public partial class Phase2Designs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Designs",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CurrentRevisionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Designs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DesignRevisions",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    SpecJson = table.Column<string>(type: "jsonb", nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Instruction = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    EngineUsed = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FrontPngUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    FrontSvgUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    BackPngUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    BackSvgUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    FrontEditorialFlatUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    BackEditorialFlatUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignRevisions_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "write",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FabricEstimates",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    NetMeters = table.Column<double>(type: "double precision", nullable: false),
                    WastagePercent = table.Column<double>(type: "double precision", nullable: false),
                    TotalMeters = table.Column<double>(type: "double precision", nullable: false),
                    EstimatedWeightG = table.Column<double>(type: "double precision", nullable: false),
                    FabricWidthCm = table.Column<double>(type: "double precision", nullable: true),
                    FabricGsm = table.Column<double>(type: "double precision", nullable: true),
                    ResponseJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FabricEstimates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FabricEstimates_DesignRevisions_DesignRevisionId",
                        column: x => x.DesignRevisionId,
                        principalSchema: "write",
                        principalTable: "DesignRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TechPacks",
                schema: "write",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignRevisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    StyleId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    HtmlUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    PdfUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    SvgUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    ImageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    ResponseJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TechPacks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TechPacks_DesignRevisions_DesignRevisionId",
                        column: x => x.DesignRevisionId,
                        principalSchema: "write",
                        principalTable: "DesignRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DesignRevisions_DesignId_RevisionNumber",
                schema: "write",
                table: "DesignRevisions",
                columns: new[] { "DesignId", "RevisionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Designs_DesignerId",
                schema: "write",
                table: "Designs",
                column: "DesignerId");

            migrationBuilder.CreateIndex(
                name: "IX_Designs_DesignerId_Status",
                schema: "write",
                table: "Designs",
                columns: new[] { "DesignerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_FabricEstimates_DesignRevisionId",
                schema: "write",
                table: "FabricEstimates",
                column: "DesignRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_TechPacks_DesignRevisionId",
                schema: "write",
                table: "TechPacks",
                column: "DesignRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_TechPacks_StyleId",
                schema: "write",
                table: "TechPacks",
                column: "StyleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FabricEstimates",
                schema: "write");

            migrationBuilder.DropTable(
                name: "TechPacks",
                schema: "write");

            migrationBuilder.DropTable(
                name: "DesignRevisions",
                schema: "write");

            migrationBuilder.DropTable(
                name: "Designs",
                schema: "write");
        }
    }
}
