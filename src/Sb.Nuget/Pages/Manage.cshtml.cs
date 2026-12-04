using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using Sb.Nuget.Core;
using Sb.Nuget.Web.Ui;

namespace Sb.Nuget.Pages;

[Authorize(Policy = UiAuthConstants.AdminPolicy)]
public sealed class ManageModel : PageModel
{
  private const int PageSizeValue = 50;

  private readonly UiAdminPackageService _packages;
  private readonly IOptionsSnapshot<SbNugetOptions> _options;

  public ManageModel(
    UiAdminPackageService packages,
    IOptionsSnapshot<SbNugetOptions> options)
  {
    ArgumentNullException.ThrowIfNull(packages);
    ArgumentNullException.ThrowIfNull(options);

    _packages = packages;
    _options = options;
  }

  public UiAdminPackageResponse Results { get; private set; } =
    new() { TotalHits = 0, Data = Array.Empty<UiAdminPackageDto>() };

  public string Query { get; private set; } = string.Empty;

  public string Status { get; private set; } = "all";

  public int PageNumber { get; private set; } = 1;

  public int PageCount => Math.Max(1, (int)Math.Ceiling(Results.TotalHits / (double)PageSizeValue));

  public bool ReadOnly => _options.Value.IsReadOnlyMode;

  public async Task<IActionResult> OnGetAsync(
    string q = null,
    string status = "all",
    int pageNumber = 1)
  {
    Query = q?.Trim() ?? string.Empty;
    Status = status is "listed" or "unlisted" ? status : "all";
    PageNumber = Math.Max(1, pageNumber);

    Results = await _packages.SearchAsync(
      Query,
      ListedFilter(Status),
      (PageNumber - 1) * PageSizeValue,
      PageSizeValue,
      HttpContext.RequestAborted);

    ViewData["Title"] = "Manage packages";
    return Page();
  }

  public Task<IActionResult> OnPostListAsync(
    string[] selected,
    string q = null,
    string status = "all",
    int pageNumber = 1)
  {
    return UpdateAsync(selected, listed: true, q, status, pageNumber);
  }

  public Task<IActionResult> OnPostUnlistAsync(
    string[] selected,
    string q = null,
    string status = "all",
    int pageNumber = 1)
  {
    return UpdateAsync(selected, listed: false, q, status, pageNumber);
  }

  private async Task<IActionResult> UpdateAsync(
    string[] selected,
    bool listed,
    string q,
    string status,
    int pageNumber)
  {
    if (ReadOnly)
    {
      TempData["Error"] = "Package management is disabled in read-only mode.";
      return RedirectToPage("/Manage", new { q, status, pageNumber });
    }

    var packages = ParseSelected(selected);
    if (packages.Count == 0)
    {
      TempData["Error"] = "No package versions were selected.";
      return RedirectToPage("/Manage", new { q, status, pageNumber });
    }

    var result = await _packages.SetListedAsync(
      packages,
      listed,
      HttpContext.RequestAborted);

    TempData["Notice"] =
      $"{ (listed ? "Listed" : "Unlisted") } {result.Succeeded} package version(s).";

    if (result.Failed > 0)
    {
      TempData["Error"] =
        $"{result.Failed} package version(s) could not be updated. {string.Join(" ", result.Failures)}";
    }

    return RedirectToPage("/Manage", new { q, status, pageNumber });
  }

  private static List<UiAdminPackageKeyDto> ParseSelected(string[] selected)
  {
    var packages = new List<UiAdminPackageKeyDto>();

    foreach (var value in selected ?? Array.Empty<string>())
    {
      var parts = value.Split('|', 2);
      if (parts.Length == 2 &&
          !string.IsNullOrWhiteSpace(parts[0]) &&
          !string.IsNullOrWhiteSpace(parts[1]))
      {
        packages.Add(new UiAdminPackageKeyDto
        {
          Id = parts[0],
          Version = parts[1],
        });
      }
    }

    return packages;
  }

  private static bool? ListedFilter(string status) => status switch
  {
    "listed" => true,
    "unlisted" => false,
    _ => null,
  };

  public string PageUrl(int pageNumber)
  {
    return Url.Page("/Manage", new
    {
      q = string.IsNullOrEmpty(Query) ? null : Query,
      status = Status == "all" ? null : Status,
      pageNumber = pageNumber > 1 ? pageNumber : (int?)null,
    }) ?? "/";
  }
}
