using System;
using System.Collections.Generic;
using System.Linq;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Core;

/// <summary>
/// Builds the registration index and registration leaf responses for packages.
/// </summary>
public class RegistrationBuilder
{
  private readonly IUrlGenerator _url;

  /// <summary>
  /// Initialize a new instance of the <see cref="RegistrationBuilder"/> class.
  /// </summary>
  /// <param name="url">The service used to generate URLs.</param>
  public RegistrationBuilder(IUrlGenerator url)
  {
    ArgumentNullException.ThrowIfNull(url);

    _url = url;
  }

  /// <summary>
  /// Build the registration index for the given package registration.
  /// </summary>
  /// <param name="registration">The package registration to build the index for.</param>
  /// <returns>The registration index response.</returns>
  public virtual SbNugetRegistrationIndexResponse BuildIndex(PackageRegistration registration)
  {
    ArgumentNullException.ThrowIfNull(registration);

    var sortedPackages = registration.Packages.OrderBy(p => p.Version).ToList();

    // TODO: Paging of registration items.
    // "Un-paged" example: https://api.nuget.org/v3/registration3/newtonsoft.json/index.json
    // Paged example: https://api.nuget.org/v3/registration3/fake/index.json
    return new SbNugetRegistrationIndexResponse
    {
      RegistrationIndexUrl = _url.GetRegistrationIndexUrl(registration.PackageId),
      Type = RegistrationIndexResponse.DefaultType,
      Count = 1,
      TotalDownloads = registration.Packages.Sum(p => p.Downloads),
      Pages = new[]
      {
        new SbNugetRegistrationIndexPage
        {
          RegistrationPageUrl = _url.GetRegistrationIndexUrl(registration.PackageId),
          Count = registration.Packages.Count,
          Lower = sortedPackages[0].Version.ToNormalizedString().ToLowerInvariant(),
          Upper = sortedPackages[sortedPackages.Count - 1].Version.ToNormalizedString().ToLowerInvariant(),
          ItemsOrNull = sortedPackages.Select(ToRegistrationIndexPageItem).ToList(),
        }
      }
    };
  }

  /// <summary>
  /// Build the registration leaf for the given package.
  /// </summary>
  /// <param name="package">The package to build the leaf for.</param>
  /// <returns>The registration leaf response.</returns>
  public virtual RegistrationLeafResponse BuildLeaf(Package package)
  {
    var id = package.Id;
    var version = package.Version;

    return new RegistrationLeafResponse
    {
      Type = RegistrationLeafResponse.DefaultType,
      Listed = package.Listed,
      Published = package.Published,
      RegistrationLeafUrl = _url.GetRegistrationLeafUrl(id, version),
      PackageContentUrl = _url.GetPackageDownloadUrl(id, version),
      RegistrationIndexUrl = _url.GetRegistrationIndexUrl(id)
    };
  }

  private SbNugetRegistrationIndexPageItem ToRegistrationIndexPageItem(Package package) =>
    new SbNugetRegistrationIndexPageItem
    {
      RegistrationLeafUrl = _url.GetRegistrationLeafUrl(package.Id, package.Version),
      PackageContentUrl = _url.GetPackageDownloadUrl(package.Id, package.Version),
      PackageMetadata = new SbNugetPackageMetadata
      {
        PackageId = package.Id,
        Version = package.Version.ToFullString(),
        Authors = string.Join(", ", package.Authors),
        Description = package.Description,
        Downloads = package.Downloads,
        HasReadme = package.HasReadme,
        IconUrl = package.HasEmbeddedIcon
          ? _url.GetPackageIconDownloadUrl(package.Id, package.Version)
          : package.IconUrlString,
        Language = package.Language,
        LicenseUrl = package.LicenseUrlString,
        Listed = package.Listed,
        MinClientVersion = package.MinClientVersion,
        ReleaseNotes = package.ReleaseNotes,
        PackageContentUrl = _url.GetPackageDownloadUrl(package.Id, package.Version),
        PackageTypes = package.PackageTypes.Select(t => t.Name).ToList(),
        ProjectUrl = package.ProjectUrlString,
        RepositoryUrl = package.RepositoryUrlString,
        RepositoryType = package.RepositoryType,
        Published = package.Published,
        RequireLicenseAcceptance = package.RequireLicenseAcceptance,
        Summary = package.Summary,
        Tags = package.Tags,
        Title = package.Title,
        DependencyGroups = ToDependencyGroups(package)
      },
    };

  private static List<DependencyGroupItem> ToDependencyGroups(Package package)
  {
    return package.Dependencies
      .GroupBy(d => d.TargetFramework)
      .Select(group => new DependencyGroupItem
      {
        TargetFramework = group.Key,

        // A package that supports a target framework but does not have dependencies while on
        // that target framework is represented by a fake dependency with a null "Id" and "VersionRange".
        // This fake dependency should not be included in the output.
        Dependencies = group
          .Where(d => d.Id != null && d.VersionRange != null)
          .Select(d => new DependencyItem
          {
            Id = d.Id,
            Range = d.VersionRange
          })
          .ToList()
      })
      .ToList();
  }
}
