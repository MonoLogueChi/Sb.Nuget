using System;
using Ganss.Xss;
using Markdig;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Renders package README and release-note Markdown as sanitized HTML.
/// </summary>
public sealed class UiMarkdownService
{
  private readonly MarkdownPipeline _pipeline;
  private readonly HtmlSanitizer _sanitizer;

  /// <summary>
  /// Creates a new Markdown renderer.
  /// </summary>
  public UiMarkdownService()
  {
    _pipeline = new MarkdownPipelineBuilder()
      .UseAdvancedExtensions()
      .DisableHtml()
      .Build();

    _sanitizer = new HtmlSanitizer();
    _sanitizer.AllowedSchemes.Add("http");
    _sanitizer.AllowedSchemes.Add("https");
  }

  /// <summary>
  /// Renders Markdown to sanitized HTML.
  /// </summary>
  /// <param name="markdown">The Markdown source.</param>
  /// <returns>Sanitized HTML, or an empty string when the source is empty.</returns>
  public string ToHtml(string markdown)
  {
    if (string.IsNullOrWhiteSpace(markdown))
    {
      return string.Empty;
    }

    return _sanitizer.Sanitize(Markdown.ToHtml(markdown, _pipeline));
  }
}
