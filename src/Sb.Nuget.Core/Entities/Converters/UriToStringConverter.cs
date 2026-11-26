using System;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Sb.Nuget.Core;

/// <summary>
/// An Entity Framework Core value converter that stores <see cref="Uri"/> values as strings.
/// </summary>
public class UriToStringConverter : ValueConverter<Uri, string>
{
    /// <summary>
    /// The shared converter instance.
    /// </summary>
    public static readonly UriToStringConverter Instance = new UriToStringConverter();

    /// <summary>
    /// Creates a new converter between <see cref="Uri"/> values and strings.
    /// </summary>
    public UriToStringConverter()
        : base(
            v => v.AbsoluteUri,
            v => new Uri(v))
    
    {
    }
}
