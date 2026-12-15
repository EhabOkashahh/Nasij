using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Domain.Design;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Journey.Common;

public static class JourneyJson
{
    public static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Web);

    public static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Web)
        ?? throw new InvalidOperationException("Stored response could not be read.");

    public static JsonElement? Element(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    public static string? ReadString(string? json, string property)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.ValueKind == JsonValueKind.Object
               && doc.RootElement.TryGetProperty(property, out var value)
               && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    public static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

public static class JourneyValidation
{
    public static ValidationException Fail(string field, string message) =>
        new([new ValidationFailure(field, message)]);

    public static void Require(bool condition, string field, string message)
    {
        if (!condition) throw Fail(field, message);
    }
}

public static class JourneyDbErrors
{
    private static (string? SqlState, string? Constraint) ReadPostgres(Exception ex)
    {
        var inner = ex.InnerException;
        if (inner is null || inner.GetType().FullName != "Npgsql.PostgresException") return (null, null);
        var state = inner.GetType().GetProperty("SqlState")?.GetValue(inner) as string;
        var constraint = inner.GetType().GetProperty("ConstraintName")?.GetValue(inner) as string;
        return (state, constraint);
    }

    public static bool IsUniqueViolation(Exception ex, string constraintFragment)
    {
        var (state, constraint) = ReadPostgres(ex);
        return state == "23505" && constraint is not null &&
               constraint.Contains(constraintFragment, StringComparison.Ordinal);
    }

    public static bool IsForeignKeyViolation(Exception ex) => ReadPostgres(ex).SqlState == "23503";
}

public static class JourneyPaging
{
    public static (int PageIndex, int PageSize) Check(int pageIndex, int pageSize)
    {
        if (pageIndex < 1)
            throw JourneyValidation.Fail("pageIndex", "pageIndex must be 1 or greater.");
        if (pageSize < 1 || pageSize > 100)
            throw JourneyValidation.Fail("pageSize", "pageSize must be between 1 and 100.");
        return (pageIndex, pageSize);
    }
}

/// <summary>The one place that changes a request status. Handlers never assign Status directly.</summary>
public static class JourneyTransitions
{
    private static readonly Dictionary<(RequestStatus From, RequestActorRole Actor), RequestStatus[]> Allowed = new()
    {
        [(RequestStatus.Submitted, RequestActorRole.Designer)] = [RequestStatus.InReview],
        [(RequestStatus.InReview, RequestActorRole.Designer)] =
            [RequestStatus.NeedsClarification, RequestStatus.Accepted, RequestStatus.Declined],
        [(RequestStatus.NeedsClarification, RequestActorRole.Designer)] = [RequestStatus.InReview],
        [(RequestStatus.Submitted, RequestActorRole.Customer)] = [RequestStatus.Cancelled],
        [(RequestStatus.InReview, RequestActorRole.Customer)] = [RequestStatus.Cancelled],
        [(RequestStatus.NeedsClarification, RequestActorRole.Customer)] = [RequestStatus.Cancelled]
    };

    public static bool IsAllowed(RequestStatus from, RequestActorRole actor, RequestStatus to) =>
        Allowed.TryGetValue((from, actor), out var targets) && targets.Contains(to);

    /// <summary>Returns the append-only event; callers add it to the context and save in the same transaction.</summary>
    public static JourneyRequestEvent Apply(
        JourneyRequest request,
        RequestActorRole actor,
        Guid actorId,
        RequestStatus to,
        string? note,
        DateTime nowUtc)
    {
        if (!IsAllowed(request.Status, actor, to))
            throw new ConflictException(ErrorCodes.InvalidStatusTransition);

        var from = request.Status;
        request.Status = to;

        return new JourneyRequestEvent
        {
            RequestId = request.Id,
            ActorRole = actor,
            ActorId = actorId,
            FromStatus = from,
            ToStatus = to,
            Note = note,
            CreatedAtUtc = nowUtc
        };
    }
}

public sealed class JourneyCatalogData
{
    public required IReadOnlyList<DesignCatalogOption> Options { get; init; }
    public required IReadOnlySet<string> AvailableGarments { get; init; }
    public required bool DesignerExists { get; init; }
    public Guid? DesignerId { get; init; }

    public bool KeyExists(string category, string? garment, string? subKey, string key) =>
        Options.Any(o => o.IsActive
                         && o.Category == category
                         && (o.Garment.Length == 0 || garment is null || o.Garment == garment)
                         && (subKey is null || o.SubKey == subKey)
                         && o.Key == key);

    public bool DesignerCanMake(string? garment) =>
        garment is not null && AvailableGarments.Contains(garment);
}

public static class JourneyCatalogLoader
{
    public static async Task<JourneyCatalogData> LoadAsync(
        IApplicationDbContext db,
        Guid? designerId,
        CancellationToken ct)
    {
        var options = await db.DesignCatalogOptions
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(ct);

        if (designerId is null)
            return new JourneyCatalogData
            {
                Options = options,
                AvailableGarments = new HashSet<string>(StringComparer.Ordinal),
                DesignerExists = false
            };

        var exists = await db.Users
            .OfType<Designer>()
            .AnyAsync(x => x.Id == designerId && x.AccountStatus == AccountStatus.Active, ct);

        var available = exists
            ? await db.DesignerAvailabilities
                .Where(x => x.DesignerId == designerId && x.IsAvailable)
                .Select(x => x.Garment)
                .ToListAsync(ct)
            : [];

        return new JourneyCatalogData
        {
            Options = options,
            AvailableGarments = available.ToHashSet(StringComparer.Ordinal),
            DesignerExists = exists,
            DesignerId = designerId
        };
    }
}

public sealed record ParsedBrief(
    Guid? DesignerId,
    StartingMethod? StartingMethod,
    string? Garment,
    BriefSizingMethod? SizingMethod,
    DeadlinePreference? DeadlinePreference,
    DateOnly? DeadlineDate,
    int? BudgetPiasters,
    Guid? PhotoReferenceImageId,
    string? Occasion,
    string? WrittenIdea,
    Guid? VoiceRecordingId);

/// <summary>Strict brief validation shared by draft replace and submit.</summary>
public sealed class BriefValidator(IApplicationDbContext db, Guid customerId)
{
    private static readonly HashSet<string> BriefFields = new(StringComparer.Ordinal)
    {
        "designerId", "startingMethod", "garment", "style", "color", "fit", "specificMaterial", "details", "extras",
        "sizing", "deadlinePreference", "deadlineDate", "budget", "notes", "photoReferenceImageId", "occasion",
        "writtenIdea", "voiceRecordingId"
    };

    private static readonly HashSet<string> ChoiceFields = new(StringComparer.Ordinal)
    {
        "state", "key", "customColor", "text", "placement", "attachmentId"
    };

    private static readonly HashSet<string> SizingFields = new(StringComparer.Ordinal)
    {
        "method", "globalSize", "unit", "chest", "waist", "shoulder", "arm", "hips", "height"
    };

    private static readonly HashSet<string> BudgetFields = new(StringComparer.Ordinal) { "state", "piasters" };

    private static readonly string[] BodyFields = ["chest", "waist", "hips", "height"];
    private static readonly string[] LimbFields = ["shoulder", "arm"];

    private JourneyCatalogData _catalog = null!;

    public HashSet<Guid> ReferencedAttachmentIds { get; } = [];

    public async Task<ParsedBrief> ValidateAsync(JsonObject? brief, bool forSubmit, CancellationToken ct)
    {
        ReferencedAttachmentIds.Clear();

        if (brief is null)
        {
            if (forSubmit)
                throw JourneyValidation.Fail("brief", "The brief is required.");
            return new ParsedBrief(null, null, null, null, null, null, null, null, null, null, null);
        }

        foreach (var pair in brief)
        {
            if (!BriefFields.Contains(pair.Key))
                throw JourneyValidation.Fail($"brief.{pair.Key}", $"'{pair.Key}' is not a known brief field.");
        }

        var designerId = OptionalGuid(brief, "designerId", "brief.designerId");
        _catalog = await JourneyCatalogLoader.LoadAsync(db, designerId, ct);

        if (designerId is not null && !_catalog.DesignerExists)
            throw new BadRequestException(ErrorCodes.DesignOptionUnavailable);

        StartingMethod? startingMethod = null;
        if (brief.TryGetPropertyValue("startingMethod", out var smNode) && smNode is not null)
        {
            if (!JourneyEnumText.TryParse(NodeString(smNode), out StartingMethod sm))
                throw JourneyValidation.Fail("brief.startingMethod", "Invalid starting method.");
            startingMethod = sm;
        }

        string? garment = null;
        if (brief.TryGetPropertyValue("garment", out var garmentNode) && garmentNode is not null)
        {
            garment = NodeString(garmentNode);
            if (!JourneyCatalog.IsGarment(garment))
                throw JourneyValidation.Fail("brief.garment", "Invalid garment.");
            else if (designerId is not null && !_catalog.DesignerCanMake(garment))
                throw new BadRequestException(ErrorCodes.DesignOptionUnavailable);
        }

        if (brief.TryGetPropertyValue("style", out var styleNode) && styleNode is not null)
        {
            var style = NodeString(styleNode);
            if (string.IsNullOrWhiteSpace(style) || !_catalog.KeyExists("style", garment, null, style))
                throw JourneyValidation.Fail("brief.style", "The style is not available.");
        }

        foreach (var (field, category) in new[]
                 {
                     ("color", "color"), ("fit", "fit"), ("specificMaterial", "material")
                 })
        {
            if (!brief.TryGetPropertyValue(field, out var node) || node is null) continue;
            if (node is not JsonObject choice)
                throw JourneyValidation.Fail($"brief.{field}", "The choice must be an object.");
            await ValidateChoiceAsync((JsonObject)node, $"brief.{field}", category, garment, null, ct);
        }

        await ValidateChoiceMapAsync(brief, "details", "detail", garment, ct);
        await ValidateChoiceMapAsync(brief, "extras", "extra", garment, ct);

        BriefSizingMethod? sizingMethod = null;
        if (brief.TryGetPropertyValue("sizing", out var sizingNode) && sizingNode is not null)
            sizingMethod = ValidateSizing(sizingNode, garment);

        DeadlinePreference? deadlinePreference = null;
        if (brief.TryGetPropertyValue("deadlinePreference", out var prefNode) && prefNode is not null)
        {
            if (!JourneyEnumText.TryParse<DeadlinePreference>(NodeString(prefNode), out var pref))
                throw JourneyValidation.Fail("brief.deadlinePreference", "Invalid deadline preference.");
            deadlinePreference = pref;
        }

        DateOnly? deadlineDate = null;
        if (brief.TryGetPropertyValue("deadlineDate", out var dateNode) && dateNode is not null)
        {
            var raw = NodeString(dateNode);
            if (raw is null || !DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsedDate))
                throw JourneyValidation.Fail("brief.deadlineDate", "deadlineDate must be a date in yyyy-MM-dd format.");
            deadlineDate = parsedDate;
        }

        if (deadlinePreference == DeadlinePreference.SpecificDate && deadlineDate is null)
            throw JourneyValidation.Fail("brief.deadlineDate", "deadlineDate is required for specificDate.");
        if (deadlinePreference != DeadlinePreference.SpecificDate && deadlineDate is not null)
            throw JourneyValidation.Fail("brief.deadlineDate", "deadlineDate is only allowed for specificDate.");

        int? budgetPiasters = null;
        if (brief.TryGetPropertyValue("budget", out var budgetNode) && budgetNode is not null)
            budgetPiasters = ValidateBudget(budgetNode);

        if (brief.TryGetPropertyValue("notes", out var notesNode) && notesNode is not null)
        {
            var notes = NodeString(notesNode);
            if (notes is null || notes.Length > 2000)
                throw JourneyValidation.Fail("brief.notes", "notes must be text of 2000 characters or fewer.");
        }

        var photoId = OptionalGuid(brief, "photoReferenceImageId", "brief.photoReferenceImageId");
        var voiceId = OptionalGuid(brief, "voiceRecordingId", "brief.voiceRecordingId");
        var occasion = OptionalText(brief, "occasion", 200);
        var writtenIdea = OptionalText(brief, "writtenIdea", 2000);

        if (photoId is not null)
            await RequireAttachmentAsync(photoId.Value, "brief.photoReferenceImageId", AttachmentPurpose.PhotoReference, ct);
        if (voiceId is not null)
            await RequireAttachmentAsync(voiceId.Value, "brief.voiceRecordingId", AttachmentPurpose.VoiceNote, ct);

        if (forSubmit)
            RequireSubmitFields(designerId, startingMethod, garment, sizingMethod, photoId, occasion, writtenIdea, voiceId);

        return new ParsedBrief(designerId, startingMethod, garment, sizingMethod, deadlinePreference, deadlineDate,
            budgetPiasters, photoId, occasion, writtenIdea, voiceId);
    }

    private void RequireSubmitFields(
        Guid? designerId,
        StartingMethod? startingMethod,
        string? garment,
        BriefSizingMethod? sizingMethod,
        Guid? photoId,
        string? occasion,
        string? writtenIdea,
        Guid? voiceId)
    {
        if (designerId is null)
            throw JourneyValidation.Fail("brief.designerId", "An available designer is required.");
        if (startingMethod is null)
            throw JourneyValidation.Fail("brief.startingMethod", "A starting method is required.");
        if (garment is null)
            throw JourneyValidation.Fail("brief.garment", "A garment is required.");
        if (sizingMethod is null)
            throw JourneyValidation.Fail("brief.sizing.method", "A size method is required.");

        switch (startingMethod)
        {
            case StartingMethod.PhotoReference when photoId is null:
                throw JourneyValidation.Fail("brief.photoReferenceImageId", "A ready image is required for photoReference.");
                break;
            case StartingMethod.OccasionDiscovery when string.IsNullOrWhiteSpace(occasion):
                throw JourneyValidation.Fail("brief.occasion", "An occasion is required for occasionDiscovery.");
                break;
            case StartingMethod.WrittenIdea when string.IsNullOrWhiteSpace(writtenIdea):
                throw JourneyValidation.Fail("brief.writtenIdea", "A written idea is required for writtenIdea.");
                break;
            case StartingMethod.VoiceIdea when voiceId is null:
                throw JourneyValidation.Fail("brief.voiceRecordingId", "A ready audio file is required for voiceIdea.");
                break;
        }
    }

    private async Task ValidateChoiceMapAsync(
        JsonObject brief, string mapField, string category, string? garment, CancellationToken ct)
    {
        if (!brief.TryGetPropertyValue(mapField, out var node) || node is null) return;
        if (node is not JsonObject map)
            throw JourneyValidation.Fail($"brief.{mapField}", $"{mapField} must be an object.");

        foreach (var pair in (JsonObject)node)
        {
            var subKey = pair.Key;
            var allowedKeys = _catalog.Options
                .Where(o => o.IsActive && o.Category == category && o.SubKey == subKey)
                .Select(o => o.Key)
                .ToList();
            if (allowedKeys.Count == 0)
                throw JourneyValidation.Fail($"brief.{mapField}.{subKey}", $"'{subKey}' is not a known option.");

            if (pair.Value is not JsonObject choice)
                throw JourneyValidation.Fail($"brief.{mapField}.{subKey}", "The choice must be an object.");

            await ValidateChoiceAsync((JsonObject)pair.Value!, $"brief.{mapField}.{subKey}", category, garment, subKey, ct);
        }
    }

    private async Task ValidateChoiceAsync(
        JsonObject choice, string field, string category, string? garment, string? subKey, CancellationToken ct)
    {
        foreach (var pair in choice)
        {
            if (!ChoiceFields.Contains(pair.Key))
                throw JourneyValidation.Fail($"{field}.{pair.Key}", $"'{pair.Key}' is not a known choice field.");
        }

        var stateRaw = choice.TryGetPropertyValue("state", out var stateNode) ? NodeString(stateNode) : null;
        if (stateRaw is null || !JourneyEnumText.TryParse<ChoiceState>(stateRaw, out var state))
            throw JourneyValidation.Fail($"{field}.state", "state must be selected or delegated.");
        else if (state == ChoiceState.Delegated)
        {
            if (choice.Count != 1)
                throw JourneyValidation.Fail(field, "A delegated choice cannot carry a value.");
            return;
        }

        var hasValue = false;

        if (choice.TryGetPropertyValue("key", out var keyNode) && keyNode is not null)
        {
            hasValue = true;
            var key = NodeString(keyNode);
            if (string.IsNullOrWhiteSpace(key) || !_catalog.KeyExists(category, garment, subKey, key))
                throw JourneyValidation.Fail($"{field}.key", "The selected key is not available.");
        }

        if (choice.TryGetPropertyValue("customColor", out var colorNode) && colorNode is not null)
        {
            hasValue = true;
            var color = NodeString(colorNode);
            if (color is null || color.Length != 7 || color[0] != '#' ||
                !color[1..].All(Uri.IsHexDigit))
                throw JourneyValidation.Fail($"{field}.customColor", "customColor must be a hex color like #rrggbb.");
        }

        if (choice.TryGetPropertyValue("text", out var textNode) && textNode is not null)
        {
            hasValue = true;
            var text = NodeString(textNode);
            if (string.IsNullOrWhiteSpace(text) || text.Length > 100)
                throw JourneyValidation.Fail($"{field}.text", "text must be nonblank and 100 characters or fewer.");
        }

        if (choice.TryGetPropertyValue("placement", out var placementNode) && placementNode is not null)
        {
            var placement = NodeString(placementNode);
            if (string.IsNullOrWhiteSpace(placement) || placement.Length > 20)
                throw JourneyValidation.Fail($"{field}.placement", "placement must be 20 characters or fewer.");
        }

        if (choice.TryGetPropertyValue("attachmentId", out var attNode) && attNode is not null)
        {
            hasValue = true;
            if (!Guid.TryParse(NodeString(attNode), out var attachmentId))
                throw JourneyValidation.Fail($"{field}.attachmentId", "attachmentId must be a valid id.");
            else
                await RequireAttachmentAsync(attachmentId, $"{field}.attachmentId", AttachmentPurpose.DesignReference, ct);
        }

        if (!hasValue)
            throw JourneyValidation.Fail(field, "A selected choice needs a key, custom color, text or attachment.");
    }

    private BriefSizingMethod ValidateSizing(JsonNode node, string? garment)
    {
        if (node is not JsonObject sizing)
            throw JourneyValidation.Fail("brief.sizing", "sizing must be an object.");

        var obj = (JsonObject)node;
        foreach (var pair in obj)
        {
            if (!SizingFields.Contains(pair.Key))
                throw JourneyValidation.Fail($"brief.sizing.{pair.Key}", $"'{pair.Key}' is not a known sizing field.");
        }

        var methodRaw = obj.TryGetPropertyValue("method", out var methodNode) ? NodeString(methodNode) : null;
        if (methodRaw is null || !JourneyEnumText.TryParse<BriefSizingMethod>(methodRaw, out var method))
            throw JourneyValidation.Fail("brief.sizing.method", "method must be globalSize, guided or deferred.");

        var unit = obj.TryGetPropertyValue("unit", out var unitNode) && unitNode is not null
            ? NodeString(unitNode)
            : null;
        if (unitNode is not null && (unit is null || !JourneyCatalog.IsUnit(unit)))
            throw JourneyValidation.Fail("brief.sizing.unit", "unit must be cm or in.");

        var hasValues = SizingFields.Any(f => f is not "method" and not "globalSize" and not "unit"
                                              && obj.TryGetPropertyValue(f, out var v) && v is not null);

        if (method == BriefSizingMethod.GlobalSize)
        {
            var size = obj.TryGetPropertyValue("globalSize", out var sizeNode) ? NodeString(sizeNode) : null;
            if (size is null || !JourneyCatalog.IsSize(size))
                throw JourneyValidation.Fail("brief.sizing.globalSize", "globalSize must be xs through xxl.");
            if (hasValues || unit is not null)
                throw JourneyValidation.Fail("brief.sizing", "globalSize sizing cannot carry measurements.");
            return method;
        }

        if (method == BriefSizingMethod.Guided)
        {
            if (JourneyCatalog.IsShirt(garment))
                throw new BadRequestException(ErrorCodes.ShirtSizingRequiresApproval);
            if (garment is null)
                throw JourneyValidation.Fail("brief.sizing", "A garment is required for guided sizing.");
            if (unit is null)
                throw JourneyValidation.Fail("brief.sizing.unit", "unit is required for guided sizing.");

            var required = JourneyCatalog.RequiredMeasurementFields[garment!];
            foreach (var field in required)
            {
                if (!obj.TryGetPropertyValue(field, out var valueNode) || valueNode is null)
                    throw JourneyValidation.Fail($"brief.sizing.{field}", $"{field} is required for guided sizing.");
                ValidateMeasurement(obj, field, unit!);
            }

            foreach (var field in SizingFields.Where(f => f is not "method" and not "globalSize" and not "unit"))
            {
                if (obj.TryGetPropertyValue(field, out var valueNode) && valueNode is not null)
                    ValidateMeasurement(obj, field, unit!);
            }

            return method;
        }

        // Deferred: partial values are allowed, but must be valid when present.
        if (hasValues)
        {
            if (unit is null)
                throw JourneyValidation.Fail("brief.sizing.unit", "unit is required when measurements are present.");
            if (JourneyCatalog.IsShirt(garment))
                throw new BadRequestException(ErrorCodes.ShirtSizingRequiresApproval);

            foreach (var field in SizingFields.Where(f => f is not "method" and not "globalSize" and not "unit"))
            {
                if (obj.TryGetPropertyValue(field, out var valueNode) && valueNode is not null)
                    ValidateMeasurement(obj, field, unit!);
            }
        }

        return method;
    }

    /// <summary>Reads a JSON number no matter how the node was created (int, decimal or JsonElement).</summary>
    private static bool TryReadDecimal(JsonNode? node, out decimal number)
    {
        number = 0;
        if (node is null) return false;
        var element = JsonSerializer.SerializeToElement(node);
        return element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out number);
    }

    private static void ValidateMeasurement(JsonObject sizing, string field, string unit)
    {
        if (!sizing.TryGetPropertyValue(field, out var node) || !TryReadDecimal(node, out var number))
            throw JourneyValidation.Fail($"brief.sizing.{field}", $"{field} must be a number.");

        var isBody = BodyFields.Contains(field);
        var (min, max) = unit == "cm"
            ? (isBody ? 20m : 5m, isBody ? 250m : 150m)
            : (isBody ? 8m : 2m, isBody ? 100m : 60m);

        if (number < min || number > max)
            throw JourneyValidation.Fail($"brief.sizing.{field}",
                $"{field} is outside the plausible range for {unit} ({min}-{max}).");
    }

    private int ValidateBudget(JsonNode node)
    {
        if (node is not JsonObject budget)
            throw JourneyValidation.Fail("brief.budget", "budget must be an object.");

        var obj = (JsonObject)node;
        foreach (var pair in obj)
        {
            if (!BudgetFields.Contains(pair.Key))
                throw JourneyValidation.Fail($"brief.budget.{pair.Key}", $"'{pair.Key}' is not a known budget field.");
        }

        var stateRaw = obj.TryGetPropertyValue("state", out var stateNode) ? NodeString(stateNode) : null;
        if (stateRaw is null || !JourneyEnumText.TryParse<BudgetState>(stateRaw, out var state))
            throw JourneyValidation.Fail("brief.budget.state", "state must be amount or open.");

        if (state == BudgetState.Open)
        {
            if (obj.ContainsKey("piasters"))
                throw JourneyValidation.Fail("brief.budget.piasters", "An open quote must not include piasters.");
            return 0;
        }

        if (!obj.TryGetPropertyValue("piasters", out var piastersNode) || piastersNode is null)
            throw JourneyValidation.Fail("brief.budget.piasters", "piasters must be a whole number of EGP piasters (0 or more).");

        var element = JsonSerializer.SerializeToElement(piastersNode);
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out var piasters) || piasters < 0)
            throw JourneyValidation.Fail("brief.budget.piasters", "piasters must be a whole number of EGP piasters (0 or more).");

        return piasters;
    }

    private async Task RequireAttachmentAsync(Guid id, string field, AttachmentPurpose purpose, CancellationToken ct)
    {
        var attachment = await db.Attachments
            .FirstOrDefaultAsync(a => a.Id == id && a.CustomerId == customerId, ct);

        if (attachment is null || attachment.Status != AttachmentStatus.Ready)
            throw JourneyValidation.Fail(field, "The attachment was not found or is not ready.");
        if (attachment!.Purpose != purpose)
            throw JourneyValidation.Fail(field, "The attachment purpose does not match this field.");

        ReferencedAttachmentIds.Add(id);
    }

    private static Guid? OptionalGuid(JsonObject obj, string name, string field)
    {
        if (!obj.TryGetPropertyValue(name, out var node) || node is null) return null;
        var raw = NodeString(node);
        if (!Guid.TryParse(raw, out var id))
            throw JourneyValidation.Fail(field, "Must be a valid id.");
        return id;
    }

    private static string? OptionalText(JsonObject obj, string name, int maxLength)
    {
        if (!obj.TryGetPropertyValue(name, out var node) || node is null) return null;
        var text = NodeString(node);
        if (text is null || text.Length > maxLength)
            throw JourneyValidation.Fail($"brief.{name}", $"{name} must be text of {maxLength} characters or fewer.");
        return text;
    }

    internal static string? NodeString(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
}
