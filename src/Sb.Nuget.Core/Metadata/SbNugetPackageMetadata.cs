using System.Collections.Generic;
using System.Text.Json.Serialization;
using Sb.Nuget.Protocol.Models;

namespace Sb.Nuget.Core;

/// <summary>
/// Sb.Nuget's extensions to the package metadata model.
/// </summary>
/// <remarks>
/// Extends <see cref="PackageMetadata"/>.<br/>
/// These additions are not part of the official protocol.
/// </remarks>
public class SbNugetPackageMetadata : PackageMetadata
{
  /// <summary>
  /// The package's total downloads.
  /// </summary>
  [JsonPropertyName("downloads")]
  public long Downloads { get; set; }

  /// <summary>
  /// Whether the package has a readme.
  /// </summary>
  [JsonPropertyName("hasReadme")]
  public bool HasReadme { get; set; }

  /// <summary>
  /// The package types.
  /// </summary>
  [JsonPropertyName("packageTypes")]
  public IReadOnlyList<string> PackageTypes { get; set; }

  /// <summary>
  /// The package's release notes.
  /// </summary>
  [JsonPropertyName("releaseNotes")]
  public string ReleaseNotes { get; set; }

  /// <summary>
  /// The package's repository URL.
  /// </summary>
  [JsonPropertyName("repositoryUrl")]
  public string RepositoryUrl { get; set; }

  /// <summary>
  /// The package's repository type.
  /// </summary>
  [JsonPropertyName("repositoryType")]
  public string RepositoryType { get; set; }
}
