namespace Sb.Nuget.Core;

/// <summary>
/// The authentication schemes supported when mirroring an upstream package source.
/// </summary>
public enum MirrorAuthenticationType
{
    /// <summary>
    /// No authentication is used.
    /// </summary>
    None,

    /// <summary>
    /// HTTP basic authentication using a username and password.
    /// </summary>
    Basic,

    /// <summary>
    /// Bearer token authentication.
    /// </summary>
    Bearer,

    /// <summary>
    /// Authentication using a set of custom HTTP headers.
    /// </summary>
    Custom
}
