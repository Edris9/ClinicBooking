using System.Text;

namespace ClinicBooking.Infrastructure.Journal.Seed;

internal static class CsvSeedReader
{
    public static IReadOnlyList<Dictionary<string, string>> Read(
        string directory, string fileName, params string[] requiredColumns)
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Required seed file was not found: {fileName}", path);
        }

        var lines = Parse(File.ReadAllText(path, new UTF8Encoding(false)));
        if (lines.Count == 0)
        {
            throw new InvalidDataException($"Seed file is empty: {fileName}");
        }

        var headers = lines[0].Select((value, index) => (Name: value.Trim('\uFEFF'), Index: index))
            .ToDictionary(item => item.Name, item => item.Index, StringComparer.OrdinalIgnoreCase);
        foreach (var column in requiredColumns)
        {
            if (!headers.ContainsKey(column))
            {
                throw new InvalidDataException($"Seed file {fileName} is missing column {column}.");
            }
        }

        var rows = new List<Dictionary<string, string>>(lines.Count - 1);
        foreach (var fields in lines.Skip(1))
        {
            if (fields.Count == 1 && string.IsNullOrWhiteSpace(fields[0]))
            {
                continue;
            }

            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var column in requiredColumns)
            {
                row[column] = fields.Count > headers[column] ? fields[headers[column]] : string.Empty;
            }

            rows.Add(row);
        }

        return rows;
    }

    private static List<List<string>> Parse(string content)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;

        for (var index = 0; index < content.Length; index++)
        {
            var current = content[index];
            if (quoted)
            {
                if (current == '"' && index + 1 < content.Length && content[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else if (current == '"')
                {
                    quoted = false;
                }
                else
                {
                    field.Append(current);
                }
            }
            else
            {
                switch (current)
                {
                    case '"':
                        quoted = true;
                        break;
                    case ',':
                        row.Add(field.ToString());
                        field.Clear();
                        break;
                    case '\r':
                        if (index + 1 < content.Length && content[index + 1] == '\n')
                        {
                            index++;
                        }

                        AddRow(rows, row, field);
                        row = [];
                        field = new StringBuilder();
                        break;
                    case '\n':
                        AddRow(rows, row, field);
                        row = [];
                        field = new StringBuilder();
                        break;
                    default:
                        field.Append(current);
                        break;
                }
            }
        }

        if (quoted)
        {
            throw new InvalidDataException("CSV contains an unterminated quoted field.");
        }

        if (field.Length > 0 || row.Count > 0)
        {
            AddRow(rows, row, field);
        }

        return rows;
    }

    private static void AddRow(List<List<string>> rows, List<string> row, StringBuilder field)
    {
        row.Add(field.ToString());
        rows.Add(row);
    }
}
