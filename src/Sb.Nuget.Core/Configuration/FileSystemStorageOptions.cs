using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;

namespace Sb.Nuget.Core;

/// <summary>
/// Configures the local filesystem used to store packages' content.
/// </summary>
public class FileSystemStorageOptions : IValidatableObject
{
    /// <summary>
    /// The path at which content will be stored. Defaults to the same path
    /// as the main Sb.Nuget executable. This path will be created if it does not
    /// exist at startup. Packages will be stored in a subfolder named "packages".
    /// </summary>
    public string Path { get; set; }

    /// <summary>
    /// Validates the options and normalizes an empty <see cref="Path"/> to the
    /// current working directory.
    /// </summary>
    /// <param name="validationContext">The context information about the validation operation.</param>
    /// <returns>The validation errors, if any.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Convert an empty storage path to the current working directory.
        if (string.IsNullOrEmpty(Path))
        {
            Path = Directory.GetCurrentDirectory();
        }

        return Enumerable.Empty<ValidationResult>();
    }
}
