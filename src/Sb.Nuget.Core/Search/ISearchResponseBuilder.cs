using System.Collections.Generic;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Core;

/// <summary>
/// Builds the responses returned by the search service.
/// </summary>
public interface ISearchResponseBuilder
{
  /// <summary>
  /// Build a search response from the matching package registrations.
  /// </summary>
  /// <param name="results">The package registrations that matched the search.</param>
  /// <param name="totalHits">
  /// The total number of matches, or <see langword="null"/> to use <paramref name="results"/>'s count.
  /// </param>
  /// <returns>The search response.</returns>
  SearchResponse BuildSearch(
    IReadOnlyList<PackageRegistration> results,
    long? totalHits = null);

  /// <summary>
  /// Build an autocomplete response from a list of package IDs or versions.
  /// </summary>
  /// <param name="data">The package IDs or versions that matched the request.</param>
  /// <returns>The autocomplete response.</returns>
  AutocompleteResponse BuildAutocomplete(IReadOnlyList<string> data);

  /// <summary>
  /// Build a dependents response from the matching packages.
  /// </summary>
  /// <param name="results">The packages that depend on the queried package.</param>
  /// <param name="totalHits">
  /// The total number of matches, or <see langword="null"/> to use <paramref name="results"/>'s count.
  /// </param>
  /// <returns>The dependents response.</returns>
  DependentsResponse BuildDependents(
    IReadOnlyList<PackageDependent> results,
    long? totalHits = null);
}
