using System;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Protocol;

public partial class NuGetClientFactory
{
    private class AutocompleteClient : IAutocompleteClient
    {
        private readonly NuGetClientFactory _clientfactory;

        /// <summary>
        /// Create a new autocomplete client.
        /// </summary>
        /// <param name="clientFactory">The factory used to create the underlying client.</param>
        public AutocompleteClient(NuGetClientFactory clientFactory)
        {
            ArgumentNullException.ThrowIfNull(clientFactory);

            _clientfactory = clientFactory;
        }

        /// <inheritdoc />
        public async Task<AutocompleteResponse> AutocompleteAsync(
            string query = null,
            int skip = 0,
            int take = 20,
            bool includePrerelease = true,
            bool includeSemVer2 = true,
            CancellationToken cancellationToken = default)
        {
            // TODO: Support search failover.
            // See: https://github.com/loic-sharma/BaGet/issues/314
            var client = await _clientfactory.GetAutocompleteClientAsync(cancellationToken);

            return await client.AutocompleteAsync(query, skip, take, includePrerelease, includeSemVer2, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<AutocompleteResponse> ListPackageVersionsAsync(
            string packageId,
            bool includePrerelease = true,
            bool includeSemVer2 = true,
            CancellationToken cancellationToken = default)
        {
            // TODO: Support search failover.
            // See: https://github.com/loic-sharma/BaGet/issues/314
            var client = await _clientfactory.GetAutocompleteClientAsync(cancellationToken);

            return await client.ListPackageVersionsAsync(packageId, includePrerelease, includeSemVer2, cancellationToken);
        }
    }
}
