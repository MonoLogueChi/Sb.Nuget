using System;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Protocol;

public partial class NuGetClientFactory
{
    private class ServiceIndexClient : IServiceIndexClient
    {
        private readonly NuGetClientFactory _clientFactory;

        /// <summary>
        /// Create a new service index client.
        /// </summary>
        /// <param name="clientFactory">The factory used to fetch the service index.</param>
        public ServiceIndexClient(NuGetClientFactory clientFactory)
        {
            ArgumentNullException.ThrowIfNull(clientFactory);

            _clientFactory = clientFactory;
        }

        /// <inheritdoc />
        public async Task<ServiceIndexResponse> GetAsync(CancellationToken cancellationToken = default)
        {
            return await _clientFactory.GetServiceIndexAsync(cancellationToken);
        }
    }
}
