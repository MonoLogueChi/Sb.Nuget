using System;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using Sb.Nuget.Web.Ui;

namespace Sb.Nuget.Pages;

[AllowAnonymous]
public sealed class LoginModel : PageModel
{
  private readonly UiAuthService _auth;
  private readonly IOptions<UiAuthOptions> _authOptions;

  public LoginModel(UiAuthService auth, IOptions<UiAuthOptions> authOptions)
  {
    ArgumentNullException.ThrowIfNull(auth);
    ArgumentNullException.ThrowIfNull(authOptions);

    _auth = auth;
    _authOptions = authOptions;
  }

  [BindProperty]
  public LoginInput Input { get; set; } = new();

  public string ErrorMessage { get; private set; }

  public async Task<IActionResult> OnGetAsync()
  {
    if (!_authOptions.Value.Enabled)
    {
      return RedirectToPage("/Index");
    }

    var result = await HttpContext.AuthenticateAsync(UiAuthConstants.Scheme);
    if (result.Succeeded)
    {
      return RedirectToPage("/Index");
    }

    return Page();
  }

  public async Task<IActionResult> OnPostAsync()
  {
    if (!_authOptions.Value.Enabled)
    {
      return RedirectToPage("/Index");
    }

    var user = ModelState.IsValid
      ? _auth.ValidateCredentialsAndGetUser(Input.Username, Input.Password)
      : null;

    if (user == null)
    {
      ErrorMessage = "Invalid username or password.";
      return Page();
    }

    var claims = new[]
    {
      new Claim(ClaimTypes.Name, user.Username),
      new Claim(ClaimTypes.Role, user.Role.ToString()),
    };
    var identity = new ClaimsIdentity(claims, UiAuthConstants.Scheme);
    var principal = new ClaimsPrincipal(identity);

    await HttpContext.SignInAsync(
      UiAuthConstants.Scheme,
      principal,
      new AuthenticationProperties
      {
        IsPersistent = true,
        ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(_authOptions.Value.SessionMinutes),
      });

    return RedirectToPage("/Index");
  }

  public sealed class LoginInput
  {
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
  }
}
