using System;
using Sb.Nuget.Core.Configuration;

namespace Sb.Nuget.Core;

/// <summary>
/// The top-level Sb.Nuget configuration.
/// </summary>
public class SbNugetOptions
{
    /// <summary>
    /// The API Key required to authenticate package
    /// operations. If <see cref="NugetAuthenticationOptions.ApiKeys"/> and  <see cref="ApiKey"/> are not set, package operations do not require authentication.
    /// </summary>
    public string ApiKey { get; set; }

    /// <summary>
    /// The application root URL for usage in reverse proxy scenarios.
    /// </summary>
    public string PathBase { get; set; }

    /// <summary>
    /// If enabled, the database will be updated at app startup by running
    /// Entity Framework migrations. This is not recommended in production.
    /// </summary>
    public bool RunMigrationsAtStartup { get; set; } = true;

    /// <summary>
    /// How Sb.Nuget should interpret package deletion requests.
    /// </summary>
    public PackageDeletionBehavior PackageDeletionBehavior { get; set; } = PackageDeletionBehavior.Unlist;

    /// <summary>
    /// If enabled, pushing a package that already exists will replace the
    /// existing package.
    /// </summary>
    public PackageOverwriteAllowed AllowPackageOverwrites { get; set; } = PackageOverwriteAllowed.False;

    /// <summary>
    /// The number of hours after a package was uploaded during which the same
    /// package id and version may be overwritten. Set to <c>0</c> to disable
    /// the time window.
    /// </summary>
    public uint PackageOverwriteWindowHours { get; set; } = 24;

    /// <summary>
    /// If true, disables package pushing, deleting, and re-listing.
    /// </summary>
    public bool IsReadOnlyMode { get; set; } = false;

    /// <summary>
    /// The URLs the Sb.Nuget server will use.
    /// As per documentation <a href="https://docs.microsoft.com/en-us/aspnet/core/fundamentals/host/web-host?view=aspnetcore-3.1#server-urls">here (Server URLs)</a>.
    /// </summary>
    public string Urls { get; set; }

    /// <summary>
    /// The maximum package size in GB.
    /// Attempted uploads of packages larger than this will be rejected with an internal server error carrying one <see cref="System.IO.InvalidDataException"/>.
    /// </summary>
    public uint MaxPackageSizeGiB { get; set; } = 8;

    /// <summary>
    /// If this is set to a value, it will limit the number of versions that can be pushed for a package.
    /// the older versions will be deleted.
    /// This setting is not used anymore and is deprecated.
    /// </summary>
    [Obsolete("MaxVersionsPerPackage is deprecated. Please configure RetentionOptions parameters instead.")]
    public uint? MaxVersionsPerPackage { get; set; } = null;

    /// <summary>
    /// Configures how many versions of a package are retained.
    /// </summary>
    public RetentionOptions Retention { get; set; }

    /// <summary>
    /// Configures the database that stores packages' state.
    /// </summary>
    public DatabaseOptions Database { get; set; }

    /// <summary>
    /// Configures where packages' content is stored.
    /// </summary>
    public StorageOptions Storage { get; set; }

    /// <summary>
    /// Configures the search provider.
    /// </summary>
    public SearchOptions Search { get; set; }

    /// <summary>
    /// Configures mirroring of an upstream package source.
    /// </summary>
    public MirrorOptions Mirror { get; set; }

    /// <summary>
    /// Configures the health check endpoint.
    /// </summary>
    public HealthCheckOptions HealthCheck { get; set; } = new();

    /// <summary>
    /// Configures the statistics page.
    /// </summary>
    public StatisticsOptions Statistics { get; set; } = new();

    /// <summary>
    /// Configures the credentials and API keys used for authentication.
    /// </summary>
    public NugetAuthenticationOptions Authentication { get; set; }
}
