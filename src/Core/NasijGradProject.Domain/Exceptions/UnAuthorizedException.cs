using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Domain.Exceptions;

public class UnAuthorizedException(string code = ErrorCodes.Unauthorized, params object?[] args) : AppException(code, args)
{
}
