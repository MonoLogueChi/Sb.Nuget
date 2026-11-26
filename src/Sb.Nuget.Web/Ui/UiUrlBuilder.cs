using System;
using Microsoft.AspNetCore.Http;
using NuGet.Versioning;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Builds UI API URLs that respect the request's path base.
/// </summary>
public class UiUrlBuilder
{
  private readonly IHttpContextAccessor _httpContextAccessor;

  /// <summary>
  /// Creates a new UI URL builder.
  /// </summary>
  /// <param name="httpContextAccessor">The HTTP context accessor.</param>
  public UiUrlBuilder(IHttpContextAccessor httpContextAccessor)
  {
    ArgumentNullException.ThrowIfNull(httpContextAccessor);

    _httpContextAccessor = httpContextAccessor;
  }

  /// <summary>
  /// Gets a package's UI icon URL.
  /// </summary>
  /// <param name="id">The package ID.</param>
  /// <param name="version">The package version.</param>
  /// <returns>The UI icon URL.</returns>
  public string GetIconUrl(string id, NuGetVersion version)
  {
    return GetIconUrl(id, version.ToNormalizedString());
  }

  /// <summary>
  /// Gets a package's UI icon URL.
  /// </summary>
  /// <param name="id">The package ID.</param>
  /// <param name="version">The package version string.</param>
  /// <returns>The UI icon URL.</returns>
  public string GetIconUrl(string id, string version)
  {
    return Build($"api/ui/packages/{Escape(id)}/{Escape(version)}/icon");
  }

  /// <summary>
  /// Gets a package's UI download URL.
  /// </summary>
  /// <param name="id">The package ID.</param>
  /// <param name="version">The package version.</param>
  /// <returns>The UI download URL.</returns>
  public string GetDownloadUrl(string id, NuGetVersion version)
  {
    return Build($"api/ui/packages/{Escape(id)}/{Escape(version.ToNormalizedString())}/download");
  }

  private string Build(string path)
  {
    var pathBase = _httpContextAccessor.HttpContext?.Request.PathBase.Value ?? string.Empty;
    pathBase = pathBase.TrimEnd('/');

    return $"{pathBase}/{path}";
  }

  private static string Escape(string value)
  {
    return Uri.EscapeDataString(value?.ToLowerInvariant() ?? string.Empty);
  }
}
