public sealed class StringFieldType : GenFieldType
{
    public override string Name => "string";

    public override IReadOnlyList<string> Aliases { get; } = new[] { "str" };

    public override bool TryValidate(string value, out string error)
    {
        error = string.Empty;
        return true;
    }

    public override void Write(BinaryWriter writer, string value) => writer.Write(value);

    public override string CreateReadExpression(string readerName) => $"ReadString({readerName})";
}
