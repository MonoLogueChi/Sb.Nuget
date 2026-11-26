using System;
using System.Linq;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Sb.Nuget.Core;

/// <summary>
/// An Entity Framework Core value comparer for <see cref="string"/> arrays stored as JSON.
/// </summary>
public class StringArrayComparer : ValueComparer<string[]>
{
    /// <summary>
    /// The shared comparer instance.
    /// </summary>
    public static readonly StringArrayComparer Instance = new StringArrayComparer();

    /// <summary>
    /// Creates a new comparer for <see cref="string"/> arrays.
    /// </summary>
    public StringArrayComparer()
        : base(
            (c1, c2) => c1.SequenceEqual(c2),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToArray())
    
    {
    }
}
