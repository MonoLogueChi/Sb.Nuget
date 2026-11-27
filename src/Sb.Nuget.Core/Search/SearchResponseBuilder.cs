using System;
using System.Collections.Generic;
using System.Linq;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Core;

/// <summary>
/// Builds the responses returned by the search service.
/// </summary>
public class SearchResponseBuilder : ISearchResponseBuilder
{
  private readonly IUrlGenerator _url;

  /// <summary>
  /// Initialize a new instance of the <see cref="SearchResponseBuilder"/> class.
  /// </summary>
  /// <param name="url">The service used to generate URLs.</param>
  public SearchResponseBuilder(IUrlGenerator url)
  {
    ArgumentNullException.ThrowIfNull(url);

    _url = url;
  }

  /// <inheritdoc/>
  public SearchResponse BuildSearch(
    IReadOnlyList<PackageRegistration> packageRegistrations,
    long? totalHits = null)
  {
    var result = new List<SearchResult>();

    foreach (var packageRegistration in packageRegistrations)
    {
      var versions = packageRegistration.Packages.OrderByDescending(p => p.Version).ToList();
      var latest = versions[0];
      var iconUrl = latest.HasEmbeddedIcon
        ? _url.GetPackageIconDownloadUrl(latest.Id, latest.Version)
        : latest.IconUrlString;

      result.Add(new SearchResult
      {
        PackageId = latest.Id,
        Version = latest.Version.ToFullString(),
        Description = latest.Description,
        Authors = latest.Authors,
        IconUrl = iconUrl,
        LicenseUrl = latest.LicenseUrlString,
        ProjectUrl = latest.ProjectUrlString,
        RegistrationIndexUrl = _url.GetRegistrationIndexUrl(latest.Id),
        Summary = latest.Summary,
        Tags = latest.Tags,
        Title = latest.Title,
        TotalDownloads = versions.Sum(p => p.Downloads),
        Versions = versions
          .Select(p => new SearchResultVersion
          {
            RegistrationLeafUrl = _url.GetRegistrationLeafUrl(p.Id, p.Version),
            Version = p.Version.ToFullString(),
            Downloads = p.Downloads,
          })
          .ToList(),
      });
    }

    return new SearchResponse
    {
      TotalHits = totalHits ?? result.Count,
      Data = result,
      Context = SearchContext.Default(_url.GetPackageMetadataResourceUrl()),
    };
  }

  /// <inheritdoc/>
  public AutocompleteResponse BuildAutocomplete(IReadOnlyList<string> data)
  {
    return new AutocompleteResponse
    {
      TotalHits = data.Count,
      Data = data,
      Context = AutocompleteContext.Default
    };
  }

  /// <inheritdoc/>
  public DependentsResponse BuildDependents(
    IReadOnlyList<PackageDependent> packages,
    long? totalHits = null)
  {
    return new DependentsResponse
    {
      TotalHits = totalHits ?? packages.Count,
      Data = packages,
    };
  }
}
