using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

/// <summary>
/// Reads package download counts from NuGet's <c>downloads.v1.json</c> file.
/// </summary>
/// <remarks>See: <see href="https://github.com/NuGet/NuGet.Services.Metadata/blob/master/src/NuGet.Indexing/Downloads.cs"/></remarks>
public class PackageDownloadsJsonSource : IPackageDownloadsSource
{
  /// <summary>
  /// The URL of NuGet's <c>downloads.v1.json</c> file.
  /// </summary>
  public const string PackageDownloadsV1Url = "https://nugetprod0.blob.core.windows.net/ng-search-data/downloads.v1.json";

  private readonly HttpClient _httpClient;
  private readonly ILogger<PackageDownloadsJsonSource> _logger;

  /// <summary>
  /// Initialize a new instance of the <see cref="PackageDownloadsJsonSource"/> class.
  /// </summary>
  /// <param name="httpClient">The HTTP client used to download the downloads file.</param>
  /// <param name="logger">The logger.</param>
  public PackageDownloadsJsonSource(HttpClient httpClient, ILogger<PackageDownloadsJsonSource> logger)
  {
    ArgumentNullException.ThrowIfNull(httpClient);
    ArgumentNullException.ThrowIfNull(logger);

    _httpClient = httpClient;
    _logger = logger;
  }

  /// <inheritdoc/>
  public async Task<Dictionary<string, Dictionary<string, long>>> GetPackageDownloadsAsync()
  {
    _logger.LogInformation("Fetching package downloads...");

    var results = new Dictionary<string, Dictionary<string, long>>();

    using var downloadsStream = await GetDownloadsStreamAsync();
    using var downloadStreamReader = new StreamReader(downloadsStream);
    using var jsonReader = new JsonTextReader(downloadStreamReader);
    _logger.LogInformation("Parsing package downloads...");

    jsonReader.Read();

    while (jsonReader.Read())
    {
      try
      {
        if (jsonReader.TokenType == JsonToken.StartArray)
        {
          // TODO: This line reads the entire document into memory...
          var record = JToken.ReadFrom(jsonReader);
          var id = string.Intern(record[0].ToString().ToLowerInvariant());

          // The second entry in each record should be an array of versions, if not move on to next entry.
          // This is a check to safe guard against invalid entries.
          if (record.Count() == 2 && record[1].Type != JTokenType.Array)
          {
            continue;
          }

          if (!results.TryGetValue(id, out var value))
          {
            value = new Dictionary<string, long>();
            results.Add(id, value);
          }

          foreach (var token in record)
          {
            if (token != null && token.Count() == 2)
            {
              var version = string.Intern(NuGetVersion.Parse(token[0].ToString()).ToNormalizedString().ToLowerInvariant());
              var downloads = token[1].ToObject<long>();
              value[version] = downloads;
            }
          }
        }
      }
      catch (JsonReaderException e)
      {
        _logger.LogError(e, "Invalid entry in downloads.v1.json");
      }
    }

    _logger.LogInformation("Parsed package downloads");

    return results;
  }

  private async Task<FileStream> GetDownloadsStreamAsync()
  {
    _logger.LogInformation("Downloading downloads.v1.json...");

    var fileStream = new FileStream(
      Path.GetTempFileName(),
      FileMode.Create,
      FileAccess.ReadWrite,
      FileShare.None,
      bufferSize: 4096,
      options: FileOptions.DeleteOnClose);
    try
    {
      using var response = await _httpClient.GetAsync(PackageDownloadsV1Url, HttpCompletionOption.ResponseHeadersRead);

      response.EnsureSuccessStatusCode();

      using (var networkStream = await response.Content.ReadAsStreamAsync())
      {
        await networkStream.CopyToAsync(fileStream);
      }

      fileStream.Seek(0, SeekOrigin.Begin);

      _logger.LogInformation("Downloaded downloads.v1.json");

      return fileStream;
    }
    catch
    {
      fileStream.Dispose();
      throw;
    }
  }
}
