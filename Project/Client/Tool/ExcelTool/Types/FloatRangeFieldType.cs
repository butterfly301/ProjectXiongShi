using System.Globalization;

/// <summary>单元格为 max/current/min；二进制按相同顺序写入三个 Single。</summary>
public sealed class FloatRangeFieldType : GenFieldType
{
    public override string Name => "FloatRange";

    public override string CSharpType => "global::FloatRange";

    public override bool TryValidate(string value, out string error) => TryParse(value, out _, out _, out _, out error);

    public override void Write(BinaryWriter writer, string value)
    {
        if(!TryParse(value, out float max, out float current, out float min, out string error))
            throw new FormatException(error);

        writer.Write(max);
        writer.Write(current);
        writer.Write(min);
    }

    public override string CreateReadExpression(string readerName)
    {
        return $"new global::FloatRange({readerName}.ReadSingle(), {readerName}.ReadSingle(), {readerName}.ReadSingle())";
    }

    private static bool TryParse(string value, out float max, out float current, out float min, out string error)
    {
        max = current = min = 0f;
        ReadOnlySpan<char> cell = value.AsSpan().Trim();
        int first = cell.IndexOf('/');
        int second = first < 0 ? -1 : cell[(first + 1)..].IndexOf('/');
        if(first < 0 || second < 0)
        {
            error = "FloatRange 必须填写 max/current/min，例如 100/100/0；零区间请填写 0/0/0。";
            return false;
        }

        second += first + 1;
        if(cell[(second + 1)..].Contains('/')
           || !TryParseNumber(cell[..first], out max)
           || !TryParseNumber(cell[(first + 1)..second], out current)
           || !TryParseNumber(cell[(second + 1)..], out min))
        {
            error = $"FloatRange 需要三个有限浮点数，格式为 max/current/min: {value}";
            return false;
        }

        if(min > current || current > max)
        {
            error = $"FloatRange 要求 min <= current <= max: {value}";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static bool TryParseNumber(ReadOnlySpan<char> value, out float number)
    {
        return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && float.IsFinite(number);
    }
}
