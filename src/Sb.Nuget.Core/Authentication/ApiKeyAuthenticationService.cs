using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Core.Configuration;
using Microsoft.Extensions.Options;

namespace Sb.Nuget.Core;

/// <summary>
/// Authenticates requests using the API keys configured in <see cref="NugetAuthenticationOptions"/>.
/// </summary>
public class ApiKeyAuthenticationService : IAuthenticationService
{
    private readonly string _apiKey;
    private readonly ApiKey[] _apiKeys;

    /// <summary>
    /// Creates a new API key authentication service.
    /// </summary>
    /// <param name="options">The Sb.Nuget options that contain the configured API keys.</param>
    public ApiKeyAuthenticationService(IOptionsSnapshot<SbNugetOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _apiKey = string.IsNullOrEmpty(options.Value.ApiKey) ? null : options.Value.ApiKey;
        _apiKeys = options.Value.Authentication?.ApiKeys ?? [];
    }

    /// <inheritdoc/>
    public Task<bool> AuthenticateAsync(string apiKey, CancellationToken cancellationToken)
        => Task.FromResult(Authenticate(apiKey));

    private bool Authenticate(string apiKey)
    {
        // No authentication is necessary if there is no required API key.
        if (_apiKey == null && (_apiKeys.Length == 0)) return true;

        return _apiKey == apiKey || _apiKeys.Any(x => string.Equals(x.Key, apiKey, StringComparison.Ordinal));
    }
}
