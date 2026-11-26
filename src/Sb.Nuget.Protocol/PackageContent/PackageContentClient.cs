using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;
using NuGet.Versioning;

namespace Sb.Nuget.Protocol;

public partial class NuGetClientFactory
{
    private class PackageContentClient : IPackageContentClient
    {
        private readonly NuGetClientFactory _clientfactory;

        /// <summary>
        /// Create a new package content client.
        /// </summary>
        /// <param name="clientFactory">The factory used to create the underlying client.</param>
        public PackageContentClient(NuGetClientFactory clientFactory)
        {
            ArgumentNullException.ThrowIfNull(clientFactory);

            _clientfactory = clientFactory;
        }

        /// <inheritdoc />
        public async Task<Stream> DownloadPackageOrNullAsync(
            string packageId,
            NuGetVersion packageVersion,
            CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetPackageContentClientAsync(cancellationToken);

            return await client.DownloadPackageOrNullAsync(packageId, packageVersion, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<Stream> DownloadPackageManifestOrNullAsync(
            string packageId,
            NuGetVersion packageVersion,
            CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetPackageContentClientAsync(cancellationToken);

            return await client.DownloadPackageManifestOrNullAsync(packageId, packageVersion, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<PackageVersionsResponse> GetPackageVersionsOrNullAsync(
            string packageId,
            CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetPackageContentClientAsync(cancellationToken);

            return await client.GetPackageVersionsOrNullAsync(packageId, cancellationToken);
        }
    }
}
