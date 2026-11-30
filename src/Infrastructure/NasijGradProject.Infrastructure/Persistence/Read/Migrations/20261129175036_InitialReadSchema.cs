using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NasijGradProject.Infrastructure.Persistence.Read.Migrations
{
    /// <inheritdoc />
    public partial class InitialReadSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "read");

            migrationBuilder.CreateTable(
                name: "UserSummaries",
                schema: "read",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PhoneNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccountStatus = table.Column<int>(type: "integer", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    LastLoginAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CustomerType = table.Column<int>(type: "integer", nullable: true),
                    Preferences = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Specialization = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Bio = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ExperienceYears = table.Column<int>(type: "integer", nullable: true),
                    FactoryName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Country = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ProductionCapacityPerMonth = table.Column<int>(type: "integer", nullable: true),
                    AdminRole = table.Column<int>(type: "integer", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSummaries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserSummaries_Email",
                schema: "read",
                table: "UserSummaries",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_UserSummaries_Role",
                schema: "read",
                table: "UserSummaries",
                column: "Role");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSummaries",
                schema: "read");
        }
    }
}
