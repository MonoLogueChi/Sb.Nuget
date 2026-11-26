using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sb.Nuget.Authentication;

/// <summary>
/// Constants used by Sb.Nuget's authentication schemes.
/// </summary>
public static class AuthenticationConstants
{
    /// <summary>
    /// The name of the NuGet basic authentication scheme.
    /// </summary>
    public const string NugetBasicAuthenticationScheme = "NugetBasicAuthentication";

    /// <summary>
    /// The name of the authorization policy for NuGet users.
    /// </summary>
    public const string NugetUserPolicy = "NuGetUserPolicy";
}
