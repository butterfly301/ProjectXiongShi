public sealed class FloatFieldType : GenFieldType
{
    public override string Name => "float";

    public override bool TryValidate(string value, out string error)
    {
        bool valid = TryParse(value, out _);
        error = valid ? string.Empty : $"值无法转换为有限 float: {value}";
        return valid;
    }

    public override void Write(BinaryWriter writer, string value)
    {
        if(!TryParse(value, out float number))
            throw new FormatException($"值无法转换为有限 float: {value}");

        writer.Write(number);
    }

    public override string CreateReadExpression(string readerName) => $"ReadFloat({readerName})";

    private static bool TryParse(string value, out float number)
    {
        number = 0f;
        return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out number)
            && float.IsFinite(number);
    }
}
