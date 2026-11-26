using System;
using Microsoft.Extensions.DependencyInjection;

namespace Sb.Nuget.Core;

/// <summary>
/// A builder used to configure Sb.Nuget's services on an <see cref="IServiceCollection"/>.
/// </summary>
public class SbNugetApplication
{
    /// <summary>
    /// Creates a new Sb.Nuget application builder.
    /// </summary>
    /// <param name="services">The dependency injection container to configure.</param>
    public SbNugetApplication(IServiceCollection services)
    {
        Services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <summary>
    /// The dependency injection container being configured.
    /// </summary>
    public IServiceCollection Services { get; }
}
