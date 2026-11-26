using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Sb.Nuget.Core;

/// <summary>
/// A no-op <see cref="IContext"/> used when no database provider is configured.
/// </summary>
public class NullContext : IContext
{
    /// <inheritdoc/>
    public DatabaseFacade Database => throw new NotImplementedException();

    /// <inheritdoc/>
    public DbSet<Package> Packages { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    /// <inheritdoc/>
    public bool SupportsLimitInSubqueries => throw new NotImplementedException();

    /// <inheritdoc/>
    public bool IsUniqueConstraintViolationException(DbUpdateException exception)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc/>
    public void DiscardChanges()
    {
    }

    /// <inheritdoc/>
    public Task RunMigrationsAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
