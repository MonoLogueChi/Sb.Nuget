using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

/// <summary>
/// The service that combines the state of indexed packages and upstream packages.
/// </summary>
public class PackageService : IPackageService
{
  private readonly IPackageDatabase _db;
  private readonly IUpstreamClient _upstream;
  private readonly IPackageIndexingService _indexer;
  private readonly ILogger<PackageService> _logger;

  /// <summary>
  /// Initialize a new instance of the <see cref="PackageService"/> class.
  /// </summary>
  /// <param name="db">The local package database.</param>
  /// <param name="upstream">The upstream package source client.</param>
  /// <param name="indexer">The service used to index packages mirrored from the upstream source.</param>
  /// <param name="logger">The logger.</param>
  public PackageService(
    IPackageDatabase db,
    IUpstreamClient upstream,
    IPackageIndexingService indexer,
    ILogger<PackageService> logger)
  {
    ArgumentNullException.ThrowIfNull(db);
    ArgumentNullException.ThrowIfNull(upstream);
    ArgumentNullException.ThrowIfNull(indexer);
    ArgumentNullException.ThrowIfNull(logger);

    _db = db;
    _upstream = upstream;
    _indexer = indexer;
    _logger = logger;
  }

  /// <summary>
  /// Attempt to find a package's versions using mirroring. This will merge
  /// results from the configured upstream source with the locally indexed packages.
  /// </summary>
  /// <param name="id">The package's id to lookup.</param>
  /// <param name="cancellationToken">The token to cancel the lookup.</param>
  /// <returns>
  /// The package's versions, or an empty list if the package cannot be found.
  /// This includes unlisted versions.
  /// </returns>
  public async Task<IReadOnlyList<NuGetVersion>> FindPackageVersionsAsync(
    string id,
    CancellationToken cancellationToken)
  {
    var upstreamVersions = await _upstream.ListPackageVersionsAsync(id, cancellationToken);

    // Merge the local package versions into the upstream package versions.
    var localPackages = await _db.FindAsync(id, includeUnlisted: true, cancellationToken);
    var localVersions = localPackages.Select(p => p.Version);

    if (upstreamVersions.Count == 0) return localVersions.ToList();
    if (localPackages.Count == 0) return upstreamVersions;

    return upstreamVersions.Concat(localVersions).Distinct().ToList();
  }

  /// <summary>
  /// Attempt to find a package's metadata using mirroring. This will merge
  /// results from the configured upstream source with the locally indexed packages.
  /// </summary>
  /// <param name="id">The package's id to lookup.</param>
  /// <param name="cancellationToken">The token to cancel the lookup.</param>
  /// <returns>
  /// The metadata for all versions of a package, including unlisted versions.
  /// Returns an empty list if the package cannot be found.
  /// </returns>
  public async Task<IReadOnlyList<Package>> FindPackagesAsync(string id, CancellationToken cancellationToken)
  {
    var upstreamPackages = await _upstream.ListPackagesAsync(id, cancellationToken);
    var localPackages = await _db.FindAsync(id, includeUnlisted: true, cancellationToken);

    if (upstreamPackages.Count == 0) return localPackages;
    if (localPackages.Count == 0) return upstreamPackages;

    // Merge the local packages into the upstream packages.
    var result = upstreamPackages.ToDictionary(p => p.Version);
    var local = localPackages.ToDictionary(p => p.Version);

    foreach (var localPackage in local)
    {
      result[localPackage.Key] = localPackage.Value;
    }

    return result.Values.ToList();
  }

  /// <summary>
  /// Attempt to find a package's metadata using mirroring. This will merge
  /// results from the configured upstream source with the locally indexed packages.
  /// </summary>
  /// <param name="id">The package's id to lookup.</param>
  /// <param name="version">The package's version to lookup.</param>
  /// <param name="cancellationToken">The token to cancel the lookup.</param>
  /// <returns>
  /// The metadata for a single version of a package.
  /// Returns null if the package does not exist.
  /// </returns>
  public async Task<Package> FindPackageOrNullAsync(
    string id,
    NuGetVersion version,
    CancellationToken cancellationToken)
  {
    if (!await MirrorAsync(id, version, cancellationToken))
    {
      return null;
    }

    return await _db.FindOrNullAsync(id, version, includeUnlisted: true, cancellationToken);
  }

  /// <summary>
  /// Determine whether a package exists locally or on the upstream source.
  /// </summary>
  /// <param name="id">The package id to search.</param>
  /// <param name="version">The package version to search.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>Whether the package exists in the database.</returns>
  public async Task<bool> ExistsAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
  {
    return await MirrorAsync(id, version, cancellationToken);
  }

  /// <summary>
  /// Increment a package's download count.
  /// </summary>
  /// <param name="packageId">The id of the package to update.</param>
  /// <param name="version">The version of the package to update.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>A task that completes when the package's download count has been incremented.</returns>
  public async Task AddDownloadAsync(string packageId, NuGetVersion version, CancellationToken cancellationToken)
  {
    await _db.AddDownloadAsync(packageId, version, cancellationToken);
  }

  /// <summary>
  /// Index the package from an upstream if it does not exist locally.
  /// </summary>
  /// <param name="id">The package ID to index from an upstream.</param>
  /// <param name="version">The package version to index from an upstream.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>True if the package exists locally or was indexed from an upstream source.</returns>
  private async Task<bool> MirrorAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
  {
    if (await _db.ExistsAsync(id, version, cancellationToken))
    {
      return true;
    }

    var cacheFeedUrl = _upstream.GetServiceIndexUrl();

    _logger.LogInformation(
      "Package {PackageId} {PackageVersion} does not exist locally. Checking upstream feed ({cacheFeedUrl})...",
      id,
      version,
      cacheFeedUrl);

    try
    {
      using var packageStream = await _upstream.DownloadPackageOrNullAsync(id, version, cancellationToken);
      if (packageStream == null)
      {
        _logger.LogWarning(
          "Upstream feed does not have package {PackageId} {PackageVersion}",
          id,
          version);
        return false;
      }

      _logger.LogInformation(
        "Downloaded package {PackageId} {PackageVersion}, indexing...",
        id,
        version);

      var result = await _indexer.IndexAsync(packageStream, cacheFeedUrl, cancellationToken);

      _logger.LogInformation(
        "Finished indexing package {PackageId} {PackageVersion} from upstream feed with result {Result}",
        id,
        version,
        result);

      return result == PackageIndexingResult.Success;
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception e)
    {
      _logger.LogError(
        e,
        "Failed to index package {PackageId} {PackageVersion} from upstream",
        id,
        version);

      return false;
    }
  }
}
