using System.Net;

namespace CollegeERP.Application.Common.Exceptions;

public sealed class ForbiddenAccessException(string message = "You do not have permission to access this resource.")
    : AppException(message, HttpStatusCode.Forbidden, "forbidden_access");
