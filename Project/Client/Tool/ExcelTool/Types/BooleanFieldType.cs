public sealed class BooleanFieldType : GenFieldType
{
    public override string Name => "bool";

    public override IReadOnlyList<string> Aliases { get; } = new[] { "boolean" };

    public override bool TryValidate(string value, out string error)
    {
        bool valid = TryParse(value, out _);
        error = valid ? string.Empty : $"值无法转换为 bool: {value}";
        return valid;
    }

    public override void Write(BinaryWriter writer, string value)
    {
        if(!TryParse(value, out bool flag))
            throw new FormatException($"值无法转换为 bool: {value}");

        writer.Write(flag);
    }

    public override string CreateReadExpression(string readerName) => $"ReadBoolean({readerName})";

    private static bool TryParse(string value, out bool flag)
    {
        flag = false;
        return bool.TryParse(value, out flag);
    }
}
