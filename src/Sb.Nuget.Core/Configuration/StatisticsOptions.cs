using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Sb.Nuget.Core;

/// <summary>
/// Configures the statistics page.
/// </summary>
public class StatisticsOptions : IValidatableObject
{
    /// <summary>
    /// Whether the statistics page is enabled. Defaults to <c>true</c>.
    /// </summary>
    public bool EnableStatisticsPage { get; set; } = true;

    /// <summary>
    /// Whether the services configured for this instance are listed on the statistics page.
    /// </summary>
    public bool ListConfiguredServices { get; set; } = false;

    /// <summary>
    /// Validates the statistics options.
    /// </summary>
    /// <param name="validationContext">The context information about the validation operation.</param>
    /// <returns>The validation errors, if any.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        yield break;
    }
}
