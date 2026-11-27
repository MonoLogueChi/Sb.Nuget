namespace Sb.Nuget.Web.Ui;

/// <summary>
/// General UI configuration.
/// </summary>
public class UiOptions
{
  /// <summary>
  /// The title shown in the UI.
  /// </summary>
  public string Title { get; set; } = "Sb.Nuget";

  /// <summary>
  /// The default NuGet source name shown on the configure page.
  /// </summary>
  public string SourceName { get; set; } = "Sb.Nuget";

  /// <summary>
  /// The number of packages shown per page.
  /// </summary>
  public int PageSize { get; set; } = 20;

  /// <summary>
  /// The maximum number of files accepted by one upload request.
  /// </summary>
  public int MaxUploadFiles { get; set; } = 20;

  /// <summary>
  /// Whether to serve the frontend from embedded assembly resources.
  /// </summary>
  public bool UseEmbeddedAssets { get; set; }
}
