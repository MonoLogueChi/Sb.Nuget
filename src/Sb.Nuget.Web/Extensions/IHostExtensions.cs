using System;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Sb.Nuget.Web;

public static class IHostExtensions
{
    public static IHostBuilder UseSbNuget(this IHostBuilder host, Action<SbNugetApplication> configure)
    {
        return host.ConfigureServices(services =>
        {
            services.AddSbNugetWebApplication(configure);
        });
    }

    public static async Task RunMigrationsAsync(
        this IHost host,
        CancellationToken cancellationToken = default)
    {
        // Run migrations if necessary.
        var options = host.Services.GetRequiredService<IOptions<SbNugetOptions>>();

        if (options.Value.RunMigrationsAtStartup)
        {
            using var scope = host.Services.CreateScope();
            var ctx = scope.ServiceProvider.GetService<IContext>();
            if (ctx != null)
            {
                await ctx.RunMigrationsAsync(cancellationToken);
            }
        }
    }

    public static bool ValidateStartupOptions(this IHost host)
    {
        return host
            .Services
            .GetRequiredService<ValidateStartupOptions>()
            .Validate();
    }
}
