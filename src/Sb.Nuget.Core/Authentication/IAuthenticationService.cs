using System.Threading;
using System.Threading.Tasks;

namespace Sb.Nuget.Core;

/// <summary>
/// Authenticates requests that modify the feed, such as package pushes.
/// </summary>
public interface IAuthenticationService
{
    /// <summary>
    /// Determines whether the given API key is authenticated.
    /// </summary>
    /// <param name="apiKey">The API key supplied by the request, or null if none was supplied.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Whether the API key is authenticated.</returns>
    Task<bool> AuthenticateAsync(string apiKey, CancellationToken cancellationToken);
}
