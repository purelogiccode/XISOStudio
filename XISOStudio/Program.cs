using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Serilog;
using XISOStudio.Services;

namespace XISOStudio;

/// <summary>Application entry point and Avalonia bootstrap.</summary>
internal static class Program
{
    /// <summary>Configures logging and starts the Avalonia desktop application.</summary>
    /// <param name="args">Command-line arguments passed to the application.</param>
    [STAThread]
    public static void Main(string[] args)
    {
        // The detached update helper reuses the application executable with this switch; it
        // must run before Avalonia is initialized so no window or UI thread is created. It
        // also gets its own log file so it does not contend with the still-running parent.
        if (UpdateApplier.TryGetManifestPath(args, out var manifestPath))
        {
            try
            {
                App.ConfigureHelperLogging();
            }
            catch
            {
                // Logging setup must never prevent the detached update helper from running.
            }

            Environment.ExitCode = UpdateApplier.Run(manifestPath);
            try
            {
                Log.CloseAndFlush();
            }
            catch
            {
                // Flushing logs is best-effort during helper exit.
            }

            return;
        }

        // Configure logging before Avalonia initializes its platform subsystems so
        // framework diagnostics emitted during startup are captured as well.
        try
        {
            App.ConfigureLogging();
        }
        catch
        {
            // Startup continues with the fallback logger configured by App.ConfigureLogging.
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Builds the Avalonia application with platform detection.</summary>
    /// <returns>The configured application builder.</returns>
    // Avalonia's XAML previewer locates this exact public static method by reflection,
    // so it must stay public even though Main is the only in-repo caller.
    [SuppressMessage("ReSharper", "MemberCanBePrivate.Global",
        Justification = "Avalonia's XAML previewer locates BuildAvaloniaApp by reflection.")]
    public static AppBuilder BuildAvaloniaApp()
    {
        // Avalonia's own diagnostics are routed to Serilog by AvaloniaSerilogSink,
        // configured in the App constructor, instead of the Trace-based default.
        return AppBuilder.Configure<App>()
            .UsePlatformDetect();
    }
}