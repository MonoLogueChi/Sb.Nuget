using System;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Validates UI login credentials.
/// </summary>
public class UiAuthService
{
  private readonly IOptions<UiAuthOptions> _options;

  /// <summary>
  /// Creates a new UI authentication service.
  /// </summary>
  /// <param name="options">The UI authentication options.</param>
  public UiAuthService(IOptions<UiAuthOptions> options)
  {
    ArgumentNullException.ThrowIfNull(options);

    _options = options;
  }

  /// <summary>
  /// Validates a username and password against the configured user list.
  /// </summary>
  /// <param name="username">The submitted username.</param>
  /// <param name="password">The submitted password.</param>
  /// <returns>Whether the credentials are valid.</returns>
  public bool ValidateCredentials(string username, string password)
  {
    return ValidateCredentialsAndGetUser(username, password) != null;
  }

  /// <summary>
  /// Validates a username and password and returns the matching configured user.
  /// </summary>
  /// <param name="username">The submitted username.</param>
  /// <param name="password">The submitted password.</param>
  /// <returns>The matching user, or <see langword="null"/> when the credentials are invalid.</returns>
  public UiUserOptions ValidateCredentialsAndGetUser(string username, string password)
  {
    if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
    {
      return null;
    }

    var users = _options.Value.Users;
    if (users == null)
    {
      return null;
    }

    var passwordBytes = Encoding.UTF8.GetBytes(password);

    foreach (var user in users)
    {
      if (user == null ||
          !string.Equals(user.Username, username, StringComparison.Ordinal))
      {
        continue;
      }

      var expectedBytes = Encoding.UTF8.GetBytes(user.Password ?? string.Empty);

      return expectedBytes.Length == passwordBytes.Length &&
        CryptographicOperations.FixedTimeEquals(expectedBytes, passwordBytes)
        ? user
        : null;
    }

    return null;
  }

  /// <summary>
  /// Determines whether a UI principal is an administrator.
  /// </summary>
  /// <param name="principal">The UI principal.</param>
  /// <returns>
  /// <see langword="true"/> for administrators, or when UI authentication is disabled.
  /// </returns>
  public bool IsAdmin(ClaimsPrincipal principal)
  {
    if (!_options.Value.Enabled)
    {
      return true;
    }

    return principal?.IsInRole(nameof(UiUserRole.Admin)) == true;
  }

  /// <summary>
  /// Gets the display name for the current principal.
  /// </summary>
  /// <param name="principal">The current principal.</param>
  /// <returns>The authenticated username, or "anonymous" when authentication is disabled.</returns>
  public string GetDisplayName(ClaimsPrincipal principal)
  {
    if (!_options.Value.Enabled)
    {
      return "anonymous";
    }

    return principal?.Identity?.IsAuthenticated == true
      ? principal.Identity.Name
      : null;
  }
}
