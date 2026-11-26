using System;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Newtonsoft.Json;

namespace Sb.Nuget.Core;

/// <summary>
/// An Entity Framework Core value converter that stores <see cref="string"/> arrays as JSON.
/// </summary>
public class StringArrayToJsonConverter : ValueConverter<string[], string>
{
    /// <summary>
    /// The shared converter instance.
    /// </summary>
    public static readonly StringArrayToJsonConverter Instance = new StringArrayToJsonConverter();

    /// <summary>
    /// Creates a new converter between <see cref="string"/> arrays and JSON strings.
    /// </summary>
    public StringArrayToJsonConverter()
        : base(
            v => JsonConvert.SerializeObject(v),
            v => (!string.IsNullOrEmpty(v)) ? JsonConvert.DeserializeObject<string[]>(v) : Array.Empty<string>())
    
    {
    }
}
