using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sb.Nuget.Core.Configuration;

/// <summary>
/// An API key that can be used to authenticate package operations.
/// </summary>
public class ApiKey
{
    /// <summary>
    /// The API key's value.
    /// </summary>
    public string Key { get; set; }
}
