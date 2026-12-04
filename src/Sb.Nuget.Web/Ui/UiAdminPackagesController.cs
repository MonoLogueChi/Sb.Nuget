using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Sb.Nuget.Core;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Package management endpoints for the UI.
/// </summary>
[ApiController]
[Authorize(Policy = UiAuthConstants.AdminPolicy)]
[Route("api/ui/admin/packages")]
public sealed class UiAdminPackagesController : ControllerBase
{
  private readonly UiAdminPackageService _packages;
  private readonly IOptionsSnapshot<SbNugetOptions> _options;

  /// <summary>
  /// Creates a new package management controller.
  /// </summary>
  /// <param name="packages">The package management service.</param>
  /// <param name="options">The Sb.Nuget options.</param>
  public UiAdminPackagesController(
    UiAdminPackageService packages,
    IOptionsSnapshot<SbNugetOptions> options)
  {
    ArgumentNullException.ThrowIfNull(packages);
    ArgumentNullException.ThrowIfNull(options);

    _packages = packages;
    _options = options;
  }

  /// <summary>
  /// Searches all package versions, including unlisted versions.
  /// </summary>
  /// <param name="q">An optional package ID search query.</param>
  /// <param name="listed">An optional listed-status filter.</param>
  /// <param name="skip">The number of results to skip.</param>
  /// <param name="take">The number of results to take.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The package version page.</returns>
  [HttpGet]
  public async Task<ActionResult<UiAdminPackageResponse>> SearchAsync(
    [FromQuery(Name = "q")] string q = null,
    [FromQuery] bool? listed = null,
    [FromQuery] int skip = 0,
    [FromQuery] int take = 50,
    CancellationToken cancellationToken = default)
  {
    var response = await _packages.SearchAsync(
      q,
      listed,
      skip,
      take,
      cancellationToken);

    return Ok(response);
  }

  /// <summary>
  /// Lists multiple package versions.
  /// </summary>
  /// <param name="request">The package versions to list.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The batch result.</returns>
  [HttpPost("list")]
  public Task<ActionResult<UiAdminBatchResultDto>> ListAsync(
    [FromBody] UiAdminBatchRequest request,
    CancellationToken cancellationToken)
  {
    return UpdateAsync(request, listed: true, cancellationToken);
  }

  /// <summary>
  /// Unlists multiple package versions.
  /// </summary>
  /// <param name="request">The package versions to unlist.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The batch result.</returns>
  [HttpPost("unlist")]
  public Task<ActionResult<UiAdminBatchResultDto>> UnlistAsync(
    [FromBody] UiAdminBatchRequest request,
    CancellationToken cancellationToken)
  {
    return UpdateAsync(request, listed: false, cancellationToken);
  }

  private async Task<ActionResult<UiAdminBatchResultDto>> UpdateAsync(
    UiAdminBatchRequest request,
    bool listed,
    CancellationToken cancellationToken)
  {
    if (_options.Value.IsReadOnlyMode)
    {
      return StatusCode(
        StatusCodes.Status403Forbidden,
        new { message = "Package management is disabled in read-only mode." });
    }

    if (request?.Packages == null || request.Packages.Count == 0)
    {
      return BadRequest(new { message = "No packages were selected." });
    }

    if (request.Packages.Count > 500)
    {
      return BadRequest(new { message = "At most 500 package versions can be updated at once." });
    }

    var result = await _packages.SetListedAsync(
      request.Packages,
      listed,
      cancellationToken);

    return Ok(result);
  }
}
