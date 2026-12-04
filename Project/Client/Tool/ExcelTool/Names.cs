using ClosedXML.Excel;
using System.Text.RegularExpressions;

internal sealed class Names
{
    private readonly Dictionary<string, string> _mapping = new(StringComparer.Ordinal);
    private static readonly Regex Identifier = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
        "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
        "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is",
        "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override",
        "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte",
        "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct", "switch",
        "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe",
        "ushort", "using", "virtual", "void", "volatile", "while", "__arglist", "__makeref",
        "__reftype", "__refvalue"
    };

    public Names(string path)
    {
        Load(path, new HashSet<string>(StringComparer.OrdinalIgnoreCase), new HashSet<string>(StringComparer.Ordinal));
    }

    public string Resolve(string name)
    {
        string result = _mapping.TryGetValue(name, out string? mapped) ? mapped : name;
        if(!IsIdentifier(result))
            throw new InvalidDataException($"名称不是合法 C# 标识符，请在 NameMapping.xlsx 中配置：{name}");

        return result;
    }

    public static bool IsIdentifier(string name) => Identifier.IsMatch(name) && !Keywords.Contains(name);

    public static void Create(string path)
    {
        if(File.Exists(path))
            throw new IOException($"名称映射表已经存在：{path}");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using XLWorkbook workbook = new XLWorkbook();
        IXLWorksheet sheet = workbook.Worksheets.Add("NameMapping");
        sheet.Cell(1, 1).Value = "旧名字";
        sheet.Cell(1, 2).Value = "新名字";
        sheet.Columns(1, 2).Width = 28;
        workbook.SaveAs(path);
    }

    private void Load(string path, HashSet<string> visited, HashSet<string> names)
    {
        string fullPath = Path.GetFullPath(path);
        if(!visited.Add(fullPath))
            throw new InvalidDataException($"名称映射表循环引用：{fullPath}");

        using XLWorkbook workbook = new XLWorkbook(fullPath);
        IXLWorksheet sheet = workbook.Worksheet(1);
        int header = sheet.Cell(1, 1).GetString() == "旧名字" ? 1 : 2;
        if(sheet.Cell(header, 1).GetString() != "旧名字" || sheet.Cell(header, 2).GetString() != "新名字")
            throw new InvalidDataException($"名称映射表表头必须为旧名字、新名字：{fullPath}");

        int lastRow = sheet.LastRowUsed()!.RowNumber();
        for(int row = header + 1; row <= lastRow; row++)
        {
            string oldName = sheet.Cell(row, 1).GetString().Trim();
            string newName = sheet.Cell(row, 2).GetString().Trim();
            if(oldName.Length == 0 && newName.Length == 0)
                continue;
            if(oldName.Length == 0 || !IsIdentifier(newName))
                throw new InvalidDataException($"名称映射不合法：{fullPath}，第 {row} 行");
            if(!_mapping.TryAdd(oldName, newName) || !names.Add(newName))
                throw new InvalidDataException($"名称映射重复：{fullPath}，第 {row} 行");
        }

        if(header == 2)
        {
            string next = sheet.Cell(1, 1).GetString().Trim();
            if(Path.GetFileName(next) != next || !next.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"名称映射分页必须填写同目录的 xlsx 文件名：{next}");

            Load(Path.Combine(Path.GetDirectoryName(fullPath)!, next), visited, names);
        }
    }
}
