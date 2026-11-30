using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Sb.Nuget.Web.Ui;

namespace Sb.Nuget.Pages;

[Authorize(Policy = UiAuthConstants.Policy)]
public sealed class LogoutModel : PageModel
{
  public IActionResult OnGet()
  {
    return RedirectToPage("/Index");
  }

  public async Task<IActionResult> OnPostAsync()
  {
    await HttpContext.SignOutAsync(UiAuthConstants.Scheme);
    return RedirectToPage("/Login");
  }
}
