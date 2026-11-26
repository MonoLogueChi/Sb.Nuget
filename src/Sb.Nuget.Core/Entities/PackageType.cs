namespace Sb.Nuget.Core;

// See NuGetGallery.Core's: https://github.com/NuGet/NuGetGallery/blob/master/src/NuGetGallery.Core/Entities/PackageType.cs

/// <summary>
/// A package type declared by a package, for example <c>Dependency</c> or <c>DotnetTool</c>.
/// </summary>
public class PackageType
{
    /// <summary>
    /// The package type's unique key.
    /// </summary>
    public int Key { get; set; }

    /// <summary>
    /// The package type's name.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The package type's version.
    /// </summary>
    public string Version { get; set; }

    /// <summary>
    /// The package that declares this package type.
    /// </summary>
    public Package Package { get; set; }
}
