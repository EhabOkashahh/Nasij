namespace NasijGradProject.Domain.Localization;

public static class ErrorMessages
{
    private static readonly Dictionary<string, (string En, string Ar)> Templates = new()
    {
        [ErrorCodes.Unauthorized] = (
            "You need to be logged in to do that. Your session may have expired ÔÇö log in again.",
            "┘èÏ¼Ï¿ Ï¬Ï│Ï¼┘è┘ä Ïº┘äÏ»Ï«┘ê┘ä Ïú┘ê┘ä┘ïÏº. ┘éÏ» Ï¬┘â┘ê┘å Ï¼┘äÏ│Ï¬┘â ┘éÏ» Ïº┘åÏ¬┘çÏ¬ ÔÇö Ï│Ï¼┘æ┘ä Ïº┘äÏ»Ï«┘ê┘ä ┘àÏ¼Ï»Ï»┘ïÏº."),

        [ErrorCodes.Forbidden] = (
            "You don't have permission to do that.",
            "┘ä┘èÏ│ ┘äÏ»┘è┘â ÏÁ┘äÏºÏ¡┘èÏ® ┘ä┘ä┘é┘èÏº┘à Ï¿Ï░┘ä┘â."),

        [ErrorCodes.NotFound] = (
            "We couldn't find '{0}'. It may have been deleted.",
            "Ï¬Ï╣Ï░┘æÏ▒ Ïº┘äÏ╣Ï½┘êÏ▒ Ï╣┘ä┘ë '{0}'. Ï▒Ï¿┘àÏº Ï¬┘à Ï¡Ï░┘ü┘ç."),

        [ErrorCodes.BadRequest] = (
            "The request was invalid.",
            "Ïº┘äÏÀ┘äÏ¿ Ï║┘èÏ▒ ÏÁÏº┘äÏ¡."),

        [ErrorCodes.TooManyRequests] = (
            "Too many requests. Please slow down and try again.",
            "ÏÀ┘äÏ¿ÏºÏ¬ ┘âÏ½┘èÏ▒Ï® Ï¼Ï»┘ïÏº. ┘èÏ▒Ï¼┘ë Ïº┘äÏº┘åÏ¬Ï©ÏºÏ▒ ┘êÏº┘ä┘àÏ¡Ïº┘ê┘äÏ® ┘àÏ¼Ï»Ï»┘ïÏº."),

        [ErrorCodes.ServerError] = (
            "Something went wrong on our side. Please try again in a moment.",
            "Ï¡Ï»Ï½ Ï«ÏÀÏú ┘à┘å Ï¼┘çÏ¬┘åÏº. Ï¡Ïº┘ê┘ä ┘àÏ¼Ï»Ï»┘ïÏº Ï¿Ï╣Ï» ┘é┘ä┘è┘ä."),

        [ErrorCodes.RouteNotFound] = (
            "The page you're looking for doesn't exist. Check the address and try again.",
            "Ïº┘äÏÁ┘üÏ¡Ï® Ïº┘äÏ¬┘è Ï¬Ï¿Ï¡Ï½ Ï╣┘å┘çÏº Ï║┘èÏ▒ ┘à┘êÏ¼┘êÏ»Ï®. Ï¬Ï¡┘é┘é ┘à┘å Ïº┘äÏ╣┘å┘êÏº┘å ┘êÏ¡Ïº┘ê┘ä ┘àÏ¼Ï»Ï»┘ïÏº."),

        [ErrorCodes.ValidationError] = (
            "Some fields need your attention before we can continue.",
            "Ï¿Ï╣ÏÂ Ïº┘äÏ¡┘é┘ê┘ä Ï¬Ï¡Ï¬ÏºÏ¼ ÏÑ┘ä┘ë ┘àÏ▒ÏºÏ¼Ï╣Ï¬┘â ┘éÏ¿┘ä Ïº┘ä┘àÏ¬ÏºÏ¿Ï╣Ï®."),

        [ErrorCodes.FieldRequired] = (
            "'{0}' is required.",
            "Ï¡┘é┘ä '{0}' ┘àÏÀ┘ä┘êÏ¿."),

        [ErrorCodes.InvalidValue] = (
            "'{0}' has an invalid value.",
            "┘é┘è┘àÏ® Ï¡┘é┘ä '{0}' Ï║┘èÏ▒ ÏÁÏº┘äÏ¡Ï®."),

        [ErrorCodes.EmailTaken] = (
            "This email address is already registered. Try signing in instead.",
            "┘çÏ░Ïº Ïº┘äÏ¿Ï▒┘èÏ» Ïº┘äÏÑ┘ä┘âÏ¬Ï▒┘ê┘å┘è ┘àÏ│Ï¼┘æ┘ä Ï¿Ïº┘ä┘üÏ╣┘ä. Ï¡Ïº┘ê┘ä Ï¬Ï│Ï¼┘è┘ä Ïº┘äÏ»Ï«┘ê┘ä Ï¿Ï»┘ä┘ïÏº ┘à┘å Ï░┘ä┘â."),

        [ErrorCodes.EmailNotFound] = (
            "No account is registered with this email address.",
            "لا يوجد حساب مسجّل بهذا البريد الإلكتروني."),

        [ErrorCodes.EmailRegistered] = (
            "This email address is registered. Sign in or reset your password to continue.",
            "هذا البريد الإلكتروني مسجّل. سجّل الدخول أو استعد كلمة المرور للمتابعة."),

        [ErrorCodes.PhoneTaken] = (
            "This phone number is already registered to another account.",
            "Ï▒┘é┘à Ïº┘ä┘çÏºÏ¬┘ü ┘çÏ░Ïº ┘àÏ│Ï¼┘æ┘ä Ï¿Ïº┘ä┘üÏ╣┘ä ┘ü┘è Ï¡Ï│ÏºÏ¿ ÏóÏ«Ï▒."),

        [ErrorCodes.AccountInactive] = (
            "This account is not active. Contact support for help.",
            "┘çÏ░Ïº Ïº┘äÏ¡Ï│ÏºÏ¿ Ï║┘èÏ▒ ┘åÏ┤ÏÀ. Ï¬┘êÏºÏÁ┘ä ┘àÏ╣ Ïº┘äÏ»Ï╣┘à ┘ä┘ä┘àÏ│ÏºÏ╣Ï»Ï®."),

        [ErrorCodes.RoleNotSeeded] = (
            "The selected role is not configured yet. Contact support.",
            "Ïº┘äÏ»┘êÏ▒ Ïº┘ä┘àÏ¡Ï»Ï» Ï║┘èÏ▒ ┘à┘ÅÏ╣Ï»┘æ Ï¿Ï╣Ï». Ï¬┘êÏºÏÁ┘ä ┘àÏ╣ Ïº┘äÏ»Ï╣┘à."),

        [ErrorCodes.CurrentUserNotFound] = (
            "We couldn't find your profile. Try signing in again.",
            "Ï¬Ï╣Ï░┘æÏ▒ Ïº┘äÏ╣Ï½┘êÏ▒ Ï╣┘ä┘ë ┘à┘ä┘ü┘â Ïº┘äÏ┤Ï«ÏÁ┘è. Ï¡Ïº┘ê┘ä Ï¬Ï│Ï¼┘è┘ä Ïº┘äÏ»Ï«┘ê┘ä ┘àÏ¼Ï»Ï»┘ïÏº."),

        [ErrorCodes.InvalidCredentials] = (
            "The email or password you entered is incorrect.",
            "Ïº┘äÏ¿Ï▒┘èÏ» Ïº┘äÏÑ┘ä┘âÏ¬Ï▒┘ê┘å┘è Ïú┘ê ┘â┘ä┘àÏ® Ïº┘ä┘àÏ▒┘êÏ▒ Ï║┘èÏ▒ ÏÁÏ¡┘èÏ¡Ï®."),

        [ErrorCodes.EmailNotVerified] = (
            "Your email address isn't verified yet. Check your inbox for the verification code.",
            "┘ä┘à ┘èÏ¬┘à Ï¬Ïú┘â┘èÏ» Ï¿Ï▒┘èÏ»┘â Ïº┘äÏÑ┘ä┘âÏ¬Ï▒┘ê┘å┘è Ï¿Ï╣Ï». Ï¬Ï¡┘é┘é ┘à┘å ÏÁ┘åÏ»┘ê┘é Ïº┘ä┘êÏºÏ▒Ï» ┘ä┘äÏ¡ÏÁ┘ê┘ä Ï╣┘ä┘ë Ï▒┘àÏ▓ Ïº┘äÏ¬Ïú┘â┘èÏ»."),

        [ErrorCodes.OtpInvalid] = (
            "The code you entered is incorrect.",
            "Ïº┘äÏ▒┘àÏ▓ Ïº┘äÏ░┘è ÏúÏ»Ï«┘äÏ¬┘ç Ï║┘èÏ▒ ÏÁÏ¡┘èÏ¡."),

        [ErrorCodes.OtpExpired] = (
            "This code has expired. Request a new one and try again.",
            "Ïº┘åÏ¬┘çÏ¬ ÏÁ┘äÏºÏ¡┘èÏ® ┘çÏ░Ïº Ïº┘äÏ▒┘àÏ▓. ÏºÏÀ┘äÏ¿ Ï▒┘àÏ▓┘ïÏº Ï¼Ï»┘èÏ»┘ïÏº ┘êÏ¡Ïº┘ê┘ä ┘àÏ¼Ï»Ï»┘ïÏº."),

        [ErrorCodes.ResetInvalid] = (
            "This reset request is invalid or has expired. Start again.",
            "ÏÀ┘äÏ¿ Ïº┘äÏºÏ│Ï¬Ï╣ÏºÏ»Ï® Ï║┘èÏ▒ ÏÁÏº┘äÏ¡ Ïú┘ê Ïº┘åÏ¬┘çÏ¬ ÏÁ┘äÏºÏ¡┘èÏ¬┘ç. ÏºÏ¿Ï»Ïú ┘à┘å Ï¼Ï»┘èÏ»."),

        [ErrorCodes.OtpRequestAccepted] = (
            "If the account exists and no active code is pending, we've sent a code to that email.",
            "ÏÑÏ░Ïº ┘âÏº┘å Ïº┘äÏ¡Ï│ÏºÏ¿ ┘à┘êÏ¼┘êÏ»┘ïÏº ┘ê┘äÏº ┘è┘êÏ¼Ï» Ï▒┘àÏ▓ Ï│ÏºÏ▒┘ì Ï¿Ïº┘ä┘üÏ╣┘äÏî ┘ü┘éÏ» ÏúÏ▒Ï│┘ä┘åÏº Ï▒┘àÏ▓┘ïÏº ÏÑ┘ä┘ë Ï░┘ä┘â Ïº┘äÏ¿Ï▒┘èÏ» Ïº┘äÏÑ┘ä┘âÏ¬Ï▒┘ê┘å┘è."),

        [ErrorCodes.AiServiceUnavailable] = (
            "The design service is unavailable right now. Please try again in a moment.",
            "Ï«Ï»┘àÏ® Ïº┘äÏ¬ÏÁ┘à┘è┘à Ï║┘èÏ▒ ┘àÏ¬ÏºÏ¡Ï® Ïº┘äÏó┘å. ┘èÏ▒Ï¼┘ë Ïº┘ä┘àÏ¡Ïº┘ê┘äÏ® Ï¿Ï╣Ï» ┘é┘ä┘è┘ä."),

        [ErrorCodes.AiTimeout] = (
            "The design service took too long to respond. Please try again.",
            "ÏºÏ│Ï¬Ï║Ï▒┘éÏ¬ Ï«Ï»┘àÏ® Ïº┘äÏ¬ÏÁ┘à┘è┘à ┘ê┘éÏ¬┘ïÏº ÏÀ┘ê┘è┘ä┘ïÏº ┘ä┘äÏ▒Ï». ┘èÏ▒Ï¼┘ë Ïº┘ä┘àÏ¡Ïº┘ê┘äÏ® ┘àÏ¼Ï»Ï»┘ïÏº."),

        [ErrorCodes.AiValidationFailed] = (
            "The design service could not process the request. Check the submitted values and try again.",
            "Ï¬Ï╣Ï░┘æÏ▒Ï¬ Ï╣┘ä┘ë Ï«Ï»┘àÏ® Ïº┘äÏ¬ÏÁ┘à┘è┘à ┘àÏ╣Ïº┘äÏ¼Ï® Ïº┘äÏÀ┘äÏ¿. Ï¬Ï¡┘é┘é ┘à┘å Ïº┘ä┘é┘è┘à Ïº┘ä┘àÏ▒Ï│┘äÏ® ┘êÏ¡Ïº┘ê┘ä ┘àÏ¼Ï»Ï»┘ïÏº."),

        [ErrorCodes.AiUpstreamError] = (
            "The design service rejected the request.",
            "Ï▒┘üÏÂÏ¬ Ï«Ï»┘àÏ® Ïº┘äÏ¬ÏÁ┘à┘è┘à Ïº┘äÏÀ┘äÏ¿."),

        [ErrorCodes.AiBadRequest] = (
            "The design service could not accept the request. Check the submitted values and try again.",
            "Ï¬Ï╣Ï░┘æÏ▒ Ï╣┘ä┘ë Ï«Ï»┘àÏ® Ïº┘äÏ¬ÏÁ┘à┘è┘à ┘éÏ¿┘ê┘ä Ïº┘äÏÀ┘äÏ¿. Ï¬Ï¡┘é┘é ┘à┘å Ïº┘ä┘é┘è┘à Ïº┘ä┘àÏ▒Ï│┘äÏ® ┘êÏ¡Ïº┘ê┘ä ┘àÏ¼Ï»Ï»┘ïÏº."),

        [ErrorCodes.AiNotFound] = (
            "The requested design asset could not be found.",
            "Ï¬Ï╣Ï░┘æÏ▒ Ïº┘äÏ╣Ï½┘êÏ▒ Ï╣┘ä┘ë Ï╣┘åÏÁÏ▒ Ïº┘äÏ¬ÏÁ┘à┘è┘à Ïº┘ä┘àÏÀ┘ä┘êÏ¿."),

        [ErrorCodes.DesignNotFound] = (
            "We couldn't find that design. It may have been deleted.",
            "Ï¬Ï╣Ï░┘æÏ▒ Ïº┘äÏ╣Ï½┘êÏ▒ Ï╣┘ä┘ë ┘çÏ░Ïº Ïº┘äÏ¬ÏÁ┘à┘è┘à. Ï▒Ï¿┘àÏº Ï¬┘à Ï¡Ï░┘ü┘ç."),

        [ErrorCodes.DesignRevisionNotFound] = (
            "We couldn't find that design revision.",
            "Ï¬Ï╣Ï░┘æÏ▒ Ïº┘äÏ╣Ï½┘êÏ▒ Ï╣┘ä┘ë ┘åÏ│Ï«Ï® Ïº┘äÏ¬ÏÁ┘à┘è┘à ┘çÏ░┘ç."),

        [ErrorCodes.DesignArchived] = (
            "This design is archived. Restore it before making changes.",
            "┘çÏ░Ïº Ïº┘äÏ¬ÏÁ┘à┘è┘à ┘àÏñÏ▒Ï┤┘ü. ÏºÏ│Ï¬Ï╣Ï»┘ç ┘éÏ¿┘ä ÏÑÏ¼Ï▒ÏºÏí Ïú┘è Ï¬Ï╣Ï»┘è┘äÏºÏ¬."),

        [ErrorCodes.DesignRevisionNumberConflict] = (
            "A newer revision was added at the same time. Reload the design and try again.",
            "Ïú┘ÅÏÂ┘è┘üÏ¬ ┘åÏ│Ï«Ï® ÏúÏ¡Ï»Ï½ ┘ü┘è Ïº┘ä┘ê┘éÏ¬ ┘å┘üÏ│┘ç. ÏúÏ╣Ï» Ï¬Ï¡┘à┘è┘ä Ïº┘äÏ¬ÏÁ┘à┘è┘à ┘êÏ¡Ïº┘ê┘ä ┘àÏ¼Ï»Ï»┘ïÏº."),
    };

    public static string Get(string code, string locale, params object?[] args)
    {
        if (!Templates.TryGetValue(code, out var template))
            template = Templates[ErrorCodes.ServerError];

        var text = locale == "ar" ? template.Ar : template.En;
        return args.Length == 0 ? text : string.Format(text, args);
    }

    public static string ResolveLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
            return "en";

        var primary = locale.Split(',', 2)[0].Trim().Split('-', 2)[0].Trim();
        return string.Equals(primary, "ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
    }
}

