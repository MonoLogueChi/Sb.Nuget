using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

/// <summary>
/// Implements the NuGet Package Content resource in NuGet's V3 protocol.
/// </summary>
public class DefaultPackageContentService : IPackageContentService
{
    private readonly IPackageService _packages;
    private readonly IPackageStorageService _storage;

    /// <summary>
    /// Creates a new package content service.
    /// </summary>
    /// <param name="packages">The service used to look up packages' state.</param>
    /// <param name="storage">The service used to retrieve packages' content.</param>
    public DefaultPackageContentService(
        IPackageService packages,
        IPackageStorageService storage)
    {
        _packages = packages ?? throw new ArgumentNullException(nameof(packages));
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    /// <inheritdoc/>
    public async Task<PackageVersionsResponse> GetPackageVersionsOrNullAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var versions = await _packages.FindPackageVersionsAsync(id, cancellationToken);
        if (versions.Count == 0)
        {
            return null;
        }

        return new PackageVersionsResponse
        {
            Versions = versions
                .Select(v => v.ToNormalizedString())
                .Select(v => v.ToLowerInvariant())
                .ToList()
        };
    }

    /// <inheritdoc/>
    public async Task<Stream> GetPackageContentStreamOrNullAsync(
        string id,
        NuGetVersion version,
        CancellationToken cancellationToken = default)
    {
        if (!await _packages.ExistsAsync(id, version, cancellationToken))
        {
            return null;
        }

        await _packages.AddDownloadAsync(id, version, cancellationToken);
        return await _storage.GetPackageStreamAsync(id, version, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Stream> GetPackageManifestStreamOrNullAsync(string id, NuGetVersion version, CancellationToken cancellationToken = default)
    {
        if (!await _packages.ExistsAsync(id, version, cancellationToken))
        {
            return null;
        }

        return await _storage.GetNuspecStreamAsync(id, version, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Stream> GetPackageReadmeStreamOrNullAsync(string id, NuGetVersion version, CancellationToken cancellationToken = default)
    {
        var package = await _packages.FindPackageOrNullAsync(id, version, cancellationToken);
        if (package == null || !package.HasReadme)
        {
            return null;
        }

        return await _storage.GetReadmeStreamAsync(id, version, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Stream> GetPackageIconStreamOrNullAsync(string id, NuGetVersion version, CancellationToken cancellationToken = default)
    {
        var package = await _packages.FindPackageOrNullAsync(id, version, cancellationToken);
        if (package == null || !package.HasEmbeddedIcon)
        {
            return null;
        }

        return await _storage.GetIconStreamAsync(id, version, cancellationToken);
    }
}
