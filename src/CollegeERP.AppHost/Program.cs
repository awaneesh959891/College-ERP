using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var useContainers = builder.Configuration.GetValue("Aspire:UseContainers", false);

IResourceBuilder<IResourceWithConnectionString> database;
IResourceBuilder<RedisResource>? redis = null;

if (useContainers)
{
    var sql = builder.AddSqlServer("sql")
        .WithLifetime(ContainerLifetime.Persistent);

    database = sql.AddDatabase("CollegeErpDb");
    redis = builder.AddRedis("redis")
        .WithLifetime(ContainerLifetime.Persistent);
}
else
{
    database = builder.AddConnectionString("CollegeErpDb");
}

var api = builder.AddProject<Projects.CollegeERP_Api>("api")
    .WithReference(database)
    .WithEnvironment("Database__AutoMigrateOnStartup", "true")
    .WithEnvironment("DemoData__Enabled", "false")
    .WithExternalHttpEndpoints();

var worker = builder.AddProject<Projects.CollegeERP_Worker>("worker")
    .WithReference(database)
    .WaitFor(api);

if (useContainers && redis is not null)
{
    api.WithReference(redis).WaitFor(database);
    worker.WithReference(redis).WaitFor(database);
}

builder.AddJavaScriptApp("web", "../../web/college-erp-web")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("NG_CLI_ANALYTICS", "false")
    .WithHttpEndpoint(env: "PORT", port: 4200, isProxied: false)
    .WithExternalHttpEndpoints();

builder.Build().Run();
