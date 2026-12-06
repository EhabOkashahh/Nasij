using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NasijGradProject.Infrastructure.Persistence.Write.Migrations
{
    /// <inheritdoc />
    public partial class DropLegacyCustomerMeasurements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Safety net: snapshot the legacy measurement columns before dropping them
            // so the data can be restored manually if anything looks wrong.
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS write."_CustomerMeasurementsBackup" AS
                SELECT "Id", "Chest", "Hips", "Inseam", "MeasurementsUpdatedAtUtc",
                       "ShoulderWidth", "SleeveLength", "Waist"
                FROM write."Customers";
                """);

            migrationBuilder.DropColumn(
                name: "Chest",
                schema: "write",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "Hips",
                schema: "write",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "Inseam",
                schema: "write",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "MeasurementsUpdatedAtUtc",
                schema: "write",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ShoulderWidth",
                schema: "write",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "SleeveLength",
                schema: "write",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "Waist",
                schema: "write",
                table: "Customers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Re-add the columns first so the UPDATE below has a target.
            migrationBuilder.AddColumn<decimal>(
                name: "Chest",
                schema: "write",
                table: "Customers",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Hips",
                schema: "write",
                table: "Customers",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Inseam",
                schema: "write",
                table: "Customers",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "MeasurementsUpdatedAtUtc",
                schema: "write",
                table: "Customers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ShoulderWidth",
                schema: "write",
                table: "Customers",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SleeveLength",
                schema: "write",
                table: "Customers",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Waist",
                schema: "write",
                table: "Customers",
                type: "numeric",
                nullable: true);

            // Restore every original value from the backup table that Up() created.
            // The backup uses IF NOT EXISTS so it always holds the pre-Up() snapshot.
            migrationBuilder.Sql("""
                UPDATE write."Customers" AS c
                SET "Chest"                   = b."Chest",
                    "Hips"                    = b."Hips",
                    "Inseam"                  = b."Inseam",
                    "MeasurementsUpdatedAtUtc" = b."MeasurementsUpdatedAtUtc",
                    "ShoulderWidth"           = b."ShoulderWidth",
                    "SleeveLength"            = b."SleeveLength",
                    "Waist"                   = b."Waist"
                FROM write."_CustomerMeasurementsBackup" AS b
                WHERE c."Id" = b."Id";

                -- Keep the backup in place until the caller explicitly removes it
                -- so it can be used for verification or further recovery.
                """);
        }
    }
}
