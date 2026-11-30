using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Sb.Nuget.Web.Ui;

namespace Sb.Nuget.Pages;

[Authorize(Policy = UiAuthConstants.Policy)]
public sealed class PackageModel : PageModel
{
  private readonly UiPackageService _packages;
  private readonly UiMarkdownService _markdown;

  public PackageModel(UiPackageService packages, UiMarkdownService markdown)
  {
    ArgumentNullException.ThrowIfNull(packages);
    ArgumentNullException.ThrowIfNull(markdown);

    _packages = packages;
    _markdown = markdown;
  }

  public UiPackageDetailDto Package { get; private set; }

  public string ReadmeHtml { get; private set; } = string.Empty;

  public string ReleaseNotesHtml { get; private set; } = string.Empty;

  public IReadOnlyList<InstallOption> InstallOptions { get; private set; } =
    Array.Empty<InstallOption>();

  public string LicenseUrl { get; private set; }

  public string ProjectUrl { get; private set; }

  public string RepositoryUrl { get; private set; }

  public string RepositoryLabel { get; private set; } = "Repository";

  public bool LatestDifferent =>
    !string.IsNullOrEmpty(Package?.LatestVersion) &&
    Package.LatestVersion != Package.Version;

  public async Task<IActionResult> OnGetAsync(string id, string version = null)
  {
    Package = await _packages.GetPackageAsync(id, version, HttpContext.RequestAborted);
    if (Package == null)
    {
      return NotFound();
    }

    ReadmeHtml = _markdown.ToHtml(Package.ReadmeMarkdown);
    ReleaseNotesHtml = _markdown.ToHtml(Package.ReleaseNotesMarkdown);
    LicenseUrl = SafeUrl(Package.LicenseUrl);
    ProjectUrl = SafeUrl(Package.ProjectUrl);
    RepositoryUrl = SafeUrl(Package.RepositoryUrl);
    RepositoryLabel = string.IsNullOrWhiteSpace(Package.RepositoryType)
      ? "Repository"
      : $"Repository ({Package.RepositoryType})";

    InstallOptions = new[]
    {
      new InstallOption(
        "dotnet",
        ".NET CLI",
        $"dotnet add package {Package.Id} --version {Package.Version}"),
      new InstallOption(
        "nuget",
        "NuGet CLI",
        $"nuget install {Package.Id} -Version {Package.Version}"),
      new InstallOption(
        "packageManager",
        "Package Manager",
        $"Install-Package {Package.Id} -Version {Package.Version}"),
      new InstallOption(
        "packageReference",
        "PackageReference",
        $"<PackageReference Include=\"{Package.Id}\" Version=\"{Package.Version}\" />"),
      new InstallOption(
        "paket",
        "Paket",
        $"paket add {Package.Id} --version {Package.Version}"),
    };

    ViewData["Title"] = $"{Package.Id} {Package.Version}";
    return Page();
  }

  private static string SafeUrl(string url)
  {
    return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
      (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
      ? url
      : null;
  }

  public sealed record InstallOption(string Key, string Label, string Command);
}
