using System;
using Sb.Nuget.Core;
using Sb.Nuget.Core.Statistics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Sb.Nuget;

/// <summary>
/// Extension methods for configuring a <see cref="SbNugetApplication"/>.
/// </summary>
public static class SbNugetApplicationExtensions
{
    /// <summary>
    /// Adds filesystem storage to the application.
    /// </summary>
    /// <param name="app">The Sb.Nuget application.</param>
    /// <returns>The Sb.Nuget application.</returns>
    public static SbNugetApplication AddFileStorage(this SbNugetApplication app)
    {
        app.Services.TryAddTransient<IStorageService>(provider => provider.GetRequiredService<FileStorageService>());

        return app;
    }

    /// <summary>
    /// Adds filesystem storage to the application and configures its options.
    /// </summary>
    /// <param name="app">The Sb.Nuget application.</param>
    /// <param name="configure">An action that configures the filesystem storage options.</param>
    /// <returns>The Sb.Nuget application.</returns>
    public static SbNugetApplication AddFileStorage(
        this SbNugetApplication app,
        Action<FileSystemStorageOptions> configure)
    {
        app.AddFileStorage();
        app.Services.Configure(configure);
        return app;
    }

    /// <summary>
    /// Adds a no-op storage implementation to the application.
    /// </summary>
    /// <param name="app">The Sb.Nuget application.</param>
    /// <returns>The Sb.Nuget application.</returns>
    public static SbNugetApplication AddNullStorage(this SbNugetApplication app)
    {
        app.Services.TryAddTransient<IStorageService>(provider => provider.GetRequiredService<NullStorageService>());
        return app;
    }

    /// <summary>
    /// Adds no-op search services to the application.
    /// </summary>
    /// <param name="app">The Sb.Nuget application.</param>
    /// <returns>The Sb.Nuget application.</returns>
    public static SbNugetApplication AddNullSearch(this SbNugetApplication app)
    {
        app.Services.TryAddTransient<ISearchIndexer>(provider => provider.GetRequiredService<NullSearchIndexer>());
        app.Services.TryAddTransient<ISearchService>(provider => provider.GetRequiredService<NullSearchService>());
        return app;
    }

    /// <summary>
    /// Adds the statistics service to the application.
    /// </summary>
    /// <param name="app">The Sb.Nuget application.</param>
    /// <returns>The Sb.Nuget application.</returns>
    public static SbNugetApplication AddStatistics(this SbNugetApplication app)
    {
        app.Services.TryAddSingleton<IStatisticsService, StatisticsService>();
        return app;
    }
}
