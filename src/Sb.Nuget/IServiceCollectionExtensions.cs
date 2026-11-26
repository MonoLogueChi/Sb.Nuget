#nullable enable
using Sb.Nuget.Authentication;
using Sb.Nuget.Core;
using Sb.Nuget.Web.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace Sb.Nuget;

/// <summary>
/// Extension methods that add NuGet basic HTTP authentication and authorization
/// to a <see cref="SbNugetApplication"/>.
/// </summary>
internal static class IServiceCollectionExtensions
{
    /// <summary>
    /// Adds the NuGet basic HTTP authentication scheme and makes it the default
    /// authenticate and challenge scheme.
    /// </summary>
    /// <param name="app">The application to configure.</param>
    /// <returns>The application, to allow calls to be chained.</returns>
    internal static SbNugetApplication AddNugetBasicHttpAuthentication(this SbNugetApplication app)
    {
        app.Services.AddAuthentication(options =>
        {
            // Breaks existing tests if the contains check is not here.
            if (!options.SchemeMap.ContainsKey(AuthenticationConstants.NugetBasicAuthenticationScheme))
            {
                options.AddScheme<NugetBasicAuthenticationHandler>(AuthenticationConstants.NugetBasicAuthenticationScheme, AuthenticationConstants.NugetBasicAuthenticationScheme);
                options.DefaultAuthenticateScheme = AuthenticationConstants.NugetBasicAuthenticationScheme;
                options.DefaultChallengeScheme = AuthenticationConstants.NugetBasicAuthenticationScheme;
            }
        });

        return app;
    }

    /// <summary>
    /// Adds the authorization policy used to protect NuGet package operations.
    /// </summary>
    /// <param name="app">The application to configure.</param>
    /// <param name="configurePolicy">
    /// An optional callback that adds requirements to the NuGet user policy.
    /// </param>
    /// <returns>The application, to allow calls to be chained.</returns>
    internal static SbNugetApplication AddNugetBasicHttpAuthorization(this SbNugetApplication app, Action<AuthorizationPolicyBuilder>? configurePolicy = null)
    {
        app.Services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthenticationConstants.NugetUserPolicy, policy =>
            {
                policy.RequireAuthenticatedUser();
                configurePolicy?.Invoke(policy);
            });
        });

        return app;
    }
}
