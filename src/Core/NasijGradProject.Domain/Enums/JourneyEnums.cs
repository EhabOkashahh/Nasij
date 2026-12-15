using System.Text.Json;

namespace NasijGradProject.Domain.Enums;

/// <summary>Stable names for the customer design journey. Stored as text, never as ordinal.</summary>
public static class JourneyEnumText
{
    public static string ToApi<T>(T value) where T : struct, Enum =>
        JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    public static bool TryParse<T>(string? raw, out T value) where T : struct, Enum
    {
        value = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        return Enum.TryParse(raw, ignoreCase: false, out value)
               && Enum.IsDefined(value)
               && string.Equals(ToApi(value), raw, StringComparison.Ordinal);
    }
}

public enum JourneyStep
{
    Designer,
    StartingMethod,
    Garment,
    Style,
    Color,
    Fit,
    Material,
    Details,
    Extras,
    Sizing,
    Deadline,
    Budget,
    Confirm
}

public enum StartingMethod
{
    DirectPiece,
    PhotoReference,
    OccasionDiscovery,
    WrittenIdea,
    VoiceIdea
}

public enum BriefSizingMethod
{
    GlobalSize,
    Guided,
    Deferred
}

public enum MeasurementProfileMethod
{
    Guided,
    Deferred
}

public enum SizingUnit
{
    Cm,
    In
}

public enum BudgetState
{
    Amount,
    Open
}

public enum ChoiceState
{
    Selected,
    Delegated
}

public enum DeadlinePreference
{
    Flexible,
    SpecificDate
}

public enum AttachmentPurpose
{
    Inspiration,
    PhotoReference,
    DesignReference,
    Logo,
    VoiceNote
}

public enum AttachmentStatus
{
    Ready
}

public enum DraftStatus
{
    Draft,
    Submitted
}

public enum RequestStatus
{
    Submitted,
    InReview,
    NeedsClarification,
    Accepted,
    Declined,
    Cancelled
}

public enum RequestActorRole
{
    Customer,
    Designer
}

public enum DesignerTransition
{
    InReview,
    NeedsClarification,
    Accepted,
    Declined
}
