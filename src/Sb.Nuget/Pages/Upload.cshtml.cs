using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using Sb.Nuget.Core;
using Sb.Nuget.Web.Ui;

namespace Sb.Nuget.Pages;

[Authorize(Policy = UiAuthConstants.AdminPolicy)]
public sealed class UploadModel : PageModel
{
  private readonly UiUploadService _uploads;
  private readonly IOptions<UiOptions> _uiOptions;
  private readonly IOptionsSnapshot<SbNugetOptions> _options;

  public UploadModel(
    UiUploadService uploads,
    IOptions<UiOptions> uiOptions,
    IOptionsSnapshot<SbNugetOptions> options)
  {
    ArgumentNullException.ThrowIfNull(uploads);
    ArgumentNullException.ThrowIfNull(uiOptions);
    ArgumentNullException.ThrowIfNull(options);

    _uploads = uploads;
    _uiOptions = uiOptions;
    _options = options;
  }

  public UiUploadResponse Results { get; private set; }

  public string ErrorMessage { get; private set; }

  public bool ReadOnly => _options.Value.IsReadOnlyMode;

  public int MaxFiles => Math.Max(1, _uiOptions.Value.MaxUploadFiles);

  public void OnGet()
  {
    ViewData["Title"] = "Upload";
  }

  public async Task<IActionResult> OnPostAsync()
  {
    ViewData["Title"] = "Upload";

    if (ReadOnly)
    {
      ErrorMessage = "Uploads are disabled in read-only mode.";
      return Page();
    }

    var files = Request.Form.Files.ToList();
    if (files.Count == 0)
    {
      ErrorMessage = "Select at least one .nupkg or .snupkg file.";
      return Page();
    }

    if (files.Count > MaxFiles)
    {
      ErrorMessage = $"At most {MaxFiles} files can be uploaded at once.";
      return Page();
    }

    Results = await _uploads.UploadAsync(files, HttpContext.RequestAborted);
    return Page();
  }
}
