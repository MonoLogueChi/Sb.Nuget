using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sb.Nuget.Core;

namespace Sb.Nuget.Database.Sqlite;

/// <summary>
/// The SQLite implementation of the Sb.Nuget database context.
/// </summary>
/// <remarks>
/// Creates a new SQLite database context.
/// </remarks>
/// <param name="efOptions">The Entity Framework options for this context.</param>
/// <param name="databaseOptions">The database options snapshot.</param>
public class SqliteContext(DbContextOptions<SqliteContext> efOptions, IOptionsSnapshot<DatabaseOptions> databaseOptions) : AbstractContext<SqliteContext>(efOptions)
{
  private readonly DatabaseOptions _databaseOptions = databaseOptions.Value;

  /// <summary>
  /// The Sqlite error code for when a unique constraint is violated.
  /// </summary>
  private const int SqliteUniqueConstraintViolationErrorCode = 19;

  /// <summary>
  /// Determines whether the exception was caused by a SQLite unique constraint violation.
  /// </summary>
  /// <param name="exception">The exception to inspect.</param>
  /// <returns>
  /// <see langword="true"/> if the exception is a unique constraint violation; otherwise, <see langword="false"/>.
  /// </returns>
  public override bool IsUniqueConstraintViolationException(DbUpdateException exception)
  {
    return exception.InnerException is SqliteException sqliteException &&
        sqliteException.SqliteErrorCode == SqliteUniqueConstraintViolationErrorCode;
  }

  /// <inheritdoc/>
  protected override void OnModelCreating(ModelBuilder builder)
  {
    base.OnModelCreating(builder);

    _ = builder.Entity<Package>()
        .Property(p => p.Id)
        .HasColumnType("TEXT COLLATE NOCASE");

    _ = builder.Entity<Package>()
        .Property(p => p.NormalizedVersionString)
        .HasColumnType("TEXT COLLATE NOCASE");

    _ = builder.Entity<PackageDependency>()
        .Property(d => d.Id)
        .HasColumnType("TEXT COLLATE NOCASE");

    _ = builder.Entity<PackageType>()
        .Property(t => t.Name)
        .HasColumnType("TEXT COLLATE NOCASE");

    _ = builder.Entity<TargetFramework>()
        .Property(f => f.Moniker)
        .HasColumnType("TEXT COLLATE NOCASE");
  }

  /// <summary>
  /// Applies any pending migrations, creating the directory of the SQLite database file if needed.
  /// </summary>
  /// <param name="cancellationToken">A token to cancel the operation.</param>
  /// <returns>A task that completes once migrations have been applied.</returns>
  public override async Task RunMigrationsAsync(CancellationToken cancellationToken)
  {
    if (Database.GetDbConnection() is SqliteConnection connection) {
      /* Create the folder of the Sqlite blob if it does not exist. */
      EnsureDataSourceDirectoryExists(connection);
    }

    await base.RunMigrationsAsync(cancellationToken);
  }

  /// <summary>
  /// Creates directories specified in the Database::ConnectionString config for the Sqlite database file.
  /// </summary>
  /// <param name="connection">Instance of the <see cref="SqliteConnection"/>.</param>
  private static void EnsureDataSourceDirectoryExists(SqliteConnection connection)
  {
    var pathToCreate = Path.GetDirectoryName(connection.DataSource);

    if (string.IsNullOrWhiteSpace(pathToCreate)) {
      return;
    }

    _ = Directory.CreateDirectory(pathToCreate);
  }

  /// <inheritdoc/>
  protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
  {
    if (!optionsBuilder.IsConfigured) {
      _ = optionsBuilder.UseSqlite(_databaseOptions.ConnectionString);
    }
  }
}
