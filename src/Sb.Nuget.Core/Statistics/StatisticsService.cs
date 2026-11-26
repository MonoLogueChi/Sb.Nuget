using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Sb.Nuget.Core.Statistics;

/// <summary>
/// The default implementation of <see cref="IStatisticsService"/>.
/// </summary>
public class StatisticsService : IStatisticsService
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a new statistics service.
    /// </summary>
    /// <param name="serviceProvider">The service provider used to create database scopes.</param>
    public StatisticsService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc/>
    public async Task<int> GetPackagesTotalAmount()
    {
        var (scope, dbContext) = GetDbContext();
        try
        {
            return await dbContext.Packages.GroupBy(p => p.Id).CountAsync();
        }
        finally
        {
            scope.Dispose();
        }
    }

    /// <inheritdoc/>
    public async Task<int> GetVersionsTotalAmount()
    {
        var (scope, dbContext) = GetDbContext();
        try
        {
            return await dbContext.Packages.CountAsync();
        }
        finally
        {
            scope.Dispose();
        }
    }

    /// <inheritdoc/>
    public IEnumerable<string> GetKnownServices()
    {
        using var newScope = _serviceProvider.CreateScope();
        var configuration = newScope.ServiceProvider.GetRequiredService<IConfiguration>();
        var servicesNames = new List<string>();

        // Database providers.
        if (configuration.HasDatabaseType("Sqlite")) servicesNames.Add("Sqlite");

        // Storage providers.
        if (configuration.HasStorageType("FileSystem")) servicesNames.Add("FileSystem");
        return servicesNames;
    }

    /// <summary>
    /// Creates a new DI scope and resolves an <see cref="IContext"/>.
    /// </summary>
    /// <remarks>Note, that the scope has to be disposed after the db queries.</remarks>
    /// <returns>A tuple of <see cref="IServiceScope"/> and <see cref="IContext"/>.</returns>
    private (IServiceScope, IContext) GetDbContext()
    {
        var newScope = _serviceProvider.CreateScope();
        var dbContext = newScope.ServiceProvider.GetRequiredService<IContext>();

        return (newScope, dbContext);
    }
}
