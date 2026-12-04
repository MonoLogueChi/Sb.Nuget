using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using Sb.Nuget.Web.Ui;

namespace Sb.Nuget.Pages;

[Authorize(Policy = UiAuthConstants.Policy)]
public sealed class IndexModel : PageModel
{
  private readonly UiPackageService _packages;
  private readonly UiAuthService _auth;
  private readonly IOptions<UiOptions> _uiOptions;

  public IndexModel(
    UiPackageService packages,
    UiAuthService auth,
    IOptions<UiOptions> uiOptions)
  {
    ArgumentNullException.ThrowIfNull(packages);
    ArgumentNullException.ThrowIfNull(auth);
    ArgumentNullException.ThrowIfNull(uiOptions);

    _packages = packages;
    _auth = auth;
    _uiOptions = uiOptions;
  }

  public UiPackageSearchResponse Results { get; private set; } =
    new() { TotalHits = 0, Data = Array.Empty<UiPackageSummaryDto>() };

  public string Query { get; private set; } = string.Empty;

  public int PageNumber { get; private set; } = 1;

  public bool IncludePrerelease { get; private set; } = true;

  public bool IsAdmin { get; private set; }

  public int PageSize => Math.Max(1, _uiOptions.Value.PageSize);

  public int PageCount => Math.Max(1, (int)Math.Ceiling(Results.TotalHits / (double)PageSize));

  public async Task<IActionResult> OnGetAsync(
    string q = null,
    int pageNumber = 1,
    bool prerelease = true)
  {
    Query = q?.Trim() ?? string.Empty;
    PageNumber = Math.Max(1, pageNumber);
    IncludePrerelease = prerelease;

    var uiAuth = await HttpContext.AuthenticateAsync(UiAuthConstants.Scheme);
    IsAdmin = _auth.IsAdmin(uiAuth.Principal);

    Results = await _packages.SearchAsync(
      Query,
      (PageNumber - 1) * PageSize,
      PageSize,
      IncludePrerelease,
      packageType: null,
      framework: null,
      HttpContext.RequestAborted);

    if (string.Equals(Request.Headers["HX-Request"], "true", StringComparison.OrdinalIgnoreCase))
    {
      return Partial("_PackagesResults", this);
    }

    return Page();
  }

  public string PageUrl(int pageNumber)
  {
    var values = new
    {
      q = string.IsNullOrEmpty(Query) ? null : Query,
      pageNumber = pageNumber > 1 ? pageNumber : (int?)null,
      prerelease = IncludePrerelease ? (bool?)null : false,
    };

    return Url.Page("/Index", values) ?? "/";
  }
}
