using System.Collections.Generic;
using System.Text.Json.Serialization;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Core;

/// <summary>
/// Sb.Nuget's extensions to a registration index response.
/// </summary>
/// <remarks>Extends <see cref="RegistrationIndexResponse"/>.</remarks>
public class SbNugetRegistrationIndexResponse : RegistrationIndexResponse
{
    /// <summary>
    /// The pages that contain all of the versions of the package, ordered by the package's version.
    /// </summary>
    /// <remarks>This was modified to use Sb.Nuget's extended registration index page model.</remarks>
    [JsonPropertyName("items")]
    [JsonPropertyOrder(int.MaxValue)]
    public new IReadOnlyList<SbNugetRegistrationIndexPage> Pages { get; set; }

    /// <summary>
    /// The package's total downloads across all versions.
    /// </summary>
    /// <remarks>This is not part of the official NuGet protocol.</remarks>
    [JsonPropertyName("totalDownloads")]
    [JsonPropertyOrder(int.MaxValue)]
    public long TotalDownloads { get; set; }
}
