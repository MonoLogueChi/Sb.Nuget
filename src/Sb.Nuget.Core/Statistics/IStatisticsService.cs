using System.Collections.Generic;
using System.Threading.Tasks;

namespace Sb.Nuget.Core.Statistics;

/// <summary>
/// Provides statistics about the packages indexed by Sb.Nuget.
/// </summary>
public interface IStatisticsService
{
    /// <summary>
    /// Gets the total number of distinct package IDs.
    /// </summary>
    /// <returns>The total number of distinct package IDs.</returns>
    Task<int> GetPackagesTotalAmount();

    /// <summary>
    /// Gets the total number of package versions.
    /// </summary>
    /// <returns>The total number of package versions.</returns>
    Task<int> GetVersionsTotalAmount();

    /// <summary>
    /// Gets the names of the services configured for this instance.
    /// </summary>
    /// <returns>The names of the configured services.</returns>
    IEnumerable<string> GetKnownServices();
}
