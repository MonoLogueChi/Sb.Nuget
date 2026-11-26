using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Sb.Nuget.Core;
using Sb.Nuget.Core.Statistics;
using Sb.Nuget.Web.Helper;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// UI statistics endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = UiAuthConstants.Policy)]
[Route("api/ui/statistics")]
public class UiStatisticsController : ControllerBase
{
  private readonly IStatisticsService _statistics;
  private readonly IOptionsSnapshot<StatisticsOptions> _options;
  private readonly ApplicationVersion _version;

  /// <summary>
  /// Creates a new UI statistics controller.
  /// </summary>
  /// <param name="statistics">The statistics service.</param>
  /// <param name="options">The statistics options.</param>
  /// <param name="version">The application version.</param>
  public UiStatisticsController(
    IStatisticsService statistics,
    IOptionsSnapshot<StatisticsOptions> options,
    ApplicationVersion version)
  {
    ArgumentNullException.ThrowIfNull(statistics);
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(version);

    _statistics = statistics;
    _options = options;
    _version = version;
  }

  /// <summary>
  /// Gets statistics about the local package repository.
  /// </summary>
  /// <returns>The statistics.</returns>
  [HttpGet]
  public async Task<IActionResult> GetAsync()
  {
    if (!_options.Value.EnableStatisticsPage)
    {
      return NotFound();
    }

    var totalPackages = await _statistics.GetPackagesTotalAmount();
    var totalVersions = await _statistics.GetVersionsTotalAmount();

    return Ok(new UiStatisticsDto
    {
      AppVersion = _version.InformationalVersion ?? _version.Version ?? string.Empty,
      TotalPackages = totalPackages,
      TotalVersions = totalVersions,
      Services = _statistics.GetKnownServices()?.ToList() ?? [],
    });
  }
}
