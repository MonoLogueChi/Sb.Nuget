using System.Text.Json.Serialization;

namespace Sb.Nuget.Protocol.Models;

/// <summary>
/// The JSON-LD context for an autocomplete response.
/// </summary>
/// <remarks>See: <see href="https://docs.microsoft.com/en-us/nuget/api/search-autocomplete-service-resource#response"/></remarks>
public class AutocompleteContext
{
    /// <summary>
    /// The default autocomplete context.
    /// </summary>
    public static readonly AutocompleteContext Default = new AutocompleteContext
    {
        Vocab = "http://schema.nuget.org/schema#"
    };

    /// <summary>
    /// The JSON-LD vocabulary used by the autocomplete response.
    /// </summary>
    [JsonPropertyName("@vocab")]
    public string Vocab { get; set; }
}
