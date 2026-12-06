using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Infrastructure.Persistence.Write.Migrations;

namespace NasijGradProject.Tests.Erd;

public class ErdModelTests
{
    [Fact]
    public void WriteModel_ContainsAllErdTables()
    {
        using var db = TestDb.CreateWriteDb();

        var tables = db.Model.GetEntityTypes()
            .Select(entity => entity.GetTableName())
            .Where(name => name is not null)
            .ToHashSet(StringComparer.Ordinal);

        tables.Should().Contain(new[]
        {
            "UserAccounts",
            "Admins",
            "Designers",
            "PortfolioItems",
            "Customers",
            "Measurements",
            "DesignRequests",
            "Designs",
            "DesignReviews",
            "DesignFiles",
            "DesignMaterials",
            "Materials",
            "QuotationMaterials",
            "Quotations",
            "Orders",
            "Factories",
            "ManufacturingCapabilities"
        });
    }

    [Fact]
    public void RenamedProperties_KeepApiNamesAndMapToErdColumns()
    {
        using var db = TestDb.CreateWriteDb();

        var customer = db.Model.FindEntityType(typeof(Customer))!;
        customer.FindProperty(nameof(Customer.CustomerType))!.GetColumnName().Should().Be("Type");

        var designer = db.Model.FindEntityType(typeof(Designer))!;
        designer.FindProperty(nameof(Designer.ExperienceYears))!.GetColumnName().Should().Be("Experience");

        var factory = db.Model.FindEntityType(typeof(Factory))!;
        factory.FindProperty(nameof(Factory.FactoryName))!.GetColumnName().Should().Be("Name");
        factory.FindProperty(nameof(Factory.Location)).Should().NotBeNull();
        factory.FindProperty(nameof(Factory.ContactInformation)).Should().NotBeNull();

        var design = db.Model.FindEntityType(typeof(Design))!;
        design.FindProperty(nameof(Design.Version))!.GetDefaultValue().Should().Be(1);
        design.FindProperty(nameof(Design.RequestId))!.IsNullable.Should().BeTrue();
    }

    [Fact]
    public void JunctionTables_UseCompositePrimaryKeys()
    {
        using var db = TestDb.CreateWriteDb();

        var designMaterial = db.Model.FindEntityType(typeof(DesignMaterial))!;
        designMaterial.GetTableName().Should().Be("DesignMaterials");
        designMaterial.FindPrimaryKey()!.Properties.Select(p => p.Name)
            .Should().Equal(nameof(DesignMaterial.DesignId), nameof(DesignMaterial.MaterialId));

        var quotationMaterial = db.Model.FindEntityType(typeof(QuotationMaterial))!;
        quotationMaterial.GetTableName().Should().Be("QuotationMaterials");
        quotationMaterial.FindPrimaryKey()!.Properties.Select(p => p.Name)
            .Should().Equal(nameof(QuotationMaterial.QuotationId), nameof(QuotationMaterial.MaterialId));
    }

    [Fact]
    public void Relationships_HaveExpectedDeleteBehaviour()
    {
        using var db = TestDb.CreateWriteDb();

        var design = db.Model.FindEntityType(typeof(Design))!;
        var designFks = design.GetForeignKeys();

        designFks.Single(fk => fk.Properties.Any(p => p.Name == nameof(Design.RequestId)))
            .DeleteBehavior.Should().Be(DeleteBehavior.SetNull);
        // Designs are creative IP: removing a designer must not erase them.
        designFks.Single(fk => fk.Properties.Any(p => p.Name == nameof(Design.DesignerId)))
            .DeleteBehavior.Should().Be(DeleteBehavior.Restrict);

        // Reviews are the audit trail of design decisions.
        db.Model.FindEntityType(typeof(DesignReview))!.GetForeignKeys().Single()
            .DeleteBehavior.Should().Be(DeleteBehavior.Restrict);
        db.Model.FindEntityType(typeof(DesignFile))!.GetForeignKeys().Single()
            .DeleteBehavior.Should().Be(DeleteBehavior.Cascade);
        db.Model.FindEntityType(typeof(Measurement))!.GetForeignKeys().Single()
            .DeleteBehavior.Should().Be(DeleteBehavior.Cascade);

        // Orders, design requests and quotations are business records; only their
        // own children (files, capabilities, junction rows) cascade.
        db.Model.FindEntityType(typeof(Order))!.GetForeignKeys().Single()
            .DeleteBehavior.Should().Be(DeleteBehavior.Restrict);
        db.Model.FindEntityType(typeof(DesignRequest))!.GetForeignKeys().Single()
            .DeleteBehavior.Should().Be(DeleteBehavior.Restrict);
        db.Model.FindEntityType(typeof(Quotation))!.GetForeignKeys()
            .Should().OnlyContain(fk => fk.DeleteBehavior == DeleteBehavior.Restrict);

        var designMaterial = db.Model.FindEntityType(typeof(DesignMaterial))!;
        designMaterial.GetForeignKeys().Single(fk => fk.Properties.Any(p => p.Name == nameof(DesignMaterial.DesignId)))
            .DeleteBehavior.Should().Be(DeleteBehavior.Cascade);
        designMaterial.GetForeignKeys().Single(fk => fk.Properties.Any(p => p.Name == nameof(DesignMaterial.MaterialId)))
            .DeleteBehavior.Should().Be(DeleteBehavior.Restrict);
    }

    [Fact]
    public void PortfolioItem_UsesGuidIdWithUniqueItemNumber()
    {
        using var db = TestDb.CreateWriteDb();

        var portfolioItem = db.Model.FindEntityType(typeof(PortfolioItem))!;

        // The ERD shows ItemNumber as the primary key. The project keeps the house-style
        // Guid Id primary key and enforces ItemNumber through a unique index instead.
        portfolioItem.FindPrimaryKey()!.Properties.Single().Name.Should().Be(nameof(PortfolioItem.Id));

        var itemNumberIndex = portfolioItem.GetIndexes()
            .Single(index => index.Properties.Any(p => p.Name == nameof(PortfolioItem.ItemNumber)));
        itemNumberIndex.IsUnique.Should().BeTrue();
    }

    [Fact]
    public async Task NewEntities_RoundTripThroughTheContext()
    {
        await using var db = TestDb.CreateWriteDb();

        var designer = new Designer
        {
            Name = "Designer",
            Email = "designer@nasij.test",
            NormalizedEmail = "DESIGNER@NASIJ.TEST",
            PasswordHash = "hash",
            Role = Role.Designer,
            Specialization = "Couture",
            ExperienceYears = 7
        };
        var customer = new Customer
        {
            Name = "Customer",
            Email = "customer@nasij.test",
            NormalizedEmail = "CUSTOMER@NASIJ.TEST",
            PasswordHash = "hash",
            Role = Role.Customer,
            CustomerType = CustomerType.Individual,
            Preferences = "Linen"
        };
        var factory = new Factory
        {
            Name = "Factory",
            Email = "factory@nasij.test",
            NormalizedEmail = "FACTORY@NASIJ.TEST",
            PasswordHash = "hash",
            Role = Role.Factory,
            FactoryName = "Nile Mill",
            Country = "EG",
            City = "Cairo",
            Location = "Cairo, EG"
        };

        db.Users.AddRange(designer, customer, factory);
        await db.SaveChangesAsync();

        var request = new DesignRequest
        {
            CustomerId = customer.Id,
            Title = "Evening gown",
            ProductCategory = "Dress",
            Budget = 1500m
        };
        var design = new Design
        {
            DesignerId = designer.Id,
            RequestId = request.Id,
            Title = "Silk gown",
            Version = 2,
            Status = DesignStatus.Active
        };
        var material = new Material
        {
            Name = "Silk",
            Composition = "100% silk",
            Cost = 25m,
            Color = "Ivory",
            Supplier = "Nile",
            Availability = MaterialAvailability.InStock,
            PhysicalProperties = "GSM 90"
        };
        var order = new Order
        {
            CustomerId = customer.Id,
            Price = 1500m,
            OrderDate = DateTime.UtcNow,
            ExpectedDeliveryDate = DateTime.UtcNow.AddDays(30)
        };
        var quotation = new Quotation
        {
            OrderId = order.Id,
            FactoryId = factory.Id,
            Quantity = 1,
            Status = QuotationStatus.Submitted,
            Price = 1200m,
            LeadTime = 21,
            EstimatedDeliveryDate = DateTime.UtcNow.AddDays(21)
        };

        db.DesignRequests.Add(request);
        db.Designs.Add(design);
        db.Materials.Add(material);
        db.Orders.Add(order);
        db.Quotations.Add(quotation);
        db.Measurements.Add(new Measurement
        {
            CustomerId = customer.Id,
            Label = "Default",
            Chest = 92m,
            Unit = "cm"
        });
        db.DesignReviews.Add(new DesignReview
        {
            DesignId = design.Id,
            ReviewType = ReviewType.Design,
            Decision = ReviewDecision.Approved,
            Comments = "Approved"
        });
        db.DesignFiles.Add(new DesignFile
        {
            DesignId = design.Id,
            FileType = "png",
            FilePath = "/files/front.png",
            FileName = "front.png"
        });
        db.ManufacturingCapabilities.Add(new ManufacturingCapability
        {
            FactoryId = factory.Id,
            Name = "Embroidery",
            Description = "Hand work"
        });
        db.DesignMaterials.Add(new DesignMaterial { DesignId = design.Id, MaterialId = material.Id });
        db.QuotationMaterials.Add(new QuotationMaterial { QuotationId = quotation.Id, MaterialId = material.Id });

        await db.SaveChangesAsync();

        var loadedDesign = await db.Designs
            .Include(x => x.Reviews)
            .Include(x => x.Files)
            .Include(x => x.Materials).ThenInclude(x => x.Material)
            .SingleAsync();

        loadedDesign.Version.Should().Be(2);
        loadedDesign.RequestId.Should().Be(request.Id);
        loadedDesign.Reviews.Should().ContainSingle();
        loadedDesign.Files.Should().ContainSingle();
        loadedDesign.Materials.Should().ContainSingle()
            .Which.Material.Name.Should().Be("Silk");

        var loadedQuotation = await db.Quotations
            .Include(x => x.Materials).ThenInclude(x => x.Material)
            .SingleAsync();

        loadedQuotation.LeadTime.Should().Be(21);
        loadedQuotation.Materials.Should().ContainSingle()
            .Which.Material.Name.Should().Be("Silk");

        (await db.Measurements.CountAsync()).Should().Be(1);
        (await db.DesignRequests.CountAsync()).Should().Be(1);
        (await db.ManufacturingCapabilities.CountAsync()).Should().Be(1);
    }

    [Fact]
    public void AlignmentMigration_RenamesAndBackfillsBeforeCleanupMigrationDrops()
    {
        var alignment = new TestableAlignmentMigration();
        var alignmentBuilder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
        alignment.ApplyUp(alignmentBuilder);

        var renames = alignmentBuilder.Operations.OfType<RenameColumnOperation>().ToList();
        renames.Should().Contain(operation =>
            operation.Table == "Designers" && operation.Name == "ExperienceYears" && operation.NewName == "Experience");
        renames.Should().Contain(operation =>
            operation.Table == "Factories" && operation.Name == "FactoryName" && operation.NewName == "Name");

        var backfill = alignmentBuilder.Operations.OfType<SqlOperation>().Single().Sql;
        backfill.Should().Contain("INSERT INTO write.\"Measurements\"");
        backfill.Should().Contain("c.\"Hips\"");
        backfill.Should().Contain("UPDATE write.\"Factories\"");
        // Email lives on the UserAccounts base table (TPT), so the factory backfill must
        // join it instead of reading a non-existent Factories."Email" column.
        backfill.Should().Contain("FROM write.\"UserAccounts\"");
        backfill.Should().NotContain("NULLIF(\"Email\"");

        var cleanup = new TestableCleanupMigration();
        var cleanupBuilder = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
        cleanup.ApplyUp(cleanupBuilder);

        var droppedColumns = cleanupBuilder.Operations.OfType<DropColumnOperation>()
            .Select(operation => operation.Name)
            .ToHashSet(StringComparer.Ordinal);

        droppedColumns.Should().BeEquivalentTo(
            "Chest", "Hips", "Inseam", "MeasurementsUpdatedAtUtc", "ShoulderWidth", "SleeveLength", "Waist");
    }

    private sealed class TestableAlignmentMigration : ErdSchemaAlignment
    {
        public void ApplyUp(MigrationBuilder builder) => Up(builder);
    }

    private sealed class TestableCleanupMigration : DropLegacyCustomerMeasurements
    {
        public void ApplyUp(MigrationBuilder builder) => Up(builder);
    }
}
