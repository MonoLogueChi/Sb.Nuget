using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Authorization requirement for UI API endpoints.
/// </summary>
public sealed class UiAuthRequirement : IAuthorizationRequirement
{
}

/// <summary>
/// Allows UI API access when UI authentication is disabled, or when the user is authenticated.
/// </summary>
public sealed class UiAuthHandler : AuthorizationHandler<UiAuthRequirement>
{
  private readonly IOptions<UiAuthOptions> _options;

  /// <summary>
  /// Creates a new UI authorization handler.
  /// </summary>
  /// <param name="options">The UI authentication options.</param>
  public UiAuthHandler(IOptions<UiAuthOptions> options)
  {
    ArgumentNullException.ThrowIfNull(options);

    _options = options;
  }

  /// <inheritdoc/>
  protected override Task HandleRequirementAsync(
    AuthorizationHandlerContext context,
    UiAuthRequirement requirement)
  {
    if (!_options.Value.Enabled || context.User.Identity?.IsAuthenticated == true)
    {
      context.Succeed(requirement);
    }

    return Task.CompletedTask;
  }
}
