namespace InterestEngine.ConsoleApp;

/// <summary>
/// The columns the tables of a run keep: only the ones <c>--columns</c> names, in the order named, or every one but the
/// ones <c>--drop-columns</c> names, in the table's own order. A name is matched to the labels on a table's first line in
/// any case, and each table keeps the named columns it has, so one choice fits every table a run writes. The choice only
/// picks columns: what a table holds is the same with or without it.
/// </summary>
internal sealed class ColumnChoice
{
    /// <summary>How often each name was typed, in any case.</summary>
    private readonly Dictionary<string, int> _times = new(StringComparer.OrdinalIgnoreCase);

    private ColumnChoice(string flag, IReadOnlyList<string> typed, bool keep)
    {
        Flag = flag;
        Keep = keep;
        var names = new List<string>();
        foreach (var name in typed)
        {
            if (_times.TryGetValue(name, out var times))
            {
                _times[name] = times + 1;
            }
            else
            {
                _times[name] = 1;
                names.Add(name);
            }
        }

        Names = names;
    }

    /// <summary>Only the columns named, in the order named (<c>--columns</c>).</summary>
    /// <param name="names">The names as typed.</param>
    public static ColumnChoice Only(IReadOnlyList<string> names) => new("--columns", names, keep: true);

    /// <summary>Every column but the ones named, in the table's own order (<c>--drop-columns</c>).</summary>
    /// <param name="names">The names as typed.</param>
    public static ColumnChoice AllBut(IReadOnlyList<string> names) => new("--drop-columns", names, keep: false);

    /// <summary>The flag that made the choice, for what's said about it.</summary>
    public string Flag { get; }

    /// <summary>Whether the named columns are the ones kept (<c>--columns</c>), or the ones dropped (<c>--drop-columns</c>).</summary>
    public bool Keep { get; }

    /// <summary>The names, each once, as first typed and in the order first named: a name typed again in another case is the same name.</summary>
    public IReadOnlyList<string> Names { get; }

    /// <summary>The positions of a table's columns that are written, in the order they're written: none when it keeps no column.</summary>
    /// <param name="labels">The labels on the table's first line.</param>
    public IReadOnlyList<int> Kept(IReadOnlyList<string> labels)
    {
        if (Keep)
        {
            return [.. Names.SelectMany(name => Enumerable.Range(0, labels.Count).Where(index => Same(labels[index], name)))];
        }

        var dropped = new HashSet<string>(Names, StringComparer.OrdinalIgnoreCase);
        return [.. Enumerable.Range(0, labels.Count).Where(index => !dropped.Contains(labels[index]))];
    }

    /// <summary>
    /// What's said before the run about names that change nothing: a name no table of the run has, with the column it
    /// most likely meant, and a name typed more than once. The run goes on.
    /// </summary>
    /// <param name="labels">The labels of every table the run writes.</param>
    public IEnumerable<string> Warnings(IReadOnlyCollection<string> labels)
    {
        var known = new HashSet<string>(labels, StringComparer.OrdinalIgnoreCase);
        foreach (var name in Names)
        {
            if (!known.Contains(name))
            {
                var nothing = Keep ? "" : ", so it drops nothing";
                yield return $"{Flag} {Words.Quoted(name)}: no table of this run has that column{nothing}.{Suggestions.DidYouMean(name, labels)}";
            }
            else if (_times[name] is var times and > 1)
            {
                var often = times == 2 ? "twice" : $"{Words.Count(times)} times";
                yield return $"{Flag} names {Words.Quoted(name)} {often}; {(Keep ? "it's written once" : "it counts once")}.";
            }
        }
    }

    /// <summary>What's said before the run about tables the choice leaves without a column: they're written empty.</summary>
    /// <param name="files">The tables without a column, as the summary shows them.</param>
    public string Empty(IReadOnlyList<string> files) => files.Count == 1
        ? $"{Flag} keeps no column of {files[0]}, so it's written empty."
        : $"{Flag} keeps no column of {ConsoleApp.Names.And(files)}, so they're written empty.";

    /// <summary>What's said before the run when the table <c>-o -</c> writes keeps no column.</summary>
    public string NothingToStandardOutput => $"{Flag} keeps no column of the table, so nothing is written to standard output.";

    private static bool Same(string label, string name) => string.Equals(label, name, StringComparison.OrdinalIgnoreCase);
}
