namespace NasijGradProject.Domain.Localization;

public static class ErrorMessages
{
    private static readonly Dictionary<string, (string En, string Ar)> Templates = new()
    {
        [ErrorCodes.Unauthorized] = (
            "You need to be logged in to do that. Your session may have expired — log in again.",
            "يجب تسجيل الدخول أولًا. قد تكون جلستك قد انتهت — سجّل الدخول مجددًا."),

        [ErrorCodes.Forbidden] = (
            "You don't have permission to do that.",
            "ليس لديك صلاحية للقيام بذلك."),

        [ErrorCodes.NotFound] = (
            "We couldn't find '{0}'. It may have been deleted.",
            "تعذّر العثور على '{0}'. ربما تم حذفه."),

        [ErrorCodes.BadRequest] = (
            "The request was invalid.",
            "الطلب غير صالح."),

        [ErrorCodes.TooManyRequests] = (
            "Too many requests. Please slow down and try again.",
            "طلبات كثيرة جدًا. يرجى الانتظار والمحاولة مجددًا."),

        [ErrorCodes.ServerError] = (
            "Something went wrong on our side. Please try again in a moment.",
            "حدث خطأ من جهتنا. حاول مجددًا بعد قليل."),

        [ErrorCodes.RouteNotFound] = (
            "The page you're looking for doesn't exist. Check the address and try again.",
            "الصفحة التي تبحث عنها غير موجودة. تحقق من العنوان وحاول مجددًا."),

        [ErrorCodes.ValidationError] = (
            "Some fields need your attention before we can continue.",
            "بعض الحقول تحتاج إلى مراجعتك قبل المتابعة."),

        [ErrorCodes.FieldRequired] = (
            "'{0}' is required.",
            "حقل '{0}' مطلوب."),

        [ErrorCodes.InvalidValue] = (
            "'{0}' has an invalid value.",
            "قيمة حقل '{0}' غير صالحة."),

        [ErrorCodes.EmailTaken] = (
            "This email address is already registered. Try signing in instead.",
            "هذا البريد الإلكتروني مسجّل بالفعل. حاول تسجيل الدخول بدلًا من ذلك."),

        [ErrorCodes.EmailNotFound] = (
            "No account is registered with this email address.",
            "لا يوجد حساب مسجّل بهذا البريد الإلكتروني."),

        [ErrorCodes.EmailRegistered] = (
            "This email address is registered. Sign in or reset your password to continue.",
            "هذا البريد الإلكتروني مسجّل. سجّل الدخول أو استعد كلمة المرور للمتابعة."),

        [ErrorCodes.PhoneTaken] = (
            "This phone number is already registered to another account.",
            "رقم الهاتف هذا مسجّل بالفعل في حساب آخر."),

        [ErrorCodes.AccountInactive] = (
            "This account is not active. Contact support for help.",
            "هذا الحساب غير نشط. تواصل مع الدعم للمساعدة."),

        [ErrorCodes.RoleNotSeeded] = (
            "The selected role is not configured yet. Contact support.",
            "الدور المحدد غير مُعدّ بعد. تواصل مع الدعم."),

        [ErrorCodes.CurrentUserNotFound] = (
            "We couldn't find your profile. Try signing in again.",
            "تعذّر العثور على ملفك الشخصي. حاول تسجيل الدخول مجددًا."),

        [ErrorCodes.InvalidCredentials] = (
            "The email or password you entered is incorrect.",
            "البريد الإلكتروني أو كلمة المرور غير صحيحة."),

        [ErrorCodes.EmailNotVerified] = (
            "Your email address isn't verified yet. Check your inbox for the verification code.",
            "لم يتم تأكيد بريدك الإلكتروني بعد. تحقق من صندوق الوارد للحصول على رمز التأكيد."),

        [ErrorCodes.OtpInvalid] = (
            "The code you entered is incorrect.",
            "الرمز الذي أدخلته غير صحيح."),

        [ErrorCodes.OtpExpired] = (
            "This code has expired. Request a new one and try again.",
            "انتهت صلاحية هذا الرمز. اطلب رمزًا جديدًا وحاول مجددًا."),

        [ErrorCodes.ResetInvalid] = (
            "This reset request is invalid or has expired. Start again.",
            "طلب الاستعادة غير صالح أو انتهت صلاحيته. ابدأ من جديد."),

        [ErrorCodes.OtpRequestAccepted] = (
            "If the account exists and no active code is pending, we've sent a code to that email.",
            "إذا كان الحساب موجودًا ولا يوجد رمز سارٍ بالفعل، فقد أرسلنا رمزًا إلى ذلك البريد الإلكتروني."),

        [ErrorCodes.AiServiceUnavailable] = (
            "The design service is unavailable right now. Please try again in a moment.",
            "خدمة التصميم غير متاحة الآن. يرجى المحاولة بعد قليل."),

        [ErrorCodes.AiTimeout] = (
            "The design service took too long to respond. Please try again.",
            "استغرقت خدمة التصميم وقتًا طويلًا للرد. يرجى المحاولة مجددًا."),

        [ErrorCodes.AiValidationFailed] = (
            "The design service could not process the request. Check the submitted values and try again.",
            "تعذّرت على خدمة التصميم معالجة الطلب. تحقق من القيم المرسلة وحاول مجددًا."),

        [ErrorCodes.AiUpstreamError] = (
            "The design service rejected the request.",
            "رفضت خدمة التصميم الطلب."),

        [ErrorCodes.AiBadRequest] = (
            "The design service could not accept the request. Check the submitted values and try again.",
            "تعذّر على خدمة التصميم قبول الطلب. تحقق من القيم المرسلة وحاول مجددًا."),

        [ErrorCodes.AiNotFound] = (
            "The requested design asset could not be found.",
            "تعذّر العثور على عنصر التصميم المطلوب."),

        [ErrorCodes.DesignNotFound] = (
            "We couldn't find that design. It may have been deleted.",
            "تعذّر العثور على هذا التصميم. ربما تم حذفه."),

        [ErrorCodes.DesignRevisionNotFound] = (
            "We couldn't find that design revision.",
            "تعذّر العثور على نسخة التصميم هذه."),

        [ErrorCodes.DesignArchived] = (
            "This design is archived. Restore it before making changes.",
            "هذا التصميم مؤرشف. استعده قبل إجراء أي تعديلات."),

        [ErrorCodes.DesignRevisionNumberConflict] = (
            "A newer revision was added at the same time. Reload the design and try again.",
            "أُضيفت نسخة أحدث في الوقت نفسه. أعد تحميل التصميم وحاول مجددًا."),
    };

    public static string Get(string code, string locale, params object?[] args)
    {
        if (!Templates.TryGetValue(code, out var template))
            template = Templates[ErrorCodes.ServerError];

        var text = locale == "ar" ? template.Ar : template.En;
        return args.Length == 0 ? text : string.Format(text, args);
    }

    public static string ResolveLocale(string? locale) =>
        string.Equals(locale?.Trim(), "ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
}
