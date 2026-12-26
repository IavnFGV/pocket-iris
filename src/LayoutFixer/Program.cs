using System.Runtime.InteropServices;
using System.Windows.Threading;
using BusyGarden.Support;
using BusyGarden.Wpf;

namespace LayoutFixer;

internal static class Program
{
    [STAThread]
    public static int Main(string[] arguments)
    {
        var demo = arguments.Contains("--demo");
        if (demo) AppFolder.Path = AppFolder.Of("demo");
        // Answers come back to this thread from the very beginning, not only when the message loop runs.
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        if (arguments is ["--shot", var folder, ..])
        {
            Speech.Load(typeof(App).Assembly);
            return Pictures.Make(folder);
        }

        using var services = new Services(demo);
        var rescue = arguments.Contains(Crash.Argument);
        services.WatchFailures(restart: !demo && !rescue);
        if (rescue)
        {
            services.Run.Start("rescue", "crash");
            var ended = services.Rescue(hung: false);
            services.Run.Exit("person");
            return ended;
        }
        Speech.Load(typeof(App).Assembly);

        // One program near the clock for one folder of data. A second start shows the window of the first.
        var copy = (demo ? ".Demo" : "") + AppFolder.Mark;
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\LayoutFixer.Show" + copy, out var first);
        if (!first) return Ask(services, show, copy);
        using var answer = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\LayoutFixer.Shown" + copy);
        // The installer asks for this before it replaces the files.
        using var leave = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\LayoutFixer.Exit.{Environment.ProcessId}");
        var updated = arguments.Contains("--updated");
        services.Run.Start(demo ? "demo" : updated ? "updated" : "usual", updated ? "update" : arguments.Contains(StartupRegistration.Argument) ? "windows" : "person");
        var app = new App(demo, updated, services);
        var shown = ThreadPool.RegisterWaitForSingleObject(show, (_, _) => app.Dispatcher.BeginInvoke(() => { app.ShowSettings(); answer.Set(); }), null, Timeout.Infinite, false);
        var left = ThreadPool.RegisterWaitForSingleObject(leave, (_, _) => app.Dispatcher.BeginInvoke(() => app.End("installer")), null, Timeout.Infinite, true);
        try
        {
            var code = app.Run();
            services.Run.Exit("unknown"); // Only when nobody has told the reason.
            return code;
        }
        finally { shown.Unregister(null); left.Unregister(null); }
    }

    /// <summary>The program runs already: it is asked to show itself. The answer comes from the thread of its windows, so one that hangs cannot give it.</summary>
    private static int Ask(Services services, EventWaitHandle show, string copy)
    {
        AllowSetForegroundWindow(-1); // The user has started this one, so Windows would open the window of the first behind the others.
        if (!EventWaitHandle.TryOpenExisting(@"Local\LayoutFixer.Shown" + copy, out var answer)) { show.Set(); return 0; } // An older build does not answer.
        using (answer)
        {
            answer.Reset();
            show.Set();
            if (answer.WaitOne(TimeSpan.FromSeconds(15))) return 0; // It may still be opening.
        }
        services.Run.Hung();
        var ended = services.Rescue(hung: true);
        services.Run.Exit("person");
        return ended;
    }

    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(int process);
}
