using System.Collections.Generic;

namespace Sb.Nuget.Pages;

internal static class PaginationItems
{
  public static IReadOnlyList<int?> Build(int page, int pageCount)
  {
    var items = new List<int?>();

    if (pageCount <= 7)
    {
      for (var i = 1; i <= pageCount; i++)
      {
        items.Add(i);
      }

      return items;
    }

    items.Add(1);
    var start = System.Math.Max(2, page - 1);
    var end = System.Math.Min(pageCount - 1, page + 1);

    if (start > 2)
    {
      items.Add(null);
    }

    for (var i = start; i <= end; i++)
    {
      items.Add(i);
    }

    if (end < pageCount - 1)
    {
      items.Add(null);
    }

    items.Add(pageCount);
    return items;
  }
}
