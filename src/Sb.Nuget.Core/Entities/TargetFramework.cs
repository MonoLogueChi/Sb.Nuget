namespace Sb.Nuget.Core;

/// <summary>
/// A target framework supported by a package.
/// </summary>
public class TargetFramework
{
    /// <summary>
    /// The target framework's unique key.
    /// </summary>
    public int Key { get; set; }

    /// <summary>
    /// The target framework's short folder moniker, for example <c>net8.0</c>.
    /// </summary>
    public string Moniker { get; set; }

    /// <summary>
    /// The package that declares this target framework.
    /// </summary>
    public Package Package { get; set; }
}
