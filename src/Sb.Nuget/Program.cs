using System;
using System.Threading.Tasks;
using Sb.Nuget.Core;
using Sb.Nuget.Web;
using McMaster.Extensions.CommandLineUtils;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Sb.Nuget;

/// <summary>
/// The entry point for the Sb.Nuget server.
/// </summary>
public class Program
{
  /// <summary>
  /// Runs the Sb.Nuget server or one of its command line commands.
  /// </summary>
  /// <param name="args">The command line arguments.</param>
  /// <returns>A task that completes when the server stops or the command finishes.</returns>
  public static async Task Main(string[] args)
  {
    var host = CreateHostBuilder(args).Build();
    if (!host.ValidateStartupOptions())
    {
      Environment.ExitCode = 1;
      return;
    }

    var app = new CommandLineApplication
    {
      Name = "sbnuget",
      Description = "A light-weight NuGet service",
    };

    app.HelpOption(inherited: true);

    app.Command("import", import =>
    {
      import.Command("downloads", downloads =>
      {
        downloads.OnExecuteAsync(async cancellationToken =>
        {
          using var scope = host.Services.CreateScope();
          var importer = scope.ServiceProvider.GetRequiredService<DownloadsImporter>();

          await importer.ImportAsync(cancellationToken);
        });
      });
    });

    app.Option("--urls", "The URLs that Sb.Nuget should bind to.", CommandOptionType.SingleValue);

    app.OnExecuteAsync(async cancellationToken =>
    {
      await host.RunMigrationsAsync(cancellationToken);
      await host.RunAsync(cancellationToken);
    });

    await app.ExecuteAsync(args);
  }

  /// <summary>
  /// Creates the host builder used to run the Sb.Nuget server.
  /// </summary>
  /// <param name="args">The command line arguments.</param>
  /// <returns>The configured host builder.</returns>
  public static IHostBuilder CreateHostBuilder(string[] args)
  {
    return Host
      .CreateDefaultBuilder(args)
      .ConfigureAppConfiguration((ctx, config) =>
      {
        var root = Environment.GetEnvironmentVariable("SBNUGET_CONFIG_ROOT");

        if (!string.IsNullOrEmpty(root))
        {
          config.SetBasePath(root);
        }

        // Optionally load secrets from files in the conventional path
        config.AddKeyPerFile("/run/secrets", optional: true);
      })
      .ConfigureLogging((context, logging) =>
      {
        // Avoid the Windows EventLog provider: it requires elevated permissions
        // to create its source, which breaks single-file deployments for normal users.
        logging.ClearProviders();
        logging.AddConfiguration(context.Configuration.GetSection("Logging"));
        logging.AddConsole();
      })
      .ConfigureWebHostDefaults(web =>
      {
        web.ConfigureKestrel(options =>
        {
          // Remove the upload limit from Kestrel. If needed, an upload limit can
          // be enforced by a reverse proxy server, like IIS.
          options.Limits.MaxRequestBodySize = null;
        });

        web.UseStartup<Startup>();
      });
  }
}
