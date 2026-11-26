using Sb.Nuget.Core.Configuration;

namespace Sb.Nuget.Core;

/// <summary>
/// Configures the credentials and API keys used to authenticate NuGet requests.
/// </summary>
public sealed class NugetAuthenticationOptions
{
    /// <summary>
    /// Username and password credentials for downloading packages.
    /// </summary>
    public NugetCredentials[] Credentials { get; set; }

    /// <summary>
    /// Api keys for pushing packages into the feed.
    /// </summary>
    public ApiKey[] ApiKeys { get; set; }
}
