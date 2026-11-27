namespace Sb.Nuget.Logging;

/// <summary>
/// Configures rolling file logging.
/// </summary>
public sealed class FileLoggingOptions
{
  /// <summary>
  /// Gets or sets whether file logging is enabled.
  /// </summary>
  public bool Enabled { get; set; }

  /// <summary>
  /// Gets or sets the log directory. Relative paths are resolved from the content root.
  /// </summary>
  public string Path { get; set; } = "Logs";

  /// <summary>
  /// Gets or sets the ZLogger rolling interval name.
  /// </summary>
  public string RollingInterval { get; set; } = "Month";

  /// <summary>
  /// Gets or sets the maximum size of a single log file in megabytes.
  /// </summary>
  public int MaxFileSizeMB { get; set; } = 30;

  /// <summary>
  /// Resolves the configured log directory against the content root.
  /// </summary>
  /// <param name="contentRoot">The application content root.</param>
  /// <returns>The absolute log directory path.</returns>
  public string ResolvePath(string contentRoot)
  {
    return System.IO.Path.IsPathRooted(Path)
      ? Path
      : System.IO.Path.Combine(contentRoot, Path);
  }
}
