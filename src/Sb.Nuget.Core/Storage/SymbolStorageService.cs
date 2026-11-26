using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sb.Nuget.Core;

/// <summary>
/// The default implementation of <see cref="ISymbolStorageService"/>.
/// </summary>
public class SymbolStorageService : ISymbolStorageService
{
    private const string SymbolsPathPrefix = "symbols";
    private const string PdbContentType = "binary/octet-stream";

    private readonly IStorageService _storage;

    /// <summary>
    /// Creates a new symbol storage service.
    /// </summary>
    /// <param name="storage">The low-level storage used to persist symbol content.</param>
    public SymbolStorageService(IStorageService storage)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
    }

    /// <inheritdoc/>
    public async Task SavePortablePdbContentAsync(
        string filename,
        string key,
        Stream pdbStream,
        CancellationToken cancellationToken)
    {
        var path = GetPathForKey(filename, key);
        var result = await _storage.PutAsync(path, pdbStream, PdbContentType, cancellationToken);

        if (result == StoragePutResult.Conflict)
        {
            throw new InvalidOperationException($"Could not save PDB {filename} {key} due to conflict");
        }
    }

    /// <inheritdoc/>
    public async Task<Stream> GetPortablePdbContentStreamOrNullAsync(string filename, string key)
    {
        try
        {
            var path = GetPathForKey(filename, key);

            return await _storage.GetAsync(path);
        }
        catch
        {
            return null;
        }
    }

    private static string GetPathForKey(string filename, string key)
    {
        // Ensure the filename doesn't try to escape out of the current directory.
        var tempPath = Path.GetDirectoryName(Path.GetTempPath());
        var expandedPath = Path.GetDirectoryName(Path.Combine(tempPath, filename));

        if (expandedPath != tempPath)
        {
            throw new ArgumentException($"Invalid file name: \"{filename}\" (can't escape the current directory)", nameof(filename));
        }

        if (!key.All(char.IsLetterOrDigit))
        {
            throw new ArgumentException($"Invalid key: \"{key}\" (must contain exclusively letters and digits)", nameof(key));
        }

        if (key.Length < 32)
        {
            throw new ArgumentException($"Invalid key: \"{key}\" (must be at least 32 characters)", nameof(key));
        }

        // The key's first 32 characters are the GUID, the remaining characters are the age.
        // See: https://github.com/dotnet/symstore/blob/98717c63ec8342acf8a07aa5c909b88bd0c664cc/docs/specs/SSQP_Key_Conventions.md#portable-pdb-signature
        // Debuggers should always use the age "ffffffff", however Visual Studio 2019
        // users have reported other age values. We will ignore the age.
        key = string.Concat(key.AsSpan(0, 32), "ffffffff");

        return Path.Combine(
            SymbolsPathPrefix,
            filename.ToLowerInvariant(),
            key.ToLowerInvariant());
    }
}
