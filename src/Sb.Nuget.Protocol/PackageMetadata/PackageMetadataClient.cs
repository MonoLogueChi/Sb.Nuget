using System;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Protocol;

public partial class NuGetClientFactory
{
    private class PackageMetadataClient : IPackageMetadataClient
    {
        private readonly NuGetClientFactory _clientfactory;

        /// <summary>
        /// Create a new package metadata client.
        /// </summary>
        /// <param name="clientFactory">The factory used to create the underlying client.</param>
        public PackageMetadataClient(NuGetClientFactory clientFactory)
        {
            ArgumentNullException.ThrowIfNull(clientFactory);

            _clientfactory = clientFactory;
        }

        /// <inheritdoc />
        public async Task<RegistrationIndexResponse> GetRegistrationIndexOrNullAsync(
            string packageId,
            CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetPackageMetadataClientAsync(cancellationToken);

            return await client.GetRegistrationIndexOrNullAsync(packageId, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<RegistrationPageResponse> GetRegistrationPageAsync(
            string pageUrl,
            CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetPackageMetadataClientAsync(cancellationToken);

            return await client.GetRegistrationPageAsync(pageUrl, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<RegistrationLeafResponse> GetRegistrationLeafAsync(
            string leafUrl,
            CancellationToken cancellationToken = default)
        {
            var client = await _clientfactory.GetPackageMetadataClientAsync(cancellationToken);

            return await client.GetRegistrationLeafAsync(leafUrl, cancellationToken);
        }
    }
}
