using Trips.Api.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using System.Text.Json.Serialization;
using System.Reflection;
using Shared.Services;
using Trips.Api.Services;
using Worker.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenForService(builder.Configuration.GetValue<int?>("HttpPort") ?? 7003, HttpProtocols.Http1);
    options.ListenForService(builder.Configuration.GetValue<int?>("GrpcPort") ?? 7103, HttpProtocols.Http2);
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowGateway", policy =>
    {
        policy.WithOrigins("http://localhost:5000", "https://localhost:5010")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddGrpcClient<WorkerLookup.WorkerLookupClient>(opt =>
{
    opt.Address = new Uri(builder.Configuration["Grpc:Workers"] ?? "http://localhost:7102");
});

var connString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<TripsDbContext>(options => options.UseNpgsql(connString));
builder.Services.AddGrpc();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddControllers().AddJsonOptions(opt =>
    opt.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));;
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath);
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TripsDbContext>();
    await db.Database.MigrateAsync();
}

app.UseCors("AllowGateway");
app.MapGrpcService<TripLookupService>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (app.Configuration.GetValue("HttpsRedirection:Enabled", true))
    app.UseHttpsRedirection();
app.MapControllers();
app.Run();