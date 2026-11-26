using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NuGet.Versioning;

namespace Sb.Nuget.Core;

/// <summary>
/// The client used when there are no upstream package sources.
/// </summary>
public class DisabledUpstreamClient : IUpstreamClient
{
  private readonly IReadOnlyList<NuGetVersion> _emptyVersionList = new List<NuGetVersion>();
  private readonly IReadOnlyList<Package> _emptyPackageList = new List<Package>();

  /// <inheritdoc/>
  public Task<IReadOnlyList<NuGetVersion>> ListPackageVersionsAsync(string id, CancellationToken cancellationToken)
  {
    return Task.FromResult(_emptyVersionList);
  }

  /// <inheritdoc/>
  public Task<IReadOnlyList<Package>> ListPackagesAsync(string id, CancellationToken cancellationToken)
  {
    return Task.FromResult(_emptyPackageList);
  }

  /// <inheritdoc/>
  public Task<Stream> DownloadPackageOrNullAsync(
    string id,
    NuGetVersion version,
    CancellationToken cancellationToken)
  {
    return Task.FromResult<Stream>(null);
  }

  /// <inheritdoc/>
  public string GetServiceIndexUrl()
  {
    return null;
  }
}
