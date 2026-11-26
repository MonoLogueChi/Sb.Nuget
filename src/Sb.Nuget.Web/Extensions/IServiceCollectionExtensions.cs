using System;
using System.Text.Json.Serialization;
using Sb.Nuget.Core;
using Sb.Nuget.Web;
using Sb.Nuget.Web.Helper;
using Sb.Nuget.Web.Ui;
using Microsoft.Extensions.DependencyInjection;

namespace Sb.Nuget;

/// <summary>
/// Registers the Sb.Nuget web application services.
/// </summary>
public static class IServiceCollectionExtensions
{
  /// <summary>
  /// Adds the Sb.Nuget web API and UI services.
  /// </summary>
  /// <param name="services">The service collection.</param>
  /// <param name="configureAction">Configures the Sb.Nuget application.</param>
  /// <returns>The service collection.</returns>
  public static IServiceCollection AddSbNugetWebApplication(
    this IServiceCollection services,
    Action<SbNugetApplication> configureAction)
  {
    services
      .AddRouting(options => options.LowercaseUrls = true)
      .AddControllers()
      .AddApplicationPart(typeof(PackageContentController).Assembly)
      .AddJsonOptions(options =>
      {
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
      });

    services.AddHttpContextAccessor();
    services.AddTransient<IUrlGenerator, SbNugetUrlGenerator>();
    services.AddSingleton(ApplicationVersionHelper.GetVersion());

    services.AddSbNugetUi();

    var app = services.AddSbNugetApplication(configureAction);

    return services;
  }
}
