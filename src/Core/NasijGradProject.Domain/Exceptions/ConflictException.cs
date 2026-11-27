using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Domain.Exceptions;

public class ConflictException(string code, params object?[] args) : AppException(code, args)
{
}
