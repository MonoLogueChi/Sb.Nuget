using System;

namespace Sb.Nuget.Core;

/// <summary>
/// A wrapper that allows for unit tests related to system time.
/// </summary>
public class SystemTime
{
    /// <summary>
    /// Gets the current UTC time.
    /// </summary>
    public virtual DateTime UtcNow => DateTime.UtcNow;
}
