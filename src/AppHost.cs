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

// var isWatch = builder.Configuration.GetValue<string>("DOTNET_WATCH") == "1";
var isWatch = true;
if (isWatch)
{
    var uiProjectDirectory = Path.Combine(builder.AppHostDirectory, "Recollections.Blazor.UI");

    builder
        .AddExecutable("ui", "dotnet", uiProjectDirectory, ["watch", "--non-interactive", "--verbose"])
        .WithEnvironment(context =>
        {
            context.EnvironmentVariables["DOTNET_WATCH_SUPPRESS_LAUNCH_BROWSER"] = "1";
            context.EnvironmentVariables["DOTNET_WATCH_RESTART_ON_RUDE_EDIT"] = "1";
        })
        .WithHttpEndpoint(targetPort: 33881, isProxied: false)
        .WithReference(api);

    builder
        .AddExecutable("watch-scss", "dotnet", ".", ["watch", "--no-restore", "--non-interactive", "--verbose", "build", ".\\WatchScss.proj", $"--property:RootPath={uiProjectDirectory}"]);
}
else
{
    builder
        .AddDotnetProject("ui", "Recollections.Blazor.UI/Recollections.Blazor.UI.csproj")
        .WithReference(api);
}

builder.Build().Run();
