using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

/// <summary>
/// The database used to persist the state and metadata of packages.
/// </summary>
public class PackageDatabase : IPackageDatabase
{
  private readonly IContext _context;

  /// <summary>
  /// Initialize a new instance of the <see cref="PackageDatabase"/> class.
  /// </summary>
  /// <param name="context">The database context.</param>
  public PackageDatabase(IContext context)
  {
    ArgumentNullException.ThrowIfNull(context);

    _context = context;
  }

  /// <summary>
  /// Attempt to add a new package to the database.
  /// </summary>
  /// <param name="package">The package to add to the database.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>The result of attempting to add the package to the database.</returns>
  public async Task<PackageAddResult> AddAsync(Package package, CancellationToken cancellationToken)
  {
    try
    {
      _context.Packages.Add(package);

      await _context.SaveChangesAsync(cancellationToken);

      return PackageAddResult.Success;
    }
    catch (DbUpdateException e)
      when (_context.IsUniqueConstraintViolationException(e))
    {
      _context.DiscardChanges();
      return PackageAddResult.PackageAlreadyExists;
    }
  }

  /// <summary>
  /// Replace an existing package's metadata with the provided package.
  /// The replacement is performed in a single database transaction.
  /// </summary>
  /// <param name="package">The package to store.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>The result of replacing the package.</returns>
  public async Task<PackageAddResult> ReplaceAsync(Package package, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(package);

    await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

    try
    {
      var existing = await _context.Packages
        .Where(p => p.Id == package.Id)
        .Where(p => p.NormalizedVersionString == package.NormalizedVersionString)
        .Include(p => p.Dependencies)
        .Include(p => p.PackageTypes)
        .Include(p => p.TargetFrameworks)
        .AsSingleQuery()
        .FirstOrDefaultAsync(cancellationToken);

      if (existing != null)
      {
        _context.Packages.Remove(existing);
        await _context.SaveChangesAsync(cancellationToken);
      }

      _context.Packages.Add(package);
      await _context.SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);

      return PackageAddResult.Success;
    }
    catch (DbUpdateException e)
      when (_context.IsUniqueConstraintViolationException(e))
    {
      _context.DiscardChanges();
      return PackageAddResult.PackageAlreadyExists;
    }
  }

  /// <summary>
  /// Determine whether a package exists in the database (even if the package is unlisted).
  /// </summary>
  /// <param name="id">The package id to search.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>Whether the package exists in the database.</returns>
  public async Task<bool> ExistsAsync(string id, CancellationToken cancellationToken)
  {
    return await _context
      .Packages
      .Where(p => p.Id == id)
      .AnyAsync(cancellationToken);
  }

  /// <summary>
  /// Determine whether a package exists in the database (even if the package is unlisted).
  /// </summary>
  /// <param name="id">The package id to search.</param>
  /// <param name="version">The package version to search.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>Whether the package exists in the database.</returns>
  public async Task<bool> ExistsAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
  {
    return await _context
      .Packages
      .Where(p => p.Id == id)
      .Where(p => p.NormalizedVersionString == version.ToNormalizedString())
      .AnyAsync(cancellationToken);
  }

  /// <summary>
  /// Attempt to find all packages with a given id.
  /// </summary>
  /// <param name="id">The packages' id.</param>
  /// <param name="includeUnlisted">Whether unlisted results should be included.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>The packages found. Always non-null.</returns>
  public async Task<IReadOnlyList<Package>> FindAsync(string id, bool includeUnlisted, CancellationToken cancellationToken)
  {
    var query = _context.Packages
      .Include(p => p.Dependencies)
      .Include(p => p.PackageTypes)
      .Include(p => p.TargetFrameworks)
      .Where(p => p.Id == id);

    if (!includeUnlisted)
    {
      query = query.Where(p => p.Listed);
    }

    return (await query.AsSingleQuery().ToListAsync(cancellationToken)).AsReadOnly();
  }

  /// <summary>
  /// Attempt to find a package with the given id and version.
  /// </summary>
  /// <param name="id">The package's id.</param>
  /// <param name="version">The package's version.</param>
  /// <param name="includeUnlisted">Whether unlisted results should be included.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>The package found, or null.</returns>
  public Task<Package> FindOrNullAsync(
    string id,
    NuGetVersion version,
    bool includeUnlisted,
    CancellationToken cancellationToken)
  {
    var query = _context.Packages
      .Include(p => p.Dependencies)
      .Include(p => p.TargetFrameworks)
      .Where(p => p.Id == id)
      .Where(p => p.NormalizedVersionString == version.ToNormalizedString());

    if (!includeUnlisted)
    {
      query = query.Where(p => p.Listed);
    }

    return query.AsSingleQuery().FirstOrDefaultAsync(cancellationToken);
  }

  /// <summary>
  /// Unlist a package, making it undiscoverable.
  /// </summary>
  /// <param name="id">The id of the package to unlist.</param>
  /// <param name="version">The version of the package to unlist.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>False if the package does not exist.</returns>
  public Task<bool> UnlistPackageAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
  {
    return TryUpdatePackageAsync(id, version, p => p.Listed = false, cancellationToken);
  }

  /// <summary>
  /// Relist a package, making it discoverable.
  /// </summary>
  /// <param name="id">The id of the package to relist.</param>
  /// <param name="version">The version of the package to relist.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>False if the package does not exist.</returns>
  public Task<bool> RelistPackageAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
  {
    return TryUpdatePackageAsync(id, version, p => p.Listed = true, cancellationToken);
  }

  /// <summary>
  /// Increment a package's download count.
  /// </summary>
  /// <param name="id">The id of the package to update.</param>
  /// <param name="version">The version of the package to update.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>A task that completes when the package's download count has been incremented.</returns>
  public async Task AddDownloadAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
  {
    await TryUpdatePackageAsync(id, version, p => p.Downloads += 1, cancellationToken);
  }

  /// <summary>
  /// Completely remove the package from the database.
  /// </summary>
  /// <param name="id">The id of the package to remove.</param>
  /// <param name="version">The version of the package to remove.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>False if the package doesn't exist.</returns>
  public async Task<bool> HardDeletePackageAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
  {
    var package = await _context.Packages
      .Where(p => p.Id == id)
      .Where(p => p.NormalizedVersionString == version.ToNormalizedString())
      .Include(p => p.Dependencies)
      .Include(p => p.TargetFrameworks)
      .AsSingleQuery()
      .FirstOrDefaultAsync(cancellationToken);

    if (package == null)
    {
      return false;
    }

    _context.Packages.Remove(package);
    await _context.SaveChangesAsync(cancellationToken);

    return true;
  }

  private async Task<bool> TryUpdatePackageAsync(
    string id,
    NuGetVersion version,
    Action<Package> action,
    CancellationToken cancellationToken)
  {
    var package = await _context.Packages
      .Where(p => p.Id == id)
      .Where(p => p.NormalizedVersionString == version.ToNormalizedString())
      .FirstOrDefaultAsync(cancellationToken);

    if (package != null)
    {
      action(package);
      await _context.SaveChangesAsync(cancellationToken);

      return true;
    }

    return false;
  }
}
