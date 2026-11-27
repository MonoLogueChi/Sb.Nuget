using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NuGet.Packaging;

namespace Sb.Nuget.Core;

/// <summary>
/// The service used to accept and index new packages.
/// </summary>
public class PackageIndexingService : IPackageIndexingService
{
  private readonly IPackageDatabase _packages;
  private readonly IPackageStorageService _storage;
  private readonly ISearchIndexer _search;
  private readonly SystemTime _time;
  private readonly IOptionsSnapshot<SbNugetOptions> _options;
  private readonly IOptionsSnapshot<RetentionOptions> _retentionOptions;
  private readonly ILogger<PackageIndexingService> _logger;
  private readonly IPackageDeletionService _packageDeletionService;

  /// <summary>
  /// Initialize a new instance of the <see cref="PackageIndexingService"/> class.
  /// </summary>
  /// <param name="packages">The package database.</param>
  /// <param name="storage">The package storage service.</param>
  /// <param name="packageDeletionService">The service used to delete old package versions.</param>
  /// <param name="search">The search indexer.</param>
  /// <param name="time">The system clock.</param>
  /// <param name="options">The Sb.Nuget options.</param>
  /// <param name="retentionOptions">The package retention options.</param>
  /// <param name="logger">The logger.</param>
  public PackageIndexingService(
    IPackageDatabase packages,
    IPackageStorageService storage,
    IPackageDeletionService packageDeletionService,
    ISearchIndexer search,
    SystemTime time,
    IOptionsSnapshot<SbNugetOptions> options,
    IOptionsSnapshot<RetentionOptions> retentionOptions,
    ILogger<PackageIndexingService> logger)
  {
    ArgumentNullException.ThrowIfNull(packages);
    ArgumentNullException.ThrowIfNull(storage);
    ArgumentNullException.ThrowIfNull(search);
    ArgumentNullException.ThrowIfNull(time);
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(retentionOptions);
    ArgumentNullException.ThrowIfNull(logger);
    ArgumentNullException.ThrowIfNull(packageDeletionService);

    _packages = packages;
    _storage = storage;
    _search = search;
    _time = time;
    _options = options;
    _retentionOptions = retentionOptions;
    _logger = logger;
    _packageDeletionService = packageDeletionService;
#pragma warning disable CS0618 // Type or member is obsolete
    if (_options.Value.MaxVersionsPerPackage > 0)
    {
      _logger.LogError("MaxVersionsPerPackage is deprecated and is not used. Please use MaxMajorVersions, MaxMinorVersions, MaxPatchVersions, and MaxPrereleaseVersions instead.");
    }
#pragma warning restore CS0618 // Type or member is obsolete
  }

  /// <inheritdoc/>
  public Task<PackageIndexingResult> IndexAsync(Stream stream, CancellationToken cancellationToken = default)
  {
    return IndexAsync(stream, null, cancellationToken);
  }

  /// <inheritdoc/>
  public async Task<PackageIndexingResult> IndexAsync(
    Stream packageStream,
    string cacheFeedUrl = null,
    CancellationToken cancellationToken = default)
  {
    Package package = null;
    Stream nuspecStream = null;
    Stream readmeStream = null;
    Stream iconStream = null;

    try
    {
      try
      {
        using var packageReader = new PackageArchiveReader(packageStream, leaveStreamOpen: true);
        package = packageReader.GetPackageMetadata();
        package.CachedFrom = cacheFeedUrl;
        package.Published = _time.UtcNow;

        nuspecStream = await packageReader.GetNuspecAsync(cancellationToken);
        nuspecStream = await nuspecStream.AsTemporaryFileStreamAsync(cancellationToken);

        if (package.HasReadme)
        {
          readmeStream = await packageReader.GetReadmeAsync(cancellationToken);
          readmeStream = await readmeStream.AsTemporaryFileStreamAsync(cancellationToken);
        }

        if (package.HasEmbeddedIcon)
        {
          iconStream = await packageReader.GetIconAsync(cancellationToken);
          iconStream = await iconStream.AsTemporaryFileStreamAsync(cancellationToken);
        }
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception e)
      {
        _logger.LogError(e, "Uploaded package is invalid");

        return PackageIndexingResult.InvalidPackage;
      }

      var packageExists = await _packages.ExistsAsync(package.Id, package.Version, cancellationToken);
      var allowOverwrite = packageExists && await CanOverwriteAsync(package, cancellationToken);

      if (packageExists && !allowOverwrite)
      {
        return PackageIndexingResult.PackageAlreadyExists;
      }

      // TODO: Add more package validations
      // TODO: Call PackageArchiveReader.ValidatePackageEntriesAsync
      _logger.LogInformation(
        "Validated package {PackageId} {PackageVersion}, staging content...",
        package.Id,
        package.NormalizedVersionString);

      StagedPackageContent staged;

      try
      {
        packageStream.Position = 0;

        staged = await _storage.StagePackageContentAsync(
          package,
          packageStream,
          nuspecStream,
          readmeStream,
          iconStream,
          cancellationToken);
      }
      catch (Exception e)
      {
        _logger.LogError(
          e,
          "Failed to stage package {PackageId} {PackageVersion} content",
          package.Id,
          package.NormalizedVersionString);

        throw;
      }

      bool committed;

      try
      {
        committed = await _storage.CommitStagedPackageContentAsync(
          staged,
          allowOverwrite,
          cancellationToken);
      }
      catch
      {
        await _storage.DiscardStagedPackageContentAsync(staged, cancellationToken);
        throw;
      }

      if (!committed)
      {
        await _storage.DiscardStagedPackageContentAsync(staged, cancellationToken);

        return PackageIndexingResult.PackageAlreadyExists;
      }

      _logger.LogInformation(
        "Persisted package {Id} {Version} content to storage, saving metadata to database...",
        package.Id,
        package.NormalizedVersionString);

      PackageAddResult result;

      try
      {
        result = allowOverwrite
          ? await _packages.ReplaceAsync(package, cancellationToken)
          : await _packages.AddAsync(package, cancellationToken);
      }
      catch
      {
        await TryRollbackStorageAsync(staged, cancellationToken);
        throw;
      }

      if (result == PackageAddResult.PackageAlreadyExists)
      {
        _logger.LogWarning(
          "Package {Id} {Version} metadata already exists in database",
          package.Id,
          package.NormalizedVersionString);

        if (allowOverwrite)
        {
          await TryRollbackStorageAsync(staged, cancellationToken);
        }

        return PackageIndexingResult.PackageAlreadyExists;
      }

      if (result != PackageAddResult.Success)
      {
        _logger.LogError($"Unknown {nameof(PackageAddResult)} value: {{PackageAddResult}}", result);

        await TryRollbackStorageAsync(staged, cancellationToken);

        throw new InvalidOperationException($"Unknown {nameof(PackageAddResult)} value: {result}");
      }

      if (allowOverwrite)
      {
        try
        {
          await _storage.DiscardBackupPackageContentAsync(staged, cancellationToken);
        }
        catch (Exception e)
        {
          _logger.LogWarning(
            e,
            "Failed to remove the package content backup for {PackageId} {PackageVersion}",
            staged.PackageId,
            staged.NormalizedVersion);
        }
      }

      _logger.LogInformation(
        "Successfully persisted package {Id} {Version} metadata to database. Indexing in search...",
        package.Id,
        package.NormalizedVersionString);

      await _search.IndexAsync(package, cancellationToken);

      if (_retentionOptions.Value.MaxMajorVersions.HasValue)
      {
        try
        {
          _logger.LogInformation(
            "Deleting older packages for package {PackageId} {PackageVersion}",
            package.Id,
            package.NormalizedVersionString);

          var deleted = await _packageDeletionService.DeleteOldVersionsAsync(
            package,
            _retentionOptions.Value.MaxMajorVersions,
            _retentionOptions.Value.MaxMinorVersions,
            _retentionOptions.Value.MaxPatchVersions,
            _retentionOptions.Value.MaxPrereleaseVersions,
            cancellationToken);
          if (deleted > 0)
          {
            _logger.LogInformation(
              "Deleted {packages} older packages for package {PackageId} {PackageVersion}",
              deleted,
              package.Id,
              package.NormalizedVersionString);
          }
        }
        catch (Exception e)
        {
          _logger.LogError(
            e,
            "Failed to cleanup older versions of package {PackageId} {PackageVersion}",
            package.Id,
            package.NormalizedVersionString);
        }
      }

      _logger.LogInformation(
        "Successfully indexed package {Id} {Version} in search",
        package.Id,
        package.NormalizedVersionString);

      return PackageIndexingResult.Success;
    }
    finally
    {
      nuspecStream?.Dispose();
      readmeStream?.Dispose();
      iconStream?.Dispose();
    }
  }

  private async Task<bool> CanOverwriteAsync(
    Package package,
    CancellationToken cancellationToken)
  {
    var overwrite = _options.Value.AllowPackageOverwrites;

    if (overwrite == PackageOverwriteAllowed.True ||
        (overwrite == PackageOverwriteAllowed.PrereleaseOnly && package.IsPrerelease))
    {
      return true;
    }

    var windowHours = _options.Value.PackageOverwriteWindowHours;
    if (windowHours == 0)
    {
      return false;
    }

    var existing = await _packages.FindOrNullAsync(
      package.Id,
      package.Version,
      includeUnlisted: true,
      cancellationToken);

    if (existing == null)
    {
      return false;
    }

    var cutoff = _time.UtcNow.AddHours(-(double)windowHours);
    return existing.Published >= cutoff;
  }

  private async Task TryRollbackStorageAsync(
    StagedPackageContent staged,
    CancellationToken cancellationToken)
  {
    try
    {
      await _storage.RollbackCommittedPackageContentAsync(staged, cancellationToken);
    }
    catch (Exception e)
    {
      _logger.LogError(
        e,
        "Failed to roll back package content for {PackageId} {PackageVersion}",
        staged.PackageId,
        staged.NormalizedVersion);
    }
  }
}
