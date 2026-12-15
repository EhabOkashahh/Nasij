namespace NasijGradProject.Domain.Localization;

public static class ErrorCodes
{
    public const string Unauthorized = "unauthorized";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string BadRequest = "bad_request";
    public const string ServerError = "server_error";
    public const string RouteNotFound = "route_not_found";
    public const string ValidationError = "validation_error";
    public const string FieldRequired = "field_required";
    public const string InvalidValue = "invalid_value";
    public const string TooManyRequests = "too_many_requests";
    public const string EmailTaken = "email_taken";
    public const string EmailNotFound = "email_not_found";
    public const string EmailRegistered = "email_registered";
    public const string PhoneTaken = "phone_taken";
    public const string AccountInactive = "account_inactive";
    public const string RoleNotSeeded = "role_not_seeded";
    public const string CurrentUserNotFound = "current_user_not_found";
    public const string InvalidCredentials = "invalid_credentials";
    public const string EmailNotVerified = "email_not_verified";
    public const string OtpInvalid = "otp_invalid";
    public const string OtpExpired = "otp_expired";
    public const string ResetInvalid = "reset_invalid";
    public const string OtpRequestAccepted = "otp_request_accepted";
    public const string AiServiceUnavailable = "ai_service_unavailable";
    public const string AiTimeout = "ai_timeout";
    public const string AiValidationFailed = "ai_validation_failed";
    public const string AiUpstreamError = "ai_upstream_error";
    public const string AiBadRequest = "ai_bad_request";
    public const string AiNotFound = "ai_not_found";
    public const string DesignNotFound = "design_not_found";
    public const string DesignRevisionNotFound = "design_revision_not_found";
    public const string DesignArchived = "design_archived";
    public const string DesignRevisionNumberConflict = "design_revision_number_conflict";

    // Customer design journey
    public const string DesignerNotFound = "designer_not_found";
    public const string MeasurementProfileNotFound = "measurement_profile_not_found";
    public const string AttachmentNotFound = "attachment_not_found";
    public const string AttachmentInUse = "attachment_in_use";
    public const string AttachmentTooLarge = "attachment_too_large";
    public const string AttachmentTypeNotAllowed = "attachment_type_not_allowed";
    public const string StorageNotConfigured = "storage_not_configured";
    public const string DraftNotFound = "draft_not_found";
    public const string DraftSubmitted = "draft_submitted";
    public const string DraftAlreadySubmitted = "draft_already_submitted";
    public const string PreconditionRequired = "precondition_required";
    public const string PreconditionFailed = "precondition_failed";
    public const string IdempotencyKeyReused = "idempotency_key_reused";
    public const string IdempotencyKeyRequired = "idempotency_key_required";
    public const string RequestNotFound = "request_not_found";
    public const string InvalidStatusTransition = "invalid_status_transition";
    public const string ShirtSizingRequiresApproval = "shirt_sizing_requires_approval";
    public const string DesignOptionUnavailable = "design_option_unavailable";
    public const string JourneyValidationFailed = "journey_validation_failed";
}
