using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NuGet.Packaging;
using Sb.Nuget.Core;

namespace Sb.Nuget.Web.Ui;

/// <summary>
/// Handles batch uploads from the UI.
/// </summary>
public class UiUploadService
{
  private readonly IServiceScopeFactory _scopeFactory;
  private readonly IOptionsSnapshot<SbNugetOptions> _options;
  private readonly ILogger<UiUploadService> _logger;

  /// <summary>
  /// Creates a new UI upload service.
  /// </summary>
  /// <param name="scopeFactory">The service scope factory used to isolate each uploaded file.</param>
  /// <param name="options">The Sb.Nuget options.</param>
  /// <param name="logger">The logger.</param>
  public UiUploadService(
    IServiceScopeFactory scopeFactory,
    IOptionsSnapshot<SbNugetOptions> options,
    ILogger<UiUploadService> logger)
  {
    ArgumentNullException.ThrowIfNull(scopeFactory);
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(logger);

    _scopeFactory = scopeFactory;
    _options = options;
    _logger = logger;
  }

  /// <summary>
  /// Uploads multiple package and symbol files.
  /// Package files are always processed before symbol files so symbols can find their package.
  /// </summary>
  /// <param name="files">The uploaded files.</param>
  /// <param name="cancellationToken">A token to cancel the operation.</param>
  /// <returns>The per-file results.</returns>
  public async Task<UiUploadResponse> UploadAsync(
    IReadOnlyList<IFormFile> files,
    CancellationToken cancellationToken)
  {
    var results = new UiUploadResultDto[files.Count];

    var packageIndexes = Enumerable
      .Range(0, files.Count)
      .Where(index => IsExtension(files[index].FileName, ".nupkg"))
      .ToList();

    var symbolIndexes = Enumerable
      .Range(0, files.Count)
      .Where(index => IsExtension(files[index].FileName, ".snupkg"))
      .ToList();

    var unknownIndexes = Enumerable
      .Range(0, files.Count)
      .Except(packageIndexes)
      .Except(symbolIndexes)
      .ToList();

    foreach (var index in unknownIndexes)
    {
      results[index] = Failure(
        files[index].FileName,
        "unknown",
        StatusCodes.Status400BadRequest,
        "Only .nupkg and .snupkg files are supported.");
    }

    // Index one file at a time. Each file gets its own scope so package and symbol
    // indexing never share a DbContext with another file in the same batch.
    foreach (var index in packageIndexes)
    {
      results[index] = await IndexFileAsync(files[index], "package", cancellationToken);
    }

    // Symbol indexing requires the corresponding package to exist, so this must run after packages.
    foreach (var index in symbolIndexes)
    {
      results[index] = await IndexFileAsync(files[index], "symbol", cancellationToken);
    }

    return new UiUploadResponse
    {
      Results = results,
    };
  }

  private async Task<UiUploadResultDto> IndexFileAsync(
    IFormFile file,
    string kind,
    CancellationToken cancellationToken)
  {
    var maxSize = (long)_options.Value.MaxPackageSizeGiB * 1024 * 1024 * 1024;
    if (file.Length <= 0)
    {
      return Failure(file.FileName, kind, StatusCodes.Status400BadRequest, "The file is empty.");
    }

    if (file.Length > maxSize)
    {
      return Failure(
        file.FileName,
        kind,
        StatusCodes.Status413PayloadTooLarge,
        $"The file exceeds the {_options.Value.MaxPackageSizeGiB} GiB limit.");
    }

    try
    {
      await using var stream = await CopyToTemporaryFileAsync(file, cancellationToken);
      var (packageId, packageVersion) = ReadPackageMetadata(stream);

      if (packageId == null || packageVersion == null)
      {
        return Failure(
          file.FileName,
          kind,
          StatusCodes.Status400BadRequest,
          "The uploaded file is not a valid NuGet package.");
      }

      stream.Position = 0;

      await using var scope = _scopeFactory.CreateAsyncScope();

      if (kind == "symbol")
      {
        var symbols = scope.ServiceProvider.GetRequiredService<ISymbolIndexingService>();
        var result = await symbols.IndexAsync(stream, cancellationToken);
        return MapSymbolResult(file.FileName, packageId, packageVersion, result);
      }

      var packages = scope.ServiceProvider.GetRequiredService<IPackageIndexingService>();
      var packageResult = await packages.IndexAsync(stream, cancellationToken);
      return MapPackageResult(file.FileName, packageId, packageVersion, packageResult);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      throw;
    }
    catch (Exception exception)
    {
      _logger.LogError(
        exception,
        "Failed to upload UI file {FileName}",
        file.FileName);

      return Failure(
        file.FileName,
        kind,
        StatusCodes.Status500InternalServerError,
        "The file could not be uploaded.");
    }
  }

  private static (string Id, string Version) ReadPackageMetadata(FileStream stream)
  {
    try
    {
      using var reader = new PackageArchiveReader(stream, leaveStreamOpen: true);
      var id = reader.NuspecReader.GetId();
      var version = reader.NuspecReader.GetVersion()?.ToNormalizedString();

      stream.Position = 0;

      return (id, version);
    }
    catch
    {
      stream.Position = 0;
      return (null, null);
    }
  }

  private static async Task<FileStream> CopyToTemporaryFileAsync(
    IFormFile file,
    CancellationToken cancellationToken)
  {
    var path = Path.Combine(
      Path.GetTempPath(),
      $"sbnuget-upload-{Guid.NewGuid():N}");

    var stream = new FileStream(
      path,
      FileMode.CreateNew,
      FileAccess.ReadWrite,
      FileShare.None,
      81920,
      FileOptions.Asynchronous | FileOptions.DeleteOnClose);

    try
    {
      await file.CopyToAsync(stream, cancellationToken);
      stream.Position = 0;

      return stream;
    }
    catch
    {
      await stream.DisposeAsync();
      throw;
    }
  }

  private static UiUploadResultDto MapPackageResult(
    string fileName,
    string packageId,
    string packageVersion,
    PackageIndexingResult result)
  {
    return result switch
    {
      PackageIndexingResult.Success => Success(
        fileName,
        "package",
        packageId,
        packageVersion,
        "Package uploaded successfully."),
      PackageIndexingResult.PackageAlreadyExists => Failure(
        fileName,
        "package",
        StatusCodes.Status409Conflict,
        "The package already exists.",
        packageId,
        packageVersion),
      PackageIndexingResult.InvalidPackage => Failure(
        fileName,
        "package",
        StatusCodes.Status400BadRequest,
        "The package is invalid.",
        packageId,
        packageVersion),
      _ => Failure(
        fileName,
        "package",
        StatusCodes.Status500InternalServerError,
        "Unknown package indexing result.",
        packageId,
        packageVersion),
    };
  }

  private static UiUploadResultDto MapSymbolResult(
    string fileName,
    string packageId,
    string packageVersion,
    SymbolIndexingResult result)
  {
    return result switch
    {
      SymbolIndexingResult.Success => Success(
        fileName,
        "symbol",
        packageId,
        packageVersion,
        "Symbol package uploaded successfully."),
      SymbolIndexingResult.PackageNotFound => Failure(
        fileName,
        "symbol",
        StatusCodes.Status404NotFound,
        "The corresponding package must be uploaded first.",
        packageId,
        packageVersion),
      SymbolIndexingResult.InvalidSymbolPackage => Failure(
        fileName,
        "symbol",
        StatusCodes.Status400BadRequest,
        "The symbol package is invalid.",
        packageId,
        packageVersion),
      _ => Failure(
        fileName,
        "symbol",
        StatusCodes.Status500InternalServerError,
        "Unknown symbol indexing result.",
        packageId,
        packageVersion),
    };
  }

  private static bool IsExtension(string fileName, string extension)
  {
    return string.Equals(
      Path.GetExtension(fileName),
      extension,
      StringComparison.OrdinalIgnoreCase);
  }

  private static UiUploadResultDto Success(
    string fileName,
    string kind,
    string packageId,
    string packageVersion,
    string message)
  {
    return new UiUploadResultDto
    {
      FileName = fileName,
      Kind = kind,
      Success = true,
      StatusCode = StatusCodes.Status201Created,
      PackageId = packageId,
      Version = packageVersion,
      Message = message,
    };
  }

  private static UiUploadResultDto Failure(
    string fileName,
    string kind,
    int statusCode,
    string message,
    string packageId = null,
    string packageVersion = null)
  {
    return new UiUploadResultDto
    {
      FileName = fileName,
      Kind = kind,
      Success = false,
      StatusCode = statusCode,
      PackageId = packageId,
      Version = packageVersion,
      Message = message,
    };
  }
}
