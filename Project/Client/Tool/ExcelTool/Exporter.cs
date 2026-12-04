using System.Text;
using System.Text.Json;

internal sealed class Exporter
{
    private readonly ToolConfig _config;
    private readonly GenFieldTypes _types = new();
    private readonly Dictionary<string, byte[]> _outputs = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _typeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "ConfigMgr", "ConfigTable", "ConfigRow", "IConfigTable", "BaseInstance", "System",
        "BinaryReader", "MemoryStream", "Dictionary", "List", "IReadOnlyDictionary", "IReadOnlyCollection",
        "StringComparer", "InvalidDataException", "Enum"
    };

    public Exporter(ToolConfig config)
    {
        _config = config;
    }

    public void Run(bool write)
    {
        Names names = new Names(_config.Resolve(_config.NameMapping));
        TableReader reader = new TableReader(names, _types);
        List<EnumSheet> enums = reader.ReadEnums(_config.Resolve(_config.EnumInput));
        List<GenSheet> sheets = reader.ReadGen(_config.Resolve(_config.GenInput));
        CodeGenerator generator = new CodeGenerator(_types, _config.Version);
        string codeRoot = _config.Resolve(_config.CodeOutput);

        foreach(var group in enums.GroupBy(sheet => sheet.FileName, StringComparer.Ordinal))
        {
            AddType(group.Key);
            AddText(Path.Combine(codeRoot, "Enum", group.Key + "Enum.cs"), generator.CreateEnum(group.Key, group));
        }

        HashSet<string> assetNames = new(StringComparer.OrdinalIgnoreCase);
        foreach(var group in sheets.GroupBy(sheet => sheet.FileName, StringComparer.Ordinal))
        {
            AddType(group.Key + "Table");
            string codeDirectory = Path.Combine(codeRoot, "Gen", group.Key);
            List<GenSheet> tables = group.ToList();
            foreach(GenSheet sheet in tables)
            {
                AddType(sheet.Name + "Row");
                string dataPath = GetDataPath(sheet);
                if(!assetNames.Add(Path.GetFileName(dataPath)))
                    throw new InvalidDataException($"数据文件名重复，无法生成唯一 AddressableKeys：{dataPath}");

                AddText(Path.Combine(codeDirectory, sheet.Name + "Row.cs"), generator.CreateRow(sheet));
                AddBytes(dataPath, CreateBytes(sheet));
            }

            string tableCode = generator.CreateTable(group.Key, tables, sheet => _config.AssetPath(GetDataPath(sheet)));
            AddText(Path.Combine(codeDirectory, group.Key + "Table.cs"), tableCode);
        }

        string recordPath = _config.Resolve(_config.OutputRecord);
        List<string> previous = File.Exists(recordPath)
            ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(recordPath)) ?? throw new InvalidDataException("输出记录为空。")
            : new List<string>();
        List<string> stale = new();
        foreach(string relative in previous)
        {
            string path = _config.Resolve(relative);
            bool code = ToolConfig.IsUnder(path, codeRoot) && Path.GetExtension(path) == ".cs";
            bool data = ToolConfig.IsUnder(path, _config.Resolve(_config.DataOutput)) && Path.GetExtension(path) == ".bytes";
            if(!code && !data)
                throw new InvalidDataException($"输出记录越过生成目录：{relative}");
            if(_outputs.ContainsKey(path) || !File.Exists(path))
                continue;
            if(code && File.ReadLines(path).FirstOrDefault() != CodeGenerator.Header)
                throw new InvalidDataException($"旧输出已经不是本工具生成的代码，拒绝删除：{relative}");

            stale.Add(path);
        }

        if(!write)
            return;

        foreach(var output in _outputs)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output.Key)!);
            File.WriteAllBytes(output.Key, output.Value);
        }

        foreach(string path in stale)
        {
            File.Delete(path);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(recordPath)!);
        string record = JsonSerializer.Serialize(_outputs.Keys.Select(_config.AssetPath), new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(recordPath, record, Encoding.UTF8);
    }

    private string GetDataPath(GenSheet sheet)
    {
        return Path.Combine(_config.Resolve(_config.DataOutput), sheet.FileName, $"{sheet.FileName}_{sheet.Name}.bytes");
    }

    private byte[] CreateBytes(GenSheet sheet)
    {
        using MemoryStream stream = new MemoryStream();
        using(BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true))
        {
            writer.Write(_config.Version);
            writer.Write(sheet.Rows.Count);
            foreach(string[] row in sheet.Rows)
            {
                for(int index = 0; index < sheet.Fields.Count; index++)
                {
                    _types.Write(writer, row[index], sheet.Fields[index].Type);
                }
            }
        }

        return stream.ToArray();
    }

    private void AddType(string name)
    {
        if(!_typeNames.Add(name))
            throw new InvalidDataException($"生成类型与已有类型同名或重复：{name}");
    }

    private void AddText(string path, string content) => AddBytes(path, Encoding.UTF8.GetBytes(content));

    private void AddBytes(string path, byte[] bytes)
    {
        if(!_outputs.TryAdd(path, bytes))
            throw new InvalidDataException($"生成文件路径重复：{path}");
    }
}
