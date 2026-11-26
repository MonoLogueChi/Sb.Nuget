using System.Text.Json.Serialization;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Core;

/// <summary>
/// Sb.Nuget's extensions to a registration index page.
/// </summary>
/// <remarks>Extends <see cref="RegistrationIndexPageItem"/>.</remarks>
public class SbNugetRegistrationIndexPageItem : RegistrationIndexPageItem
{
    /// <summary>
    /// The catalog entry containing the package metadata.
    /// </summary>
    /// <remarks>This was modified to use Sb.Nuget's extended package metadata model.</remarks>
    [JsonPropertyName("catalogEntry")]
    [JsonPropertyOrder(int.MaxValue)]
    public new SbNugetPackageMetadata PackageMetadata { get; set; }
}
