using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Sb.Nuget.Core;

/// <summary>
/// Configures mirroring of an upstream package source.
/// </summary>
public class MirrorOptions : IValidatableObject
{
    /// <summary>
    /// If true, packages that aren't found locally will be indexed
    /// using the upstream source.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// The v3 index that will be mirrored.
    /// </summary>
    public Uri PackageSource { get; set; }

    /// <summary>
    /// Whether or not the package source is a v2 package source feed.
    /// </summary>
    public bool Legacy { get; set; }

    /// <summary>
    /// The maximum supported package download timeout, in seconds.
    /// </summary>
    public const int MaxPackageDownloadTimeoutSeconds = 2_147_483;

    /// <summary>
    /// The time before a download from the package source times out.
    /// A value of zero means the download does not time out.
    /// </summary>
    [Range(0, MaxPackageDownloadTimeoutSeconds)]
    public int PackageDownloadTimeoutSeconds { get; set; } = 600;

    /// <summary>
    /// The authentication used when accessing the upstream package source.
    /// </summary>
    public MirrorAuthenticationOptions Authentication { get; set; }

    /// <summary>
    /// Validates the mirroring options when mirroring is enabled.
    /// </summary>
    /// <param name="validationContext">The context information about the validation operation.</param>
    /// <returns>The validation errors, if any.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enabled)
        {
            yield break;
        }

        if (PackageSource == null)
        {
            yield return new ValidationResult(
                $"The {nameof(PackageSource)} configuration is required if mirroring is enabled",
                [nameof(PackageSource)]);
        }

        if (Authentication != null)
        {
            if (Legacy && Authentication.Type is not (MirrorAuthenticationType.None or MirrorAuthenticationType.Basic))
            {
                yield return new ValidationResult(
                    "Legacy v2 feeds only support basic authentication",
                    [nameof(Legacy), nameof(Authentication)]);
            }

            switch (Authentication.Type)
            {
                case MirrorAuthenticationType.Basic:
                    if (string.IsNullOrEmpty(Authentication.Username))
                    {
                        yield return new ValidationResult(
                            $"The {nameof(Authentication.Username)} configuration is required for basic authentication",
                            [nameof(Authentication.Username)]);
                    }

                    if (string.IsNullOrEmpty(Authentication.Password))
                    {
                        yield return new ValidationResult(
                            $"The {nameof(Authentication.Password)} configuration is required for basic authentication",
                            [nameof(Authentication.Password)]);
                    }
                    break;

                case MirrorAuthenticationType.Bearer:
                    if (string.IsNullOrEmpty(Authentication.Token))
                    {
                        yield return new ValidationResult(
                            $"The {nameof(Authentication.Token)} configuration is required for bearer authentication",
                            [nameof(Authentication.Token)]);
                    }
                    break;

                case MirrorAuthenticationType.Custom:
                    if (Authentication.CustomHeaders == null)
                    {
                        yield return new ValidationResult(
                            $"The {nameof(Authentication.CustomHeaders)} configuration is required for custom authentication",
                            [nameof(Authentication.CustomHeaders)]);
                        break;
                    }

                    if (Authentication.CustomHeaders.Count == 0)
                    {
                        yield return new ValidationResult(
                            $"The {nameof(Authentication.CustomHeaders)} configuration has no headers defined." +
                            $" Use \"{nameof(Authentication.Type)}\": \"{nameof(MirrorAuthenticationType.None)}\" instead if you intend you use no authentication.",
                            [nameof(Authentication.CustomHeaders)]);
                    }
                    break;
            }
        }
    }
}
