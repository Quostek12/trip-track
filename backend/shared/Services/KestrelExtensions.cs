using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace Shared.Services;

public static class KestrelExtensions
{
    public static void ListenForService(this KestrelServerOptions options, int port, HttpProtocols protocol)
    {
        if (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true")
            options.ListenAnyIP(port, endpoint => endpoint.Protocols = protocol);
        else
            options.ListenLocalhost(port, endpoint => endpoint.Protocols = protocol);
    }
}
