using System;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Protocol;

public partial class NuGetClientFactory
{
    private class CatalogClient : ICatalogClient
    {
        private readonly NuGetClientFactory _clientfactory;

        /// <summary>
        /// Create a new catalog client.
        /// </summary>
        /// <param name="clientFactory">The factory used to create the underlying client.</param>
        public CatalogClient(NuGetClientFactory clientFactory)
        {
            ArgumentNullException.ThrowIfNull(clientFactory);

            _clientfactory = clientFactory;
        }

        /// <inheritdoc />
        public async Task<CatalogIndex> GetIndexAsync(CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetCatalogClientAsync(cancellationToken);

            return await client.GetIndexAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<CatalogPage> GetPageAsync(string pageUrl, CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetCatalogClientAsync(cancellationToken);

            return await client.GetPageAsync(pageUrl, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<PackageDetailsCatalogLeaf> GetPackageDetailsLeafAsync(string leafUrl, CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetCatalogClientAsync(cancellationToken);

            return await client.GetPackageDetailsLeafAsync(leafUrl, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<PackageDeleteCatalogLeaf> GetPackageDeleteLeafAsync(string leafUrl, CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetCatalogClientAsync(cancellationToken);

            return await client.GetPackageDeleteLeafAsync(leafUrl, cancellationToken);
        }
    }
}
