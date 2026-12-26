using System.IO;
using BusyGarden.Support;
using BusyGarden.Wpf;
using BusyGarden.Wpf.Pages;

namespace LayoutFixer;

/// <summary>Updates, the journal and messages to the developer.</summary>
internal sealed class Services : IDisposable
{
    private readonly Journal journal;
    private readonly UpdateSchedule schedule;

    internal AppInfo App { get; }
    internal RunLog Run { get; }
    internal UpdateChecker Checker { get; }
    internal UpdateDownload Download { get; }
    internal UpdateInstall Install { get; }
    internal Feedback Feedback { get; }

    /// <summary>It has become known whether there is a new version.</summary>
    internal event Action? Checked;

    /// <summary>Whether the user lets it look for a new version by itself.</summary>
    internal Func<bool> Daily { get; set; } = () => true;

    /// <summary>Made before anything else, so that a failure has where to be written.</summary>
    internal Services(bool demo)
    {
        var folder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        App = AppInfo.From(typeof(Services).Assembly, "pocket-iris", "IavnFGV/pocket-iris", "PocketIris", AppFolder.Path, "{6E0B7C52-3F0E-4C57-9B1B-6C7D5A3E4F18}") with
        {
            ReportSettings = Path.Combine(folder, "report-hub.json"),
            InstallRoot = Path.GetDirectoryName(folder) ?? folder,
            ExeName = "LayoutFixer.exe",
        };
        journal = new Journal(App with { DataFolder = AppFolder.Usual });
        Run = new RunLog(journal, demo);
        Checker = new UpdateChecker(App, new TimedNet(Run));
        schedule = new UpdateSchedule(Checker, () => Daily());
        schedule.Checked += Told;
        Download = new UpdateDownload(App, journal, new TimedNet(Run));
        Install = new UpdateInstall(App, journal, demo);
        Feedback = new Feedback(App, journal, new TimedNet(Run));
    }

    internal UpdateSource Source => new(App, Checker) 
    {
        Download = Download, Install = Install, Installing = Gathering.Movie,
        Close = () =>
        {
            Run.Exit("update");
            System.Windows.Application.Current.Shutdown();
            return Task.CompletedTask;
        },
    };

    /// <summary>An error that nobody has caught gets into the journal, and another copy talks to the user.</summary>
    internal void WatchFailures(bool restart)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, _) => Run.Exit("crash"); // First: the common watch may start another copy.
        Crash.Watch(journal, restart ? Crash.Restart : null);
    }

    /// <summary>After a failure, or when the copy that runs does not answer: only the way to a new version and to the developer.</summary>
    internal int Rescue(bool hung)
    {
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnMainWindowClose };
        Speech.Load(typeof(Services).Assembly);
        Theme.Attach(app, "iris");
        return app.Run(new RescueWindow(Speech.Text("iris.name"), Source, Feedback, Speech.Text("feedback.journal"), hung));
    }

    internal bool HasUpdate => Checker.State == UpdateState.Available;

    /// <summary>After the start and then once a day, without words if there is no network.</summary>
    internal void CheckDaily()
    {
        if (App.Version.Released) schedule.Start();
    }

    public void Dispose() => schedule.Dispose();

    internal void Told() => Checked?.Invoke();

    /// <summary>Only the length and the layout. The text itself never gets to the journal.</summary>
    /// <param name="way">Which of the three ways: in_place, typed or clipboard.</param>
    /// <param name="since">Stopwatch.GetTimestamp before it.</param>
    internal void Log(Correction done, string way, long since)
    {
        var problem = done.Text == null ? "NoText" : done.Problem;
        Run.Add("fix_layout", problem == null ? null : new EventError(problem, null, null),
            ("length", done.Text?.Length ?? 0), ("layout", TranslITMap.Told(done.Layout) ?? "next"), ("way", way), ("replaced", done.Corrected != null), ("ms", RunLog.Ms(since)));
    }

    /// <summary>The kind of the error and the place in the code. Its message may hold a text or a path of the user.</summary>
    internal void Log(string operation, Exception error) => Run.Add(operation, Crash.Describe(error));
}
