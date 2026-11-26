namespace Sb.Nuget.Core;

// See NuGetGallery.Core's: https://github.com/NuGet/NuGetGallery/blob/master/src/NuGetGallery.Core/Entities/PackageDependency.cs

/// <summary>
/// A dependency declared by a package.
/// </summary>
public class PackageDependency
{
    /// <summary>
    /// The dependency's unique key.
    /// </summary>
    public int Key { get; set; }

    /// <summary>
    /// The dependency's package ID. Null if this is a dependency group without any dependencies.
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// The dependency's package version. Null if this is a dependency group without any dependencies.
    /// </summary>
    public string VersionRange { get; set; }

    /// <summary>
    /// The target framework that this dependency applies to.
    /// </summary>
    public string TargetFramework { get; set; }

    /// <summary>
    /// The package that declares this dependency.
    /// </summary>
    public Package Package { get; set; }
}
