using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;
using NuGet.Versioning;

namespace Sb.Nuget.Protocol.Internal;

/// <summary>
/// The client to interact with an upstream source's Package Content resource.
/// </summary>
public class RawPackageContentClient : IPackageContentClient
{
    private readonly HttpClient _httpClient;
    private readonly string _packageContentUrl;

    /// <summary>
    /// Create a new Package Content client.
    /// </summary>
    /// <param name="httpClient">The HTTP client used to send requests.</param>
    /// <param name="packageContentUrl">The NuGet Server's package content URL.</param>
    public RawPackageContentClient(HttpClient httpClient, string packageContentUrl)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(packageContentUrl);

        _httpClient = httpClient;
        _packageContentUrl = packageContentUrl.TrimEnd('/');
    }

    /// <inheritdoc />
    public async Task<PackageVersionsResponse> GetPackageVersionsOrNullAsync(
        string packageId,
        CancellationToken cancellationToken = default)
    {
        var id = packageId.ToLowerInvariant();
        var url = $"{_packageContentUrl}/{id}/index.json";

        return await _httpClient.GetFromJsonOrDefaultAsync<PackageVersionsResponse>(url, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Stream> DownloadPackageOrNullAsync(
        string packageId,
        NuGetVersion packageVersion,
        CancellationToken cancellationToken = default)
    {
        var id = packageId.ToLowerInvariant();
        var version = packageVersion.ToNormalizedString().ToLowerInvariant();

        // The response will be disposed when the returned content stream is disposed.
        var url = $"{_packageContentUrl}/{id}/{version}/{id}.{version}.nupkg";
        var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            response.Dispose();
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStreamAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Stream> DownloadPackageManifestOrNullAsync(
        string packageId,
        NuGetVersion packageVersion,
        CancellationToken cancellationToken = default)
    {
        var id = packageId.ToLowerInvariant();
        var version = packageVersion.ToNormalizedString().ToLowerInvariant();

        // The response will be disposed when the returned content stream is disposed.
        var url = $"{_packageContentUrl}/{id}/{version}/{id}.nuspec";
        var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            response.Dispose();
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStreamAsync(cancellationToken);
    }
}
