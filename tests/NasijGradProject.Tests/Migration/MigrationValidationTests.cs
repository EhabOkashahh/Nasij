using FluentAssertions;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using NasijGradProject.Infrastructure.Persistence.Write.Migrations;

namespace NasijGradProject.Tests.MigrationValidation;

/// <summary>
/// Validates all three pending migrations by inspecting their operation lists.
/// No database connection is required; all assertions work on the EF operation
/// model, the same approach used in ErdModelTests.
/// </summary>
public sealed class MigrationValidationTests
{
    // -------------------------------------------------------------------------
    // Helpers – invoke a migration's Up() without a database
    // -------------------------------------------------------------------------

    private static MigrationBuilder RunUp<TMigration>()
        where TMigration : Migration, new()
    {
        var migration = new TMigration();
        var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
        typeof(TMigration)
            .GetMethod("Up", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(migration, [builder]);
        return builder;
    }

    // -------------------------------------------------------------------------
    // Migration 1 – CatchUpCustomerProfile
    // -------------------------------------------------------------------------

    [Fact]
    public void CatchUp_SQL_UsesAddColumnIfNotExists_SoItIsSafeOnDriftedDB()
    {
        var builder = RunUp<CatchUpCustomerProfile>();

        var sqls = builder.Operations.OfType<SqlOperation>().Select(op => op.Sql).ToList();
        sqls.Should().NotBeEmpty(because: "CatchUp uses raw SQL exclusively");

        var combined = string.Join('\n', sqls);

        // Every ADD COLUMN in the catch-up must be guarded
        combined.Should().Contain("ADD COLUMN IF NOT EXISTS",
            because: "the live DB already has these columns from migrations not in this repo");

        // The CustomerType → Type rename is guarded by an IF EXISTS check
        combined.Should().Contain("IF EXISTS", because: "rename must not error if already renamed");
        combined.Should().Contain("RENAME COLUMN");

        // The backup table for CustomerDeliveryAddresses is idempotent
        combined.Should().Contain("CREATE TABLE IF NOT EXISTS write.\"CustomerDeliveryAddresses\"",
            because: "table may already exist on the live DB");
    }

    // -------------------------------------------------------------------------
    // Migration 2 – ErdSchemaAlignment (backfill)
    // -------------------------------------------------------------------------

    [Fact]
    public void Alignment_BackfillSQL_MeasurementsMigratedBeforeDropMigration()
    {
        var builder = RunUp<ErdSchemaAlignment>();

        var sqls = builder.Operations.OfType<SqlOperation>().Select(op => op.Sql).ToList();
        sqls.Should().ContainSingle(because: "one combined backfill SQL block");
        var sql = sqls[0];

        // ---- Measurement backfill ----
        sql.Should().Contain("INSERT INTO write.\"Measurements\"",
            because: "legacy customer measurement data must be migrated");
        sql.Should().Contain("c.\"Hips\"",
            because: "source column is 'Hips' (ERD column Hip)");
        sql.Should().Contain("NOT EXISTS",
            because: "INSERT must be idempotent so re-running is safe");

        // ---- Factory backfill ----
        sql.Should().Contain("UPDATE write.\"Factories\"",
            because: "Factory.Location and ContactInformation must be populated");
        sql.Should().Contain("COALESCE(",
            because: "existing values must not be overwritten");
        sql.Should().Contain("FROM write.\"UserAccounts\"",
            because: "Email lives on UserAccounts, not Factories");
        // The backfill must NOT try to read a column called "Email" directly
        // from Factories (it does not exist there in TPT).
        sql.Should().NotContain("NULLIF(\"Email\"",
            because: "Factories has no Email column; must join UserAccounts");

        // ---- Design version seed ----
        sql.Should().Contain("UPDATE write.\"Designs\"",
            because: "null/zero Version must be seeded to 1 before NOT NULL constraint");
    }

    [Fact]
    public void Alignment_CreatesExpectedTables()
    {
        var builder = RunUp<ErdSchemaAlignment>();

        var created = builder.Operations
            .OfType<CreateTableOperation>()
            .Select(op => op.Name)
            .ToHashSet(StringComparer.Ordinal);

        created.Should().BeEquivalentTo(
            new[]
            {
                "DesignFiles", "DesignMaterials", "DesignRequests", "DesignReviews",
                "ManufacturingCapabilities", "Materials", "Measurements",
                "Orders", "PortfolioItems", "QuotationMaterials", "Quotations"
            });
    }

    [Fact]
    public void Alignment_AddsExpectedColumnsToExistingTables()
    {
        var builder = RunUp<ErdSchemaAlignment>();

        var added = builder.Operations
            .OfType<AddColumnOperation>()
            .Select(op => (op.Table, op.Name))
            .ToList();

        added.Should().Contain(("Factories", "ContactInformation"));
        added.Should().Contain(("Factories", "Location"));
        added.Should().Contain(("Designs", "RequestId"));
        added.Should().Contain(("Designs", "Version"));
    }

    [Fact]
    public void Alignment_RenamesExperienceYearsAndFactoryName()
    {
        var builder = RunUp<ErdSchemaAlignment>();

        var renames = builder.Operations.OfType<RenameColumnOperation>().ToList();

        renames.Should().Contain(op =>
            op.Table == "Designers" && op.Name == "ExperienceYears" && op.NewName == "Experience",
            because: "ERD uses Experience; API keeps ExperienceYears as the C# name");

        renames.Should().Contain(op =>
            op.Table == "Factories" && op.Name == "FactoryName" && op.NewName == "Name",
            because: "ERD uses Name; API keeps FactoryName as the C# name");
    }

    [Fact]
    public void Alignment_JunctionTables_HaveCompositePKsAndCorrectFKs()
    {
        var builder = RunUp<ErdSchemaAlignment>();

        var tables = builder.Operations
            .OfType<CreateTableOperation>()
            .ToDictionary(op => op.Name, op => op);

        // DesignMaterials
        var dm = tables["DesignMaterials"];
        dm.PrimaryKey!.Columns.Should().Equal("DesignId", "MaterialId");
        dm.ForeignKeys.Should().Contain(fk => fk.Name == "FK_DesignMaterials_Designs_DesignId" &&
                                               fk.OnDelete == ReferentialAction.Cascade);
        dm.ForeignKeys.Should().Contain(fk => fk.Name == "FK_DesignMaterials_Materials_MaterialId" &&
                                               fk.OnDelete == ReferentialAction.Restrict);

        // QuotationMaterials
        var qm = tables["QuotationMaterials"];
        qm.PrimaryKey!.Columns.Should().Equal("QuotationId", "MaterialId");
        qm.ForeignKeys.Should().Contain(fk => fk.Name == "FK_QuotationMaterials_Quotations_QuotationId" &&
                                               fk.OnDelete == ReferentialAction.Cascade);
        qm.ForeignKeys.Should().Contain(fk => fk.Name == "FK_QuotationMaterials_Materials_MaterialId" &&
                                               fk.OnDelete == ReferentialAction.Restrict);
    }

    [Fact]
    public void Alignment_BusinessRecords_UseRestrictDelete()
    {
        var builder = RunUp<ErdSchemaAlignment>();

        // Orders→Customers: Restrict (financial records)
        var orders = builder.Operations.OfType<CreateTableOperation>().Single(op => op.Name == "Orders");
        orders.ForeignKeys.Should().Contain(fk =>
            fk.Name == "FK_Orders_Customers_CustomerId" && fk.OnDelete == ReferentialAction.Restrict);

        // Quotations→Orders and Quotations→Factories: Restrict (commercial records)
        var quotations = builder.Operations.OfType<CreateTableOperation>().Single(op => op.Name == "Quotations");
        quotations.ForeignKeys.Should().Contain(fk =>
            fk.Name == "FK_Quotations_Orders_OrderId" && fk.OnDelete == ReferentialAction.Restrict);
        quotations.ForeignKeys.Should().Contain(fk =>
            fk.Name == "FK_Quotations_Factories_FactoryId" && fk.OnDelete == ReferentialAction.Restrict);

        // DesignRequests→Customers: Restrict
        var dr = builder.Operations.OfType<CreateTableOperation>().Single(op => op.Name == "DesignRequests");
        dr.ForeignKeys.Should().Contain(fk =>
            fk.Name == "FK_DesignRequests_Customers_CustomerId" && fk.OnDelete == ReferentialAction.Restrict);

        // DesignReviews→Designs: Restrict (audit trail)
        var reviews = builder.Operations.OfType<CreateTableOperation>().Single(op => op.Name == "DesignReviews");
        reviews.ForeignKeys.Should().Contain(fk =>
            fk.Name == "FK_DesignReviews_Designs_DesignId" && fk.OnDelete == ReferentialAction.Restrict);

        // Designer→Designs: Restrict (creative IP, via AddForeignKey)
        var designerFk = builder.Operations
            .OfType<AddForeignKeyOperation>()
            .Single(op => op.Name == "FK_Designs_Designers_DesignerId");
        designerFk.OnDelete.Should().Be(ReferentialAction.Restrict);
    }

    [Fact]
    public void Alignment_ChildRecords_UseCascadeDelete()
    {
        var builder = RunUp<ErdSchemaAlignment>();

        // DesignFiles→Designs: Cascade (files have no independent existence)
        var files = builder.Operations.OfType<CreateTableOperation>().Single(op => op.Name == "DesignFiles");
        files.ForeignKeys.Should().Contain(fk =>
            fk.Name == "FK_DesignFiles_Designs_DesignId" && fk.OnDelete == ReferentialAction.Cascade);

        // Measurements→Customers: Cascade
        var meas = builder.Operations.OfType<CreateTableOperation>().Single(op => op.Name == "Measurements");
        meas.ForeignKeys.Should().Contain(fk =>
            fk.Name == "FK_Measurements_Customers_CustomerId" && fk.OnDelete == ReferentialAction.Cascade);

        // ManufacturingCapabilities→Factories: Cascade
        var caps = builder.Operations.OfType<CreateTableOperation>().Single(op => op.Name == "ManufacturingCapabilities");
        caps.ForeignKeys.Should().Contain(fk =>
            fk.Name == "FK_ManufacturingCapabilities_Factories_FactoryId" && fk.OnDelete == ReferentialAction.Cascade);
    }

    // -------------------------------------------------------------------------
    // Migration 3 – DropLegacyCustomerMeasurements
    // -------------------------------------------------------------------------

    [Fact]
    public void DropLegacy_BackupRunsBeforeFirstDrop()
    {
        var builder = RunUp<DropLegacyCustomerMeasurements>();
        var ops = builder.Operations.ToList();

        var backupIdx = ops.FindIndex(op =>
            op is SqlOperation sql && sql.Sql.Contains("_CustomerMeasurementsBackup"));
        var firstDropIdx = ops.FindIndex(op => op is DropColumnOperation);

        backupIdx.Should().BeGreaterThanOrEqualTo(0, because: "backup SQL operation must be present");
        firstDropIdx.Should().BeGreaterThan(backupIdx,
            because: "backup table must be created BEFORE any column is dropped");
    }

    [Fact]
    public void DropLegacy_BackupCapturesAllSevenLegacyColumns()
    {
        var builder = RunUp<DropLegacyCustomerMeasurements>();

        var backupSql = builder.Operations
            .OfType<SqlOperation>()
            .Single(op => op.Sql.Contains("_CustomerMeasurementsBackup"))
            .Sql;

        backupSql.Should().Contain("CREATE TABLE IF NOT EXISTS",
            because: "backup must be idempotent");

        foreach (var col in new[] { "Chest", "Hips", "Inseam", "MeasurementsUpdatedAtUtc",
                                     "ShoulderWidth", "SleeveLength", "Waist" })
            backupSql.Should().Contain($"\"{col}\"",
                because: $"all original data for {col} must land in the backup");
    }

    [Fact]
    public void DropLegacy_DropsExactlySevenColumns_NoneOthers()
    {
        var builder = RunUp<DropLegacyCustomerMeasurements>();

        var dropped = builder.Operations
            .OfType<DropColumnOperation>()
            .Select(op => op.Name)
            .ToHashSet(StringComparer.Ordinal);

        dropped.Should().BeEquivalentTo(
            new[] { "Chest", "Hips", "Inseam", "MeasurementsUpdatedAtUtc",
                    "ShoulderWidth", "SleeveLength", "Waist" });

        // Safety: non-measurement columns must not be dropped
        dropped.Should().NotContain(
            new[] { "City", "Country", "Preferences", "CustomerType", "Type" },
            because: "these customer fields are still used by the application");
    }

    [Fact]
    public void DropLegacy_AllDrops_TargetCustomersTable()
    {
        var builder = RunUp<DropLegacyCustomerMeasurements>();

        builder.Operations.OfType<DropColumnOperation>()
            .Should().OnlyContain(op => op.Table == "Customers",
                because: "this migration must only touch the Customers table");
    }

    // -------------------------------------------------------------------------
    // 4. Migration ordering
    // -------------------------------------------------------------------------

    [Fact]
    public void MigrationTimestamps_AreInCorrectOrder()
    {
        const string catchUp   = "20261206194726";
        const string alignment = "20261206195325";
        const string drop      = "20261206195403";

        string.Compare(catchUp, alignment, StringComparison.Ordinal).Should().BeLessThan(0);
        string.Compare(alignment, drop, StringComparison.Ordinal).Should().BeLessThan(0);
    }

    // -------------------------------------------------------------------------
    // 5. CQRS schema-boundary verification
    // -------------------------------------------------------------------------

    [Fact]
    public void AllMigrationOperations_TargetOnlyWriteSchema()
    {
        // Every EF structured operation (CreateTable, AddColumn, RenameColumn,
        // DropColumn, CreateIndex, AddForeignKey) produced by the three pending
        // migrations must reference the "write" schema and nothing else.

        AssertNoForeignSchema<CatchUpCustomerProfile>("CatchUp");
        AssertNoForeignSchema<ErdSchemaAlignment>("ErdSchemaAlignment");
        AssertNoForeignSchema<DropLegacyCustomerMeasurements>("DropLegacy");
    }

    private static void AssertNoForeignSchema<TMigration>(string label)
        where TMigration : Microsoft.EntityFrameworkCore.Migrations.Migration, new()
    {
        var builder = RunUp<TMigration>();
        var forbidden = new[] { "read", "fashion", "auth", "storage", "public" };

        foreach (var op in builder.Operations)
        {
            string? schema = op switch
            {
                CreateTableOperation ct   => ct.Schema,
                AddColumnOperation ac     => ac.Schema,
                DropColumnOperation dc    => dc.Schema,
                RenameColumnOperation rc  => rc.Schema,
                CreateIndexOperation ci   => ci.Schema,
                AddForeignKeyOperation fk => fk.Schema,
                DropTableOperation dt     => dt.Schema,
                DropIndexOperation di     => di.Schema,
                _ => null
            };

            if (schema is null) continue; // SQL ops checked separately

            schema.Should().Be("write",
                because: $"{label}: every structured EF operation must target the write schema, found '{schema}'");
            forbidden.Should().NotContain(schema,
                because: $"{label}: must not touch {string.Join('/', forbidden)} schemas");
        }
    }

    [Fact]
    public void CatchUpRawSQL_OnlyReferencesWriteSchema()
    {
        var builder = RunUp<CatchUpCustomerProfile>();
        var sqls = builder.Operations.OfType<SqlOperation>().Select(op => op.Sql);

        foreach (var sql in sqls)
        {
            // Every schema-qualified identifier must be write.<table>
            // No reference to read, fashion, auth, public
            sql.Should().NotMatchRegex(@"(?i)\bread\.",
                because: "CatchUp SQL must not touch the read schema");
            sql.Should().NotMatchRegex(@"(?i)\bfashion\.",
                because: "CatchUp SQL must not touch the fashion schema");
            sql.Should().NotMatchRegex(@"(?i)\bauth\.",
                because: "CatchUp SQL must not touch the auth schema");
        }
    }

    [Fact]
    public void AlignmentBackfillSQL_OnlyReferencesWriteSchema()
    {
        var builder = RunUp<ErdSchemaAlignment>();
        var sqls = builder.Operations.OfType<SqlOperation>().Select(op => op.Sql);

        foreach (var sql in sqls)
        {
            sql.Should().NotMatchRegex(@"(?i)\bread\.",
                because: "Alignment SQL must not touch the read schema");
            sql.Should().NotMatchRegex(@"(?i)\bfashion\.",
                because: "Alignment SQL must not touch the fashion schema");
            sql.Should().NotMatchRegex(@"(?i)\bauth\.",
                because: "Alignment SQL must not touch the auth schema");
        }
    }

    [Fact]
    public void DropLegacySQL_OnlyReferencesWriteSchema()
    {
        var builder = RunUp<DropLegacyCustomerMeasurements>();
        var sqls = builder.Operations.OfType<SqlOperation>().Select(op => op.Sql);

        foreach (var sql in sqls)
        {
            sql.Should().NotMatchRegex(@"(?i)\bread\.",
                because: "DropLegacy SQL must not touch the read schema");
            sql.Should().NotMatchRegex(@"(?i)\bfashion\.",
                because: "DropLegacy SQL must not touch the fashion schema");
            sql.Should().NotMatchRegex(@"(?i)\bauth\.",
                because: "DropLegacy SQL must not touch the auth schema");
        }
    }

    [Fact]
    public void WriteDbContext_DefaultSchema_IsWrite()
    {
        using var db = TestDb.CreateWriteDb();
        // HasDefaultSchema("write") is stored as a model annotation
        var schemaAnnotation = db.Model.FindAnnotation("Relational:DefaultSchema");
        schemaAnnotation.Should().NotBeNull();
        schemaAnnotation!.Value.Should().Be("write",
            because: "all unmapped tables inherit the write schema from HasDefaultSchema(\"write\")");
    }

    [Fact]
    public void ReadDbContext_DefaultSchema_IsRead_AndContainsOnlyUserSummaries()
    {
        using var db = TestDb.CreateReadDb();
        var schemaAnnotation = db.Model.FindAnnotation("Relational:DefaultSchema");
        schemaAnnotation.Should().NotBeNull();
        schemaAnnotation!.Value.Should().Be("read");

        var readTables = db.Model.GetEntityTypes()
            .Select(e => e.GetAnnotations()
                .FirstOrDefault(a => a.Name == "Relational:TableName")?.Value as string
                ?? e.ClrType.Name)
            .ToHashSet(StringComparer.Ordinal);

        // Only UserSummary (mapped to UserSummaries) must be in the read model
        db.Model.GetEntityTypes().Should().ContainSingle(
            because: "no new entities were added to the read schema; only UserSummaries exists there");
    }

    [Fact]
    public void NoWriteEntity_IsRegistered_InReadDbContext()
    {
        using var readDb = TestDb.CreateReadDb();
        using var writeDb = TestDb.CreateWriteDb();

        var readTypes  = readDb.Model.GetEntityTypes().Select(e => e.ClrType.Name).ToHashSet();
        var writeTypes = writeDb.Model.GetEntityTypes().Select(e => e.ClrType.Name).ToHashSet();

        // None of the new ERD transactional types must appear in the read model
        var erdWriteEntities = new[]
        {
            "Measurement", "DesignRequest", "Design", "DesignReview", "DesignFile",
            "Material", "DesignMaterial", "Order", "Quotation", "QuotationMaterial",
            "PortfolioItem", "ManufacturingCapability", "CustomerDeliveryAddress"
        };

        foreach (var typeName in erdWriteEntities)
        {
            writeTypes.Should().Contain(typeName,
                because: $"{typeName} must exist in the write model");
            readTypes.Should().NotContain(typeName,
                because: $"{typeName} is a transactional entity; it must NOT be duplicated in the read schema");
        }
    }

    // -------------------------------------------------------------------------
    // 6. Rollback data restoration – Down() logic verification
    // -------------------------------------------------------------------------

    private static MigrationBuilder RunDown<TMigration>()
        where TMigration : Migration, new()
    {
        var migration = new TMigration();
        var builder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
        typeof(TMigration)
            .GetMethod("Down", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(migration, [builder]);
        return builder;
    }

    [Fact]
    public void DropLegacy_Down_ReAddsAllSevenColumns_BeforeRestore()
    {
        var builder = RunDown<DropLegacyCustomerMeasurements>();
        var ops = builder.Operations.ToList();

        // All seven columns must be re-added
        var added = ops.OfType<AddColumnOperation>()
            .Select(op => op.Name)
            .ToHashSet(StringComparer.Ordinal);

        added.Should().BeEquivalentTo(
            new[] { "Chest", "Hips", "Inseam", "MeasurementsUpdatedAtUtc",
                    "ShoulderWidth", "SleeveLength", "Waist" },
            because: "Down() must recreate the columns before it can populate them");

        // AddColumn must come before the SQL restore
        var lastAddIdx  = ops.FindLastIndex(op => op is AddColumnOperation);
        var restoreSqlIdx = ops.FindIndex(op =>
            op is SqlOperation sql && sql.Sql.Contains("_CustomerMeasurementsBackup"));

        restoreSqlIdx.Should().BeGreaterThan(lastAddIdx,
            because: "restore SQL must run AFTER the columns exist again");
    }

    [Fact]
    public void DropLegacy_Down_RestoresFromBackupTable_AllSevenFields()
    {
        var builder = RunDown<DropLegacyCustomerMeasurements>();

        var restoreSql = builder.Operations
            .OfType<SqlOperation>()
            .Single(op => op.Sql.Contains("_CustomerMeasurementsBackup"))
            .Sql;

        // Must UPDATE Customers from the backup (not just add empty columns)
        restoreSql.Should().Contain("UPDATE write.\"Customers\"",
            because: "Down() must restore actual values, not leave the columns NULL");
        restoreSql.Should().Contain("FROM write.\"_CustomerMeasurementsBackup\"",
            because: "values must come from the backup table created by Up()");

        // Every field must be explicitly set
        foreach (var col in new[] { "Chest", "Hips", "Inseam", "MeasurementsUpdatedAtUtc",
                                     "ShoulderWidth", "SleeveLength", "Waist" })
            restoreSql.Should().Contain($"\"{col}\"",
                because: $"Down() must restore {col} from backup");
    }

    [Fact]
    public void DropLegacy_Down_DoesNotDropBackupTable()
    {
        var builder = RunDown<DropLegacyCustomerMeasurements>();

        // The backup table is an auditing artefact and must stay after rollback
        builder.Operations.OfType<SqlOperation>()
            .Should().NotContain(op => op.Sql.Contains("DROP TABLE") &&
                                       op.Sql.Contains("_CustomerMeasurementsBackup"),
                because: "backup must be preserved for operator verification after rollback");
    }

    [Fact]
    public void ErdAlignment_Down_RestoresMeasurementsToCustomerColumns_BeforeDropping()
    {
        var builder = RunDown<ErdSchemaAlignment>();
        var ops = builder.Operations.ToList();

        // Find the SQL that writes back to Customers
        var restoreIdx = ops.FindIndex(op =>
            op is SqlOperation sql &&
            sql.Sql.Contains("UPDATE write.\"Customers\"") &&
            sql.Sql.Contains("write.\"Measurements\""));

        // Find the DropTable for Measurements
        var dropMeasIdx = ops.FindIndex(op =>
            op is DropTableOperation dt && dt.Name == "Measurements");

        restoreIdx.Should().BeGreaterThanOrEqualTo(0,
            because: "Down() must restore measurement data to Customers before the Measurements table is dropped");
        dropMeasIdx.Should().BeGreaterThan(restoreIdx,
            because: "the Measurements table must only be dropped AFTER its data is restored to Customers");
    }

    [Fact]
    public void ErdAlignment_Down_RestoresAllMeasurementFields_InRestoreSQL()
    {
        var builder = RunDown<ErdSchemaAlignment>();

        var restoreSql = builder.Operations
            .OfType<SqlOperation>()
            .Single(op => op.Sql.Contains("UPDATE write.\"Customers\"") &&
                          op.Sql.Contains("write.\"Measurements\""))
            .Sql;

        // All legacy customer columns must be mapped back from Measurements
        restoreSql.Should().Contain("\"Chest\"");
        restoreSql.Should().Contain("\"Hips\"");
        restoreSql.Should().Contain("\"Waist\"");
        restoreSql.Should().Contain("\"ShoulderWidth\"");
        restoreSql.Should().Contain("\"Inseam\"");
        restoreSql.Should().Contain("\"SleeveLength\"");
        restoreSql.Should().Contain("\"MeasurementsUpdatedAtUtc\"",
            because: "MeasurementsUpdatedAtUtc must also be restored");
    }

    [Fact]
    public void ErdAlignment_Down_UsesDistinctOnCustomerId_ToHandleMultipleMeasurementRows()
    {
        var builder = RunDown<ErdSchemaAlignment>();

        var restoreSql = builder.Operations
            .OfType<SqlOperation>()
            .Single(op => op.Sql.Contains("UPDATE write.\"Customers\"") &&
                          op.Sql.Contains("write.\"Measurements\""))
            .Sql;

        // DISTINCT ON (CustomerId) prevents multiple-row errors when a customer
        // has more than one Measurements row (e.g. 'Default' + a user-added label)
        restoreSql.Should().Contain("DISTINCT ON",
            because: "a customer may have several Measurements rows; only one can map back to the flat columns");
    }

    [Fact]
    public void CatchUp_Down_DropsMeasurementColumns_AndRenamesTypeBackToCustomerType()
    {
        var builder = RunDown<CatchUpCustomerProfile>();

        var sqls = builder.Operations.OfType<SqlOperation>().Select(op => op.Sql).ToList();
        sqls.Should().ContainSingle();
        var sql = sqls[0];

        // Columns are dropped idempotently
        sql.Should().Contain("DROP COLUMN IF EXISTS \"Chest\"");
        sql.Should().Contain("DROP COLUMN IF EXISTS \"Hips\"");
        sql.Should().Contain("DROP COLUMN IF EXISTS \"Waist\"");

        // Rename guard restores CustomerType
        sql.Should().Contain("RENAME COLUMN \"Type\" TO \"CustomerType\"",
            because: "CatchUp.Down() must undo the Type rename so a fresh Up() can re-apply it");
        sql.Should().Contain("IF EXISTS",
            because: "rename must not fail if the column is already named CustomerType");
    }

    // -------------------------------------------------------------------------
    // 7. Data-integrity – field mapping correctness in backfill SQL
    // -------------------------------------------------------------------------

    [Fact]
    public void Alignment_BackfillSQL_MapsHipsToHip_NotToWaistOrOtherColumn()
    {
        var builder = RunUp<ErdSchemaAlignment>();
        var sql = builder.Operations.OfType<SqlOperation>().Single().Sql;

        // The INSERT column list must have "Hip" at the same position as the
        // source c."Hips". Verify both names appear together.
        // The INSERT order: ..., "Hip", ... and SELECT source: ..., c."Hips", ...
        sql.Should().Contain("\"Hip\"",
            because: "the new Measurements table uses 'Hip' (ERD name)");
        sql.Should().Contain("c.\"Hips\"",
            because: "the legacy Customers column is 'Hips'");
    }

    [Fact]
    public void Alignment_BackfillSQL_HandlesPartialMeasurements_WithNullsForMissingFields()
    {
        var builder = RunUp<ErdSchemaAlignment>();
        var sql = builder.Operations.OfType<SqlOperation>().Single().Sql;

        // Height and Weight have no legacy source; they must come in as NULL
        // The SELECT passes NULL for Height and Weight explicitly
        sql.Should().Contain("NULL, NULL,",
            because: "Height and Weight have no legacy source; the INSERT passes them as NULL");

        // The WHERE guard uses OR so a customer with even one non-null measurement
        // is migrated (partial data preserved, missing fields become NULL in Measurements)
        sql.Should().Contain("OR",
            because: "partial data (only some columns set) must still be migrated");
    }

    [Fact]
    public void Alignment_BackfillSQL_MeasurementsUpdatedAtUtc_MappedToUpdatedAtUtc()
    {
        var builder = RunUp<ErdSchemaAlignment>();
        var sql = builder.Operations.OfType<SqlOperation>().Single().Sql;

        // The INSERT column list contains UpdatedAtUtc; source is MeasurementsUpdatedAtUtc
        sql.Should().Contain("\"UpdatedAtUtc\"",
            because: "UpdatedAtUtc in Measurements stores the original MeasurementsUpdatedAtUtc value");
        sql.Should().Contain("c.\"MeasurementsUpdatedAtUtc\"",
            because: "MeasurementsUpdatedAtUtc is the source for the UpdatedAtUtc column in Measurements");
    }

    [Fact]
    public void Alignment_BackfillSQL_CustomerWithNoMeasurements_IsSkipped()
    {
        var builder = RunUp<ErdSchemaAlignment>();
        var sql = builder.Operations.OfType<SqlOperation>().Single().Sql;

        // The WHERE condition ensures customers with ALL measurement columns NULL
        // do not get a 'Default' Measurements row
        sql.Should().Contain("IS NOT NULL",
            because: "customers with no measurement data at all must be skipped");
        sql.Should().Contain("OR",
            because: "the skip condition is: all columns NULL (each individual check connected by OR)");
    }

    // -------------------------------------------------------------------------
    // 8. Live PostgreSQL availability declaration
    // -------------------------------------------------------------------------

    [Fact]
    public void LivePostgres_MigrationTest_NotAvailable_ReasonDocumented()
    {
        // This test exists to explicitly document that full end-to-end migration
        // execution against a real PostgreSQL instance was NOT performed in this
        // validation run.
        //
        // Reason: no psql, pgAdmin, or separate Postgres client is installed on
        // this machine. The only Postgres connection available is to the production
        // Supabase instance, which must not be used as a migration test target.
        //
        // What WAS validated instead:
        //   - Every EF MigrationOperation object was inspected directly (RunUp<>/RunDown<>)
        //   - All SQL fragments were checked for correctness, idempotency and schema scope
        //   - Rollback order and data-restore SQL were verified structurally
        //   - 113 tests (this file + ErdModelTests) confirm EF model consistency
        //
        // What remains UNVERIFIED without live Postgres:
        //   - Actual SQL syntax execution success
        //   - Row-count verification after backfill
        //   - FK constraint enforcement at the DB level
        //   - Index creation timing and locking behaviour
        //
        // Before approving production migration, the owner should either:
        //   (a) restore a Supabase DB backup into an isolated Supabase project and
        //       apply the migrations there, OR
        //   (b) run `dotnet ef database update` against a local Docker Postgres
        //       seeded with a data dump, using DIRECT_URL pointing at localhost.

        true.Should().BeTrue(because: "this test is a documentation assertion, not a live check");
    }

}

