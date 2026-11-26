using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Protocol.Internal;

/// <summary>
/// A catalog client that only supports loading an empty catalog index. All other operations are not supported.
/// </summary>
public class NullCatalogClient : ICatalogClient
{
    /// <inheritdoc />
    public Task<CatalogIndex> GetIndexAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new CatalogIndex
        {
            CommitTimestamp = DateTimeOffset.MinValue,
            Count = 0,
            Items = new List<CatalogPageItem>()
        });
    }

    /// <inheritdoc />
    public Task<CatalogPage> GetPageAsync(string pageUrl, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException($"{nameof(NullCatalogClient)} does not support loading catalog pages.");
    }

    /// <inheritdoc />
    public Task<PackageDeleteCatalogLeaf> GetPackageDeleteLeafAsync(string leafUrl, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException($"{nameof(NullCatalogClient)} does not support loading catalog leaves.");
    }

    /// <inheritdoc />
    public Task<PackageDetailsCatalogLeaf> GetPackageDetailsLeafAsync(string leafUrl, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException($"{nameof(NullCatalogClient)} does not support loading catalog leaves.");
    }
}
