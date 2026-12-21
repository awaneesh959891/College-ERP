using System.Net;

namespace CollegeERP.Application.Common.Exceptions;

public sealed class TenantIsolationException(string message = "Cross-tenant data access or mutation is prohibited.")
    : AppException(message, HttpStatusCode.Forbidden, "tenant_isolation_violation");
