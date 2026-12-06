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
        }
    }
}
