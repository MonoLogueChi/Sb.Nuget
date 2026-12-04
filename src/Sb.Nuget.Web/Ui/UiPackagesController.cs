using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NuGet.Versioning;
using Sb.Nuget.Core;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// UI package endpoints.
/// </summary>
[ApiController]
[Authorize(Policy = UiAuthConstants.Policy)]
[Route("api/ui/packages")]
public class UiPackagesController : ControllerBase
{
  private readonly UiPackageService _packages;
  private readonly IPackageContentService _content;
  private readonly UiUploadService _uploads;
  private readonly IOptionsSnapshot<SbNugetOptions> _options;
  private readonly IOptions<UiOptions> _uiOptions;

  /// <summary>
  /// Creates a new UI package controller.
  /// </summary>
  /// <param name="packages">The UI package service.</param>
  /// <param name="content">The package content service.</param>
  /// <param name="uploads">The UI upload service.</param>
  /// <param name="options">The Sb.Nuget options.</param>
  /// <param name="uiOptions">The UI options.</param>
  public UiPackagesController(
    UiPackageService packages,
    IPackageContentService content,
    UiUploadService uploads,
    IOptionsSnapshot<SbNugetOptions> options,
    IOptions<UiOptions> uiOptions)
  {
    ArgumentNullException.ThrowIfNull(packages);
    ArgumentNullException.ThrowIfNull(content);
    ArgumentNullException.ThrowIfNull(uploads);
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(uiOptions);

    _packages = packages;
    _content = content;
    _uploads = uploads;
    _options = options;
    _uiOptions = uiOptions;
  }

  /// <summary>
  /// Searches for packages.
  /// </summary>
  /// <param name="q">The search query.</param>
  /// <param name="skip">The number of results to skip.</param>
  /// <param name="take">The number of results to take.</param>
  /// <param name="prerelease">Whether to include prerelease packages.</param>
  /// <param name="packageType">An optional package type filter.</param>
  /// <param name="framework">An optional target framework filter.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The search results.</returns>
  [HttpGet]
  public async Task<ActionResult<UiPackageSearchResponse>> SearchAsync(
    [FromQuery(Name = "q")] string q = null,
    [FromQuery] int skip = 0,
    [FromQuery] int take = 20,
    [FromQuery] bool prerelease = true,
    [FromQuery] string packageType = null,
    [FromQuery] string framework = null,
    CancellationToken cancellationToken = default)
  {
    var response = await _packages.SearchAsync(
      q,
      skip,
      take,
      prerelease,
      packageType,
      framework,
      cancellationToken);

    return Ok(response);
  }

  /// <summary>
  /// Gets the latest version of a package.
  /// </summary>
  /// <param name="id">The package ID.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The package details.</returns>
  [HttpGet("{id}")]
  public Task<ActionResult<UiPackageDetailDto>> GetLatestAsync(
    string id,
    CancellationToken cancellationToken)
  {
    return GetVersionAsync(id, null, cancellationToken);
  }

  /// <summary>
  /// Gets a specific package version.
  /// </summary>
  /// <param name="id">The package ID.</param>
  /// <param name="version">The package version.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The package details.</returns>
  [HttpGet("{id}/{version}")]
  public async Task<ActionResult<UiPackageDetailDto>> GetVersionAsync(
    string id,
    string version,
    CancellationToken cancellationToken)
  {
    var package = await _packages.GetPackageAsync(id, version, cancellationToken);

    return package == null ? NotFound() : Ok(package);
  }

  /// <summary>
  /// Downloads a package's embedded icon.
  /// </summary>
  /// <param name="id">The package ID.</param>
  /// <param name="version">The package version.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The icon stream.</returns>
  [HttpGet("{id}/{version}/icon")]
  public async Task<IActionResult> GetIconAsync(
    string id,
    string version,
    CancellationToken cancellationToken)
  {
    if (!NuGetVersion.TryParse(version, out var nugetVersion))
    {
      return NotFound();
    }

    var stream = await _content.GetPackageIconStreamOrNullAsync(id, nugetVersion, cancellationToken);
    if (stream == null)
    {
      return NotFound();
    }

    return File(stream, await GetImageContentTypeAsync(stream, cancellationToken));
  }

  /// <summary>
  /// Downloads a package.
  /// </summary>
  /// <param name="id">The package ID.</param>
  /// <param name="version">The package version.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The package stream.</returns>
  [HttpGet("{id}/{version}/download")]
  public async Task<IActionResult> DownloadAsync(
    string id,
    string version,
    CancellationToken cancellationToken)
  {
    if (!NuGetVersion.TryParse(version, out var nugetVersion))
    {
      return NotFound();
    }

    var stream = await _content.GetPackageContentStreamOrNullAsync(id, nugetVersion, cancellationToken);
    if (stream == null)
    {
      return NotFound();
    }

    return File(stream, "application/octet-stream", $"{id}.{version}.nupkg");
  }

  /// <summary>
  /// Uploads package and symbol files.
  /// </summary>
  /// <param name="files">The uploaded files.</param>
  /// <param name="cancellationToken">A token to cancel the request.</param>
  /// <returns>The per-file upload results.</returns>
  [HttpPost]
  [Authorize(Policy = UiAuthConstants.AdminPolicy)]
  public async Task<IActionResult> UploadAsync(
    [FromForm] List<IFormFile> files,
    CancellationToken cancellationToken)
  {
    if (files == null || files.Count == 0)
    {
      return BadRequest(new { message = "No files were uploaded." });
    }

    if (_options.Value.IsReadOnlyMode)
    {
      return StatusCode(StatusCodes.Status403Forbidden, new { message = "Uploads are disabled." });
    }

    if (files.Count > _uiOptions.Value.MaxUploadFiles)
    {
      return BadRequest(new
      {
        message = $"At most {_uiOptions.Value.MaxUploadFiles} files can be uploaded at once.",
      });
    }

    var response = await _uploads.UploadAsync(files, cancellationToken);
    var allSucceeded = response.Results.All(result => result.Success);
    var statusCode = allSucceeded
      ? StatusCodes.Status201Created
      : StatusCodes.Status207MultiStatus;

    return StatusCode(statusCode, response);
  }

  private static async Task<string> GetImageContentTypeAsync(
    Stream stream,
    CancellationToken cancellationToken)
  {
    if (!stream.CanSeek)
    {
      return "image/xyz";
    }

    var buffer = new byte[16];
    var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
    stream.Position = 0;

    if (read >= 8 &&
        buffer[0] == 0x89 &&
        buffer[1] == 0x50 &&
        buffer[2] == 0x4E &&
        buffer[3] == 0x47)
    {
      return "image/png";
    }

    if (read >= 3 &&
        buffer[0] == 0xFF &&
        buffer[1] == 0xD8 &&
        buffer[2] == 0xFF)
    {
      return "image/jpeg";
    }

    if (read >= 3 &&
        buffer[0] == 0x47 &&
        buffer[1] == 0x49 &&
        buffer[2] == 0x46)
    {
      return "image/gif";
    }

    if (read >= 4 &&
        buffer[0] == 0x52 &&
        buffer[1] == 0x49 &&
        buffer[2] == 0x46 &&
        buffer[3] == 0x46)
    {
      return "image/webp";
    }

    var header = System.Text.Encoding.UTF8.GetString(buffer, 0, read);
    if (header.TrimStart().StartsWith("<svg", StringComparison.OrdinalIgnoreCase) ||
        header.TrimStart().StartsWith("<?xml", StringComparison.OrdinalIgnoreCase))
    {
      return "image/svg+xml";
    }

    return "image/xyz";
  }
}
