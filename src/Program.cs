using System.Reflection;
using Adw;
using Microsoft.Extensions.Logging;
using NearShare;

Logging = LoggerFactory.Create(builder =>
{
    builder.ClearProviders();
    builder.AddConsole();

    builder.SetMinimumLevel(LogLevel.Information);
});

App = Adw.Application.New("de.shortdev.nearshare", Gio.ApplicationFlags.FlagsNone);
App.Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString();
App.OnActivate += (app, args) =>
{
    StyleManager.GetDefault().ColorScheme = ColorScheme.PreferDark;

    var window = MainWindow.NewWithProperties([]);
    App.AddWindow(window);
    window.Present();
};

return App.RunWithSynchronizationContext(args);

partial class Program
{
    public static Adw.Application App
    {
        get => field ?? throw new InvalidOperationException("Application is not initialized yet");
        private set;
    }

    public static ILoggerFactory Logging
    {
        get => field ?? throw new InvalidOperationException("Application is not initialized yet");
        private set;
    }
}