using System;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Sb.Nuget.Core;

/// <summary>
/// Validates Sb.Nuget's options, used at startup.
/// </summary>
public class ValidateStartupOptions
{
    private readonly IOptions<SbNugetOptions> _root;
    private readonly IOptions<DatabaseOptions> _database;
    private readonly IOptions<StorageOptions> _storage;
    private readonly IOptions<MirrorOptions> _mirror;
    private readonly IOptions<HealthCheckOptions> _healthCheck;
    private readonly IOptions<StatisticsOptions> _statistics;
    private readonly ILogger<ValidateStartupOptions> _logger;

    /// <summary>
    /// Creates a new startup options validator.
    /// </summary>
    /// <param name="root">The top-level Sb.Nuget options.</param>
    /// <param name="database">The database options.</param>
    /// <param name="storage">The storage options.</param>
    /// <param name="mirror">The mirroring options.</param>
    /// <param name="healthCheck">The health check options.</param>
    /// <param name="statistics">The statistics options.</param>
    /// <param name="logger">The logger used to report validation failures.</param>
    public ValidateStartupOptions(
        IOptions<SbNugetOptions> root,
        IOptions<DatabaseOptions> database,
        IOptions<StorageOptions> storage,
        IOptions<MirrorOptions> mirror,
        IOptions<HealthCheckOptions> healthCheck,
        IOptions<StatisticsOptions> statistics,
        ILogger<ValidateStartupOptions> logger)
    {
        _root = root ?? throw new ArgumentNullException(nameof(root));
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _mirror = mirror ?? throw new ArgumentNullException(nameof(mirror));
        _healthCheck = healthCheck ?? throw new ArgumentNullException(nameof(healthCheck));
        _statistics = statistics ?? throw new ArgumentNullException(nameof(statistics));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Forces all configured options to be validated.
    /// </summary>
    /// <returns><c>true</c> if the configuration is valid; otherwise, <c>false</c>.</returns>
    public bool Validate()
    {
        try
        {
            // Access each option to force validations to run.
            // Invalid options will trigger an "OptionsValidationException" exception.
            _ = _root.Value;
            _ = _database.Value;
            _ = _storage.Value;
            _ = _mirror.Value;
            _ = _healthCheck.Value;
            _ = _statistics.Value;

            return true;
        }
        catch (OptionsValidationException e)
        {
            foreach (var failure in e.Failures)
            {
                _logger.LogError("{OptionsFailure}", failure);
            }

            _logger.LogError(e, "Sb.Nuget configuration is invalid.");
            return false;
        }
    }
}
