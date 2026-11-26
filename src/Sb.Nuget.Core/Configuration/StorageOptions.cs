namespace Sb.Nuget.Core;

/// <summary>
/// Configures the storage provider.
/// </summary>
public class StorageOptions
{
    /// <summary>
    /// The type of the storage provider, for example <c>FileSystem</c> or <c>null</c>.
    /// </summary>
    public string Type { get; set; }
}
