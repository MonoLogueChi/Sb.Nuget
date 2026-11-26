using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Sb.Nuget.Core;

/// <summary>
/// Configures the health check endpoint.
/// </summary>
public class HealthCheckOptions : IValidatableObject
{
    /// <summary>
    /// The path at which the health check is exposed.
    /// </summary>
    [Required]
    public string Path { get; set; }

    /// <summary>
    /// What the overall status property is called in the health check response. Default is "Status".
    /// </summary>
    public string StatusPropertyName { get; set; } = "Status";

    /// <summary>
    /// Validates that the health check path starts with a forward slash.
    /// </summary>
    /// <param name="validationContext">The context information about the validation operation.</param>
    /// <returns>The validation errors, if any.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrEmpty(Path))
        {
            yield break;
        }

        if (!Path.StartsWith('/'))
        {
            yield return new ValidationResult(
                $"The {nameof(Path)} needs to start with a /",
                new[] { nameof(Path) });
        }
    }
}
