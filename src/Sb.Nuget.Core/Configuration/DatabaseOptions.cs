using System.ComponentModel.DataAnnotations;

namespace Sb.Nuget.Core;

/// <summary>
/// Configures the database that stores packages' state.
/// </summary>
public class DatabaseOptions
{
    /// <summary>
    /// The type of the database provider, for example <c>Sqlite</c>.
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// The connection string used to connect to the database.
    /// </summary>
    [Required]
    public string ConnectionString { get; set; }
}
