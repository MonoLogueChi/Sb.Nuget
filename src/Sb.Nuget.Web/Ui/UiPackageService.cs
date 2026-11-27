using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NuGet.Frameworks;
using NuGet.Versioning;
using Sb.Nuget.Core;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Builds UI-facing package data from Sb.Nuget's core services.
/// </summary>
public class UiPackageService
{
  private readonly IPackageService _packages;
  private readonly IPackageContentService _content;
  private readonly ISearchService _search;
  private readonly UiUrlBuilder _urls;
  private readonly ILogger<UiPackageService> _logger;

  /// <summary>
  /// Creates a new UI package service.
  /// </summary>
  /// <param name="packages">The package service.</param>
  /// <param name="content">The package content service.</param>
  /// <param name="search">The search service.</param>
  /// <param name="urls">The UI URL builder.</param>
  /// <param name="logger">The logger.</param>
  public UiPackageService(
    IPackageService packages,
    IPackageContentService content,
    ISearchService search,
    UiUrlBuilder urls,
    ILogger<UiPackageService> logger)
  {
    ArgumentNullException.ThrowIfNull(packages);
    ArgumentNullException.ThrowIfNull(content);
    ArgumentNullException.ThrowIfNull(search);
    ArgumentNullException.ThrowIfNull(urls);
    ArgumentNullException.ThrowIfNull(logger);

    _packages = packages;
    _content = content;
    _search = search;
    _urls = urls;
    _logger = logger;
  }

  /// <summary>
  /// Searches for packages.
  /// </summary>
  /// <param name="query">The search query.</param>
  /// <param name="skip">The number of results to skip.</param>
  /// <param name="take">The number of results to take.</param>
  /// <param name="includePrerelease">Whether to include prerelease packages.</param>
  /// <param name="packageType">An optional package type filter.</param>
  /// <param name="framework">An optional target framework filter.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>The search response.</returns>
  public async Task<UiPackageSearchResponse> SearchAsync(
    string query,
    int skip,
    int take,
    bool includePrerelease,
    string packageType,
    string framework,
    CancellationToken cancellationToken)
  {
    skip = Math.Max(0, skip);
    take = Math.Clamp(take, 1, 100);

    var response = await _search.SearchAsync(
      new SearchRequest
      {
        Skip = skip,
        Take = take,
        IncludePrerelease = includePrerelease,
        IncludeSemVer2 = true,
        PackageType = packageType,
        Framework = framework,
        Query = query,
      },
      cancellationToken);

    // The database returns packages in insertion order. The UI is version-ordered
    // so that re-uploading a package does not move it around the package list.
    var data = response.Data
      .Select(result => new
      {
        Result = result,
        Version = NuGetVersion.TryParse(result.Version, out var version) ? version : null,
      })
      .OrderByDescending(item => item.Version)
      .ThenBy(item => item.Result.PackageId, StringComparer.OrdinalIgnoreCase)
      .Select(item => MapSummary(item.Result))
      .ToList();

    return new UiPackageSearchResponse
    {
      TotalHits = response.TotalHits,
      Data = data,
    };
  }

  /// <summary>
  /// Gets detailed package information.
  /// </summary>
  /// <param name="id">The package ID.</param>
  /// <param name="version">The requested version, or null for the latest version.</param>
  /// <param name="cancellationToken">A token to cancel the task.</param>
  /// <returns>The package details, or null when the package does not exist.</returns>
  public async Task<UiPackageDetailDto> GetPackageAsync(
    string id,
    string version,
    CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(id))
    {
      return null;
    }

    var packages = await _packages.FindPackagesAsync(id, cancellationToken);
    if (packages == null || packages.Count == 0)
    {
      return null;
    }

    var listedPackages = packages.Where(p => p.Listed).ToList();
    Package selected = null;

    if (NuGetVersion.TryParse(version, out var requestedVersion))
    {
      selected = packages.FirstOrDefault(p => p.Version == requestedVersion);
    }

    selected ??= listedPackages
      .OrderByDescending(p => p.Version)
      .FirstOrDefault();

    if (selected == null)
    {
      return null;
    }

    var latest = listedPackages
      .OrderByDescending(p => p.Version)
      .FirstOrDefault() ?? selected;

    var dependents = await _search.FindDependentsAsync(selected.Id, cancellationToken);
    var readmeMarkdown = await GetReadmeMarkdownOrNullAsync(selected, cancellationToken);

    return new UiPackageDetailDto
    {
      Id = selected.Id,
      Version = selected.Version.ToNormalizedString(),
      LatestVersion = latest.Version.ToNormalizedString(),
      IsListed = selected.Listed,
      IsPrerelease = selected.IsPrerelease,
      Title = selected.Title,
      Description = selected.Description,
      Summary = selected.Summary,
      Authors = selected.Authors ?? Array.Empty<string>(),
      Tags = selected.Tags ?? Array.Empty<string>(),
      ProjectUrl = selected.ProjectUrlString,
      LicenseUrl = selected.LicenseUrlString,
      RepositoryUrl = selected.RepositoryUrlString,
      RepositoryType = selected.RepositoryType,
      Published = selected.Published,
      Downloads = selected.Downloads,
      TotalDownloads = packages.Sum(p => p.Downloads),
      LastUpdated = packages.Max(p => p.Published),
      HasReadme = selected.HasReadme,
      HasEmbeddedIcon = selected.HasEmbeddedIcon,
      PackageTypes = selected.PackageTypes == null
        ? Array.Empty<string>()
        : selected.PackageTypes
          .Select(packageType => packageType.Name)
          .ToList(),
      IconUrl = selected.HasEmbeddedIcon
        ? _urls.GetIconUrl(selected.Id, selected.Version)
        : null,
      DownloadUrl = _urls.GetDownloadUrl(selected.Id, selected.Version),
      ReadmeMarkdown = readmeMarkdown,
      ReleaseNotesMarkdown = selected.ReleaseNotes,
      DependencyGroups = ToDependencyGroups(selected),
      Versions = listedPackages
        .Select(p => new UiPackageVersionDto
        {
          Version = p.Version.ToNormalizedString(),
          Downloads = p.Downloads,
          Listed = p.Listed,
          Published = p.Published,
          IsPrerelease = p.IsPrerelease,
          Selected = p.Version == selected.Version,
        })
        .OrderByDescending(p => NuGetVersion.Parse(p.Version))
        .ToList(),
      Dependents = dependents.Data
        .Select(d => new UiDependentDto
        {
          Id = d.Id,
          Description = d.Description,
          TotalDownloads = d.TotalDownloads,
        })
        .ToList(),
    };
  }

  private UiPackageSummaryDto MapSummary(SearchResult result)
  {
    return new UiPackageSummaryDto
    {
      Id = result.PackageId,
      Version = result.Version,
      Description = result.Description,
      Authors = result.Authors ?? Array.Empty<string>(),
      IconUrl = _urls.GetIconUrl(result.PackageId, result.Version),
      TotalDownloads = result.TotalDownloads,
      Tags = result.Tags ?? Array.Empty<string>(),
    };
  }

  private async Task<string> GetReadmeMarkdownOrNullAsync(
    Package package,
    CancellationToken cancellationToken)
  {
    if (!package.HasReadme)
    {
      return null;
    }

    try
    {
      await using var readmeStream = await _content.GetPackageReadmeStreamOrNullAsync(
        package.Id,
        package.Version,
        cancellationToken);

      if (readmeStream == null)
      {
        return null;
      }

      using var reader = new StreamReader(readmeStream);
      return await reader.ReadToEndAsync(cancellationToken);
    }
    catch (Exception exception)
    {
      _logger.LogWarning(
        exception,
        "Failed to read the README for {PackageId} {PackageVersion}",
        package.Id,
        package.Version);

      return null;
    }
  }

  private static List<UiDependencyGroupDto> ToDependencyGroups(Package package)
  {
    var dependencies = package.Dependencies ?? [];

    return dependencies
      .GroupBy(d => d.TargetFramework)
      .Select(group => new UiDependencyGroupDto
      {
        TargetFramework = group.Key,
        TargetFrameworkDisplay = PrettifyTargetFramework(group.Key),
        Dependencies = group
          .Where(d => d.Id != null)
          .Select(d => new UiDependencyDto
          {
            Id = d.Id,
            VersionRange = ParseVersionRange(d.VersionRange),
          })
          .ToList(),
      })
      .ToList();
  }

  private static string ParseVersionRange(string versionRange)
  {
    if (string.IsNullOrWhiteSpace(versionRange))
    {
      return string.Empty;
    }

    try
    {
      return VersionRange.Parse(versionRange).PrettyPrint();
    }
    catch
    {
      return versionRange;
    }
  }

  private static string PrettifyTargetFramework(string targetFramework)
  {
    if (targetFramework == null)
    {
      return "All Frameworks";
    }

    NuGetFramework framework;
    try
    {
      framework = NuGetFramework.Parse(targetFramework);
    }
    catch
    {
      return targetFramework;
    }

    string frameworkName;
    if (framework.Framework.Equals(
      FrameworkConstants.FrameworkIdentifiers.NetCoreApp,
      StringComparison.OrdinalIgnoreCase))
    {
      frameworkName = framework.Version.Major >= 5 ? ".NET" : ".NET Core";
    }
    else if (framework.Framework.Equals(
      FrameworkConstants.FrameworkIdentifiers.NetStandard,
      StringComparison.OrdinalIgnoreCase))
    {
      frameworkName = ".NET Standard";
    }
    else if (framework.Framework.Equals(
      FrameworkConstants.FrameworkIdentifiers.Net,
      StringComparison.OrdinalIgnoreCase))
    {
      frameworkName = ".NET Framework";
    }
    else
    {
      frameworkName = framework.Framework;
    }

    var frameworkVersion = framework.Version.Build == 0
      ? framework.Version.ToString(2)
      : framework.Version.ToString(3);

    return $"{frameworkName} {frameworkVersion}";
  }
}
