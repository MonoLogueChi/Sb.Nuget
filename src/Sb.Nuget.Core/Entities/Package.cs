using System;
using System.Collections.Generic;
using System.Diagnostics;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

// See NuGetGallery's: https://github.com/NuGet/NuGetGallery/blob/master/src/NuGetGallery.Core/Entities/Package.cs

/// <summary>
/// The metadata and state of an indexed package.
/// </summary>
[DebuggerDisplay("{Id} {Version}")]
public class Package
{
    /// <summary>
    /// The package's unique key.
    /// </summary>
    public int Key { get; set; }

    /// <summary>
    /// The package's ID.
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// The package's version. Getting this value prefers the original version string;
    /// setting it updates both the normalized and original version strings.
    /// </summary>
    public NuGetVersion Version
    {
        get
        {
            // Favor the original version string as it contains more information.
            // Packages uploaded with older versions of Sb.Nuget may not have the original version string.
            return NuGetVersion.Parse(
                OriginalVersionString ?? NormalizedVersionString);
        }

        set
        {
            NormalizedVersionString = value.ToNormalizedString().ToLowerInvariant();
            OriginalVersionString = value.OriginalVersion;
        }
    }

    /// <summary>
    /// The package's authors.
    /// </summary>
    public string[] Authors { get; set; }
    /// <summary>
    /// The package's description.
    /// </summary>
    public string Description { get; set; }
    /// <summary>
    /// The number of times this package's version has been downloaded.
    /// </summary>
    public long Downloads { get; set; }
    /// <summary>
    /// Whether the package contains a readme.
    /// </summary>
    public bool HasReadme { get; set; }
    /// <summary>
    /// Whether the package contains an embedded icon.
    /// </summary>
    public bool HasEmbeddedIcon { get; set; }
    /// <summary>
    /// Whether this package's version is a prerelease.
    /// </summary>
    public bool IsPrerelease { get; set; }
    /// <summary>
    /// The upstream source this package was mirrored from, or null if it was pushed locally.
    /// </summary>
    public string CachedFrom { get; set; }
    /// <summary>
    /// The package's release notes.
    /// </summary>
    public string ReleaseNotes { get; set; }
    /// <summary>
    /// The package's language.
    /// </summary>
    public string Language { get; set; }
    /// <summary>
    /// Whether this package's version is listed and discoverable.
    /// </summary>
    public bool Listed { get; set; }
    /// <summary>
    /// The minimum NuGet client version required to install this package.
    /// </summary>
    public string MinClientVersion { get; set; }
    /// <summary>
    /// When this package's version was published.
    /// </summary>
    public DateTime Published { get; set; }
    /// <summary>
    /// Whether the package requires the consumer to accept a license.
    /// </summary>
    public bool RequireLicenseAcceptance { get; set; }
    /// <summary>
    /// The package's SemVer level.
    /// </summary>
    public SemVerLevel SemVerLevel { get; set; }
    /// <summary>
    /// The package's summary.
    /// </summary>
    public string Summary { get; set; }
    /// <summary>
    /// The package's title.
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// The package's icon URL.
    /// </summary>
    public Uri IconUrl { get; set; }
    /// <summary>
    /// The package's license URL.
    /// </summary>
    public Uri LicenseUrl { get; set; }
    /// <summary>
    /// The package's project URL.
    /// </summary>
    public Uri ProjectUrl { get; set; }

    /// <summary>
    /// The package's repository URL.
    /// </summary>
    public Uri RepositoryUrl { get; set; }
    /// <summary>
    /// The type of the package's repository, for example <c>git</c>.
    /// </summary>
    public string RepositoryType { get; set; }

    /// <summary>
    /// The package's tags.
    /// </summary>
    public string[] Tags { get; set; }

    /// <summary>
    /// Used for optimistic concurrency.
    /// </summary>
    public byte[] RowVersion { get; set; }

    /// <summary>
    /// The package's dependencies.
    /// </summary>
    public List<PackageDependency> Dependencies { get; set; }
    /// <summary>
    /// The package's package types.
    /// </summary>
    public List<PackageType> PackageTypes { get; set; }
    /// <summary>
    /// The package's target frameworks.
    /// </summary>
    public List<TargetFramework> TargetFrameworks { get; set; }

    /// <summary>
    /// The package's normalized version string.
    /// </summary>
    public string NormalizedVersionString { get; set; }
    /// <summary>
    /// The package's original version string, as specified by its author.
    /// </summary>
    public string OriginalVersionString { get; set; }


    /// <summary>
    /// The <see cref="IconUrl"/> as a string, or an empty string if it is not set.
    /// </summary>
    public string IconUrlString => IconUrl?.AbsoluteUri ?? string.Empty;
    /// <summary>
    /// The <see cref="LicenseUrl"/> as a string, or an empty string if it is not set.
    /// </summary>
    public string LicenseUrlString => LicenseUrl?.AbsoluteUri ?? string.Empty;
    /// <summary>
    /// The <see cref="ProjectUrl"/> as a string, or an empty string if it is not set.
    /// </summary>
    public string ProjectUrlString => ProjectUrl?.AbsoluteUri ?? string.Empty;
    /// <summary>
    /// The <see cref="RepositoryUrl"/> as a string, or an empty string if it is not set.
    /// </summary>
    public string RepositoryUrlString => RepositoryUrl?.AbsoluteUri ?? string.Empty;
}
