var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres").WithDataVolume();

var authDb = postgres.AddDatabase("auth-db");
var auth = AddApi("auth", "services/Auth/Auth.Api", 7000)
    .WithReference(authDb, connectionName: "DefaultConnection")
    .WaitFor(authDb);

var workersDb = postgres.AddDatabase("workers-db");
var workers = AddApi("workers", "services/Workers/Workers.Api", 7002)
    .WithReference(workersDb, connectionName: "DefaultConnection")
    .WaitFor(workersDb)
    .WithHttpEndpoint(targetPort: 8081, name: "grpc", env: "GrpcPort");

var tripsDb = postgres.AddDatabase("trips-db");
var trips = AddApi("trips", "services/Trips/Trips.Api", 7003)
    .WithReference(tripsDb, connectionName: "DefaultConnection")
    .WaitFor(tripsDb)
    .WithHttpEndpoint(targetPort: 8081, name: "grpc", env: "GrpcPort");

var resourcesDb = postgres.AddDatabase("resources-db");
var resources = AddApi("resources", "services/Resources/Resources.Api", 7001)
    .WithReference(resourcesDb, connectionName: "DefaultConnection")
    .WaitFor(resourcesDb)
    .WithHttpEndpoint(targetPort: 8081, name: "grpc", env: "GrpcPort");

workers.WithEnvironment("HttpPort", workers.GetEndpoint("http").Property(EndpointProperty.TargetPort));
trips.WithEnvironment("HttpPort", trips.GetEndpoint("http").Property(EndpointProperty.TargetPort));
resources.WithEnvironment("HttpPort", resources.GetEndpoint("http").Property(EndpointProperty.TargetPort));
trips.WithEnvironment("Grpc__Workers", workers.GetEndpoint("grpc"));
resources.WithEnvironment("Grpc__Workers", workers.GetEndpoint("grpc"))
    .WithEnvironment("Grpc__Trips", trips.GetEndpoint("grpc"));

var gateway = AddApi("gateway", "gateway/Gateway.Api", 5000);
gateway.WithEnvironment("ASPNETCORE_HTTPS_PORT", "5010")
    .WithEnvironment("HttpsRedirection__Enabled", "true");
gateway.WithEnvironment("SwaggerServices__Auth", "https://localhost:7010")
    .WithEnvironment("SwaggerServices__Resources", "https://localhost:7011")
    .WithEnvironment("SwaggerServices__Workers", "https://localhost:7012")
    .WithEnvironment("SwaggerServices__Trips", "https://localhost:7013");
gateway.WithEnvironment("ReverseProxy__Clusters__auth-cluster__Destinations__destination1__Address", auth.GetEndpoint("http"));
gateway.WithEnvironment("ReverseProxy__Clusters__workers-cluster__Destinations__destination1__Address", workers.GetEndpoint("http"));
gateway.WithEnvironment("ReverseProxy__Clusters__trips-cluster__Destinations__destination1__Address", trips.GetEndpoint("http"));
gateway.WithEnvironment("ReverseProxy__Clusters__resources-cluster__Destinations__destination1__Address", resources.GetEndpoint("http"));

// Match the development ports used by Nx and the shell's federation manifest.
var profile = AddFrontend("profile", 4201);
var tripsFrontend = AddFrontend("trips", 4202);
var planner = AddFrontend("planner", 4203);

AddFrontend("shell", 4200)
    .WaitFor(profile)
    .WaitFor(tripsFrontend)
    .WaitFor(planner);

builder.Build().Run();

IResourceBuilder<ExecutableResource> AddFrontend(string project, int port) =>
    builder.AddExecutable($"frontend-{project}", "bash", "../../frontend",
            "../backend/TripTrack.AppHost/run-with-node.sh", "bun", "run", "nx", "serve", project)
        .WithEnvironment("NX_DAEMON", "false")
        .WithHttpEndpoint(port: port, targetPort: port, isProxied: false)
        .WithHttpHealthCheck("/remoteEntry.json");

// Aspire 17 certificate injection is currently an experimental API.
#pragma warning disable ASPIRECERTIFICATES001
IResourceBuilder<ContainerResource> AddApi(string name, string project, int port)
{
    var api = builder.AddDockerfile(name, "..")
        .WithBuildArg("PROJECT", project)
        .WithHttpEndpoint(port: port, targetPort: 8080, name: "http")
        .WithHttpsEndpoint(port: port + 10, targetPort: 8443, name: "https")
        .WithHttpsDeveloperCertificate()
        .WithHttpsCertificateConfiguration(context =>
        {
            context.EnvironmentVariables["Kestrel__Certificates__Default__Path"] = context.CertificatePath;
            context.EnvironmentVariables["Kestrel__Certificates__Default__KeyPath"] = context.KeyPath;
            return Task.CompletedTask;
        })
        .WithEnvironment("Kestrel__Endpoints__Https__Url", "https://+:8443")
        // HTTP remains available for the current frontend proxy and internal service calls.
        .WithEnvironment("HttpsRedirection__Enabled", "false")
        .WithEnvironment("ASPNETCORE_HTTP_PORTS", "8080")
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName);

    // The other APIs configure their HTTP and gRPC listeners in Program.cs.
    if (name is "auth" or "gateway")
        api.WithEnvironment("Kestrel__Endpoints__Http__Url", "http://+:8080");

    return api;
}
#pragma warning restore ASPIRECERTIFICATES001
