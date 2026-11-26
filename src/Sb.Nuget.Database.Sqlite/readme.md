# Sb.Nuget's SQLite Database Provider

This project contains Sb.Nuget's SQLite database provider.

## Migrations

Check for pending changes with:
```
dotnet ef migrations has-pending-model-changes --context SqliteContext --startup-project ..\Sb.Nuget\Sb.Nuget.csproj
```

Add a migration with:

```
dotnet ef migrations add MigrationName --context SqliteContext --output-dir Migrations --startup-project ..\Sb.Nuget\Sb.Nuget.csproj
```

Apply the migration to your database with:

```
dotnet ef database update --context SqliteContext
```
