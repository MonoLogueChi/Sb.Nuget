using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Protocol.Internal;

/// <summary>
/// The client used to interact with the NuGet catalog resource.
/// </summary>
/// <remarks>See: <see href="https://docs.microsoft.com/en-us/nuget/api/catalog-resource"/></remarks>
public class RawCatalogClient : ICatalogClient
{
    private readonly HttpClient _httpClient;
    private readonly string _catalogUrl;

    /// <summary>
    /// Create a new catalog client.
    /// </summary>
    /// <param name="httpClient">The HTTP client used to send requests.</param>
    /// <param name="catalogUrl">The NuGet server's catalog URL.</param>
    public RawCatalogClient(HttpClient httpClient, string catalogUrl)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(catalogUrl);

        _httpClient = httpClient;
        _catalogUrl = catalogUrl;
    }

    /// <inheritdoc />
    public async Task<CatalogIndex> GetIndexAsync(CancellationToken cancellationToken = default)
    {
        var index = await _httpClient.GetFromJsonAsync<CatalogIndex>(_catalogUrl, cancellationToken);

        return index ?? throw new InvalidDataException(
            $"The catalog index at '{_catalogUrl}' returned an empty response.");
    }

    /// <inheritdoc />
    public async Task<CatalogPage> GetPageAsync(string pageUrl, CancellationToken cancellationToken = default)
    {
        var page = await _httpClient.GetFromJsonAsync<CatalogPage>(pageUrl, cancellationToken);

        return page ?? throw new InvalidDataException(
            $"The catalog page at '{pageUrl}' returned an empty response.");
    }

    /// <inheritdoc />
    public async Task<PackageDeleteCatalogLeaf> GetPackageDeleteLeafAsync(string leafUrl, CancellationToken cancellationToken = default)
    {
        return await GetAndValidateLeafAsync<PackageDeleteCatalogLeaf>(
            "PackageDelete",
            leafUrl,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PackageDetailsCatalogLeaf> GetPackageDetailsLeafAsync(string leafUrl, CancellationToken cancellationToken = default)
    {
        return await GetAndValidateLeafAsync<PackageDetailsCatalogLeaf>(
            "PackageDetails",
            leafUrl,
            cancellationToken);
    }

    private async Task<TCatalogLeaf> GetAndValidateLeafAsync<TCatalogLeaf>(
        string leafType,
        string leafUrl,
        CancellationToken cancellationToken) where TCatalogLeaf : CatalogLeaf
    {
        var leaf = await _httpClient.GetFromJsonAsync<TCatalogLeaf>(leafUrl, cancellationToken);

        if (leaf?.Type is not { Count: > 0 } || leaf.Type[0] != leafType)
        {
            throw new InvalidDataException(
                $"The catalog leaf at '{leafUrl}' does not match the expected '{leafType}' type.");
        }

        return leaf;
    }
}
