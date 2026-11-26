using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Sb.Nuget.Core.Tests.Support;
public class NullStorageService : IStorageService
{
    private HashSet<string> _files = new();

    public NullStorageService()
    {
    }

    public bool IsNoOp => false;

    public Task DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        if (!_files.Contains(path))
        {
            throw new FileNotFoundException();
        }
        _files.Remove(path);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_files.Contains(path));
    }

    public Task<bool> MoveAsync(
        string sourcePath,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        if (!_files.Contains(sourcePath))
        {
            return Task.FromResult(false);
        }

        _files.Remove(sourcePath);
        _files.Add(destinationPath);
        return Task.FromResult(true);
    }

    public Task<Stream> GetAsync(string path, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<Uri> GetDownloadUriAsync(string path, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<StoragePutResult> PutAsync(string path, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        _files.Add(path);
        return Task.FromResult(StoragePutResult.Success);
    }
}
