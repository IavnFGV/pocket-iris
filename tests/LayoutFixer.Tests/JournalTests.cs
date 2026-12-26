using System.IO;
using System.Text.Json;
using BusyGarden.Support;
using Xunit;

namespace LayoutFixer.Tests;

[Collection("Folder")] // They change the folder of the settings.
public sealed class JournalTests : IDisposable
{
    private readonly (string Path, string Usual) before = (AppFolder.Path, AppFolder.Usual);
    private readonly string work = Directory.CreateTempSubdirectory("layoutfixer-").FullName;

    public JournalTests() => AppFolder.Usual = AppFolder.Path = Path.Combine(work, "data");

    public void Dispose()
    {
        (AppFolder.Path, AppFolder.Usual) = before;
        Directory.Delete(work, true);
    }

    private static JsonElement[] Lines() => [.. File.ReadAllLines(Path.Combine(AppFolder.Usual, "events.jsonl")).Select(line => JsonDocument.Parse(line).RootElement)];
    private static string Operation(JsonElement line) => line.GetProperty("operation").GetString()!;
    private static string Of(JsonElement line, string name) => line.GetProperty("attributes").GetProperty(name).ToString();

    [Fact]
    public void OneRunIsSeenFromTheStartToTheReasonOfTheEnd()
    {
        using var services = new Services(demo: false);
        services.Run.Start("usual", "windows");
        services.Run.Ready();
        services.Run.State(("listen", true));
        services.Run.State(("listen", true));
        services.Run.State(("listen", false));
        services.Run.Exit("person");
        services.Run.Exit("unknown");
        var lines = Lines();
        Assert.Equal(["start", "ready", "state", "state", "exit"], lines.Select(Operation));
        Assert.Single(lines.Select(line => Of(line, "run")).Distinct());
        Assert.Equal("person", Of(lines[^1], "why"));
    }

    [Fact]
    public void RepeatedCallsAreWrittenWhenTheirOutcomeChanges()
    {
        using var services = new Services(demo: false);
        var now = System.Diagnostics.Stopwatch.GetTimestamp();
        foreach (var outcome in new[] { "none", "none", "fixed", "fixed" }) services.Run.Work("ask_selection", outcome, now);
        services.Run.Work("ask_selection", "fixed", now - 5 * System.Diagnostics.Stopwatch.Frequency); // Much slower.
        Assert.Equal(["none", "fixed", "fixed"], Lines().Select(line => Of(line, "outcome")));
    }

    [Fact]
    public void ReportOfTheDemoHasTheJournalOfTheUsualStart()
    {
        using (var usual = new Services(demo: false)) usual.Run.Start("usual", "person");
        AppFolder.Path = AppFolder.Of("demo");
        using var demo = new Services(demo: true);
        demo.Run.Start("demo", "person");
        var report = Feedback.Describe(demo.Feedback.Build(true, "words", null));
        Assert.Contains("\"mode\":\"usual\"", report);
        Assert.Contains("\"demo\":true", report);
        Assert.False(File.Exists(AppFolder.Of("events.jsonl")));
    }

    [Fact]
    public void PlaceHasNoNamesAndNoPaths()
    {
        var place = string.Join(' ', Place.Look(false).Select(one => $"{one.Item1}={one.Item2}"));
        Assert.Matches(@"screens=(\d+x\d+@\d+ ?)*", place);
        Assert.Matches("keyboards=[0-9A-F]{4}", place);
        Assert.DoesNotContain("\\", place);
        Assert.DoesNotContain(Environment.UserName, place, StringComparison.OrdinalIgnoreCase);
        Assert.True(Place.Look(false).Length <= 18);
    }

    [Fact]
    public void TrialHasItsOwnMarkAndAnswers()
    {
        Assert.NotEqual("", AppFolder.Mark);
        AppFolder.Usual = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LayoutFixer");
        Assert.Equal("", AppFolder.Mark);
        var answers = Bench.Parse("selection=real,1500; clipboard=busy;wrong; net=503,x");
        Assert.Equal(("real", 1500), answers["selection"]);
        Assert.Equal(("busy", 0), answers["clipboard"]);
        Assert.Equal(("503", 0), answers["net"]);
        Assert.Equal(3, answers.Count);
        Assert.Empty(Bench.Parse(null));
    }

    [Theory]
    [InlineData(@"""C:\a b\LayoutFixer.exe""", @"C:\a b\LayoutFixer.exe")]
    [InlineData(@"""C:\a b\LayoutFixer.exe"" --with-windows", @"C:\a b\LayoutFixer.exe")]
    [InlineData(@"C:\a\LayoutFixer.exe", @"C:\a\LayoutFixer.exe")]
    [InlineData(null, null)]
    public void LineOfWindowsIsUnderstoodWithAndWithoutTheArgument(string? line, string? program) => Assert.Equal(program, StartupRegistration.Program(line));

    [Fact]
    public void OnlyTheUsualTableIsUsual()
    {
        TranslITMap.Reload();
        Assert.True(TranslITMap.Usual);
        Assert.Equal(["ru", "en", "uk"], TranslITMap.Layouts);
        TranslITMap.Map[0] = ["x", "y", "z"];
        Assert.False(TranslITMap.Usual);
        TranslITMap.Reload();
        Assert.True(TranslITMap.Usual);
    }
}
