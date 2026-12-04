/// <summary>一个 Gen 字段类型的完整导表规则；新增类型在本目录添加具体实现即可。</summary>
public abstract class GenFieldType
{
    public abstract string Name { get; }

    public virtual string CSharpType => Name;

    public virtual IReadOnlyList<string> Aliases => Array.Empty<string>();

    public abstract bool TryValidate(string value, out string error);

    public abstract void Write(BinaryWriter writer, string value);

    public abstract string CreateReadExpression(string readerName);
}
