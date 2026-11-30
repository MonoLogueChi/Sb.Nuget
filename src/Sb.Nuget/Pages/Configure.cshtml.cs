using System;
using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using Sb.Nuget.Web.Ui;

namespace Sb.Nuget.Pages;

[Authorize(Policy = UiAuthConstants.Policy)]
public sealed class ConfigureModel : PageModel
{
  private readonly IOptions<UiOptions> _uiOptions;

  public ConfigureModel(IOptions<UiOptions> uiOptions)
  {
    ArgumentNullException.ThrowIfNull(uiOptions);

    _uiOptions = uiOptions;
  }

  public string SourceName { get; private set; }

  public string SourceUrl { get; private set; }

  public string DotnetAddSource { get; private set; }

  public string NugetAddSource { get; private set; }

  public string NugetConfig { get; private set; }

  public string DotnetPush { get; private set; }

  public void OnGet()
  {
    ViewData["Title"] = "Configure source";

    SourceName = string.IsNullOrWhiteSpace(_uiOptions.Value.SourceName)
      ? _uiOptions.Value.Title
      : _uiOptions.Value.SourceName;
    SourceUrl = $"{Request.Scheme}://{Request.Host}{Url.Content("~/v3/index.json")}";
    DotnetAddSource = $"dotnet nuget add source \"{SourceUrl}\" --name \"{SourceName}\"";
    NugetAddSource = $"nuget sources add -Name \"{SourceName}\" -Source \"{SourceUrl}\"";
    DotnetPush = $"dotnet nuget push <package.nupkg> --source \"{SourceName}\" --api-key \"<your-api-key>\" --allow-insecure-connections";
    NugetConfig = $"""
      <?xml version="1.0" encoding="utf-8"?>
      <configuration>
        <packageSources>
          <add key="{WebUtility.HtmlEncode(SourceName)}" value="{WebUtility.HtmlEncode(SourceUrl)}" />
        </packageSources>
      </configuration>
      """;
  }
}
