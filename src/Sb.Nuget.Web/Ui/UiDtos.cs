using System;
using System.Collections.Generic;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Login request sent by the UI.
/// </summary>
public sealed class UiLoginRequest
{
  /// <summary>
  /// The username.
  /// </summary>
  public string Username { get; set; }

  /// <summary>
  /// The password.
  /// </summary>
  public string Password { get; set; }
}

/// <summary>
/// A UI user.
/// </summary>
public sealed class UiUserDto
{
  /// <summary>
  /// The username.
  /// </summary>
  public string Username { get; init; }
}

/// <summary>
/// UI configuration returned to the browser.
/// </summary>
public sealed class UiConfigDto
{
  /// <summary>
  /// The UI title.
  /// </summary>
  public string Title { get; init; }

  /// <summary>
  /// The default NuGet source name shown on the configure page.
  /// </summary>
  public string SourceName { get; init; }

  /// <summary>
  /// Whether package uploads are disabled.
  /// </summary>
  public bool IsReadOnlyMode { get; init; }

  /// <summary>
  /// The maximum package size, in GiB.
  /// </summary>
  public uint MaxPackageSizeGiB { get; init; }

  /// <summary>
  /// Whether the statistics page is enabled.
  /// </summary>
  public bool StatisticsEnabled { get; init; }

  /// <summary>
  /// Whether UI authentication is enabled.
  /// </summary>
  public bool UiAuthEnabled { get; init; }
}

/// <summary>
/// A package search response for the UI.
/// </summary>
public sealed class UiPackageSearchResponse
{
  /// <summary>
  /// The total number of matches.
  /// </summary>
  public long TotalHits { get; init; }

  /// <summary>
  /// The packages in the current page.
  /// </summary>
  public IReadOnlyList<UiPackageSummaryDto> Data { get; init; }
}

/// <summary>
/// A package search result for the UI.
/// </summary>
public sealed class UiPackageSummaryDto
{
  /// <summary>
  /// The package ID.
  /// </summary>
  public string Id { get; init; }

  /// <summary>
  /// The latest version.
  /// </summary>
  public string Version { get; init; }

  /// <summary>
  /// The package description.
  /// </summary>
  public string Description { get; init; }

  /// <summary>
  /// The package authors.
  /// </summary>
  public IReadOnlyList<string> Authors { get; init; }

  /// <summary>
  /// The icon URL, or null when the package has no embedded icon.
  /// </summary>
  public string IconUrl { get; init; }

  /// <summary>
  /// The total downloads for all versions.
  /// </summary>
  public long TotalDownloads { get; init; }

  /// <summary>
  /// The package tags.
  /// </summary>
  public IReadOnlyList<string> Tags { get; init; }
}

/// <summary>
/// Detailed package information for the UI.
/// </summary>
public sealed class UiPackageDetailDto
{
  /// <summary>
  /// The package ID.
  /// </summary>
  public string Id { get; init; }

  /// <summary>
  /// The selected version.
  /// </summary>
  public string Version { get; init; }

  /// <summary>
  /// The latest listed version.
  /// </summary>
  public string LatestVersion { get; init; }

  /// <summary>
  /// Whether the selected version is listed.
  /// </summary>
  public bool IsListed { get; init; }

  /// <summary>
  /// Whether the selected version is a prerelease.
  /// </summary>
  public bool IsPrerelease { get; init; }

  /// <summary>
  /// The package title.
  /// </summary>
  public string Title { get; init; }

  /// <summary>
  /// The package description.
  /// </summary>
  public string Description { get; init; }

  /// <summary>
  /// The package summary.
  /// </summary>
  public string Summary { get; init; }

  /// <summary>
  /// The package authors.
  /// </summary>
  public IReadOnlyList<string> Authors { get; init; }

  /// <summary>
  /// The package tags.
  /// </summary>
  public IReadOnlyList<string> Tags { get; init; }

  /// <summary>
  /// The project URL.
  /// </summary>
  public string ProjectUrl { get; init; }

  /// <summary>
  /// The license URL.
  /// </summary>
  public string LicenseUrl { get; init; }

  /// <summary>
  /// The repository URL.
  /// </summary>
  public string RepositoryUrl { get; init; }

  /// <summary>
  /// The repository type.
  /// </summary>
  public string RepositoryType { get; init; }

  /// <summary>
  /// The selected version's publish date.
  /// </summary>
  public DateTime Published { get; init; }

  /// <summary>
  /// The selected version's downloads.
  /// </summary>
  public long Downloads { get; init; }

  /// <summary>
  /// The total downloads across all versions.
  /// </summary>
  public long TotalDownloads { get; init; }

  /// <summary>
  /// The last update date across all versions.
  /// </summary>
  public DateTime LastUpdated { get; init; }

  /// <summary>
  /// Whether the selected version has a readme.
  /// </summary>
  public bool HasReadme { get; init; }

  /// <summary>
  /// Whether the selected version has an embedded icon.
  /// </summary>
  public bool HasEmbeddedIcon { get; init; }

  /// <summary>
  /// The package types.
  /// </summary>
  public IReadOnlyList<string> PackageTypes { get; init; }

  /// <summary>
  /// The UI icon URL, or null when there is no embedded icon.
  /// </summary>
  public string IconUrl { get; init; }

  /// <summary>
  /// The UI download URL.
  /// </summary>
  public string DownloadUrl { get; init; }

  /// <summary>
  /// The raw README Markdown, or null.
  /// </summary>
  public string ReadmeMarkdown { get; init; }

  /// <summary>
  /// The raw release notes Markdown, or null.
  /// </summary>
  public string ReleaseNotesMarkdown { get; init; }

  /// <summary>
  /// Dependencies grouped by target framework.
  /// </summary>
  public IReadOnlyList<UiDependencyGroupDto> DependencyGroups { get; init; }

  /// <summary>
  /// The listed versions.
  /// </summary>
  public IReadOnlyList<UiPackageVersionDto> Versions { get; init; }

  /// <summary>
  /// Packages that depend on this package.
  /// </summary>
  public IReadOnlyList<UiDependentDto> Dependents { get; init; }
}

/// <summary>
/// A dependency group for a target framework.
/// </summary>
public sealed class UiDependencyGroupDto
{
  /// <summary>
  /// The raw target framework moniker.
  /// </summary>
  public string TargetFramework { get; init; }

  /// <summary>
  /// The display name of the target framework.
  /// </summary>
  public string TargetFrameworkDisplay { get; init; }

  /// <summary>
  /// The dependencies in this group.
  /// </summary>
  public IReadOnlyList<UiDependencyDto> Dependencies { get; init; }
}

/// <summary>
/// A single package dependency.
/// </summary>
public sealed class UiDependencyDto
{
  /// <summary>
  /// The dependency package ID.
  /// </summary>
  public string Id { get; init; }

  /// <summary>
  /// The dependency version range.
  /// </summary>
  public string VersionRange { get; init; }
}

/// <summary>
/// A package version entry.
/// </summary>
public sealed class UiPackageVersionDto
{
  /// <summary>
  /// The version string.
  /// </summary>
  public string Version { get; init; }

  /// <summary>
  /// The version's downloads.
  /// </summary>
  public long Downloads { get; init; }

  /// <summary>
  /// Whether the version is listed.
  /// </summary>
  public bool Listed { get; init; }

  /// <summary>
  /// The version's publish date.
  /// </summary>
  public DateTime Published { get; init; }

  /// <summary>
  /// Whether the version is a prerelease.
  /// </summary>
  public bool IsPrerelease { get; init; }

  /// <summary>
  /// Whether this is the selected version.
  /// </summary>
  public bool Selected { get; init; }
}

/// <summary>
/// A package that depends on another package.
/// </summary>
public sealed class UiDependentDto
{
  /// <summary>
  /// The dependent package ID.
  /// </summary>
  public string Id { get; init; }

  /// <summary>
  /// The dependent package description.
  /// </summary>
  public string Description { get; init; }

  /// <summary>
  /// The dependent package downloads.
  /// </summary>
  public long TotalDownloads { get; init; }
}

/// <summary>
/// Upload result for a single file.
/// </summary>
public sealed class UiUploadResultDto
{
  /// <summary>
  /// The uploaded file name.
  /// </summary>
  public string FileName { get; init; }

  /// <summary>
  /// The file kind: package or symbol.
  /// </summary>
  public string Kind { get; init; }

  /// <summary>
  /// Whether the file was uploaded successfully.
  /// </summary>
  public bool Success { get; init; }

  /// <summary>
  /// The HTTP-style status code for this file.
  /// </summary>
  public int StatusCode { get; init; }

  /// <summary>
  /// The package ID, when available.
  /// </summary>
  public string PackageId { get; init; }

  /// <summary>
  /// The package version, when available.
  /// </summary>
  public string Version { get; init; }

  /// <summary>
  /// A human-readable result message.
  /// </summary>
  public string Message { get; init; }
}

/// <summary>
/// Batch upload response.
/// </summary>
public sealed class UiUploadResponse
{
  /// <summary>
  /// The per-file results.
  /// </summary>
  public IReadOnlyList<UiUploadResultDto> Results { get; init; }
}

/// <summary>
/// Statistics shown by the UI.
/// </summary>
public sealed class UiStatisticsDto
{
  /// <summary>
  /// The application version.
  /// </summary>
  public string AppVersion { get; init; }

  /// <summary>
  /// The total number of distinct package IDs.
  /// </summary>
  public int TotalPackages { get; init; }

  /// <summary>
  /// The total number of package versions.
  /// </summary>
  public int TotalVersions { get; init; }

  /// <summary>
  /// The services configured for this instance.
  /// </summary>
  public IReadOnlyList<string> Services { get; init; }
}
