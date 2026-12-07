#:package Aspire.Hosting.AppHost
#:package Aspire.Hosting.Dotnet

var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions 
{
    DashboardApplicationName = "Recollections AppHost",
    Args = args,
});

string azureFileShareConnectionString = null;

var api = builder
    .AddDotnetProject("api", "Recollections.Api/Recollections.Api.csproj")
    .WithEnvironment(context =>
    {
        if (azureFileShareConnectionString != null)
        {
            context.EnvironmentVariables["Entries__Storage__FileSystem__Server"] = "Azure";
            context.EnvironmentVariables["Entries__Storage__FileSystem__ConnectionString"] = azureFileShareConnectionString;
            context.EnvironmentVariables["Entries__Storage__FileSystem__FileShareName"] = "dev-entries";
        }
    });

builder
    .AddDotnetProject("ui", "Recollections.Blazor.UI/Recollections.Blazor.UI.csproj")
    .WithReference(api);

builder.Build().Run();
