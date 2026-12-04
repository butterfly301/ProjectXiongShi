using System.Text.Json;

internal sealed class ToolConfig
{
    public required string ProjectRoot { get; init; }
    public required string GenInput { get; init; }
    public required string EnumInput { get; init; }
    public required string NameMapping { get; init; }
    public required string CodeOutput { get; init; }
    public required string DataOutput { get; init; }
    public required string OutputRecord { get; init; }
    public required int Version { get; init; }

    public static ToolConfig Load(string path)
    {
        string configPath = Path.GetFullPath(path);
        ToolConfig config = JsonSerializer.Deserialize<ToolConfig>(File.ReadAllText(configPath))
            ?? throw new InvalidDataException("导表配置为空。");
        config._root = Path.GetFullPath(config.ProjectRoot, Path.GetDirectoryName(configPath)!);

        if(!File.Exists(Path.Combine(config._root, "ProjectSettings", "ProjectVersion.txt")))
            throw new DirectoryNotFoundException($"ProjectRoot 不是本 Unity 项目：{config._root}");
        if(config.Version < 1)
            throw new InvalidDataException("Version 必须为正整数。");

        string code = config.Resolve(config.CodeOutput);
        string data = config.Resolve(config.DataOutput);
        if(!IsUnder(code, Path.Combine(config._root, "Assets", "CharpScript", "Config", "Generated")))
            throw new InvalidDataException("CodeOutput 必须位于 Assets/CharpScript/Config/Generated。");
        if(!IsUnder(data, Path.Combine(config._root, "Assets", "GameRes")))
            throw new InvalidDataException("DataOutput 必须位于 Assets/GameRes。");

        return config;
    }

    private string _root = string.Empty;

    public string Resolve(string path) => Path.GetFullPath(path, _root);

    public string AssetPath(string path) => Path.GetRelativePath(_root, path).Replace('\\', '/');

    public static bool IsUnder(string path, string directory)
    {
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        string fullPath = Path.GetFullPath(path);
        return string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase)
            || fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
