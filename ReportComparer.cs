using System.Globalization;
using System.Text.RegularExpressions;

namespace PRMS
{
    public static class ReportComparer
    {
        // Reads entries like: Haemoglobin 10.8 g/dL (ref 12-15)
        private static Dictionary<string, (decimal Value, string Unit)> Parse(string text) =>
            Regex.Matches(text, @"([A-Za-z][A-Za-z0-9 ]*?)\s+(\d+(?:\.\d+)?)\s*([^\s(]+)\s*\(ref")
                 .GroupBy(m => m.Groups[1].Value.Trim(), StringComparer.OrdinalIgnoreCase)
                 .ToDictionary(g => g.Key,
                     g => (decimal.Parse(g.First().Groups[2].Value, CultureInfo.InvariantCulture),
                           g.First().Groups[3].Value),
                     StringComparer.OrdinalIgnoreCase);

        public static List<(string Name, string Before, string After, string Change)> Compare(string older, string newer)
        {
            var old = Parse(older);
            var rows = new List<(string, string, string, string)>();
            foreach (var (name, now) in Parse(newer))
            {
                if (!old.TryGetValue(name, out var was)) continue;
                var change = was.Unit == now.Unit
                    ? (now.Value - was.Value).ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture)
                    : "Units differ";
                rows.Add((name, $"{was.Value} {was.Unit}", $"{now.Value} {now.Unit}", change));
            }
            return rows;
        }
    }
}