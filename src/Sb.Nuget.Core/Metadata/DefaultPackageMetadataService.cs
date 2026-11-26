using System;
using System.Threading;
using System.Threading.Tasks;
using Sb.Nuget.Protocol.Models;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

/// <inheritdoc/>
public class DefaultPackageMetadataService : IPackageMetadataService
{
  private readonly IPackageService _packages;
  private readonly RegistrationBuilder _builder;

  /// <summary>
  /// Initialize a new instance of the <see cref="DefaultPackageMetadataService"/> class.
  /// </summary>
  /// <param name="packages">The package service used to look up packages.</param>
  /// <param name="builder">The registration builder.</param>
  public DefaultPackageMetadataService(IPackageService packages, RegistrationBuilder builder)
  {
    ArgumentNullException.ThrowIfNull(packages);
    ArgumentNullException.ThrowIfNull(builder);

    _packages = packages;
    _builder = builder;
  }

  /// <inheritdoc/>
  public async Task<SbNugetRegistrationIndexResponse> GetRegistrationIndexOrNullAsync(string packageId, CancellationToken cancellationToken = default)
  {
    var packages = await _packages.FindPackagesAsync(packageId, cancellationToken);
    if (packages.Count == 0)
    {
      return null;
    }

    return _builder.BuildIndex(
      new PackageRegistration(
        packageId,
        packages));
  }

  /// <inheritdoc/>
  public async Task<RegistrationLeafResponse> GetRegistrationLeafOrNullAsync(string id, NuGetVersion version, CancellationToken cancellationToken = default)
  {
    var package = await _packages.FindPackageOrNullAsync(id, version, cancellationToken);
    if (package == null)
    {
      return null;
    }

    return _builder.BuildLeaf(package);
  }
}
