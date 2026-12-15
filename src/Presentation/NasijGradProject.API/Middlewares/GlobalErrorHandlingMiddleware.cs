using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;
using Npgsql;

namespace NasijGradProject.API.Middlewares;

public class GlobalErrorHandlingMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ILogger<GlobalErrorHandlingMiddleware> logger)
    {
        var locale = ErrorMessages.ResolveLocale(
            context.Request.Headers["Accept-Language"].FirstOrDefault()
            ?? context.Request.Headers["x-locale"].FirstOrDefault());

        try
        {
            await next.Invoke(context);
            if (context.Response.StatusCode == StatusCodes.Status404NotFound)
            {
                context.Response.ContentType = "application/json";
                var notFound = new ErrorResponse
                {
                    StatusCode = StatusCodes.Status404NotFound,
                    Code = ErrorCodes.RouteNotFound,
                    ErrorMessage = ErrorMessages.Get(ErrorCodes.RouteNotFound, locale)
                };
                await context.Response.WriteAsJsonAsync(notFound);
            }
        }
        catch (Exception ex)
        {
            int status;
            string code;
            object?[] args = [];
            var log = false;
            string? detail = null;

            if (ex is DbUpdateException { InnerException: PostgresException postgres }
                && postgres.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                var conflictCode = postgres.ConstraintName switch
                {
                    "IX_UserAccounts_PhoneNumber" => ErrorCodes.PhoneTaken,
                    "IX_UserAccounts_NormalizedEmail" => ErrorCodes.EmailTaken,
                    _ => ErrorCodes.BadRequest
                };

                logger.LogWarning(
                    "Unique constraint {Constraint} violated on {Method} {Path}",
                    postgres.ConstraintName,
                    context.Request.Method,
                    context.Request.Path);

                context.Response.StatusCode = StatusCodes.Status409Conflict;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new ErrorResponse
                {
                    StatusCode = StatusCodes.Status409Conflict,
                    Code = conflictCode,
                    ErrorMessage = ErrorMessages.Get(conflictCode, locale)
                });
                return;
            }

            if (ex is AiValidationException aiValidation)
            {
                logger.LogWarning(
                    "AI validation failed on {Method} {Path} with {Count} error(s)",
                    context.Request.Method,
                    context.Request.Path,
                    aiValidation.Errors.Count);

                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new ValidationErrorResponse
                {
                    StatusCode = StatusCodes.Status400BadRequest,
                    Code = ErrorCodes.AiValidationFailed,
                    ErrorMessage = ErrorMessages.Get(ErrorCodes.AiValidationFailed, locale),
                    Errors = aiValidation.Errors
                        .GroupBy(e => e.Field)
                        .Select(g => new ValidationMessage
                        {
                            Field = g.Key,
                            Errors = g.Select(e => e.Message)
                        })
                });
                return;
            }

            if (ex is ValidationException validation)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new ValidationErrorResponse
                {
                    Code = ErrorCodes.ValidationError,
                    ErrorMessage = ErrorMessages.Get(ErrorCodes.ValidationError, locale),
                    Errors = validation.Errors.GroupBy(f => f.PropertyName).Select(g => new ValidationMessage
                    {
                        Field = g.Key,
                        Errors = g.Select(f => f.ErrorMessage)
                    })
                });
                return;
            }

            if (ex is AppException app)
            {
                status = app switch
                {
                    NotFoundException => StatusCodes.Status404NotFound,
                    BadRequestException => StatusCodes.Status400BadRequest,
                    ConflictException => StatusCodes.Status409Conflict,
                    UnAuthorizedException => StatusCodes.Status401Unauthorized,
                    ForbiddenException => StatusCodes.Status403Forbidden,
                    TooManyRequestsException => StatusCodes.Status429TooManyRequests,
                    PreconditionFailedException => StatusCodes.Status412PreconditionFailed,
                    PreconditionRequiredException => StatusCodes.Status428PreconditionRequired,
                    PayloadTooLargeException => StatusCodes.Status413PayloadTooLarge,
                    ServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
                    AiBadRequestException => StatusCodes.Status400BadRequest,
                    AiNotFoundException => StatusCodes.Status404NotFound,
                    AiServiceUnavailableException => StatusCodes.Status502BadGateway,
                    AiTimeoutException => StatusCodes.Status504GatewayTimeout,
                    _ => StatusCodes.Status500InternalServerError
                };
                code = status == StatusCodes.Status500InternalServerError ? ErrorCodes.ServerError : app.Code;
                args = app.Args;
                detail = app switch
                {
                    AiBadRequestException bad => bad.Detail,
                    AiNotFoundException missing => missing.Detail,
                    AiServiceUnavailableException unavailable => unavailable.Detail,
                    _ => null
                };
                log = status == StatusCodes.Status500InternalServerError;
            }
            else
            {
                status = StatusCodes.Status500InternalServerError;
                code = ErrorCodes.ServerError;
                log = true;
            }

            if (log)
                logger.LogError(ex, "Unhandled error {Code} on {Method} {Path}", code, context.Request.Method, context.Request.Path);
            else
                logger.LogWarning("Handled error {Code} on {Method} {Path}: {Reason}",
                    code, context.Request.Method, context.Request.Path, ex.Message);

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";

            var response = new ErrorResponse
            {
                StatusCode = status,
                Code = code,
                ErrorMessage = ErrorMessages.Get(code, locale, args),
                Detail = detail
            };

            await context.Response.WriteAsJsonAsync(response);
        }
    }
}

