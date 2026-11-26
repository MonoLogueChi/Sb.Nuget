using System.Collections.Generic;

namespace Sb.Nuget.Core;

/// <summary>
/// Configures how Sb.Nuget authenticates against the upstream package source.
/// </summary>
public class MirrorAuthenticationOptions
{
    /// <summary>
    /// The type of authentication to use. Defaults to <see cref="MirrorAuthenticationType.None"/>.
    /// </summary>
    public MirrorAuthenticationType Type { get; set; } = MirrorAuthenticationType.None;

    /// <summary>
    /// The username used for basic authentication.
    /// </summary>
    public string Username { get; set; }

    /// <summary>
    /// The password used for basic authentication.
    /// </summary>
    public string Password { get; set; }

    /// <summary>
    /// The bearer token used for bearer authentication.
    /// </summary>
    public string Token { get; set; }

    /// <summary>
    /// The custom headers used for custom authentication.
    /// </summary>
    public Dictionary<string, string> CustomHeaders { get; set; } = [];
}
