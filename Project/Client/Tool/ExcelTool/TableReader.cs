using ClosedXML.Excel;
using System.Globalization;
using System.Text.RegularExpressions;

internal sealed class TableReader
{
    private readonly Names _names;
    private readonly GenFieldTypes _types;
    private readonly Dictionary<string, HashSet<string>> _enums = new(StringComparer.Ordinal);
    private static readonly char[] ListSeparators = { ';', ',', '、', '|' };
    private static readonly HashSet<string> RowMembers = new(StringComparer.Ordinal)
    {
        "Read", "ReadInt", "ReadFloat", "ReadString", "ReadBoolean", "ReadEnum", "ReadList"
    };

    public TableReader(Names names, GenFieldTypes types)
    {
        _names = names;
        _types = types;
    }

    public List<EnumSheet> ReadEnums(string directory)
    {
        List<EnumSheet> result = new();
        HashSet<string> fileNames = new(StringComparer.OrdinalIgnoreCase);
        foreach(string file in GetFiles(directory))
        {
            using XLWorkbook workbook = new XLWorkbook(file);
            string fileName = _names.Resolve(Path.GetFileNameWithoutExtension(file));
            if(!fileNames.Add(fileName))
                throw new InvalidDataException($"枚举工作簿名称重复：{fileName}");
            foreach(IXLWorksheet sheet in workbook.Worksheets)
            {
                string name = _names.Resolve(sheet.Name);
                int lastRow = LastRow(sheet, file);
                List<(string Name, int Value, string Comment)> fields = new();
                HashSet<string> members = new(StringComparer.OrdinalIgnoreCase);
                int lastColumn = sheet.LastColumnUsed()!.ColumnNumber();
                for(int column = 4; column <= lastColumn; column++)
                {
                    ValidateTarget(sheet.Cell(2, column).GetString(), file, sheet.Name);
                }

                for(int row = 2; row <= lastRow; row++)
                {
                    string item = sheet.Cell(row, 1).GetString().Trim();
                    string value = sheet.Cell(row, 2).GetString().Trim();
                    string comment = sheet.Cell(row, 3).GetString();
                    if(item.Length == 0 && value.Length == 0 && comment.Length == 0)
                        continue;

                    string member = _names.Resolve(item);
                    if(member == name || member == "value__" || !members.Add(member))
                        throw Error(file, sheet.Name, row, 1, "枚举项为保留名称、与类型同名或重复");
                    if(!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                        throw Error(file, sheet.Name, row, 2, "枚举值必须为 int");

                    fields.Add((member, number, comment));
                }

                if(name == fileName || !_enums.TryAdd(fileName + "." + name, members))
                    throw new InvalidDataException($"枚举类型同名或重复：{fileName}.{name}");

                result.Add(new EnumSheet(fileName, name, fields));
            }
        }

        return result;
    }

    public List<GenSheet> ReadGen(string directory)
    {
        List<GenSheet> result = new();
        HashSet<string> fileNames = new(StringComparer.OrdinalIgnoreCase);
        foreach(string file in GetFiles(directory))
        {
            using XLWorkbook workbook = new XLWorkbook(file);
            string fileName = _names.Resolve(Path.GetFileNameWithoutExtension(file));
            if(!fileNames.Add(fileName))
                throw new InvalidDataException($"配置工作簿名称重复：{fileName}");
            foreach(IXLWorksheet sheet in workbook.Worksheets)
            {
                string name = _names.Resolve(sheet.Name);
                int lastRow = LastRow(sheet, file);
                int lastColumn = sheet.LastColumnUsed()!.ColumnNumber();
                List<GenField> fields = new();
                HashSet<string> fieldNames = new(StringComparer.Ordinal);
                for(int column = 1; column <= lastColumn; column++)
                {
                    string fieldName = _names.Resolve(sheet.Cell(1, column).GetString().Trim());
                    if(fieldName == name + "Row" || RowMembers.Contains(fieldName) || !fieldNames.Add(fieldName))
                        throw Error(file, sheet.Name, 1, column, "字段名与生成成员冲突或重复");

                    string declaration = sheet.Cell(2, column).GetString().Trim();
                    Match match = Regex.Match(declaration, @"^\[([^\[\]]+)\]$");
                    if(!match.Success || !_types.TryNormalize(match.Groups[1].Value, out string type, out string error))
                        throw Error(file, sheet.Name, 2, column, $"字段类型不支持：{declaration}");

                    ValidateEnumType(type, file, sheet.Name, column);
                    ValidateTarget(sheet.Cell(4, column).GetString(), file, sheet.Name);
                    fields.Add(new GenField(fieldName, type, sheet.Cell(3, column).GetString()));
                }

                if(fields[0].Type != "string")
                    throw Error(file, sheet.Name, 2, 1, "首列是唯一 ID，类型必须为 [string]");

                List<string[]> rows = new();
                HashSet<string> keys = new(StringComparer.Ordinal);
                for(int row = 5; row <= lastRow; row++)
                {
                    string[] values = new string[fields.Count];
                    bool empty = true;
                    for(int column = 0; column < fields.Count; column++)
                    {
                        values[column] = sheet.Cell(row, column + 1).GetString();
                        empty &= values[column].Length == 0;
                    }

                    if(empty)
                        continue;
                    if(string.IsNullOrWhiteSpace(values[0]) || !keys.Add(values[0]))
                        throw Error(file, sheet.Name, row, 1, "ID 为空或重复");

                    for(int column = 0; column < fields.Count; column++)
                    {
                        GenField field = fields[column];
                        if(!_types.TryValidate(field.Type, values[column], out string error))
                            throw Error(file, sheet.Name, row, column + 1, error);

                        values[column] = ValidateEnumValue(field.Type, values[column], file, sheet.Name, row, column + 1);
                    }

                    rows.Add(values);
                }

                result.Add(new GenSheet(fileName, name, fields, rows));
            }
        }

        return result;
    }

    private void ValidateEnumType(string type, string file, string sheet, int column)
    {
        string element = type.StartsWith("List<", StringComparison.Ordinal) ? type[5..^1] : type;
        if(element.EndsWith("_enum", StringComparison.Ordinal) && !_enums.ContainsKey(element[..^5]))
            throw Error(file, sheet, 2, column, $"枚举不存在，应填写 [工作簿名.工作表名_enum]：{element}");
    }

    private string ValidateEnumValue(string type, string value, string file, string sheet, int row, int column)
    {
        bool list = type.StartsWith("List<", StringComparison.Ordinal);
        string element = list ? type[5..^1] : type;
        if(!element.EndsWith("_enum", StringComparison.Ordinal))
            return value;
        if(list && string.IsNullOrWhiteSpace(value))
            return value;

        HashSet<string> members = _enums[element[..^5]];
        string[] items = list ? value.Split(ListSeparators) : new[] { value };
        for(int index = 0; index < items.Length; index++)
        {
            string item = _names.Resolve(items[index].Trim());
            if(!members.Contains(item))
                throw Error(file, sheet, row, column, $"枚举项不存在：{items[index]}");

            items[index] = item;
        }

        return string.Join(';', items);
    }

    private static IEnumerable<string> GetFiles(string directory)
    {
        return Directory.EnumerateFiles(directory, "*.xlsx", SearchOption.AllDirectories)
            .Where(path => !Path.GetFileName(path).StartsWith("~$", StringComparison.Ordinal))
            .OrderBy(path => path, StringComparer.Ordinal);
    }

    private static int LastRow(IXLWorksheet sheet, string file)
    {
        IXLRange range = sheet.RangeUsed() ?? throw new InvalidDataException($"工作表为空：{file}/{sheet.Name}");
        if(range.RangeAddress.FirstAddress.RowNumber != 1 || range.RangeAddress.FirstAddress.ColumnNumber != 1)
            throw Error(file, sheet.Name, 1, 1, "表头必须从 A1 开始");

        return range.RangeAddress.LastAddress.RowNumber;
    }

    private static void ValidateTarget(string value, string file, string sheet)
    {
        string target = value.Trim();
        if(target.Length != 0 && target != "Client" && target != "Client:CSharp")
            throw new InvalidDataException($"只支持 Client:CSharp 导出目标：{file}/{sheet}，{value}");
    }

    private static InvalidDataException Error(string file, string sheet, int row, int column, string message)
    {
        return new InvalidDataException($"{file} / {sheet} / 第 {row} 行第 {column} 列：{message}");
    }
}
