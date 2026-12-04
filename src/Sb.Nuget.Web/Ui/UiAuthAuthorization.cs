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
/// Authorization requirement for administrator-only UI endpoints and pages.
/// </summary>
public sealed class UiAdminRequirement : IAuthorizationRequirement
{
}

/// <summary>
/// Allows administrator access, or any access when UI authentication is disabled.
/// </summary>
public sealed class UiAdminHandler : AuthorizationHandler<UiAdminRequirement>
{
  private readonly IOptions<UiAuthOptions> _options;

  /// <summary>
  /// Creates a new administrator authorization handler.
  /// </summary>
  /// <param name="options">The UI authentication options.</param>
  public UiAdminHandler(IOptions<UiAuthOptions> options)
  {
    ArgumentNullException.ThrowIfNull(options);

    _options = options;
  }

  /// <inheritdoc/>
  protected override Task HandleRequirementAsync(
    AuthorizationHandlerContext context,
    UiAdminRequirement requirement)
  {
    if (!_options.Value.Enabled ||
        (context.User.Identity?.IsAuthenticated == true &&
         context.User.IsInRole(nameof(UiUserRole.Admin))))
    {
      context.Succeed(requirement);
    }

    return Task.CompletedTask;
  }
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
