using System.Text;

namespace InterestEngine.ConsoleApp.Tests.TestSupport;

/// <summary>A CSV file read back: its labels and its rows, each field unquoted.</summary>
internal sealed class CsvTable
{
    private CsvTable(IReadOnlyList<string> header, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        Header = header;
        Rows = rows;
    }

    /// <summary>The labels of the first line.</summary>
    public IReadOnlyList<string> Header { get; }

    /// <summary>The rows after the first line.</summary>
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; }

    /// <summary>A field by its row (from 0, after the labels) and its label.</summary>
    public string this[int row, string label] => Rows[row][Index(label)];

    /// <summary>Every field of a column, by its label.</summary>
    public IReadOnlyList<string> Column(string label)
    {
        var index = Index(label);
        return [.. Rows.Select(row => row[index])];
    }

    /// <summary>Reads a CSV text whose lines end in '\n'.</summary>
    public static CsvTable Parse(string text, char separator = ';')
    {
        var lines = Text.Lines(text);
        return new CsvTable(Fields(lines[0], separator), [.. lines.Skip(1).Select(line => Fields(line, separator))]);
    }

    /// <summary>The fields of one line, unquoted as RFC 4180 quotes them.</summary>
    public static IReadOnlyList<string> Fields(string line, char separator = ';')
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (quoted)
            {
                if (character == '"' && index + 1 < line.Length && line[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else if (character == '"')
                {
                    quoted = false;
                }
                else
                {
                    field.Append(character);
                }
            }
            else if (character == '"')
            {
                quoted = true;
            }
            else if (character == separator)
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else
            {
                field.Append(character);
            }
        }

        fields.Add(field.ToString());
        return fields;
    }

    private int Index(string label)
    {
        for (var index = 0; index < Header.Count; index++)
        {
            if (Header[index] == label)
            {
                return index;
            }
        }

        throw new ShouldAssertException($"No column '{label}' in {string.Join(';', Header)}");
    }
}
