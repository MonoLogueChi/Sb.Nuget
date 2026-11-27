using System;
using System.IO;
using System.Threading.Tasks;
using Sb.Nuget.Core;
using Sb.Nuget.Logging;
using Sb.Nuget.Web;
using McMaster.Extensions.CommandLineUtils;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ZLogger;
using ZLogger.Providers;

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
    ConfigureTemporaryDirectory();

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

        var consoleEnabled = context.Configuration.GetValue<bool?>(
          "Logging:Console:Enabled")
          ?? context.HostingEnvironment.IsDevelopment();

        if (consoleEnabled)
        {
          logging.AddZLoggerConsole(options => ConfigureZLogger(options));
        }

        var fileOptions = context.Configuration
          .GetSection("Logging:File")
          .Get<FileLoggingOptions>();

        if (fileOptions is not { Enabled: true })
        {
          return;
        }

        var logDirectory = fileOptions.ResolvePath(
          context.HostingEnvironment.ContentRootPath);
        Directory.CreateDirectory(logDirectory);

        var rollingInterval = Enum.TryParse<RollingInterval>(
          fileOptions.RollingInterval,
          ignoreCase: true,
          out var parsedInterval)
          ? parsedInterval
          : RollingInterval.Day;
        var rollingSizeKb = Math.Max(1, fileOptions.MaxFileSizeMB) * 1024;

        logging.AddZLoggerRollingFile(options =>
        {
          options.FilePathSelector = (timestamp, sequence) =>
            Path.Combine(
              logDirectory,
              $"{timestamp.ToLocalTime():yyyy-MM}_{sequence:000}.log");
          options.RollingInterval = rollingInterval;
          options.RollingSizeKB = rollingSizeKb;
          ConfigureZLogger(options);
        });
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

  private static void ConfigureZLogger(ZLoggerOptions options)
  {
    options.IncludeScopes = true;
    options.UsePlainTextFormatter(formatter =>
    {
      formatter.SetPrefixFormatter(
        $"{0:local-datetime} [{1:short}] ",
        (in MessageTemplate template, in LogInfo info) =>
          template.Format(info.Timestamp, info.LogLevel));
    });
  }

  private static void ConfigureTemporaryDirectory()
  {
    var candidates = new[]
    {
      Path.Combine(Directory.GetCurrentDirectory(), "Data", ".tmp"),
      Path.Combine(AppContext.BaseDirectory, "Data", ".tmp"),
    };

    foreach (var candidate in candidates)
    {
      try
      {
        Directory.CreateDirectory(candidate);

        Environment.SetEnvironmentVariable("TMP", candidate);
        Environment.SetEnvironmentVariable("TEMP", candidate);
        Environment.SetEnvironmentVariable("TMPDIR", candidate);
        return;
      }
      catch (Exception exception)
      {
        Console.Error.WriteLine(
          $"Could not use temporary directory '{candidate}': {exception.Message}");
      }
    }
  }
}
