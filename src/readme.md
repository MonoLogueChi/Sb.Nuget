# Sb.Nuget Source Code

These folders contain the core components of Sb.Nuget:

* `Sb.Nuget` - The app's entry point that glues everything together.
* `Sb.Nuget.Core` - Sb.Nuget's core logic and services.
* `Sb.Nuget.Web` - The [NuGet server APIs](https://docs.microsoft.com/en-us/nuget/api/overview) and web UI.
* `Sb.Nuget.Protocol` - Libraries to interact with [NuGet servers' APIs](https://docs.microsoft.com/en-us/nuget/api/overview).

The SQLite database provider lives in:

* `Sb.Nuget.Database.Sqlite` - Sb.Nuget's SQLite database provider.

Sb.Nuget stores package content on the local filesystem.
