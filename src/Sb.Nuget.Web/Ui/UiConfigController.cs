using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Sb.Nuget.Core;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// UI configuration endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = UiAuthConstants.Policy)]
[Route("api/ui/config")]
public class UiConfigController : ControllerBase
{
  private readonly IOptionsSnapshot<SbNugetOptions> _options;
  private readonly IOptionsSnapshot<StatisticsOptions> _statistics;
  private readonly IOptions<UiOptions> _uiOptions;
  private readonly IOptions<UiAuthOptions> _authOptions;

  /// <summary>
  /// Creates a new UI configuration controller.
  /// </summary>
  /// <param name="options">The Sb.Nuget options.</param>
  /// <param name="statistics">The statistics options.</param>
  /// <param name="uiOptions">The UI options.</param>
  /// <param name="authOptions">The UI auth options.</param>
  public UiConfigController(
    IOptionsSnapshot<SbNugetOptions> options,
    IOptionsSnapshot<StatisticsOptions> statistics,
    IOptions<UiOptions> uiOptions,
    IOptions<UiAuthOptions> authOptions)
  {
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(statistics);
    ArgumentNullException.ThrowIfNull(uiOptions);
    ArgumentNullException.ThrowIfNull(authOptions);

    _options = options;
    _statistics = statistics;
    _uiOptions = uiOptions;
    _authOptions = authOptions;
  }

  /// <summary>
  /// Gets the UI configuration.
  /// </summary>
  /// <returns>The UI configuration.</returns>
  [HttpGet]
  public IActionResult Get()
  {
    return Ok(new UiConfigDto
    {
      Title = _uiOptions.Value.Title,
      SourceName = _uiOptions.Value.SourceName,
      IsReadOnlyMode = _options.Value.IsReadOnlyMode,
      MaxPackageSizeGiB = _options.Value.MaxPackageSizeGiB,
      StatisticsEnabled = _statistics.Value.EnableStatisticsPage,
      UiAuthEnabled = _authOptions.Value.Enabled,
    });
  }
}
