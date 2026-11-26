using System.Text.Json.Serialization;

namespace Sb.Nuget.Protocol.Models;

/// <summary>
/// The JSON-LD context for a search response.
/// </summary>
/// <remarks>See: <see href="https://docs.microsoft.com/en-us/nuget/api/search-query-service-resource#response"/></remarks>
public class SearchContext
{
    /// <summary>
    /// Create the default search context for the given registration base URL.
    /// </summary>
    /// <param name="registrationBaseUrl">The base URL used to resolve relative registration URLs.</param>
    /// <returns>The default search context.</returns>
    public static SearchContext Default(string registrationBaseUrl)
    {
        return new SearchContext
        {
            Vocab = "http://schema.nuget.org/schema#",
            Base = registrationBaseUrl
        };
    }

    /// <summary>
    /// The JSON-LD vocabulary used by the search response.
    /// </summary>
    [JsonPropertyName("@vocab")]
    public string Vocab { get; set; }

    /// <summary>
    /// The base URL used to resolve relative URLs in the search response.
    /// </summary>
    [JsonPropertyName("@base")]
    public string Base { get; set; }
}
