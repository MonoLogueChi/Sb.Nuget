namespace Sb.Nuget.Core;

/// <summary>
/// A username and password pair used to authenticate NuGet requests.
/// </summary>
public sealed class NugetCredentials
{
    /// <summary>
    /// The username.
    /// </summary>
    public string Username { get; set; }

    /// <summary>
    /// The password.
    /// </summary>
    public string Password { get; set; }
}
