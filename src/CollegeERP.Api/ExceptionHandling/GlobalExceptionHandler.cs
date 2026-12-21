using System.Diagnostics;
using CollegeERP.Api.Middleware;
using CollegeERP.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CollegeERP.Api.ExceptionHandling;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId = httpContext.Items[CorrelationIdMiddleware.ItemKey]?.ToString()
                            ?? httpContext.TraceIdentifier;

        var (statusCode, title, detail, errorCode, errors) = MapException(exception);

        if (statusCode >= 500)
        {
            logger.LogError(
                exception,
                "Unhandled server exception ({ErrorCode}) for {Method} {Path} [CorrelationId={CorrelationId}]",
                errorCode,
                httpContext.Request.Method,
                httpContext.Request.Path,
                correlationId);
        }
        else
        {
            logger.LogWarning(
                "Handled client exception ({ErrorCode}, Status={StatusCode}) for {Method} {Path} [CorrelationId={CorrelationId}]: {Message}",
                errorCode,
                statusCode,
                httpContext.Request.Method,
                httpContext.Request.Path,
                correlationId,
                exception.Message);
        }

        ProblemDetails problemDetails = errors is not null
            ? new HttpValidationProblemDetails(errors)
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Type = $"https://httpstatuses.com/{statusCode}",
                Instance = httpContext.Request.Path
            }
            : new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Type = $"https://httpstatuses.com/{statusCode}",
                Instance = httpContext.Request.Path
            };

        problemDetails.Extensions["errorCode"] = errorCode;
        problemDetails.Extensions["correlationId"] = correlationId;
        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        problemDetails.Extensions["timestamp"] = DateTimeOffset.UtcNow;

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private (int StatusCode, string Title, string Detail, string ErrorCode, IDictionary<string, string[]>? Errors)
        MapException(Exception exception) =>
        exception switch
        {
            ValidationException validationEx => (
                StatusCodes.Status400BadRequest,
                "Validation Failed",
                validationEx.Message,
                validationEx.ErrorCode,
                new Dictionary<string, string[]>(validationEx.Errors, StringComparer.Ordinal)),

            AppException appEx => (
                (int)appEx.StatusCode,
                GetTitleForStatus((int)appEx.StatusCode),
                appEx.Message,
                appEx.ErrorCode,
                null),

            SqlException => (
                StatusCodes.Status503ServiceUnavailable,
                "Database Unavailable",
                "The database service is temporarily unavailable. Please verify SQL Server connectivity.",
                "database_unavailable",
                null),

            OperationCanceledException => (
                StatusCodes.Status499ClientClosedRequest,
                "Request Cancelled",
                "The request was cancelled by the client.",
                "request_cancelled",
                null),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred. Reference the correlationId when contacting support.",
                "internal_server_error",
                null)
        };

    private static string GetTitleForStatus(int statusCode) => statusCode switch
    {
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Resource Not Found",
        409 => "Conflict",
        _ => "Application Error"
    };
}
