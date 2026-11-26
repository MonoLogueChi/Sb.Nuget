using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Sb.Nuget.Core;

/// <summary>
/// A minimal storage implementation, used for advanced scenarios.
/// </summary>
public class NullStorageService : IStorageService
{
    /// <inheritdoc/>
    public bool IsNoOp => true;

    /// <inheritdoc/>
    public Task DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<Stream> GetAsync(string path, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Stream>(null);
    }

    /// <inheritdoc/>
    public Task<Uri> GetDownloadUriAsync(string path, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Uri>(null);
    }

    /// <inheritdoc/>
    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    /// <inheritdoc/>
    public Task<bool> MoveAsync(
        string sourcePath,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    /// <inheritdoc/>
    public Task<StoragePutResult> PutAsync(
        string path,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(StoragePutResult.Success);
    }
}
