public sealed class IntFieldType : GenFieldType
{
    public override string Name => "int";

    public override bool TryValidate(string value, out string error)
    {
        bool valid = TryParse(value, out _);
        error = valid ? string.Empty : $"值无法转换为 int: {value}";
        return valid;
    }

    public override void Write(BinaryWriter writer, string value)
    {
        if(!TryParse(value, out int number))
            throw new FormatException($"值无法转换为 int: {value}");

        writer.Write(number);
    }

    public override string CreateReadExpression(string readerName) => $"ReadInt({readerName})";

    private static bool TryParse(string value, out int number)
    {
        number = 0;
        return int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out number);
    }
}
