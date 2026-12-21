using CollegeERP.Application;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Infrastructure;
using CollegeERP.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class WorkerHostCompositionTests
{
    [Fact]
    public void GenericWorkerHost_WithApplicationAndInfrastructure_ValidatesAllServiceDescriptorsOnBuild()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = Environments.Development
        });

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:CollegeErpDb"] =
                "Server=(localdb)\\mssqllocaldb;Database=CollegeErpWorkerDiValidation;Trusted_Connection=True;TrustServerCertificate=True"
        });

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);

        using var provider = builder.Services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        provider.ShouldNotBeNull();

        using var scope = provider.CreateScope();
        var profileService = scope.ServiceProvider.GetRequiredService<IProfileService>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        profileService.ShouldNotBeNull();
        userManager.ShouldNotBeNull();
    }
}
