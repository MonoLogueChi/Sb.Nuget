using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

/// <summary>
/// Stores packages' content. Packages' state are stored by the
/// <see cref="IPackageDatabase"/>.
/// </summary>
public interface IPackageStorageService
{
    /// <summary>
    /// Persist a package's content to storage. This operation MUST fail if a package
    /// with the same id/version but different content has already been stored.
    /// </summary>
    /// <param name="package">The package's metadata.</param>
    /// <param name="packageStream">The package's nupkg stream.</param>
    /// <param name="nuspecStream">The package's nuspec stream.</param>
    /// <param name="readmeStream">The package's readme stream, or null if none.</param>
    /// <param name="iconStream">The package's icon stream, or null if none.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the content has been saved.</returns>
    Task SavePackageContentAsync(
        Package package,
        Stream packageStream,
        Stream nuspecStream,
        Stream readmeStream,
        Stream iconStream,
        CancellationToken cancellationToken);

    /// <summary>
    /// Stage a package's content so it can be committed atomically later.
    /// </summary>
    /// <param name="package">The package's metadata.</param>
    /// <param name="packageStream">The package's nupkg stream.</param>
    /// <param name="nuspecStream">The package's nuspec stream.</param>
    /// <param name="readmeStream">The package's readme stream, or null if none.</param>
    /// <param name="iconStream">The package's icon stream, or null if none.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Information about the staged content.</returns>
    Task<StagedPackageContent> StagePackageContentAsync(
        Package package,
        Stream packageStream,
        Stream nuspecStream,
        Stream readmeStream,
        Stream iconStream,
        CancellationToken cancellationToken);

    /// <summary>
    /// Commit staged package content to the final package paths.
    /// Previous content is moved to a backup location when overwriting.
    /// </summary>
    /// <param name="staged">The staged content.</param>
    /// <param name="allowOverwrite">Whether existing content may be replaced.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// <see langword="true"/> if the content was committed; <see langword="false"/> if
    /// existing content was found and overwriting was not allowed.
    /// </returns>
    Task<bool> CommitStagedPackageContentAsync(
        StagedPackageContent staged,
        bool allowOverwrite,
        CancellationToken cancellationToken);

    /// <summary>
    /// Restore the package content that was replaced by a committed staged package.
    /// </summary>
    /// <param name="staged">The staged content.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the previous content has been restored.</returns>
    Task RollbackCommittedPackageContentAsync(
        StagedPackageContent staged,
        CancellationToken cancellationToken);

    /// <summary>
    /// Discard staged package content that was never committed.
    /// </summary>
    /// <param name="staged">The staged content.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the staged content has been removed.</returns>
    Task DiscardStagedPackageContentAsync(
        StagedPackageContent staged,
        CancellationToken cancellationToken);

    /// <summary>
    /// Discard the backup of a previously committed package.
    /// </summary>
    /// <param name="staged">The staged content.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the backup has been removed.</returns>
    Task DiscardBackupPackageContentAsync(
        StagedPackageContent staged,
        CancellationToken cancellationToken);

    /// <summary>
    /// Retrieve a package's nupkg stream.
    /// </summary>
    /// <param name="id">The package's id.</param>
    /// <param name="version">The package's version.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The package's nupkg stream.</returns>
    Task<Stream> GetPackageStreamAsync(string id, NuGetVersion version, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieve a package's nuspec stream.
    /// </summary>
    /// <param name="id">The package's id.</param>
    /// <param name="version">The package's version.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The package's nuspec stream.</returns>
    Task<Stream> GetNuspecStreamAsync(string id, NuGetVersion version, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieve a package's readme stream.
    /// </summary>
    /// <param name="id">The package's id.</param>
    /// <param name="version">The package's version.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The package's readme stream.</returns>
    Task<Stream> GetReadmeStreamAsync(string id, NuGetVersion version, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieve a package's icon stream.
    /// </summary>
    /// <param name="id">The package's id.</param>
    /// <param name="version">The package's version.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The package's icon stream.</returns>
    Task<Stream> GetIconStreamAsync(string id, NuGetVersion version, CancellationToken cancellationToken);

    /// <summary>
    /// Remove a package's content from storage. This operation SHOULD succeed
    /// even if the package does not exist.
    /// </summary>
    /// <param name="id">The package's id.</param>
    /// <param name="version">The package's version.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the content has been deleted.</returns>
    Task DeleteAsync(string id, NuGetVersion version, CancellationToken cancellationToken);
}
