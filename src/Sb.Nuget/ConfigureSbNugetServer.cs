using Sb.Nuget.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Sb.Nuget;

/// <summary>
/// Configures the ASP.NET Core options used by the Sb.Nuget server.
/// </summary>
public class ConfigureSbNugetServer
    : IConfigureOptions<CorsOptions>
    , IConfigureOptions<FormOptions>
    , IConfigureOptions<ForwardedHeadersOptions>
    , IConfigureOptions<IISServerOptions>
{
    /// <summary>
    /// The name of the CORS policy that allows all origins, methods, and headers.
    /// </summary>
    public const string CorsPolicy = "AllowAll";
    private readonly SbNugetOptions _sbNugetOptions;

    /// <summary>
    /// Creates a new configuration instance from the application's Sb.Nuget options.
    /// </summary>
    /// <param name="sbNugetOptions">The application's Sb.Nuget options.</param>
    public ConfigureSbNugetServer(IOptions<SbNugetOptions> sbNugetOptions)
    {
        _sbNugetOptions = sbNugetOptions.Value;
    }


    /// <summary>
    /// Adds the permissive CORS policy used by the Sb.Nuget server.
    /// </summary>
    /// <param name="options">The CORS options to configure.</param>
    public void Configure(CorsOptions options)
    {
        // TODO: Consider disabling this on production builds.
        options.AddPolicy(
            CorsPolicy,
            builder => builder.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader());
    }

    /// <summary>
    /// Raises the multipart form body limit so that large packages can be uploaded.
    /// </summary>
    /// <param name="options">The form options to configure.</param>
    public void Configure(FormOptions options)
    {
        // Allow packages up to ~8GiB in size
        options.MultipartBodyLengthLimit = (long) _sbNugetOptions.MaxPackageSizeGiB * int.MaxValue / 2;
    }

    /// <summary>
    /// Configures forwarded headers so that the server works behind a reverse proxy.
    /// </summary>
    /// <param name="options">The forwarded headers options to configure.</param>
    public void Configure(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;

        // Do not restrict to local network/proxy
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    }

    /// <summary>
    /// Raises the IIS request body limit so that large packages can be uploaded.
    /// </summary>
    /// <param name="options">The IIS server options to configure.</param>
    public void Configure(IISServerOptions options)
    {
        options.MaxRequestBodySize = (long)_sbNugetOptions.MaxPackageSizeGiB * int.MaxValue / 2;
    }
}
