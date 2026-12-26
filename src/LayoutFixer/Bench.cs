namespace LayoutFixer;

/// <summary>
/// To repeat a failure from a report: POCKET_IRIS_BENCH="selection=none,1500; clipboard=busy; keys=taken; net=503,8000" answers instead of the others, after so many milliseconds.
/// The answer "real" only adds the delay. It works only with a folder of data of its own, never in the usual copy. See docs/repeat.md.
/// </summary>
internal static class Bench
{
    internal const string Variable = "POCKET_IRIS_BENCH";
    private static readonly Lazy<Dictionary<string, (string Answer, int Ms)>> Answers = new(() => AppFolder.Mark == "" ? [] : Parse(Environment.GetEnvironmentVariable(Variable)));

    /// <summary>Null: ask the real one.</summary>
    internal static (string? Answer, TimeSpan Delay) Of(string what) =>
        Answers.Value.TryGetValue(what, out var found) ? (found.Answer == "real" ? null : found.Answer, TimeSpan.FromMilliseconds(found.Ms)) : (null, TimeSpan.Zero);

    internal static Dictionary<string, (string Answer, int Ms)> Parse(string? text)
    {
        var found = new Dictionary<string, (string, int)>();
        foreach (var one in (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (one.Split('=', 2) is not [var what, var rest]) continue;
            var parts = rest.Split(',');
            found[what.Trim()] = (parts[0].Trim(), parts.Length > 1 && int.TryParse(parts[1], out var ms) ? Math.Clamp(ms, 0, 600_000) : 0);
        }
        return found;
    }
}
