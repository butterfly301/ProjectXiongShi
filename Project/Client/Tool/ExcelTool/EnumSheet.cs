internal sealed record EnumSheet(string FileName, string Name, List<(string Name, int Value, string Comment)> Fields);
