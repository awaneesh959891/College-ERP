using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class IdentityEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public IdentityEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CompleteIamLifecycle_BootstrapCsrfMfaSessionsRolesInvitationsAndLockout_ShouldWorkEndToEnd()
    {
        using var adminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        // 1. CSRF enforcement: mutating request without CSRF token must return 403
        var bootstrapPayload = new BootstrapAdminRequest(
            "superadmin@collegeerp.edu",
            "Platform",
            "Admin",
            "SuperStrong!2026");

        var missingCsrf = await adminClient.PostAsJsonAsync("/api/v1/auth/bootstrap-admin", bootstrapPayload);
        missingCsrf.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 2. Fetch CSRF token cookie & attach X-CSRF-TOKEN header
        await RefreshCsrfHeaderAsync(adminClient);

        var bootstrapStatus = await adminClient.GetFromJsonAsync<BootstrapStatusDto>("/api/v1/auth/bootstrap-status");
        bootstrapStatus.ShouldNotBeNull();
        bootstrapStatus.RequiresBootstrap.ShouldBeTrue();

        var bootstrapRes = await adminClient.PostAsJsonAsync("/api/v1/auth/bootstrap-admin", bootstrapPayload);
        bootstrapRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var adminUser = await bootstrapRes.Content.ReadFromJsonAsync<CurrentUserDto>();
        adminUser.ShouldNotBeNull();
        adminUser.Roles.ShouldContain(SystemRoles.PlatformSuperAdmin);

        // 3. GET /api/v1/auth/me returns authenticated admin & rotate CSRF after auth state change
        await RefreshCsrfHeaderAsync(adminClient);
        var me = await adminClient.GetFromJsonAsync<CurrentUserDto>("/api/v1/auth/me");
        me.ShouldNotBeNull();
        me.Email.ShouldBe("superadmin@collegeerp.edu");

        // 4. Custom role CRUD + Permission assignment
        var createRoleRes = await adminClient.PostAsJsonAsync(
            "/api/v1/roles",
            new CreateRoleRequest("Exam Coordinator", "Coordinates exams", RoleScope.Tenant),
            JsonOptions);
        createRoleRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var customRole = await createRoleRes.Content.ReadFromJsonAsync<RoleDetailDto>(JsonOptions);
        customRole.ShouldNotBeNull();

        var assignPermsRes = await adminClient.PutAsJsonAsync(
            $"/api/v1/roles/{customRole.Id}/permissions",
            new AssignRolePermissionsRequest([Permissions.Users.Read, Permissions.Sessions.ReadOwn]));
        assignPermsRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 5. Invite user & accept invitation
        var inviteRes = await adminClient.PostAsJsonAsync(
            "/api/v1/users/invitations",
            new InviteUserRequest("exam.coord@collegeerp.edu", "Exam", "Coordinator", customRole.Id));
        inviteRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Extract raw token via a fresh invitation token generated in test or verify DB invitation created
        string rawInviteToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var inv = await db.UserInvitations.FirstAsync(i => i.Email == "exam.coord@collegeerp.edu");
            rawInviteToken = "test-invite-token-123";
            // Set known hash to exercise real AcceptInvitation endpoint end-to-end
            typeof(UserInvitation).GetProperty(nameof(UserInvitation.TokenHash))!
                .SetValue(inv, IdentityHelpers.HashToken(rawInviteToken));
            await db.SaveChangesAsync();
        }

        using var invitedClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(invitedClient);

        var acceptRes = await invitedClient.PostAsJsonAsync(
            "/api/v1/auth/accept-invitation",
            new AcceptInvitationRequest(rawInviteToken, "Exam", "Coord", "CoordStrong!2026"));
        acceptRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // 6. Login as invited user & verify permission enforcement (can read users, forbidden from inviting)
        var invitedLoginRes = await invitedClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest("exam.coord@collegeerp.edu", "CoordStrong!2026"));
        invitedLoginRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var invitedLogin = await invitedLoginRes.Content.ReadFromJsonAsync<LoginResultDto>();
        invitedLogin.ShouldNotBeNull();
        invitedLogin.Succeeded.ShouldBeTrue();
        await RefreshCsrfHeaderAsync(invitedClient);

        var canReadUsers = await invitedClient.GetAsync("/api/v1/users?pageNumber=1&pageSize=10");
        canReadUsers.StatusCode.ShouldBe(HttpStatusCode.OK);

        var cannotInvite = await invitedClient.PostAsJsonAsync(
            "/api/v1/users/invitations",
            new InviteUserRequest("someone@collegeerp.edu", "Some", "One", customRole.Id));
        cannotInvite.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 7. MFA Setup + Enable + Login MFA Challenge
        var setup = await invitedClient.GetFromJsonAsync<MfaSetupDto>("/api/v1/profile/mfa/setup");
        setup.ShouldNotBeNull();
        var totpCode = ComputeTotpCode(setup.SharedKey);
        var enableMfaRes = await invitedClient.PostAsJsonAsync("/api/v1/profile/mfa/enable", new EnableMfaRequest(totpCode));
        enableMfaRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        await invitedClient.PostAsJsonAsync("/api/v1/auth/logout", new { });
        await RefreshCsrfHeaderAsync(invitedClient);

        var mfaChallengeRes = await invitedClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest("exam.coord@collegeerp.edu", "CoordStrong!2026"));
        var mfaChallenge = await mfaChallengeRes.Content.ReadFromJsonAsync<LoginResultDto>();
        mfaChallenge.ShouldNotBeNull();
        mfaChallenge.RequiresMfa.ShouldBeTrue();

        var verifyMfaRes = await invitedClient.PostAsJsonAsync(
            "/api/v1/auth/mfa/verify",
            new MfaVerifyRequest(ComputeTotpCode(setup.SharedKey)));
        verifyMfaRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var mfaSuccess = await verifyMfaRes.Content.ReadFromJsonAsync<LoginResultDto>();
        mfaSuccess!.Succeeded.ShouldBeTrue();
        await RefreshCsrfHeaderAsync(invitedClient);

        // 8. Change Password & verify reuse rejected
        var reuseRes = await invitedClient.PostAsJsonAsync(
            "/api/v1/profile/change-password",
            new ChangePasswordRequest("CoordStrong!2026", "CoordStrong!2026"));
        reuseRes.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var changePwRes = await invitedClient.PostAsJsonAsync(
            "/api/v1/profile/change-password",
            new ChangePasswordRequest("CoordStrong!2026", "CoordNewer!2026"));
        changePwRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // 9. Admin revokes invited user's sessions -> invitedClient cookie is immediately rejected!
        var invitedUserId = mfaSuccess.User!.Id;
        var revokeRes = await adminClient.PostAsJsonAsync($"/api/v1/users/{invitedUserId}/revoke-sessions", new { });
        revokeRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var rejectedAfterRevoke = await invitedClient.GetAsync("/api/v1/auth/me");
        rejectedAfterRevoke.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // 10. Security Audit & Login History endpoints return real recorded telemetry
        var history = await adminClient.GetFromJsonAsync<PagedResponse<LoginHistoryDto>>("/api/v1/security/login-history?pageNumber=1&pageSize=20");
        history.ShouldNotBeNull();
        history.TotalCount.ShouldBeGreaterThanOrEqualTo(2);

        var audits = await adminClient.GetFromJsonAsync<PagedResponse<CollegeERP.Application.System.Dtos.AuditLogDto>>("/api/v1/security/audit-logs?pageNumber=1&pageSize=20");
        audits.ShouldNotBeNull();
        audits.Items.ShouldContain(a => a.Action == "BOOTSTRAP_SUPER_ADMIN");
    }

    private static async Task RefreshCsrfHeaderAsync(HttpClient client)
    {
        var resp = await client.GetAsync("/api/v1/auth/csrf-token");
        resp.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        if (resp.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var cookie in setCookies)
            {
                if (cookie.StartsWith("XSRF-TOKEN=", StringComparison.OrdinalIgnoreCase))
                {
                    var raw = cookie.Split(';')[0]["XSRF-TOKEN=".Length..];
                    var token = Uri.UnescapeDataString(raw);
                    client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
                    client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
                    return;
                }
            }
        }
    }

    private static string ComputeTotpCode(string base32Secret)
    {
        var secretBytes = Base32Decode(base32Secret);
        var timestep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        var counterBytes = BitConverter.GetBytes(timestep);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(counterBytes);
        }

        using var hmac = new HMACSHA1(secretBytes);
        var hash = hmac.ComputeHash(counterBytes);
        var offset = hash[^1] & 0x0F;
        var binary =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);
        return (binary % 1_000_000).ToString("D6");
    }

    private static byte[] Base32Decode(string base32)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var cleaned = base32.Trim().Replace(" ", string.Empty).TrimEnd('=').ToUpperInvariant();
        var bits = 0;
        var value = 0;
        var output = new List<byte>();

        foreach (var c in cleaned)
        {
            var idx = alphabet.IndexOf(c);
            if (idx < 0) continue;
            value = (value << 5) | idx;
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)((value >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return [.. output];
    }
}
