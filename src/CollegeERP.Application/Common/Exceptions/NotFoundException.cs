using System.Net;

namespace CollegeERP.Application.Common.Exceptions;

public sealed class NotFoundException(string resourceName, object key)
    : AppException($"{resourceName} ({key}) was not found.", HttpStatusCode.NotFound, "resource_not_found");
