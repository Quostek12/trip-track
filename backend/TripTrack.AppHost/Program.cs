var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres").WithDataVolume();

var authDb = postgres.AddDatabase("auth-db");
var auth = builder.AddProject<Projects.Auth_Api>("auth", launchProfileName: "http")
    .WithReference(authDb, connectionName: "DefaultConnection")
    .WaitFor(authDb);

var workersDb = postgres.AddDatabase("workers-db");
var workers = builder.AddProject<Projects.Workers_Api>("workers", launchProfileName: "http")
    .WithReference(workersDb, connectionName: "DefaultConnection")
    .WaitFor(workersDb)
    .WithHttpEndpoint(name: "grpc", env: "GrpcPort");

var tripsDb = postgres.AddDatabase("trips-db");
var trips = builder.AddProject<Projects.Trips_Api>("trips", launchProfileName: "http")
    .WithReference(tripsDb, connectionName: "DefaultConnection")
    .WaitFor(tripsDb)
    .WithHttpEndpoint(name: "grpc", env: "GrpcPort");

var resourcesDb = postgres.AddDatabase("resources-db");
var resources = builder.AddProject<Projects.Resources_Api>("resources", launchProfileName: "http")
    .WithReference(resourcesDb, connectionName: "DefaultConnection")
    .WaitFor(resourcesDb)
    .WithHttpEndpoint(name: "grpc", env: "GrpcPort");

workers.WithEnvironment("HttpPort", workers.GetEndpoint("http").Property(EndpointProperty.TargetPort));
trips.WithEnvironment("HttpPort", trips.GetEndpoint("http").Property(EndpointProperty.TargetPort));
resources.WithEnvironment("HttpPort", resources.GetEndpoint("http").Property(EndpointProperty.TargetPort));
trips.WithEnvironment("Grpc__Workers", workers.GetEndpoint("grpc"));
resources.WithEnvironment("Grpc__Workers", workers.GetEndpoint("grpc"))
    .WithEnvironment("Grpc__Trips", trips.GetEndpoint("grpc"));

var gateway = builder.AddProject<Projects.Gateway_Api>("gateway", launchProfileName: "http");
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
    builder.AddExecutable($"frontend-{project}", "bun", "../../frontend", "run", "nx", "serve", project)
        .WithEnvironment("NX_DAEMON", "false")
        .WithHttpEndpoint(port: port, targetPort: port, isProxied: false)
        .WithHttpHealthCheck("/remoteEntry.json");
