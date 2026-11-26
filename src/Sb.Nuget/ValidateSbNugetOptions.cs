using System;
using System.Collections.Generic;
using Sb.Nuget.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Sb.Nuget;

/// <summary>
/// Sb.Nuget's options configuration, specific to the default Sb.Nuget application.
/// Don't use this if you are embedding Sb.Nuget into your own custom ASP.NET Core application.
/// </summary>
public class ValidateSbNugetOptions
    : IValidateOptions<SbNugetOptions>
{
    private static readonly HashSet<string> ValidDatabaseTypes
        = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Sqlite",
        };

    private static readonly HashSet<string> ValidStorageTypes
        = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Filesystem",
            "Null"
        };

    private static readonly HashSet<string> ValidSearchTypes
        = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Database",
            "Null",
        };

    /// <summary>
    /// Validates the Sb.Nuget options used by the default application.
    /// </summary>
    /// <param name="name">The name of the options instance being validated.</param>
    /// <param name="options">The options to validate.</param>
    /// <returns>The result of the validation.</returns>
    public ValidateOptionsResult Validate(string name, SbNugetOptions options)
    {
        var failures = new List<string>();

        if (options.Database == null) failures.Add($"The '{nameof(SbNugetOptions.Database)}' config is required");
        if (options.Mirror == null) failures.Add($"The '{nameof(SbNugetOptions.Mirror)}' config is required");
        if (options.Search == null) failures.Add($"The '{nameof(SbNugetOptions.Search)}' config is required");
        if (options.Storage == null) failures.Add($"The '{nameof(SbNugetOptions.Storage)}' config is required");

        if (!ValidDatabaseTypes.Contains(options.Database?.Type))
        {
            failures.Add(
                $"The '{nameof(SbNugetOptions.Database)}:{nameof(DatabaseOptions.Type)}' config is invalid. " +
                $"Allowed values: {string.Join(", ", ValidDatabaseTypes)}");
        }

        if (!ValidStorageTypes.Contains(options.Storage?.Type))
        {
            failures.Add(
                $"The '{nameof(SbNugetOptions.Storage)}:{nameof(StorageOptions.Type)}' config is invalid. " +
                $"Allowed values: {string.Join(", ", ValidStorageTypes)}");
        }

        if (!ValidSearchTypes.Contains(options.Search?.Type))
        {
            failures.Add(
                $"The '{nameof(SbNugetOptions.Search)}:{nameof(SearchOptions.Type)}' config is invalid. " +
                $"Allowed values: {string.Join(", ", ValidSearchTypes)}");
        }

        if (failures.Count != 0) return ValidateOptionsResult.Fail(failures);

        return ValidateOptionsResult.Success;
    }
}
