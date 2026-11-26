namespace Sb.Nuget.Core;

/// <summary>
/// Configures the search provider.
/// </summary>
public class SearchOptions
{
    /// <summary>
    /// The type of the search provider, for example <c>Database</c> or <c>null</c>.
    /// </summary>
    public string Type { get; set; }
}
