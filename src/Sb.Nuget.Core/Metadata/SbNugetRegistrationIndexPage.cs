using System.Collections.Generic;
using System.Text.Json.Serialization;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Core;

/// <summary>
/// Sb.Nuget's extensions to a registration index page.
/// </summary>
/// <remarks>Extends <see cref="RegistrationIndexPage"/>.</remarks>
public class SbNugetRegistrationIndexPage : RegistrationIndexPage
{
    /// <summary>
    /// <see langword="null"/> if this package's registration is paged. The items can be found
    /// by following the page's <see cref="RegistrationIndexPage.RegistrationPageUrl"/>.
    /// </summary>
    /// <remarks>This was modified to use Sb.Nuget's extended registration index page item model.</remarks>
    [JsonPropertyName("items")]
    [JsonPropertyOrder(int.MaxValue)]
    public new IReadOnlyList<SbNugetRegistrationIndexPageItem> ItemsOrNull { get; set; }
}
