using System;
using System.Collections.Generic;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// A package version shown on the management page.
/// </summary>
public sealed class UiAdminPackageDto
{
  /// <summary>
  /// The package ID.
  /// </summary>
  public string Id { get; init; }

  /// <summary>
  /// The package version.
  /// </summary>
  public string Version { get; init; }

  /// <summary>
  /// Whether the package version is listed.
  /// </summary>
  public bool Listed { get; init; }

  /// <summary>
  /// Whether the package version is a prerelease.
  /// </summary>
  public bool IsPrerelease { get; init; }

  /// <summary>
  /// The package version's download count.
  /// </summary>
  public long Downloads { get; init; }

  /// <summary>
  /// The package version's publish time.
  /// </summary>
  public DateTime Published { get; init; }
}

/// <summary>
/// A page of packages for the management page.
/// </summary>
public sealed class UiAdminPackageResponse
{
  /// <summary>
  /// The total number of matching package versions.
  /// </summary>
  public long TotalHits { get; init; }

  /// <summary>
  /// The package versions in the current page.
  /// </summary>
  public IReadOnlyList<UiAdminPackageDto> Data { get; init; }
}

/// <summary>
/// Identifies a package version for a batch operation.
/// </summary>
public sealed class UiAdminPackageKeyDto
{
  /// <summary>
  /// The package ID.
  /// </summary>
  public string Id { get; init; }

  /// <summary>
  /// The package version.
  /// </summary>
  public string Version { get; init; }
}

/// <summary>
/// A batch list or unlist request.
/// </summary>
public sealed class UiAdminBatchRequest
{
  /// <summary>
  /// The package versions to update.
  /// </summary>
  public IReadOnlyList<UiAdminPackageKeyDto> Packages { get; init; }
}

/// <summary>
/// The result of a batch list or unlist operation.
/// </summary>
public sealed class UiAdminBatchResultDto
{
  /// <summary>
  /// The number of package versions updated successfully.
  /// </summary>
  public int Succeeded { get; init; }

  /// <summary>
  /// The number of package versions that could not be updated.
  /// </summary>
  public int Failed { get; init; }

  /// <summary>
  /// Human-readable failure descriptions.
  /// </summary>
  public IReadOnlyList<string> Failures { get; init; }
}
