using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using Sb.Nuget.Core;
using Sb.Nuget.Core.Statistics;
using Sb.Nuget.Web.Helper;
using Sb.Nuget.Web.Ui;

namespace Sb.Nuget.Pages;

[Authorize(Policy = UiAuthConstants.Policy)]
public sealed class StatsModel : PageModel
{
  private readonly IStatisticsService _statistics;
  private readonly IOptionsSnapshot<StatisticsOptions> _options;
  private readonly ApplicationVersion _version;

  public StatsModel(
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

  public UiStatisticsDto Statistics { get; private set; }

  public async Task<IActionResult> OnGetAsync()
  {
    if (!_options.Value.EnableStatisticsPage)
    {
      return NotFound();
    }

    Statistics = new UiStatisticsDto
    {
      AppVersion = _version.InformationalVersion ?? _version.Version ?? string.Empty,
      TotalPackages = await _statistics.GetPackagesTotalAmount(),
      TotalVersions = await _statistics.GetVersionsTotalAmount(),
      Services = _statistics.GetKnownServices()?.ToList() ?? [],
    };

    ViewData["Title"] = "Statistics";
    return Page();
  }
}
