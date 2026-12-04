/// <summary>工具实例持有的字段类型目录；只发现本工具程序集中的规则，不加载外部插件。</summary>
public sealed class GenFieldTypes
{
    private readonly Dictionary<string, GenFieldType> _types = new(StringComparer.OrdinalIgnoreCase);
    private readonly char[] _listSeparators = { ';', ',', '、', '|' };

    public GenFieldTypes()
    {
        foreach(Type type in typeof(GenFieldType).Assembly.GetTypes().OrderBy(type => type.FullName, StringComparer.Ordinal))
        {
            if(type.IsAbstract || !typeof(GenFieldType).IsAssignableFrom(type))
                continue;

            if(type.ContainsGenericParameters || type.GetConstructor(Type.EmptyTypes) == null)
                throw new InvalidOperationException($"Gen 类型规则需要公开的无参构造函数: {type.FullName}");

            var definition = (GenFieldType)Activator.CreateInstance(type)!;
            AddName(definition.Name, definition);
            foreach(string alias in definition.Aliases)
                AddName(alias, definition);
        }
    }

    public bool TryNormalize(string declaration, out string type, out string error)
    {
        string name = declaration.Trim();
        if(_types.TryGetValue(name, out GenFieldType? definition))
        {
            type = definition.Name;
            error = string.Empty;
            return true;
        }

        if(name.StartsWith("List<", StringComparison.OrdinalIgnoreCase) && name.EndsWith('>'))
        {
            if(!TryNormalize(name[5..^1], out string element, out error))
            {
                type = string.Empty;
                return false;
            }

            if(element.StartsWith("List<", StringComparison.Ordinal))
            {
                type = string.Empty;
                error = "Gen 列表单元格暂不支持嵌套 List。";
                return false;
            }

            type = $"List<{element}>";
            return true;
        }

        if(name.EndsWith("_enum", StringComparison.Ordinal) && name.Length > 5 && !name.Contains('<') && !name.Contains('>'))
        {
            type = name;
            error = string.Empty;
            return true;
        }

        type = string.Empty;
        error = $"不支持的 Gen 字段类型: {declaration}。请在 Types 目录添加对应的 GenFieldType 规则。";
        return false;
    }

    public string GetCSharpType(string declaration)
    {
        string type = Normalize(declaration);
        if(_types.TryGetValue(type, out GenFieldType? definition))
            return definition.CSharpType;

        if(type.StartsWith("List<", StringComparison.Ordinal))
            return $"List<{GetCSharpType(type[5..^1])}>";

        return type[..^5]; // 已验证的命名枚举。
    }

    public string CreateReadExpression(string declaration, string readerName = "reader")
    {
        string type = Normalize(declaration);
        if(_types.TryGetValue(type, out GenFieldType? definition))
            return definition.CreateReadExpression(readerName);

        if(type.StartsWith("List<", StringComparison.Ordinal))
        {
            string element = type[5..^1];
            string subReader = readerName == "reader" ? "r" : readerName + "sub";
            return $"ReadList<{GetCSharpType(element)}>({readerName}, ({subReader}) => {CreateReadExpression(element, subReader)})";
        }

        return $"ReadEnum<{type[..^5]}>({readerName})";
    }

    public bool TryValidate(string declaration, string? value, out string error)
    {
        if(!TryNormalize(declaration, out string type, out error))
            return false;

        string cell = value ?? string.Empty;
        if(_types.TryGetValue(type, out GenFieldType? definition))
            return definition.TryValidate(cell, out error);

        if(type.StartsWith("List<", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(cell))
        {
            string elementType = type[5..^1];
            string[] elements = cell.Split(_listSeparators);
            for(int index = 0; index < elements.Length; index++)
            {
                string element = elements[index].Trim();
                if(string.IsNullOrEmpty(element))
                {
                    error = $"List 数据第 {index + 1} 项为空";
                    return false;
                }

                if(!TryValidate(elementType, element, out error))
                {
                    error = $"List 数据第 {index + 1} 项格式错误: {error}";
                    return false;
                }
            }
        }

        error = string.Empty;
        return true;
    }

    public void Write(BinaryWriter writer, string? value, string declaration)
    {
        string type = Normalize(declaration);
        string cell = value ?? string.Empty;
        if(_types.TryGetValue(type, out GenFieldType? definition))
        {
            definition.Write(writer, cell);
            return;
        }

        if(type.StartsWith("List<", StringComparison.Ordinal))
        {
            if(string.IsNullOrWhiteSpace(cell))
            {
                writer.Write(0);
                return;
            }

            string elementType = type[5..^1];
            string[] elements = cell.Split(_listSeparators);
            writer.Write(elements.Length);
            foreach(string item in elements)
            {
                string element = item.Trim();
                if(string.IsNullOrEmpty(element))
                    throw new FormatException("List 数据项不能为空。");

                Write(writer, element, elementType);
            }

            return;
        }

        writer.Write(cell); // 枚举维持已有字符串编码。
    }

    private string Normalize(string declaration)
    {
        if(!TryNormalize(declaration, out string type, out string error))
            throw new NotSupportedException(error);

        return type;
    }

    private void AddName(string name, GenFieldType definition)
    {
        if(string.IsNullOrWhiteSpace(name) || name != name.Trim() || string.IsNullOrWhiteSpace(definition.CSharpType))
            throw new InvalidOperationException($"Gen 类型规则的名称或 C# 类型无效: {definition.GetType().Name}");
        if(!_types.TryAdd(name, definition))
            throw new InvalidOperationException($"Gen 字段类型名称或别名重复: {name}");
    }
}
