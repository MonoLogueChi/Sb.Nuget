using System;
using Sb.Nuget.Authentication;
using Sb.Nuget.Core;
using Sb.Nuget.Core.Extensions;
using Sb.Nuget.Web;
using Sb.Nuget.Web.Authentication;
using Sb.Nuget.Web.Ui;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using HealthCheckOptions = Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions;

namespace Sb.Nuget;

/// <summary>
/// Configures the Sb.Nuget server's services and HTTP request pipeline.
/// </summary>
public class Startup
{
  private IConfiguration Configuration { get; }

  /// <summary>
  /// Creates a new startup configuration.
  /// </summary>
  /// <param name="configuration">The application configuration.</param>
  /// <exception cref="ArgumentNullException">
  /// Thrown when <paramref name="configuration"/> is <see langword="null"/>.
  /// </exception>
  public Startup(IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(configuration);

    Configuration = configuration;
  }

  /// <summary>
  /// Registers the services required by the Sb.Nuget server.
  /// </summary>
  /// <param name="services">The dependency injection container.</param>
  public void ConfigureServices(IServiceCollection services)
  {
    services.ConfigureOptions<ValidateSbNugetOptions>();
    services.ConfigureOptions<ConfigureSbNugetServer>();

    services.AddSbNugetOptions<IISServerOptions>(nameof(IISServerOptions));
    services.AddSbNugetWebApplication(ConfigureSbNugetApplication);

    // You can swap between implementations of subsystems like storage and search using Sb.Nuget's configuration.
    // Each subsystem's implementation has a provider that reads the configuration to determine if it should be
    // activated. Sb.Nuget will run through all its providers until it finds one that is active.
    services.AddScoped(DependencyInjectionExtensions.GetServiceFromProviders<IContext>);
    services.AddTransient(DependencyInjectionExtensions.GetServiceFromProviders<IStorageService>);
    services.AddTransient(DependencyInjectionExtensions.GetServiceFromProviders<IPackageDatabase>);
    services.AddTransient(DependencyInjectionExtensions.GetServiceFromProviders<ISearchService>);
    services.AddTransient(DependencyInjectionExtensions.GetServiceFromProviders<ISearchIndexer>);

    services.AddHealthChecks();

    services.AddCors();
  }

  private void ConfigureSbNugetApplication(SbNugetApplication app)
  {
    //Add base authentication and authorization
    app.AddNugetBasicHttpAuthentication();
    app.AddNugetBasicHttpAuthorization();

    // Add the SQLite database provider.
    app.AddSqliteDatabase();

    // Add the local filesystem storage provider.
    app.AddFileStorage();
  }

  /// <summary>
  /// Configures the HTTP request pipeline.
  /// </summary>
  /// <param name="app">The application builder.</param>
  /// <param name="env">The hosting environment.</param>
  /// <param name="logger">The logger.</param>
  public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILogger<Startup> logger)
  {
    var options = Configuration.Get<SbNugetOptions>();

    if (env.IsDevelopment())
    {
      app.UseDeveloperExceptionPage();
      app.UseStatusCodePages();
    }

    app.UseForwardedHeaders();
    app.UsePathBase(options.PathBase);

    app.Use(async (context, next) =>
    {
      context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "img-src 'self' data: https: http:; " +
        "style-src 'self' 'unsafe-inline'; " +
        "script-src 'self'; " +
        "connect-src 'self'; " +
        "font-src 'self'; " +
        "object-src 'none'; " +
        "base-uri 'self'; " +
        "frame-ancestors 'none'";
      context.Response.Headers["X-Content-Type-Options"] = "nosniff";
      context.Response.Headers["X-Frame-Options"] = "DENY";
      context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

      if (context.Request.Path.StartsWithSegments("/api/ui") &&
        !HttpMethods.IsGet(context.Request.Method) &&
        !HttpMethods.IsHead(context.Request.Method) &&
        !HttpMethods.IsOptions(context.Request.Method) &&
        !string.Equals(
          context.Request.Headers["X-Requested-With"],
          "XMLHttpRequest",
          StringComparison.OrdinalIgnoreCase))
      {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
      }

      await next();
    });

    // Force UI auth validation at startup.
    _ = app.ApplicationServices.GetRequiredService<IOptions<UiAuthOptions>>().Value;

    var uiOptions = Configuration.GetSection("Ui").Get<UiOptions>() ?? new UiOptions();

    if (!env.IsDevelopment() || uiOptions.UseEmbeddedAssets)
    {
      try
      {
        var embeddedProvider = new ManifestEmbeddedFileProvider(
          typeof(Startup).Assembly,
          "wwwroot");

        if (embeddedProvider.GetFileInfo("index.html").Exists)
        {
          env.WebRootFileProvider = embeddedProvider;
        }
      }
      catch (Exception exception)
      {
        logger.LogDebug(
          exception,
          "Embedded UI assets were not found; using the physical wwwroot directory.");
      }
    }

    // Authentication must run before the SPA gate and static files.
    app.UseAuthentication();

    app.Use(async (context, next) =>
    {
      var uiAuth = context.RequestServices
        .GetRequiredService<IOptions<UiAuthOptions>>()
        .Value;

      if (uiAuth.Enabled &&
        context.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
      {
        var result = await context.AuthenticateAsync(UiAuthConstants.Scheme);
        if (!result.Succeeded)
        {
          context.Response.Redirect($"{context.Request.PathBase}/login");
          return;
        }
      }

      await next();
    });

    // Do not use UseDefaultFiles; the root path is handled by the SPA fallback below.
    app.UseStaticFiles();
    app.UseRouting();
    app.UseRateLimiter();
    app.UseAuthorization();

    app.UseCors(ConfigureSbNugetServer.CorsPolicy);

    app.UseOperationCancelledMiddleware();

    app.UseHealthChecks(options.HealthCheck.Path,
      new HealthCheckOptions
      {
        ResponseWriter = async (context, report) =>
        {
          await report.FormatAsJson(context.Response.Body, options.Statistics.ListConfiguredServices, options.HealthCheck.StatusPropertyName,
            context.RequestAborted);
        },
        Predicate = check => check.IsConfigured(options)
      }
    );

    app.UseEndpoints(endpoints =>
    {
      var sbnuget = new SbNugetEndpointBuilder();

      sbnuget.MapEndpoints(endpoints);

      endpoints.MapFallback("{*path}", async context =>
      {
        if (context.Request.Path.StartsWithSegments("/api") ||
          context.Request.Path.StartsWithSegments("/v3") ||
          context.Request.Path.Equals(options.HealthCheck.Path, StringComparison.OrdinalIgnoreCase))
        {
          context.Response.StatusCode = StatusCodes.Status404NotFound;
          return;
        }

        var isLoginPage = context.Request.Path.Equals(
          "/login",
          StringComparison.OrdinalIgnoreCase);

        var uiAuth = context.RequestServices
          .GetRequiredService<IOptions<UiAuthOptions>>()
          .Value;

        if (uiAuth.Enabled && !isLoginPage)
        {
          var result = await context.AuthenticateAsync(UiAuthConstants.Scheme);
          if (!result.Succeeded)
          {
            context.Response.Redirect($"{context.Request.PathBase}/login");
            return;
          }
        }

        var index = env.WebRootFileProvider.GetFileInfo("index.html");
        if (!index.Exists)
        {
          context.Response.StatusCode = StatusCodes.Status404NotFound;
          return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(index);
      });
    });
  }
}
