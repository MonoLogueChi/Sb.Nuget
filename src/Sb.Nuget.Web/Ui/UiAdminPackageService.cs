using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NuGet.Versioning;
using Sb.Nuget.Core;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Provides package management operations for the UI.
/// </summary>
public sealed class UiAdminPackageService
{
  private readonly IContext _context;
  private readonly IPackageDatabase _packages;

  /// <summary>
  /// Creates a new package management service.
  /// </summary>
  /// <param name="context">The database context.</param>
  /// <param name="packages">The package database.</param>
  public UiAdminPackageService(IContext context, IPackageDatabase packages)
  {
    ArgumentNullException.ThrowIfNull(context);
    ArgumentNullException.ThrowIfNull(packages);

    _context = context;
    _packages = packages;
  }

  /// <summary>
  /// Searches package versions, including unlisted versions.
  /// </summary>
  /// <param name="query">An optional package ID search query.</param>
  /// <param name="listed">An optional listed-status filter.</param>
  /// <param name="skip">The number of results to skip.</param>
  /// <param name="take">The number of results to take.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>The package version page.</returns>
  public async Task<UiAdminPackageResponse> SearchAsync(
    string query,
    bool? listed,
    int skip,
    int take,
    CancellationToken cancellationToken)
  {
    skip = Math.Max(0, skip);
    take = Math.Clamp(take, 1, 200);

    var packages = _context.Packages.AsNoTracking();

    if (!string.IsNullOrWhiteSpace(query))
    {
      var pattern = $"%{query.Trim()}%";
      packages = packages.Where(p => EF.Functions.Like(p.Id, pattern));
    }

    if (listed.HasValue)
    {
      packages = packages.Where(p => p.Listed == listed.Value);
    }

    var totalHits = await packages.LongCountAsync(cancellationToken);

    var data = await packages
      .OrderBy(p => p.Id)
      .ThenByDescending(p => p.Published)
      .Skip(skip)
      .Take(take)
      .Select(p => new UiAdminPackageDto
      {
        Id = p.Id,
        Version = p.OriginalVersionString ?? p.NormalizedVersionString,
        Listed = p.Listed,
        IsPrerelease = p.IsPrerelease,
        Downloads = p.Downloads,
        Published = p.Published,
      })
      .ToListAsync(cancellationToken);

    return new UiAdminPackageResponse
    {
      TotalHits = totalHits,
      Data = data,
    };
  }

  /// <summary>
  /// Updates the listed state of multiple package versions.
  /// </summary>
  /// <param name="packages">The package versions to update.</param>
  /// <param name="listed">Whether the versions should be listed.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>The batch result.</returns>
  public async Task<UiAdminBatchResultDto> SetListedAsync(
    IReadOnlyList<UiAdminPackageKeyDto> packages,
    bool listed,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(packages);

    var failures = new List<string>();
    var succeeded = 0;

    foreach (var package in packages)
    {
      if (string.IsNullOrWhiteSpace(package.Id) ||
          !NuGetVersion.TryParse(package.Version, out var version))
      {
        failures.Add($"Invalid package key: {package.Id} {package.Version}");
        continue;
      }

      var updated = listed
        ? await _packages.RelistPackageAsync(package.Id, version, cancellationToken)
        : await _packages.UnlistPackageAsync(package.Id, version, cancellationToken);

      if (updated)
      {
        succeeded++;
      }
      else
      {
        failures.Add($"Package not found: {package.Id} {package.Version}");
      }
    }

    return new UiAdminBatchResultDto
    {
      Succeeded = succeeded,
      Failed = failures.Count,
      Failures = failures,
    };
  }
}
