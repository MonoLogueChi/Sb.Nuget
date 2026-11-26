using System.Collections.Generic;
using System.Threading.Tasks;

namespace Sb.Nuget.Core;

/// <summary>
/// A source of package download counts.
/// </summary>
public interface IPackageDownloadsSource
{
  /// <summary>
  /// Get the download counts for all packages.
  /// </summary>
  /// <returns>
  /// A map of lowercased package IDs to a map of lowercased package versions and their download counts.
  /// </returns>
  Task<Dictionary<string, Dictionary<string, long>>> GetPackageDownloadsAsync();
}
