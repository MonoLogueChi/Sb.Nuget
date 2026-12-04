using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Configuration for the Sb.Nuget UI login.
/// </summary>
public class UiAuthOptions : IValidatableObject
{
  /// <summary>
  /// Whether UI login is enabled. Disabling it is intended for local development only.
  /// </summary>
  public bool Enabled { get; set; } = true;

  /// <summary>
  /// The name of the UI authentication cookie.
  /// </summary>
  [Required]
  public string CookieName { get; set; } = "SbNuget.Ui";

  /// <summary>
  /// The UI session lifetime, in minutes.
  /// </summary>
  [Range(1, 525600)]
  public int SessionMinutes { get; set; } = 480;

  /// <summary>
  /// The users allowed to log in to the UI.
  /// </summary>
  public UiUserOptions[] Users { get; set; } = [];

  /// <inheritdoc/>
  public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
  {
    if (!Enabled)
    {
      yield break;
    }

    if (Users == null || Users.Length == 0)
    {
      yield return new ValidationResult(
        $"The {nameof(Users)} configuration must contain at least one user when UI authentication is enabled.",
        [nameof(Users)]);
      yield break;
    }

    var usernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    foreach (var user in Users)
    {
      if (user == null)
      {
        yield return new ValidationResult(
          $"The {nameof(Users)} configuration contains a null user.",
          [nameof(Users)]);
        continue;
      }

      if (string.IsNullOrWhiteSpace(user.Username))
      {
        yield return new ValidationResult(
          $"Each {nameof(Users)} entry must have a non-empty {nameof(UiUserOptions.Username)}.",
          [nameof(Users)]);
      }
      else if (!usernames.Add(user.Username))
      {
        yield return new ValidationResult(
          $"The username '{user.Username}' is configured more than once.",
          [nameof(Users)]);
      }

      if (string.IsNullOrEmpty(user.Password))
      {
        yield return new ValidationResult(
          $"Each {nameof(Users)} entry must have a non-empty {nameof(UiUserOptions.Password)}.",
          [nameof(Users)]);
      }
    }
  }
}

/// <summary>
/// A user allowed to log in to the Sb.Nuget UI.
/// </summary>
public class UiUserOptions
{
  /// <summary>
  /// The user name.
  /// </summary>
  public string Username { get; set; }

  /// <summary>
  /// The plain-text password.
  /// </summary>
  public string Password { get; set; }

  /// <summary>
  /// The user's role. <see cref="UiUserRole.Admin"/> users can upload packages and
  /// use the package management page.
  /// </summary>
  public UiUserRole Role { get; set; } = UiUserRole.User;
}

/// <summary>
/// The roles available to UI users.
/// </summary>
public enum UiUserRole
{
  /// <summary>
  /// A normal read-only UI user.
  /// </summary>
  User,

  /// <summary>
  /// An administrator who can upload and manage packages.
  /// </summary>
  Admin,
}
