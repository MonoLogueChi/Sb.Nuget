using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Sb.Nuget.Protocol.Catalog;

/// <summary>
/// A cursor implementation which stores the cursor in local file.<br/>
/// The cursor value is written to the file as a JSON object.
/// </summary>
/// <remarks>Based off: <see href="https://github.com/NuGet/NuGet.Services.Metadata/blob/3a468fe534a03dcced897eb5992209fdd3c4b6c9/src/NuGet.Protocol.Catalog/FileCursor.cs"/></remarks>
public class FileCursor : ICursor
{
    private readonly string _path;
    private readonly ILogger<FileCursor> _logger;

    /// <summary>
    /// Create a new file cursor.
    /// </summary>
    /// <param name="path">The path of the file that stores the cursor value.</param>
    /// <param name="logger">The logger used for telemetry.</param>
    public FileCursor(string path, ILogger<FileCursor> logger)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(logger);

        _path = path;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<DateTimeOffset?> GetAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var file = File.OpenRead(_path);
            var data = await JsonSerializer.DeserializeAsync<Data>(file, options: null, cancellationToken);
            if (data == null)
            {
                return null;
            }

            _logger.LogDebug("Read cursor value {cursor:O} from {path}.", data.Value, _path);
            return data.Value;
        }
        catch (Exception e) when (e is FileNotFoundException || e is JsonException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public Task SetAsync(DateTimeOffset value, CancellationToken cancellationToken)
    {
        var data = new Data { Value = value };
        var jsonString = JsonSerializer.Serialize(data);
        File.WriteAllText(_path, jsonString);
        _logger.LogDebug("Wrote cursor value {cursor:O} to {path}.", data.Value, _path);
        return Task.CompletedTask;
    }

    private class Data
    {
        [JsonPropertyName("value")]
        public DateTimeOffset Value { get; set; }
    }
}
