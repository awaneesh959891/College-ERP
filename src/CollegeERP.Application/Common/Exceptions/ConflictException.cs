using System.Net;

namespace CollegeERP.Application.Common.Exceptions;

public sealed class ConflictException(string message)
    : AppException(message, HttpStatusCode.Conflict, "resource_conflict");
