using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NasijGradProject.Infrastructure.Persistence.Write.Migrations
{
    /// <summary>
    /// Catch-up migration for schema that exists in the live database but was added by
    /// migrations that are not present in this repository:
    /// AddCustomerPersonalLocation, AddCustomerBodyMeasurements and
    /// AddCustomerDefaultDeliveryAddress.
    ///
    /// The statements are idempotent so they apply cleanly to both the drifted live
    /// database (where the objects already exist) and a fresh database rebuilt from
    /// this repository.
    /// </summary>
    public partial class CatchUpCustomerProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_schema = 'write' AND table_name = 'Customers' AND column_name = 'CustomerType')
                    AND NOT EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_schema = 'write' AND table_name = 'Customers' AND column_name = 'Type') THEN
                        ALTER TABLE write."Customers" RENAME COLUMN "CustomerType" TO "Type";
                    END IF;
                END $$;

                ALTER TABLE write."Customers"
                    ADD COLUMN IF NOT EXISTS "City" character varying(100) NULL,
                    ADD COLUMN IF NOT EXISTS "Country" character varying(100) NULL,
                    ADD COLUMN IF NOT EXISTS "Chest" numeric NULL,
                    ADD COLUMN IF NOT EXISTS "Hips" numeric NULL,
                    ADD COLUMN IF NOT EXISTS "Inseam" numeric NULL,
                    ADD COLUMN IF NOT EXISTS "Waist" numeric NULL,
                    ADD COLUMN IF NOT EXISTS "ShoulderWidth" numeric NULL,
                    ADD COLUMN IF NOT EXISTS "SleeveLength" numeric NULL,
                    ADD COLUMN IF NOT EXISTS "MeasurementsUpdatedAtUtc" timestamp with time zone NULL;

                CREATE TABLE IF NOT EXISTS write."CustomerDeliveryAddresses" (
                    "Id" uuid NOT NULL,
                    "CustomerUserId" uuid NOT NULL,
                    "RecipientName" character varying(200) NOT NULL,
                    "Line1" character varying(300) NOT NULL,
                    "Line2" character varying(300) NULL,
                    "City" character varying(100) NOT NULL,
                    "Region" character varying(100) NULL,
                    "PostalCode" character varying(30) NULL,
                    "CountryCode" character varying(10) NOT NULL,
                    "IsDefault" boolean NOT NULL,
                    "CreatedAtUtc" timestamp with time zone NOT NULL,
                    "UpdatedAtUtc" timestamp with time zone NULL,
                    CONSTRAINT "PK_CustomerDeliveryAddresses" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_CustomerDeliveryAddresses_Customers_CustomerUserId"
                        FOREIGN KEY ("CustomerUserId") REFERENCES write."Customers" ("Id") ON DELETE CASCADE
                );

                CREATE UNIQUE INDEX IF NOT EXISTS "IX_CustomerDeliveryAddresses_CustomerUserId"
                    ON write."CustomerDeliveryAddresses" ("CustomerUserId");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS write."CustomerDeliveryAddresses";

                ALTER TABLE write."Customers"
                    DROP COLUMN IF EXISTS "City",
                    DROP COLUMN IF EXISTS "Country",
                    DROP COLUMN IF EXISTS "Chest",
                    DROP COLUMN IF EXISTS "Hips",
                    DROP COLUMN IF EXISTS "Inseam",
                    DROP COLUMN IF EXISTS "Waist",
                    DROP COLUMN IF EXISTS "ShoulderWidth",
                    DROP COLUMN IF EXISTS "SleeveLength",
                    DROP COLUMN IF EXISTS "MeasurementsUpdatedAtUtc";

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_schema = 'write' AND table_name = 'Customers' AND column_name = 'Type')
                    AND NOT EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_schema = 'write' AND table_name = 'Customers' AND column_name = 'CustomerType') THEN
                        ALTER TABLE write."Customers" RENAME COLUMN "Type" TO "CustomerType";
                    END IF;
                END $$;
                """);
        }
    }
}
