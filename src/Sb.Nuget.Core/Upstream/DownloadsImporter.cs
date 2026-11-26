using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Sb.Nuget.Core;

/// <summary>
/// Imports the package download counts from an <see cref="IPackageDownloadsSource"/> into the database.
/// </summary>
public class DownloadsImporter
{
  private const int BatchSize = 200;

  private readonly IContext _context;
  private readonly IPackageDownloadsSource _downloadsSource;
  private readonly ILogger<DownloadsImporter> _logger;

  /// <summary>
  /// Initialize a new instance of the <see cref="DownloadsImporter"/> class.
  /// </summary>
  /// <param name="context">The database context.</param>
  /// <param name="downloadsSource">The source of the package download counts.</param>
  /// <param name="logger">The logger.</param>
  public DownloadsImporter(
    IContext context,
    IPackageDownloadsSource downloadsSource,
    ILogger<DownloadsImporter> logger)
  {
    ArgumentNullException.ThrowIfNull(context);
    ArgumentNullException.ThrowIfNull(downloadsSource);
    ArgumentNullException.ThrowIfNull(logger);

    _context = context;
    _downloadsSource = downloadsSource;
    _logger = logger;
  }

  /// <summary>
  /// Import the download counts for all packages stored in the database.
  /// </summary>
  /// <param name="cancellationToken">A token to cancel the import.</param>
  /// <returns>A task that completes when the import has finished.</returns>
  public async Task ImportAsync(CancellationToken cancellationToken)
  {
    var packageDownloads = await _downloadsSource.GetPackageDownloadsAsync();
    var packages = await _context.Packages.CountAsync(cancellationToken);
    var batches = (packages / BatchSize) + 1;

    for (var batch = 0; batch < batches; batch++)
    {
      _logger.LogInformation("Importing batch {Batch}...", batch);

      foreach (var package in await GetBatchAsync(batch, cancellationToken))
      {
        var packageId = package.Id.ToLowerInvariant();
        var packageVersion = package.NormalizedVersionString.ToLowerInvariant();

        if (!packageDownloads.TryGetValue(packageId, out var value) ||
          !value.ContainsKey(packageVersion))
        {
          continue;
        }

        package.Downloads = packageDownloads[packageId][packageVersion];
      }

      await _context.SaveChangesAsync(cancellationToken);

      _logger.LogInformation("Imported batch {Batch}", batch);
    }
  }

  private Task<List<Package>> GetBatchAsync(int batch, CancellationToken cancellationToken)
    => _context.Packages
      .OrderBy(p => p.Key)
      .Skip(batch * BatchSize)
      .Take(BatchSize)
      .ToListAsync(cancellationToken);
}
