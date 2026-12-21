using System.Net;

namespace CollegeERP.Application.Common.Exceptions;

public sealed class AuthenticationFailedException(
    string message = "Authentication failed.",
    string errorCode = "authentication_failed")
    : AppException(message, HttpStatusCode.Unauthorized, errorCode);
