using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

/// <summary>
/// The default implementation of <see cref="IPackageStorageService"/>.
/// </summary>
public class PackageStorageService : IPackageStorageService
{
    private const string PackagesPathPrefix = "packages";
    private const string StagingPathPrefix = ".staging";
    private const string BackupPathPrefix = ".backup";

    // See: https://github.com/NuGet/NuGetGallery/blob/73a5c54629056b25b3a59960373e8fef88abff36/src/NuGetGallery.Core/CoreConstants.cs#L19
    private const string PackageContentType = "binary/octet-stream";
    private const string NuspecContentType = "text/plain";
    private const string ReadmeContentType = "text/markdown";
    private const string IconContentType = "image/xyz";

    private readonly IStorageService _storage;
    private readonly ILogger<PackageStorageService> _logger;

    /// <summary>
    /// Creates a new package storage service.
    /// </summary>
    /// <param name="storage">The low-level storage used to persist content.</param>
    /// <param name="logger">The logger used to report storage operations.</param>
    public PackageStorageService(
        IStorageService storage,
        ILogger<PackageStorageService> logger)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task SavePackageContentAsync(
        Package package,
        Stream packageStream,
        Stream nuspecStream,
        Stream readmeStream,
        Stream iconStream,
        CancellationToken cancellationToken = default)
    {
        package = package ?? throw new ArgumentNullException(nameof(package));
        packageStream = packageStream ?? throw new ArgumentNullException(nameof(packageStream));
        nuspecStream = nuspecStream ?? throw new ArgumentNullException(nameof(nuspecStream));

        var lowercasedId = package.Id.ToLowerInvariant();
        var lowercasedNormalizedVersion = package.NormalizedVersionString.ToLowerInvariant();

        var packagePath = PackagePath(lowercasedId, lowercasedNormalizedVersion);
        var nuspecPath = NuspecPath(lowercasedId, lowercasedNormalizedVersion);
        var readmePath = ReadmePath(lowercasedId, lowercasedNormalizedVersion);
        var iconPath = IconPath(lowercasedId, lowercasedNormalizedVersion);

        _logger.LogInformation(
            "Storing package {PackageId} {PackageVersion} at {Path}...",
            lowercasedId,
            lowercasedNormalizedVersion,
            packagePath);

        // Store the package.
        var result = await _storage.PutAsync(packagePath, packageStream, PackageContentType, cancellationToken);
        if (result == StoragePutResult.Conflict)
        {
            // TODO: This should be returned gracefully with an enum.
            _logger.LogInformation(
                "Could not store package {PackageId} {PackageVersion} at {Path} due to conflict",
                lowercasedId,
                lowercasedNormalizedVersion,
                packagePath);

            throw new InvalidOperationException($"Failed to store package {lowercasedId} {lowercasedNormalizedVersion} due to conflict");
        }

        // Store the package's nuspec.
        _logger.LogInformation(
            "Storing package {PackageId} {PackageVersion} nuspec at {Path}...",
            lowercasedId,
            lowercasedNormalizedVersion,
            nuspecPath);

        result = await _storage.PutAsync(nuspecPath, nuspecStream, NuspecContentType, cancellationToken);
        if (result == StoragePutResult.Conflict)
        {
            // TODO: This should be returned gracefully with an enum.
            _logger.LogInformation(
                "Could not store package {PackageId} {PackageVersion} nuspec at {Path} due to conflict",
                lowercasedId,
                lowercasedNormalizedVersion,
                nuspecPath);

            throw new InvalidOperationException($"Failed to store package {lowercasedId} {lowercasedNormalizedVersion} nuspec due to conflict");
        }

        // Store the package's readme, if one exists.
        if (readmeStream != null)
        {
            _logger.LogInformation(
                "Storing package {PackageId} {PackageVersion} readme at {Path}...",
                lowercasedId,
                lowercasedNormalizedVersion,
                readmePath);

            result = await _storage.PutAsync(readmePath, readmeStream, ReadmeContentType, cancellationToken);
            if (result == StoragePutResult.Conflict)
            {
                // TODO: This should be returned gracefully with an enum.
                _logger.LogInformation(
                    "Could not store package {PackageId} {PackageVersion} readme at {Path} due to conflict",
                    lowercasedId,
                    lowercasedNormalizedVersion,
                    readmePath);

                throw new InvalidOperationException($"Failed to store package {lowercasedId} {lowercasedNormalizedVersion} readme due to conflict");
            }
        }

        // Store the package's icon, if one exists.
        if (iconStream != null)
        {
            _logger.LogInformation(
                "Storing package {PackageId} {PackageVersion} icon at {Path}...",
                lowercasedId,
                lowercasedNormalizedVersion,
                iconPath);

            result = await _storage.PutAsync(iconPath, iconStream, IconContentType, cancellationToken);
            if (result == StoragePutResult.Conflict)
            {
                // TODO: This should be returned gracefully with an enum.
                _logger.LogInformation(
                    "Could not store package {PackageId} {PackageVersion} icon at {Path} due to conflict",
                    lowercasedId,
                    lowercasedNormalizedVersion,
                    iconPath);

                throw new InvalidOperationException($"Failed to store package {lowercasedId} {lowercasedNormalizedVersion} icon");
            }
        }

        _logger.LogInformation(
            "Finished storing package {PackageId} {PackageVersion}",
            lowercasedId,
            lowercasedNormalizedVersion);
    }

    /// <inheritdoc/>
    public async Task<StagedPackageContent> StagePackageContentAsync(
        Package package,
        Stream packageStream,
        Stream nuspecStream,
        Stream readmeStream,
        Stream iconStream,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(packageStream);
        ArgumentNullException.ThrowIfNull(nuspecStream);

        var lowercasedId = package.Id.ToLowerInvariant();
        var lowercasedNormalizedVersion = package.NormalizedVersionString.ToLowerInvariant();
        var stagingPrefix = Path.Combine(StagingPathPrefix, Guid.NewGuid().ToString("N"));

        var staged = new StagedPackageContent
        {
            StagingPrefix = stagingPrefix,
            BackupPrefix = Path.Combine(BackupPathPrefix, Guid.NewGuid().ToString("N")),
            PackageId = lowercasedId,
            NormalizedVersion = lowercasedNormalizedVersion,
        };

        if (_storage.IsNoOp)
        {
            return staged;
        }

        var fileNames = GetFileNames(lowercasedId, lowercasedNormalizedVersion);

        try
        {
            await PutOrThrowAsync(
                Path.Combine(stagingPrefix, fileNames.Package),
                packageStream,
                PackageContentType,
                cancellationToken);

            await PutOrThrowAsync(
                Path.Combine(stagingPrefix, fileNames.Nuspec),
                nuspecStream,
                NuspecContentType,
                cancellationToken);

            if (readmeStream != null)
            {
                await PutOrThrowAsync(
                    Path.Combine(stagingPrefix, fileNames.Readme),
                    readmeStream,
                    ReadmeContentType,
                    cancellationToken);
            }

            if (iconStream != null)
            {
                await PutOrThrowAsync(
                    Path.Combine(stagingPrefix, fileNames.Icon),
                    iconStream,
                    IconContentType,
                    cancellationToken);
            }

            return staged;
        }
        catch
        {
            foreach (var fileName in GetAllFileNames(fileNames))
            {
                try
                {
                    await _storage.DeleteAsync(
                        Path.Combine(stagingPrefix, fileName),
                        cancellationToken);
                }
                catch
                {
                    // Best-effort cleanup of partial staging content.
                }
            }

            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> CommitStagedPackageContentAsync(
        StagedPackageContent staged,
        bool allowOverwrite,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(staged);

        if (_storage.IsNoOp)
        {
            return true;
        }

        var finalPrefix = Path.Combine(PackagesPathPrefix, staged.PackageId, staged.NormalizedVersion);
        var fileNames = GetFileNames(staged.PackageId, staged.NormalizedVersion);

        if (!await _storage.ExistsAsync(Path.Combine(staged.StagingPrefix, fileNames.Package), cancellationToken) ||
            !await _storage.ExistsAsync(Path.Combine(staged.StagingPrefix, fileNames.Nuspec), cancellationToken))
        {
            throw new InvalidOperationException("Staged package content is incomplete.");
        }

        var existingFiles = new List<string>();
        foreach (var fileName in GetAllFileNames(fileNames))
        {
            if (await _storage.ExistsAsync(Path.Combine(finalPrefix, fileName), cancellationToken))
            {
                existingFiles.Add(fileName);
            }
        }

        if (existingFiles.Count > 0 && !allowOverwrite)
        {
            return false;
        }

        var movedToBackup = new List<string>();
        var movedToFinal = new List<string>();

        try
        {
            foreach (var fileName in existingFiles)
            {
                if (await _storage.MoveAsync(
                    Path.Combine(finalPrefix, fileName),
                    Path.Combine(staged.BackupPrefix, fileName),
                    cancellationToken))
                {
                    movedToBackup.Add(fileName);
                }
            }

            foreach (var fileName in GetAllFileNames(fileNames))
            {
                if (await _storage.MoveAsync(
                    Path.Combine(staged.StagingPrefix, fileName),
                    Path.Combine(finalPrefix, fileName),
                    cancellationToken))
                {
                    movedToFinal.Add(fileName);
                }
            }

            return true;
        }
        catch
        {
            foreach (var fileName in movedToFinal)
            {
                await _storage.DeleteAsync(Path.Combine(finalPrefix, fileName), cancellationToken);
            }

            foreach (var fileName in movedToBackup)
            {
                await _storage.MoveAsync(
                    Path.Combine(staged.BackupPrefix, fileName),
                    Path.Combine(finalPrefix, fileName),
                    cancellationToken);
            }

            throw;
        }
    }

    /// <inheritdoc/>
    public async Task RollbackCommittedPackageContentAsync(
        StagedPackageContent staged,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(staged);

        if (_storage.IsNoOp)
        {
            return;
        }

        var finalPrefix = Path.Combine(PackagesPathPrefix, staged.PackageId, staged.NormalizedVersion);
        var fileNames = GetFileNames(staged.PackageId, staged.NormalizedVersion);

        foreach (var fileName in GetAllFileNames(fileNames))
        {
            await _storage.DeleteAsync(Path.Combine(finalPrefix, fileName), cancellationToken);
        }

        foreach (var fileName in GetAllFileNames(fileNames))
        {
            await _storage.MoveAsync(
                Path.Combine(staged.BackupPrefix, fileName),
                Path.Combine(finalPrefix, fileName),
                cancellationToken);
        }
    }

    /// <inheritdoc/>
    public async Task DiscardStagedPackageContentAsync(
        StagedPackageContent staged,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(staged);

        if (_storage.IsNoOp)
        {
            return;
        }

        var fileNames = GetFileNames(staged.PackageId, staged.NormalizedVersion);

        foreach (var fileName in GetAllFileNames(fileNames))
        {
            await _storage.DeleteAsync(
                Path.Combine(staged.StagingPrefix, fileName),
                cancellationToken);
        }
    }

    /// <inheritdoc/>
    public async Task DiscardBackupPackageContentAsync(
        StagedPackageContent staged,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(staged);

        if (_storage.IsNoOp)
        {
            return;
        }

        var fileNames = GetFileNames(staged.PackageId, staged.NormalizedVersion);

        foreach (var fileName in GetAllFileNames(fileNames))
        {
            await _storage.DeleteAsync(
                Path.Combine(staged.BackupPrefix, fileName),
                cancellationToken);
        }
    }

    private async Task PutOrThrowAsync(
        string path,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        var result = await _storage.PutAsync(path, content, contentType, cancellationToken);
        if (result == StoragePutResult.Conflict)
        {
            throw new InvalidOperationException($"Failed to stage package content at '{path}' due to conflict.");
        }
    }

    private static (string Package, string Nuspec, string Readme, string Icon) GetFileNames(
        string id,
        string version)
    {
        return (
            $"{id}.{version}.nupkg",
            $"{id}.nuspec",
            "readme",
            "icon");
    }

    private static IEnumerable<string> GetAllFileNames(
        (string Package, string Nuspec, string Readme, string Icon) fileNames)
    {
        yield return fileNames.Package;
        yield return fileNames.Nuspec;
        yield return fileNames.Readme;
        yield return fileNames.Icon;
    }

    /// <inheritdoc/>
    public async Task<Stream> GetPackageStreamAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
    {
        return await GetStreamAsync(id, version, PackagePath, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Stream> GetNuspecStreamAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
    {
        return await GetStreamAsync(id, version, NuspecPath, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Stream> GetReadmeStreamAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
    {
        return await GetStreamAsync(id, version, ReadmePath, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Stream> GetIconStreamAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
    {
        return await GetStreamAsync(id, version, IconPath, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(string id, NuGetVersion version, CancellationToken cancellationToken)
    {
        var lowercasedId = id.ToLowerInvariant();
        var lowercasedNormalizedVersion = version.ToNormalizedString().ToLowerInvariant();

        var packagePath = PackagePath(lowercasedId, lowercasedNormalizedVersion);
        var nuspecPath = NuspecPath(lowercasedId, lowercasedNormalizedVersion);
        var readmePath = ReadmePath(lowercasedId, lowercasedNormalizedVersion);
        var iconPath = IconPath(lowercasedId, lowercasedNormalizedVersion);

        await _storage.DeleteAsync(packagePath, cancellationToken);
        await _storage.DeleteAsync(nuspecPath, cancellationToken);
        await _storage.DeleteAsync(readmePath, cancellationToken);
        await _storage.DeleteAsync(iconPath, cancellationToken);
    }

    private async Task<Stream> GetStreamAsync(
        string id,
        NuGetVersion version,
        Func<string, string, string> pathFunc,
        CancellationToken cancellationToken)
    {
        var lowercasedId = id.ToLowerInvariant();
        var lowercasedNormalizedVersion = version.ToNormalizedString().ToLowerInvariant();
        var path = pathFunc(lowercasedId, lowercasedNormalizedVersion);

        try
        {
            return await _storage.GetAsync(path, cancellationToken);
        }
        catch (DirectoryNotFoundException)
        {
            // The "packages" prefix was lowercased, which was a breaking change
            // on filesystems that are case sensitive. Handle this case to help
            // users migrate to the latest version of Sb.Nuget.
            // See https://github.com/loic-sharma/BaGet/issues/298
            _logger.LogError(
                $"Unable to find the '{PackagesPathPrefix}' folder. " +
                "If you've recently upgraded Sb.Nuget, please make sure this folder starts with a lowercased letter. " +
                "For more information, please see https://github.com/loic-sharma/BaGet/issues/298");
            throw;
        }
    }

    private string PackagePath(string lowercasedId, string lowercasedNormalizedVersion)
    {
        return Path.Combine(
            PackagesPathPrefix,
            lowercasedId,
            lowercasedNormalizedVersion,
            $"{lowercasedId}.{lowercasedNormalizedVersion}.nupkg");
    }

    private string NuspecPath(string lowercasedId, string lowercasedNormalizedVersion)
    {
        return Path.Combine(
            PackagesPathPrefix,
            lowercasedId,
            lowercasedNormalizedVersion,
            $"{lowercasedId}.nuspec");
    }

    private string ReadmePath(string lowercasedId, string lowercasedNormalizedVersion)
    {
        return Path.Combine(
            PackagesPathPrefix,
            lowercasedId,
            lowercasedNormalizedVersion,
            "readme");
    }

    private string IconPath(string lowercasedId, string lowercasedNormalizedVersion)
    {
        return Path.Combine(
            PackagesPathPrefix,
            lowercasedId,
            lowercasedNormalizedVersion,
            "icon");
    }
}
