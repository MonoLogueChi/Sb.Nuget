using System;
using Sb.Nuget.Core;
using Sb.Nuget.Database.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Sb.Nuget;

/// <summary>
/// Extension methods for registering the SQLite database provider.
/// </summary>
public static class SqliteApplicationExtensions
{
    /// <summary>
    /// Adds the SQLite database provider to the application.
    /// </summary>
    /// <param name="app">The application to configure.</param>
    /// <returns>The application, to allow calls to be chained.</returns>
    public static SbNugetApplication AddSqliteDatabase(this SbNugetApplication app)
    {
        app.Services.AddSbNugetDbContextProvider<SqliteContext>("Sqlite");

        return app;
    }

    /// <summary>
    /// Adds the SQLite database provider to the application and configures its options.
    /// </summary>
    /// <param name="app">The application to configure.</param>
    /// <param name="configure">
    /// A callback that configures the database options, such as the connection string.
    /// </param>
    /// <returns>The application, to allow calls to be chained.</returns>
    public static SbNugetApplication AddSqliteDatabase(
        this SbNugetApplication app,
        Action<DatabaseOptions> configure)
    {
        app.AddSqliteDatabase();
        app.Services.Configure(configure);
        return app;
    }
}
