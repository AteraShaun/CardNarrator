using System;
using System.Collections.Generic;
using System.Text;

namespace CardNarrator.Core
{
    public class ImportException : Exception
    {
        public ImportException(string message) : base(message) { }
    }

    public struct CsvRow
    {
        public int Line;
        public string[] Fields;
    }

    public static class Csv
    {
        public static List<CsvRow> ParseAll(string text)
        {
            var rows = new List<CsvRow>();
            if (string.IsNullOrWhiteSpace(text)) return rows;
            var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                rows.Add(new CsvRow { Line = i + 1, Fields = ParseLine(line) });
            }
            return rows;
        }

        public static string[] ParseLine(string line)
        {
            var fields = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;
            // 手工 CSV 解析：逗号分列，双引号内允许出现逗号（"" 表示转义的引号）
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else current.Append(c);
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == ',') { fields.Add(current.ToString().Trim()); current.Clear(); }
                    else current.Append(c);
                }
            }
            if (inQuotes) throw new ImportException($"CSV 引号未闭合: {line}");
            fields.Add(current.ToString().Trim());
            return fields.ToArray();
        }

        public static List<int> ParseIdList(string field, int line, string what)
        {
            var ids = new List<int>();
            if (string.IsNullOrWhiteSpace(field) || field == "null" || field == "-") return ids;
            foreach (var token in field.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!int.TryParse(token, out int id))
                    throw new ImportException($"第 {line} 行: {what} 含有非数字 token '{token}'");
                ids.Add(id);
            }
            return ids;
        }

        public static int ParseInt(string field, int line, string what)
        {
            var f = field.Trim().TrimEnd('%');
            if (!int.TryParse(f, out int v))
                throw new ImportException($"第 {line} 行: {what} '{field}' 不是整数");
            return v;
        }
    }
}
