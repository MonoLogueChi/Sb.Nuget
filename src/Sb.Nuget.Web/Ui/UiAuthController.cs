using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// UI login endpoints.
/// </summary>
[ApiController]
[Route("api/ui/auth")]
public class UiAuthController : ControllerBase
{
  private readonly UiAuthService _auth;
  private readonly IOptions<UiAuthOptions> _options;

  /// <summary>
  /// Creates a new UI authentication controller.
  /// </summary>
  /// <param name="auth">The UI authentication service.</param>
  /// <param name="options">The UI authentication options.</param>
  public UiAuthController(UiAuthService auth, IOptions<UiAuthOptions> options)
  {
    ArgumentNullException.ThrowIfNull(auth);
    ArgumentNullException.ThrowIfNull(options);

    _auth = auth;
    _options = options;
  }

  /// <summary>
  /// Logs in a UI user.
  /// </summary>
  /// <param name="request">The login request.</param>
  /// <returns>The logged-in user.</returns>
  [AllowAnonymous]
  [EnableRateLimiting(UiAuthConstants.LoginRateLimitPolicy)]
  [HttpPost("login")]
  public async Task<IActionResult> LoginAsync([FromBody] UiLoginRequest request)
  {
    var user = request == null
      ? null
      : _auth.ValidateCredentialsAndGetUser(request.Username, request.Password);

    if (user == null)
    {
      return Unauthorized(new { message = "Invalid username or password." });
    }

    var claims = new[]
    {
      new Claim(ClaimTypes.Name, user.Username),
      new Claim(ClaimTypes.Role, user.Role.ToString()),
    };

    var identity = new ClaimsIdentity(claims, UiAuthConstants.Scheme);
    var principal = new ClaimsPrincipal(identity);
    var expiresUtc = DateTimeOffset.UtcNow.AddMinutes(_options.Value.SessionMinutes);

    await HttpContext.SignInAsync(
      UiAuthConstants.Scheme,
      principal,
      new AuthenticationProperties
      {
        IsPersistent = true,
        ExpiresUtc = expiresUtc,
      });

    return Ok(new UiUserDto { Username = user.Username });
  }

  /// <summary>
  /// Logs out the current UI user.
  /// </summary>
  /// <returns>No content.</returns>
  [Authorize(Policy = UiAuthConstants.Policy)]
  [HttpPost("logout")]
  public async Task<IActionResult> LogoutAsync()
  {
    await HttpContext.SignOutAsync(UiAuthConstants.Scheme);
    return NoContent();
  }

  /// <summary>
  /// Gets the current UI user.
  /// </summary>
  /// <returns>The current user.</returns>
  [Authorize(Policy = UiAuthConstants.Policy)]
  [HttpGet("me")]
  public IActionResult Me()
  {
    var username = _auth.GetDisplayName(User);

    return string.IsNullOrEmpty(username)
      ? Unauthorized()
      : Ok(new UiUserDto { Username = username });
  }
}
