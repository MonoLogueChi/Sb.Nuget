using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Sb.Nuget.Core;

/// <summary>
/// The base Entity Framework Core database context used by Sb.Nuget.
/// </summary>
/// <typeparam name="TContext">The concrete database context type.</typeparam>
public abstract class AbstractContext<TContext> : DbContext, IContext where TContext : DbContext
{
    /// <summary>
    /// The default maximum length of string columns.
    /// </summary>
    public const int DefaultMaxStringLength = 4000;

    /// <summary>
    /// The maximum length of a package ID.
    /// </summary>
    public const int MaxPackageIdLength = 128;

    /// <summary>
    /// The maximum length of a normalized package version.
    /// </summary>
    public const int MaxPackageVersionLength = 64;

    /// <summary>
    /// The maximum length of a package's minimum client version.
    /// </summary>
    public const int MaxPackageMinClientVersionLength = 44;

    /// <summary>
    /// The maximum length of a package's language.
    /// </summary>
    public const int MaxPackageLanguageLength = 20;

    /// <summary>
    /// The maximum length of a package's title.
    /// </summary>
    public const int MaxPackageTitleLength = 256;

    /// <summary>
    /// The maximum length of a package type's name.
    /// </summary>
    public const int MaxPackageTypeNameLength = 512;

    /// <summary>
    /// The maximum length of a package type's version.
    /// </summary>
    public const int MaxPackageTypeVersionLength = 64;

    /// <summary>
    /// The maximum length of a package's repository type.
    /// </summary>
    public const int MaxRepositoryTypeLength = 100;

    /// <summary>
    /// The maximum length of a target framework moniker.
    /// </summary>
    public const int MaxTargetFrameworkLength = 256;

    /// <summary>
    /// The maximum length of a package dependency's version range.
    /// </summary>
    public const int MaxPackageDependencyVersionRangeLength = 256;

    /// <summary>
    /// Creates a new database context.
    /// </summary>
    /// <param name="efOptions">The Entity Framework Core options for the context.</param>
    protected AbstractContext(DbContextOptions<TContext> efOptions)
        : base(efOptions)
    
    { }

    /// <summary>
    /// The packages stored in the database.
    /// </summary>
    public DbSet<Package> Packages { get; set; }
    /// <summary>
    /// The package dependencies stored in the database.
    /// </summary>
    public DbSet<PackageDependency> PackageDependencies { get; set; }
    /// <summary>
    /// The package types stored in the database.
    /// </summary>
    public DbSet<PackageType> PackageTypes { get; set; }
    /// <summary>
    /// The target frameworks stored in the database.
    /// </summary>
    public DbSet<TargetFramework> TargetFrameworks { get; set; }

    /// <summary>
    /// Saves all changes made to the database without a cancellation token.
    /// </summary>
    /// <returns>The number of state entries written to the database.</returns>
    public Task<int> SaveChangesAsync() => SaveChangesAsync(default);

    /// <inheritdoc/>
    public void DiscardChanges() => ChangeTracker.Clear();

    /// <summary>
    /// Applies any pending migrations for the context to the database.
    /// Creates the database if it does not already exist.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the task.</param>
    /// <returns>A task that completes once migrations are applied.</returns>
    public virtual async Task RunMigrationsAsync(CancellationToken cancellationToken)
        => await Database.MigrateAsync(cancellationToken);

    /// <summary>
    /// Checks whether a <see cref="DbUpdateException"/> is due to a SQL unique constraint violation.
    /// </summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <returns>Whether the exception was caused by a SQL unique constraint violation.</returns>
    public abstract bool IsUniqueConstraintViolationException(DbUpdateException exception);

    /// <summary>
    /// Whether this database engine supports LINQ "Take" in subqueries.
    /// </summary>
    public virtual bool SupportsLimitInSubqueries => true;

    /// <summary>
    /// Configures the database model.
    /// </summary>
    /// <param name="builder">The model builder used to configure the model.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Package>(BuildPackageEntity);
        builder.Entity<PackageDependency>(BuildPackageDependencyEntity);
        builder.Entity<PackageType>(BuildPackageTypeEntity);
        builder.Entity<TargetFramework>(BuildTargetFrameworkEntity);
    }

    private void BuildPackageEntity(EntityTypeBuilder<Package> package)
    {
        package.HasKey(p => p.Key);
        package.HasIndex(p => p.Id);
        package.HasIndex(p => new { p.Id, p.NormalizedVersionString })
            .IsUnique();

        package.Property(p => p.Id)
            .HasMaxLength(MaxPackageIdLength)
            .IsRequired();

        package.Property(p => p.NormalizedVersionString)
            .HasColumnName("Version")
            .HasMaxLength(MaxPackageVersionLength)
            .IsRequired();

        package.Property(p => p.OriginalVersionString)
            .HasColumnName("OriginalVersion")
            .HasMaxLength(MaxPackageVersionLength);

        package.Property(p => p.ReleaseNotes)
            .HasColumnName("ReleaseNotes");

        package.Property(p => p.Authors)
            .HasMaxLength(DefaultMaxStringLength)
            .HasConversion(StringArrayToJsonConverter.Instance)
            .Metadata.SetValueComparer(StringArrayComparer.Instance);

        package.Property(p => p.IconUrl)
            .HasConversion(UriToStringConverter.Instance)
            .HasMaxLength(DefaultMaxStringLength);

        package.Property(p => p.LicenseUrl)
            .HasConversion(UriToStringConverter.Instance)
            .HasMaxLength(DefaultMaxStringLength);

        package.Property(p => p.ProjectUrl)
            .HasConversion(UriToStringConverter.Instance)
            .HasMaxLength(DefaultMaxStringLength);

        package.Property(p => p.RepositoryUrl)
            .HasConversion(UriToStringConverter.Instance)
            .HasMaxLength(DefaultMaxStringLength);

        package.Property(p => p.Tags)
            .HasMaxLength(DefaultMaxStringLength)
            .HasConversion(StringArrayToJsonConverter.Instance)
            .Metadata.SetValueComparer(StringArrayComparer.Instance);

        package.Property(p => p.Description).HasMaxLength(DefaultMaxStringLength);
        package.Property(p => p.Language).HasMaxLength(MaxPackageLanguageLength);
        package.Property(p => p.MinClientVersion).HasMaxLength(MaxPackageMinClientVersionLength);
        package.Property(p => p.Summary).HasMaxLength(DefaultMaxStringLength);
        package.Property(p => p.Title).HasMaxLength(MaxPackageTitleLength);
        package.Property(p => p.RepositoryType).HasMaxLength(MaxRepositoryTypeLength);
        package.Property(p => p.CachedFrom).HasMaxLength(DefaultMaxStringLength);

        package.Ignore(p => p.Version);
        package.Ignore(p => p.IconUrlString);
        package.Ignore(p => p.LicenseUrlString);
        package.Ignore(p => p.ProjectUrlString);
        package.Ignore(p => p.RepositoryUrlString);

        // TODO: This is needed to make the dependency to package relationship required.
        // Unfortunately, this would generate a migration that drops a foreign key, which
        // isn't supported by SQLite. The migrations will be need to be recreated for this.
        // Consumers will need to recreate their database and reindex all their packages.
        // To make this transition easier, I'd like to finish this change:
        // https://github.com/loic-sharma/BaGet/pull/174
        //package.HasMany(p => p.Dependencies)
        //    .WithOne(d => d.Package)
        //    .IsRequired();

        package.HasMany(p => p.PackageTypes)
            .WithOne(d => d.Package)
            .IsRequired();

        package.HasMany(p => p.TargetFrameworks)
            .WithOne(d => d.Package)
            .IsRequired();

        package.Property(p => p.RowVersion).IsRowVersion();
    }

    private void BuildPackageDependencyEntity(EntityTypeBuilder<PackageDependency> dependency)
    {
        dependency.HasKey(d => d.Key);
        dependency.HasIndex(d => d.Id);

        dependency.Property(d => d.Id).HasMaxLength(MaxPackageIdLength);
        dependency.Property(d => d.VersionRange).HasMaxLength(MaxPackageDependencyVersionRangeLength);
        dependency.Property(d => d.TargetFramework).HasMaxLength(MaxTargetFrameworkLength);
    }

    private void BuildPackageTypeEntity(EntityTypeBuilder<PackageType> type)
    {
        type.HasKey(d => d.Key);
        type.HasIndex(d => d.Name);

        type.Property(d => d.Name).HasMaxLength(MaxPackageTypeNameLength);
        type.Property(d => d.Version).HasMaxLength(MaxPackageTypeVersionLength);
    }

    private void BuildTargetFrameworkEntity(EntityTypeBuilder<TargetFramework> targetFramework)
    {
        targetFramework.HasKey(f => f.Key);
        targetFramework.HasIndex(f => f.Moniker);

        targetFramework.Property(f => f.Moniker).HasMaxLength(MaxTargetFrameworkLength);
    }
}
