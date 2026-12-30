using Aspire.Hosting.JavaScript;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Origin.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

// Keeps the database, the private files and their passwords between runs. The launch profiles turn it on. Tests turn
// it off, because they need empty ones and must never open the developer's own.
var keepData = builder.Configuration.GetValue("Postgres:KeepData", false);

var migratorPassword = AddPassword("business-migrator-password");
var appPassword = AddPassword("business-app-password");
var workerPassword = AddPassword("business-worker-password");
var cmsMigratorPassword = AddPassword("cms-migrator-password");
var cmsPassword = AddPassword("cms-app-password");

var postgres = builder.AddPostgres("postgres", password: AddPassword("postgres-password"))
    .WithImageTag("17.12")
    .WithInitFiles("postgres")
    .WithEnvironment("BUSINESS_MIGRATOR_PASSWORD", migratorPassword)
    .WithEnvironment("BUSINESS_APP_PASSWORD", appPassword)
    .WithEnvironment("BUSINESS_WORKER_PASSWORD", workerPassword)
    .WithEnvironment("CMS_MIGRATOR_PASSWORD", cmsMigratorPassword)
    .WithEnvironment("CMS_APP_PASSWORD", cmsPassword);
if (keepData)
    postgres.WithDataVolume("origin-dev-postgres");

var migrationsDatabase = AddRoleConnection("businessdb-migrations", "businessdb", "business_migrator", migratorPassword);
var businessDatabase = AddRoleConnection("businessdb", "businessdb", "business_app", appPassword);
var workerDatabase = AddRoleConnection("businessdb-worker", "businessdb", "business_worker", workerPassword);
// The CMS reads its login from separate variables. Tests use these.
AddRoleConnection("cmsdb-migrations", "cmsdb", "cms_migrator", cmsMigratorPassword);
AddRoleConnection("cmsdb", "cmsdb", "cms_app", cmsPassword);

var migrations = builder.AddDotnetProject("migrations", "../MigrationService/MigrationService.csproj")
    .WithEnvironment("DOTNET_ENVIRONMENT", builder.Environment.EnvironmentName)
    .WithReference(migrationsDatabase)
    .WaitFor(postgres);

// Catches every email, so nothing leaves this computer. Read them on its web page.
var mailpit = builder.AddContainer("mailpit", "axllent/mailpit", "v1.35.1")
    .WithHttpEndpoint(targetPort: 8025, name: "http")
    .WithEndpoint(targetPort: 1025, name: "smtp")
    .WithHttpHealthCheck("/readyz");
var smtp = mailpit.GetEndpoint("smtp");

// Holds private files, such as the documents of a brand. Files belong to database rows, so both are kept or neither is.
var filesSecret = AddPassword("files-evidence-secret");
var imageSecret = AddPassword("files-images-secret");
var storefrontImageSecret = AddPassword("files-storefront-images-secret");
var files = builder.AddFileStorage("files", AddPassword("files-setup-secret"), filesSecret, imageSecret, storefrontImageSecret);
if (keepData)
    files.WithVolume("origin-dev-files", "/data");

var cmsKey = AddPassword("cms-key");

var api = WithCmsSettings(WithFileSettings(WithRecoverySettings(
        builder.AddDotnetProject("api", "../../Web/WebApi/WebApi.csproj", options => options.LaunchProfileName = "http"))))
    .WithReference(businessDatabase)
    .WithHttpHealthCheck("/health")
    .WaitForCompletion(migrations);

WithCmsSettings(WithFileSettings(WithRecoverySettings(builder.AddDotnetProject(
        "background-jobs", "../BackgroundJobs/BackgroundJobs.csproj", options => options.LaunchProfileName = "http"))))
    // The same connection name as the API, with the worker's own login.
    .WithReference(workerDatabase, connectionName: "businessdb")
    // Where invitation links lead. The API has it in its Development settings.
    .WithEnvironment("Brand__Origin", "http://localhost:3001")
    // It does not wait for Mailpit, because the worker must also start while email is down.
    .WithEnvironment("Email__Provider", "smtp")
    .WithEnvironment("Email__Smtp__Host", smtp.Property(EndpointProperty.Host))
    .WithEnvironment("Email__Smtp__Port", smtp.Property(EndpointProperty.Port))
    .WithEnvironment("Email__Smtp__Tls", "None")
    .WithEnvironment("Email__Smtp__SenderAddress", "no-reply@origin.test")
    .WithEnvironment("Email__Smtp__SendingHost", "origin.test")
    .WithHttpHealthCheck("/health")
    .WaitForCompletion(migrations);

// Holds storefront content. Nothing waits for it, because everything else must work while it is down.
var cmsSecret = AddPassword("cms-payload-secret");
var cmsMigrations = AddCmsProcess("cms-migrations", "migrate", "cms_migrator", cmsMigratorPassword)
    .WaitFor(postgres);
AddCmsProcess("cms", "dev", "cms_app", cmsPassword)
    .WithEnvironment("CMS_KEY", cmsKey)
    // Its own configuration sets this port, and it listens only on this computer.
    .WithHttpEndpoint(port: 3003, isProxied: false)
    .WithHttpHealthCheck("/health")
    .WaitForCompletion(cmsMigrations);

AddWebApp("storefront", 3000);
AddWebApp("roaster-portal", 3001);
AddWebApp("system-admin", 3002);

await using var app = builder.Build();
if (builder.Configuration["StopWithInput"] == "true")
{
    // Lets a script stop everything cleanly on any operating system. The input also closes if the script is killed.
    var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
    _ = Task.Run(async () =>
    {
        await Console.In.ReadToEndAsync();
        lifetime.StopApplication();
    });
}

await app.RunAsync();

// Without these a process counts as being in a recovery hold. Change the period after restoring a database.
static IResourceBuilder<T> WithRecoverySettings<T>(IResourceBuilder<T> project) where T : IResourceWithEnvironment =>
    project.WithEnvironment("Operations__Environment", "local")
        .WithEnvironment("Operations__RecoveryHold", "off")
        .WithEnvironment("Operations__RecoveryPeriod", "local-1");

// A fixed address, because a reference to the endpoint would keep the project from starting without the CMS.
IResourceBuilder<T> WithCmsSettings<T>(IResourceBuilder<T> project) where T : IResourceWithEnvironment =>
    project.WithEnvironment("Cms__Endpoint", "http://127.0.0.1:3003")
        .WithEnvironment("Cms__Key", cmsKey);

// Nothing waits for the storage, because everything except uploads and downloads must work while it is down.
IResourceBuilder<T> WithFileSettings<T>(IResourceBuilder<T> project) where T : IResourceWithEnvironment =>
    project.WithEnvironment("Files__Endpoint", files.GetEndpoint("http"))
        .WithEnvironment("Files__EvidenceBucket", FileStorage.EvidenceBucket)
        .WithEnvironment("Files__AccessKey", FileStorage.EvidenceAccessKey)
        .WithEnvironment("Files__SecretKey", filesSecret)
        .WithEnvironment("ProductImages__Endpoint", files.GetEndpoint("http"))
        .WithEnvironment("ProductImages__Bucket", FileStorage.ImageBucket)
        .WithEnvironment("ProductImages__AccessKey", FileStorage.ImageAccessKey)
        .WithEnvironment("ProductImages__SecretKey", imageSecret)
        .WithEnvironment("StorefrontImages__Endpoint", files.GetEndpoint("http"))
        .WithEnvironment("StorefrontImages__Bucket", FileStorage.StorefrontImageBucket)
        .WithEnvironment("StorefrontImages__AccessKey", FileStorage.StorefrontImageAccessKey)
        .WithEnvironment("StorefrontImages__SecretKey", storefrontImageSecret);

// Packages come from `npm ci`. The apps share one lockfile, so installing once per app would conflict.
void AddWebApp(string name, int port) =>
    builder.AddJavaScriptApp(name, $"../../Frontend/apps/{name}")
        .WithNpm(install: false)
        // Each app's own configuration sets this port, so nothing sits in front of it.
        .WithHttpEndpoint(port: port, isProxied: false)
        .WithEnvironment("API_HTTP", api.GetEndpoint("http"))
        .WithHttpHealthCheck("/")
        .WaitFor(api);

// Runs one npm script of the CMS with the database login that it needs.
IResourceBuilder<JavaScriptAppResource> AddCmsProcess(
    string name, string script, string role, IResourceBuilder<ParameterResource> password)
{
    var endpoint = postgres.Resource.PrimaryEndpoint;
    return builder.AddJavaScriptApp(name, "../../Frontend/apps/cms", script)
        .WithNpm(install: false)
        .WithEnvironment("PGHOST", endpoint.Property(EndpointProperty.Host))
        .WithEnvironment("PGPORT", endpoint.Property(EndpointProperty.Port))
        .WithEnvironment("PGDATABASE", "cmsdb")
        .WithEnvironment("PGUSER", role)
        .WithEnvironment("PGPASSWORD", password)
        .WithEnvironment("PAYLOAD_SECRET", cmsSecret)
        .WithEnvironment("NEXT_TELEMETRY_DISABLED", "1");
}

IResourceBuilder<ParameterResource> AddPassword(string name) =>
    // No special characters, so the value needs no escaping in a connection string.
    // PostgreSQL sets it only when the database is created, so a kept database needs the same one again.
    builder.AddParameter(name, new GenerateParameterDefault { MinLength = 32, Special = false }, secret: true, persist: keepData);

IResourceBuilder<ConnectionStringResource> AddRoleConnection(
    string name, string database, string role, IResourceBuilder<ParameterResource> password)
{
    var endpoint = postgres.Resource.PrimaryEndpoint;
    return builder.AddConnectionString(name, ReferenceExpression.Create(
        $"Host={endpoint.Property(EndpointProperty.Host)};Port={endpoint.Property(EndpointProperty.Port)};Database={database};Username={role};Password={password}"));
}
