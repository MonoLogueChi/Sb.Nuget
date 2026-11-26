namespace Sb.Nuget.Core;

/// <summary>
/// Describes package content that has been staged for an atomic commit.
/// </summary>
public class StagedPackageContent
{
  /// <summary>
  /// Gets the storage prefix that contains the staged content.
  /// </summary>
  public string StagingPrefix { get; init; }

  /// <summary>
  /// Gets the storage prefix used to back up the previous package content.
  /// </summary>
  public string BackupPrefix { get; init; }

  /// <summary>
  /// Gets the package ID.
  /// </summary>
  public string PackageId { get; init; }

  /// <summary>
  /// Gets the normalized, lower-cased package version.
  /// </summary>
  public string NormalizedVersion { get; init; }
}
