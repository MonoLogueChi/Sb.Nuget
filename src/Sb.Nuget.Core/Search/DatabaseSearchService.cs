using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;
using Microsoft.EntityFrameworkCore;

namespace Sb.Nuget.Core;

/// <summary>
/// The search service that queries packages stored in the database.
/// </summary>
public class DatabaseSearchService : ISearchService
{
  private readonly IContext _context;
  private readonly IFrameworkCompatibilityService _frameworks;
  private readonly ISearchResponseBuilder _searchBuilder;

  /// <summary>
  /// Initialize a new instance of the <see cref="DatabaseSearchService"/> class.
  /// </summary>
  /// <param name="context">The database context.</param>
  /// <param name="frameworks">The service used to resolve compatible frameworks.</param>
  /// <param name="searchBuilder">The service used to build search responses.</param>
  public DatabaseSearchService(IContext context, IFrameworkCompatibilityService frameworks, ISearchResponseBuilder searchBuilder)
  {
    ArgumentNullException.ThrowIfNull(context);
    ArgumentNullException.ThrowIfNull(frameworks);
    ArgumentNullException.ThrowIfNull(searchBuilder);

    _context = context;
    _frameworks = frameworks;
    _searchBuilder = searchBuilder;
  }

  /// <inheritdoc/>
  public async Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
  {
    var frameworks = GetCompatibleFrameworksOrNull(request.Framework);

    IQueryable<Package> search = _context.Packages;
    search = ApplySearchQuery(search, request.Query);
    search = ApplySearchFilters(
      search,
      request.IncludePrerelease,
      request.IncludeSemVer2,
      request.PackageType,
      frameworks);

    var matchingPackageIds = search
      .Select(p => p.Id)
      .Distinct();
    var totalHits = await matchingPackageIds.LongCountAsync(cancellationToken);

    var packageIds = matchingPackageIds
      .OrderBy(id => id)
      .Skip(request.Skip)
      .Take(request.Take);

    // This query MUST fetch all versions for each package that matches the search,
    // otherwise the results for a package's latest version may be incorrect.
    // If possible, we'll find all these packages in a single query by matching
    // the package IDs in a subquery. Otherwise, run two queries:
    //   1. Find the package IDs that match the search
    //   2. Find all package versions for these package IDs
    if (_context.SupportsLimitInSubqueries)
    {
      search = _context.Packages.Where(p => packageIds.Contains(p.Id));
    }
    else
    {
      var packageIdResults = await packageIds.ToListAsync(cancellationToken);

      search = _context.Packages.Where(p => packageIdResults.Contains(p.Id));
    }

    search = ApplySearchFilters(
      search,
      request.IncludePrerelease,
      request.IncludeSemVer2,
      request.PackageType,
      frameworks);

    var results = await search.ToListAsync(cancellationToken);
    var groupedResults = results
      .GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
      .Select(group => new PackageRegistration(group.Key, group.ToList()))
      .ToList();

    return _searchBuilder.BuildSearch(groupedResults, totalHits);
  }

  /// <inheritdoc/>
  public async Task<AutocompleteResponse> AutocompleteAsync(AutocompleteRequest request, CancellationToken cancellationToken)
  {
    IQueryable<Package> search = _context.Packages;

    search = ApplySearchQuery(search, request.Query);
    search = ApplySearchFilters(
      search,
      request.IncludePrerelease,
      request.IncludeSemVer2,
      request.PackageType,
      frameworks: null);

    var packageIds = await search
      .OrderByDescending(p => p.Downloads)
      .Select(p => p.Id)
      .Distinct()
      .Skip(request.Skip)
      .Take(request.Take)
      .ToListAsync(cancellationToken);

    return _searchBuilder.BuildAutocomplete(packageIds);
  }

  /// <inheritdoc/>
  public async Task<AutocompleteResponse> ListPackageVersionsAsync(VersionsRequest request, CancellationToken cancellationToken)
  {
    var packageId = request.PackageId?.ToLowerInvariant();

    if (string.IsNullOrEmpty(packageId))
    {
      return _searchBuilder.BuildAutocomplete(Array.Empty<string>());
    }

    var search = _context
      .Packages
      .Where(p => p.Id.ToLower().Equals(packageId));

    search = ApplySearchFilters(
      search,
      request.IncludePrerelease,
      request.IncludeSemVer2,
      packageType: null,
      frameworks: null);

    var packageVersions = await search
      .Select(p => p.NormalizedVersionString)
      .ToListAsync(cancellationToken);

    return _searchBuilder.BuildAutocomplete(packageVersions);
  }

  /// <inheritdoc/>
  public async Task<DependentsResponse> FindDependentsAsync(string packageId, CancellationToken cancellationToken)
  {
    var dependentsQuery = _context
      .Packages
      .Where(p => p.Listed)
      .Where(p => p.Dependencies.Any(d => d.Id == packageId));

    var totalHits = await dependentsQuery
      .Select(p => p.Id)
      .Distinct()
      .LongCountAsync(cancellationToken);

    var dependents = await dependentsQuery
      .OrderByDescending(p => p.Downloads)
      .Take(20)
      .Select(r => new PackageDependent
      {
        Id = r.Id,
        Description = r.Description,
        TotalDownloads = r.Downloads
      })
      .Distinct()
      .ToListAsync(cancellationToken);

    return _searchBuilder.BuildDependents(dependents, totalHits);
  }

  [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1862:Use the 'StringComparison' method overloads to perform case-insensitive string comparisons", Justification = "Not for EF queries")]
  private static IQueryable<Package> ApplySearchQuery(IQueryable<Package> query, string search)
  {
    if (string.IsNullOrEmpty(search))
    {
      return query;
    }

    search = search.ToLowerInvariant();

    return query.Where(p => p.Id.ToLower().Contains(search));
  }

  private static IQueryable<Package> ApplySearchFilters(
    IQueryable<Package> query,
    bool includePrerelease,
    bool includeSemVer2,
    string packageType,
    IReadOnlyList<string> frameworks)
  {
    if (!includePrerelease)
    {
      query = query.Where(p => !p.IsPrerelease);
    }

    if (!includeSemVer2)
    {
      query = query.Where(p => p.SemVerLevel != SemVerLevel.SemVer2);
    }

    if (!string.IsNullOrEmpty(packageType))
    {
      query = query.Where(p => p.PackageTypes.Any(t => t.Name == packageType));
    }

    if (frameworks != null)
    {
      query = query.Where(p => p.TargetFrameworks.Any(f => frameworks.Contains(f.Moniker)));
    }

    return query.Where(p => p.Listed);
  }

  private IReadOnlyList<string> GetCompatibleFrameworksOrNull(string framework)
  {
    if (framework == null) return null;

    return _frameworks.FindAllCompatibleFrameworks(framework);
  }
}
