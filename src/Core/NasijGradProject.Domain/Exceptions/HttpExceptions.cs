namespace NasijGradProject.Domain.Exceptions;

public class PreconditionFailedException(string code, params object?[] args) : AppException(code, args)
{
}

public class PreconditionRequiredException(string code, params object?[] args) : AppException(code, args)
{
}

public class PayloadTooLargeException(string code, params object?[] args) : AppException(code, args)
{
}

public class ServiceUnavailableException(string code, params object?[] args) : AppException(code, args)
{
}
