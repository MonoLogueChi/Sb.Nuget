using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sb.Nuget.Core;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Registers the Sb.Nuget UI services.
/// </summary>
public static class UiServiceCollectionExtensions
{
  /// <summary>
  /// Adds UI authentication, authorization, rate limiting and UI services.
  /// </summary>
  /// <param name="services">The service collection.</param>
  /// <returns>The service collection.</returns>
  public static IServiceCollection AddSbNugetUi(this IServiceCollection services)
  {
    ArgumentNullException.ThrowIfNull(services);

    services.AddSbNugetOptions<UiAuthOptions>("UiAuth");
    services.AddSbNugetOptions<UiOptions>("Ui");

    services.AddSingleton<IAuthorizationHandler, UiAuthHandler>();
    services.AddSingleton<IAuthorizationHandler, UiAdminHandler>();
    services.AddSingleton<UiAuthService>();
    services.AddSingleton<UiMarkdownService>();
    services.AddScoped<UiPackageService>();
    services.AddScoped<UiAdminPackageService>();
    services.AddScoped<UiUploadService>();
    services.AddScoped<UiUrlBuilder>();

    services.AddAuthentication()
      .AddCookie(UiAuthConstants.Scheme);

    services
      .AddOptions<CookieAuthenticationOptions>(UiAuthConstants.Scheme)
      .Configure<IOptions<UiAuthOptions>>((cookie, uiAuth) =>
      {
        var options = uiAuth.Value;

        cookie.Cookie.Name = options.CookieName;
        cookie.Cookie.HttpOnly = true;
        cookie.Cookie.SameSite = SameSiteMode.Strict;
        cookie.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        cookie.ExpireTimeSpan = TimeSpan.FromMinutes(options.SessionMinutes);
        cookie.SlidingExpiration = true;
        cookie.LoginPath = "/login";
        cookie.AccessDeniedPath = "/";

        cookie.Events.OnRedirectToLogin = context =>
        {
          if (context.Request.Path.StartsWithSegments("/api"))
          {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
          }
          else
          {
            context.Response.Redirect(context.RedirectUri);
          }

          return Task.CompletedTask;
        };

        cookie.Events.OnRedirectToAccessDenied = context =>
        {
          if (context.Request.Path.StartsWithSegments("/api"))
          {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
          }
          else
          {
            context.Response.Redirect($"{context.Request.PathBase}/");
          }

          return Task.CompletedTask;
        };
      });

    services.AddAuthorization(options =>
    {
      options.AddPolicy(UiAuthConstants.Policy, policy =>
      {
        policy.AddAuthenticationSchemes(UiAuthConstants.Scheme);
        policy.AddRequirements(new UiAuthRequirement());
      });

      options.AddPolicy(UiAuthConstants.AdminPolicy, policy =>
      {
        policy.AddAuthenticationSchemes(UiAuthConstants.Scheme);
        policy.AddRequirements(new UiAdminRequirement());
      });
    });

    services.AddRateLimiter(options =>
    {
      options.AddFixedWindowLimiter(UiAuthConstants.LoginRateLimitPolicy, limiter =>
      {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
      });
    });

    return services;
  }
}
