namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Constants used by the Sb.Nuget UI authentication scheme.
/// </summary>
public static class UiAuthConstants
{
  /// <summary>
  /// The name of the UI cookie authentication scheme.
  /// </summary>
  public const string Scheme = "SbNugetUiCookie";

  /// <summary>
  /// The name of the UI authorization policy.
  /// </summary>
  public const string Policy = "SbNugetUiUser";

  /// <summary>
  /// The name of the UI administrator authorization policy.
  /// </summary>
  public const string AdminPolicy = "SbNugetUiAdmin";

  /// <summary>
  /// The name of the login rate limiting policy.
  /// </summary>
  public const string LoginRateLimitPolicy = "ui-login";
}
