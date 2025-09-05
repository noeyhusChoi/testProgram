using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace RemoteTest_winform.Forms
{
    public partial class xlsx2xaml : Form
    {
        public xlsx2xaml()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            var input = @"C:\Users\niaci\Downloads\translations.xlsx";
            var output = @"C:\Users\niaci\RiderProjects\MONEYBOX_2\KIOSK\Assets\LANGUAGE";
            var baseLocale = "ko-KR";

            Converting converter = new Converting();

            converter.Convert(input, output, baseLocale);
        }
    }

    public class Converting
    {
        const string SHEET_STRINGS = "Strings";
        static readonly Regex LocaleHeaderRegex = new Regex(@"^[a-z]{2}(-[A-Z]{2})?$", RegexOptions.Compiled);
        static readonly Regex PlaceholderRegex = new Regex(@"\{(?<name>[\w\.]+)\}", RegexOptions.Compiled);

        public int Convert(string input, string output, string _baseLocale = null)
        {
            var xlsxPath = input;
            var outDir = output;
            var baseLocale = _baseLocale == null ? "ko-KR" : _baseLocale;

            if (!File.Exists(xlsxPath))
            {
                Console.Error.WriteLine("Not found: " + xlsxPath);
                return 2;
            }

            // 폴더 없으면 생성
            if (!Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            try
            {
                // ⬇⬇⬇ 옵션 A: 공유 읽기 ⬇⬇⬇
                using (var fs = new FileStream(
                    xlsxPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                using (var wb = new XLWorkbook(fs))
                {
                    IXLWorksheet ws;
                    if (!wb.Worksheets.TryGetWorksheet(SHEET_STRINGS, out ws))
                        throw new InvalidOperationException("Worksheet '" + SHEET_STRINGS + "' not found.");

                    // 1) 헤더 파싱
                    var headerRow = ws.FirstRowUsed();
                    var headers = headerRow.CellsUsed().ToDictionary(c => c.Address.ColumnNumber, c => c.GetString());
                    var keyCol = FindCol(headers, "Key", true);
                    var descCol = FindCol(headers, "Description", false);
                    var placeholdersCol = FindCol(headers, "Placeholders", false);

                    // 로캘 헤더 자동 인식
                    var localeCols = headers
                        .Where(kv => LocaleHeaderRegex.IsMatch(kv.Value))
                        .ToDictionary(kv => kv.Value, kv => kv.Key);

                    if (localeCols.Count == 0)
                        throw new InvalidOperationException("No locale columns found (e.g., 'ko-KR', 'en-US').");

                    // 2) 데이터 읽기
                    var firstDataRow = headerRow.RowBelow();
                    var lastRow = ws.LastRowUsed().RowNumber();
                    var rows = new List<LocalizationRow>();

                    for (int r = firstDataRow.RowNumber(); r <= lastRow; r++)
                    {
                        var row = ws.Row(r);
                        var key = (row.Cell(keyCol).GetString() ?? "").Trim();
                        if (string.IsNullOrEmpty(key)) continue;

                        var desc = descCol > 0 ? row.Cell(descCol).GetString() : string.Empty;
                        var placeholdersDeclared = placeholdersCol > 0 ? row.Cell(placeholdersCol).GetString() : string.Empty;

                        var vals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var kv in localeCols)
                        {
                            var locale = kv.Key;
                            var col = kv.Value;
                            var v = row.Cell(col).GetString();
                            vals[locale] = v;
                        }

                        rows.Add(new LocalizationRow
                        {
                            Key = key,
                            Description = desc,
                            PlaceholdersDeclared = placeholdersDeclared,
                            Values = vals
                        });
                    }

                    // 3) 키 중복 검사
                    var dupKeys = rows.GroupBy(r => r.Key).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                    if (dupKeys.Any())
                        throw new InvalidOperationException("Duplicate keys: " + string.Join(", ", dupKeys));

                    // 4) 플레이스홀더 일관성 검사
                    ValidatePlaceholders(rows, localeCols.Keys.ToList(), baseLocale);

                    // 5) 로캘별 XAML 생성
                    foreach (var locale in localeCols.Keys)
                    {
                        var outPath = Path.Combine(outDir, "StringResources." + locale + ".xaml");
                        WriteXaml(outPath, rows, locale);
                        Console.WriteLine("Wrote: " + outPath);
                    }
                }

                Console.WriteLine("Done.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 9;
            }
        }

        static int FindCol(Dictionary<int, string> headers, string name, bool required)
        {
            var kv = headers.FirstOrDefault(h => string.Equals(h.Value, name, StringComparison.OrdinalIgnoreCase));
            if (kv.Key == 0 && required)
                throw new InvalidOperationException("Required column '" + name + "' not found.");
            return kv.Key;
        }

        static void ValidatePlaceholders(IEnumerable<LocalizationRow> rows, IList<string> locales, string baseLocale)
        {
            foreach (var row in rows)
            {
                HashSet<string> baseline;
                if (!string.IsNullOrWhiteSpace(row.PlaceholdersDeclared))
                {
                    var parts = (row.PlaceholdersDeclared ?? "")
                        .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim());
                    baseline = new HashSet<string>(parts, StringComparer.OrdinalIgnoreCase);
                }
                else
                {
                    var baseText = row.Values.ContainsKey(baseLocale)
                        ? row.Values[baseLocale]
                        : (row.Values.Values.FirstOrDefault() ?? string.Empty);
                    baseline = ExtractPlaceholders(baseText);
                }

                foreach (var locale in locales)
                {
                    string text;
                    if (!row.Values.TryGetValue(locale, out text)) text = string.Empty;
                    var phs = ExtractPlaceholders(text);

                    if (!SetEquals(baseline, phs))
                    {
                        Console.WriteLine(
                            "[WARN] Placeholder mismatch | Key=" + row.Key +
                            " | Locale=" + locale +
                            " | Declared=[" + string.Join(",", baseline) + "]" +
                            " | Actual=[" + string.Join(",", phs) + "]");
                    }
                }
            }
        }

        static bool SetEquals(HashSet<string> a, HashSet<string> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var x in a) if (!b.Contains(x)) return false;
            return true;
        }

        static HashSet<string> ExtractPlaceholders(string s)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (s == null) return set;
            foreach (Match m in PlaceholderRegex.Matches(s))
            {
                set.Add(m.Groups["name"].Value);
            }
            return set;
        }

        static void WriteXaml(string path, IEnumerable<LocalizationRow> rows, string locale)
        {
            var settings = new XmlWriterSettings
            {
                Indent = true,
                OmitXmlDeclaration = true,
                NewLineOnAttributes = false
            };

            using (var xw = XmlWriter.Create(path, settings))
            {
                xw.WriteStartElement("ResourceDictionary", "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
                xw.WriteAttributeString("xmlns", "x", null, "http://schemas.microsoft.com/winfx/2006/xaml");
                xw.WriteAttributeString("xmlns", "sys", null, "clr-namespace:System;assembly=mscorlib");

                foreach (var row in rows.OrderBy(r => r.Key, StringComparer.Ordinal))
                {
                    string value;
                    if (!row.Values.TryGetValue(locale, out value)) value = string.Empty;

                    xw.WriteStartElement("sys", "String", null);
                    xw.WriteAttributeString("x", "Key", null, row.Key);

                    if (!string.IsNullOrWhiteSpace(row.Description))
                    {
                        xw.WriteComment(" " + row.Description + " ");
                    }

                    xw.WriteString(value ?? string.Empty);
                    xw.WriteEndElement(); // sys:String
                }

                xw.WriteEndElement(); // ResourceDictionary
            }
        }

        class LocalizationRow
        {
            public string Key { get; set; }
            public string Description { get; set; }
            public string PlaceholdersDeclared { get; set; }
            public Dictionary<string, string> Values { get; set; }

            public LocalizationRow()
            {
                Key = "";
                Description = "";
                PlaceholdersDeclared = "";
                Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
        }
    }

}
