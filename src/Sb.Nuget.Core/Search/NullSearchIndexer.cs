using System.Threading;
using System.Threading.Tasks;

namespace Sb.Nuget.Core;

/// <summary>
/// A no-op indexer, used when search does not need to index packages.
/// </summary>
public class NullSearchIndexer : ISearchIndexer
{
  /// <inheritdoc/>
  public Task IndexAsync(Package package, CancellationToken cancellationToken = default)
  {
    return Task.CompletedTask;
  }
}
