using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Protocol.Internal;

/// <summary>
/// An autocomplete client that always returns an empty response.
/// </summary>
public class NullAutocompleteClient : IAutocompleteClient
{
    /// <inheritdoc />
    public Task<AutocompleteResponse> AutocompleteAsync(string query = null, int skip = 0, int take = 20, bool includePrerelease = true, bool includeSemVer2 = true, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new AutocompleteResponse
        {
            TotalHits = 0,
            Data = new List<string>()
        });
    }

    /// <inheritdoc />
    public Task<AutocompleteResponse> ListPackageVersionsAsync(string packageId, bool includePrerelease = true, bool includeSemVer2 = true, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new AutocompleteResponse
        {
            TotalHits = 0,
            Data = new List<string>()
        });
    }
}
