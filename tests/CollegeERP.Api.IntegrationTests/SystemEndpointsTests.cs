using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Domain.Platform;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class SystemEndpointsTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task AliveEndpoint_ShouldReturnHealthy()
    {
        var response = await _client.GetAsync("/alive");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("Healthy");
    }

    [Fact]
    public async Task GetStatus_ShouldReturnConnectedStatus_AndCorrelationHeaders()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/system/status");
        request.Headers.Add("X-Correlation-Id", "integration-test-corr-001");

        var response = await _client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.TryGetValues("X-Correlation-Id", out var corrValues).ShouldBeTrue();
        corrValues!.ShouldContain("integration-test-corr-001");
        response.Headers.Contains("api-supported-versions").ShouldBeTrue();

        var dto = await response.Content.ReadFromJsonAsync<SystemStatusDto>();
        dto.ShouldNotBeNull();
        dto.ServiceName.ShouldBe("CollegeERP Platform API");
        dto.Database.IsConnected.ShouldBeTrue();
        dto.OverallStatus.ShouldBe("Healthy");
        dto.Modules.ShouldContain(m => m.Key == "platform");
    }

    [Fact]
    public async Task GetHealth_ShouldReturnChecks()
    {
        var response = await _client.GetAsync("/api/v1/system/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<SystemHealthDto>();
        dto.ShouldNotBeNull();
        dto.Checks.ShouldContain(c => c.Name == "self" && c.Status == "Healthy");
        dto.Checks.ShouldContain(c => c.Name == "sqlserver" && c.Status == "Healthy");
    }

    [Fact]
    public async Task ValidateProbe_WithValidPayload_ShouldReturn200()
    {
        var payload = new ValidationProbeRequest("phase1-check", "admin@collegeerp.edu", 3);

        var response = await _client.PostAsJsonAsync("/api/v1/system/validate-probe", payload);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<ValidationProbeResponse>();
        dto.ShouldNotBeNull();
        dto.Validated.ShouldBeTrue();
        dto.CorrelationTag.ShouldBe("phase1-check");
    }

    [Fact]
    public async Task ValidateProbe_WithInvalidPayload_ShouldReturnRfc7807ValidationProblemDetails()
    {
        var payload = new ValidationProbeRequest("!", "invalid-email", 10);

        var response = await _client.PostAsJsonAsync("/api/v1/system/validate-probe", payload);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("title").GetString().ShouldBe("Validation Failed");
        json.GetProperty("status").GetInt32().ShouldBe(400);
        json.GetProperty("errorCode").GetString().ShouldBe("validation_error");
        json.TryGetProperty("correlationId", out _).ShouldBeTrue();
        json.TryGetProperty("errors", out var errors).ShouldBeTrue();
        errors.TryGetProperty("correlationTag", out _).ShouldBeTrue();
        errors.TryGetProperty("sampleEmail", out _).ShouldBeTrue();
        errors.TryGetProperty("priority", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task GetAuditLogs_ShouldReturnPagedResults()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            db.AuditLogs.Add(AuditLog.Create(
                null,
                "integration-runner",
                "SEED",
                "Platform",
                "1",
                "corr-seed",
                null,
                DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
        }

        var response = await _client.GetAsync("/api/v1/system/audit-logs?pageNumber=1&pageSize=10&searchTerm=integration-runner");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<AuditLogDto>>();
        paged.ShouldNotBeNull();
        paged.TotalCount.ShouldBeGreaterThanOrEqualTo(1);
        paged.Items.ShouldContain(x => x.ActorId == "integration-runner");
    }

    [Fact]
    public async Task OpenApiDocument_ShouldBeAvailableInDevelopment()
    {
        var response = await _client.GetAsync("/openapi/v1.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.ShouldContain("/api/v1/system/status");
    }
}
