using Microsoft.Extensions.DependencyInjection;

namespace Basemix.Services;

public static class ServiceHelper
{
    public static IServiceProvider Services =>
        IPlatformApplication.Current?.Services
        ?? throw new InvalidOperationException("MAUI services are not available yet.");

    public static T GetRequiredService<T>() where T : notnull =>
        Services.GetRequiredService<T>();
}
