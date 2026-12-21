using System.Net;

namespace CollegeERP.Application.Common.Exceptions;

public sealed class ValidationException : AppException
{
    public ValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation failures occurred.", HttpStatusCode.BadRequest, "validation_error")
    {
        Errors = new Dictionary<string, string[]>(errors, StringComparer.Ordinal);
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
