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
        // 完整 CSV 解析（RFC 4180 风格）：逐字符状态机，
        // 双引号内的逗号与换行都属于字段内容，因此一个数据行可以跨多个物理行。
        // 空行与 '#' 开头的注释行跳过；Line 记录的是数据行的起始物理行号。
        public static List<CsvRow> ParseAll(string text) => Parse(text, false);

        public static string[] ParseLine(string line) => Parse(line, true)[0].Fields;

        static List<CsvRow> Parse(string text, bool singleLine)
        {
            var rows = new List<CsvRow>();
            if (!singleLine)
            {
                if (text == null) return rows;
                text = text.Replace("\r\n", "\n").Replace('\r', '\n');
                if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            }

            var fields = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;
            int rowStartLine = 1;
            int physicalLine = 1;

            void FinishRow()
            {
                fields.Add(field.ToString().Trim());
                field.Clear();
                bool skip = (fields.Count == 1 && fields[0].Length == 0) || fields[0].StartsWith("#");
                if (singleLine || !skip)
                    rows.Add(new CsvRow { Line = rowStartLine, Fields = fields.ToArray() });
                fields.Clear();
                rowStartLine = physicalLine;
            }

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\n') physicalLine++;
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else field.Append(c); // 引号内的换行与逗号都是字段内容
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == ',') { fields.Add(field.ToString().Trim()); field.Clear(); }
                    else if (c == '\n' && !singleLine) FinishRow();
                    else field.Append(c);
                }
            }
            if (inQuotes)
                throw new ImportException(singleLine ? $"CSV 引号未闭合: {text}" : $"CSV 引号未闭合（数据行起始于第 {rowStartLine} 行）");
            if (singleLine || fields.Count > 0 || field.Length > 0) FinishRow();
            return rows;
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
