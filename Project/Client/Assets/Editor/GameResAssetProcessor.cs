using UnityEngine;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;

namespace HotUpdate.Utility.Editor
{
    /// <summary>
    /// 监听 GameRes 文件夹变化，自动更新 AddressableKeys.cs 并添加到 Addressable 系统
    /// </summary>
    public class GameResAssetProcessor : AssetPostprocessor
    {
        private static readonly string GameResPath = "Assets/GameRes";
        private static readonly string OutputPath = "Assets/CharpScript/Res/AddressableKeys.cs";
        private static readonly string AutoGenHeader = "// 此文件由 GameResAssetProcessor 自动生成\n// 请勿手动修改此文件\n";
        private static readonly string DefaultGroupName = "Default Local Group";
        private static readonly string[] GroupNames =
        {
            DefaultGroupName, "Obstacles", "Environment", "UI", "Bootstrap", "Player", "Shared"
        };
        private const string BuiltInDataGroupName = "Built In Data";
        private static readonly string CachePath = "Library/GameResAssetProcessorCache.txt";
        private const int SequenceFrameMinCount = 10;
        private const string IgnoreMarkerFileName = ".ignore_addressable_keys";

        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            // 只关心 GameRes 下的变化
            bool hasGameResChange = false;
            foreach (var asset in importedAssets)
                if (asset.StartsWith(GameResPath) && !asset.EndsWith(".meta")) { hasGameResChange = true; break; }
            if (!hasGameResChange)
                foreach (var asset in deletedAssets)
                    if (asset.StartsWith(GameResPath) && !asset.EndsWith(".meta")) { hasGameResChange = true; break; }
            if (!hasGameResChange)
                foreach (var asset in movedAssets)
                    if (asset.StartsWith(GameResPath) && !asset.EndsWith(".meta")) { hasGameResChange = true; break; }
            if (!hasGameResChange)
                foreach (var asset in movedFromAssetPaths)
                    if (asset.StartsWith(GameResPath) && !asset.EndsWith(".meta")) { hasGameResChange = true; break; }

            if (!hasGameResChange) return;

            // 扫描当前 GameRes 所有文件
            var current = new HashSet<string>(AssetDatabase.FindAssets("", new[] { GameResPath })
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .Where(p => !string.IsNullOrEmpty(p) &&
                            !p.EndsWith(".meta") &&
                            !Directory.Exists(p) &&
                            !IsIgnoreMarkerPath(p) &&
                            !IsInIgnoredFolder(p)));

            // 加载缓存
            var cached = LoadCache();

            bool changed = false;
            foreach (var p in current)
                if (!cached.Contains(p)) { changed = true; AddToAddressable(p); }
            foreach (var p in cached)
                if (!current.Contains(p)) { changed = true; RemoveFromAddressable(p); }

            if (changed)
            {
                SaveCache(current);
                GenerateAddressableKeys();
            }
        }

        private static HashSet<string> LoadCache()
        {
            if (!File.Exists(CachePath)) return new HashSet<string>();
            return new HashSet<string>(File.ReadAllLines(CachePath).Where(l => !string.IsNullOrWhiteSpace(l)));
        }

        private static void SaveCache(HashSet<string> paths)
        {
            var dir = Path.GetDirectoryName(CachePath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllLines(CachePath, paths.OrderBy(p => p));
        }

        [MenuItem("工具/重置索引")]
        public static void ResetIndexMenu()
        {
            // 先将所有 GameRes 文件添加到 Addressable
            AddAllGameResToAddressable();

            // 然后生成 AddressableKeys
            GenerateAddressableKeys();

            Debug.Log("索引重置完成：已将所有 GameRes 文件添加到 Addressable 并生成 AddressableKeys");
        }

        [MenuItem("Tools/生成 AddressableKeys")]
        public static void GenerateAddressableKeysMenu()
        {
            GenerateAddressableKeys();
        }

        /// <summary>按资源用途整理 Addressables 本地分组，保持所有地址不变。</summary>
        [MenuItem("Tools/规范 Addressable 分组")]
        public static void RebalanceGroupsMenu()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if(settings == null)
            {
                Debug.LogError("Addressable Asset Settings 未找到，无法整理分组");
                return;
            }

            EnsureGroups(settings);
            var groups = settings.groups.Where(g => g.Name != BuiltInDataGroupName).ToList();
            int moved = 0;
            foreach(var group in groups)
            {
                foreach(var entry in group.entries.ToList())
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(entry.guid);
                    if(string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith(GameResPath)) continue;

                    string groupName = ResolveGroupName(assetPath);
                    var target = settings.groups.FirstOrDefault(g => g.Name == groupName);
                    if(target == null) continue;
                    string address = entry.address;
                    if(!ReferenceEquals(entry.parentGroup, target))
                    {
                        var movedEntry = settings.CreateOrMoveEntry(entry.guid, target);
                        if(movedEntry != null && !string.IsNullOrEmpty(address)) movedEntry.SetAddress(address);
                        moved++;
                    }
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Addressable 分组整理完成：移动 {moved} 个条目，地址保持不变");
        }

        private static void EnsureGroups(AddressableAssetSettings settings)
        {
            foreach(string name in GroupNames) GetOrCreateGroup(settings, name);
        }

        private static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, string name)
        {
            var group = settings.groups.FirstOrDefault(g => g.Name == name);
            if(group == null) group = settings.CreateGroup(name, false, false, false, null);
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if(schema == null) schema = group.AddSchema<BundledAssetGroupSchema>();
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            schema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            schema.IncludeInBuild = true;
            EditorUtility.SetDirty(schema);
            EditorUtility.SetDirty(group);
            return group;
        }

        private static string ResolveGroupName(string assetPath)
        {
            string path = (assetPath ?? string.Empty).Replace('\\', '/');
            string lower = path.ToLowerInvariant();

            if(lower.Contains("/ui/")) return "UI";
            if(lower.StartsWith(GameResPath.ToLowerInvariant() + "/input/") || lower.EndsWith(".json") || lower.EndsWith(".bytes") || lower.EndsWith(".csv")) return "Bootstrap";
            if(lower.Contains("/prefabs/characters/player.") || lower.Contains("/prefabs/models/") || lower.Contains("/animations/player.") || lower.Contains("/animations/throwarms.") || lower.Contains("/animations/upperbody.")) return "Player";
            if(lower.Contains("obstacle") || lower.Contains("/prefabs/characters/npc_") || lower.Contains("/prefabs/created/fallenleaves") || lower.Contains("/prefabs/created/strayfootball")) return "Obstacles";
            if(lower.Contains("/prefabs/sportsfield/") || lower.Contains("/prefabs/environments/") || lower.Contains("/prefabs/created/posterboard") || lower.Contains("/runtesttrack/") || lower.Contains("/2d/poster/")) return "Environment";
            return "Shared";
        }

        [MenuItem("Tools/清理 Addressable 中不存在的 GameRes 文件")]
        public static void CleanupMissingAddressableEntries()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                EditorUtility.DisplayDialog("错误", "Addressable Asset Settings 未找到", "确定");
                return;
            }

            if (!EditorUtility.DisplayDialog("确认清理", "这将删除 Addressable 中所有指向 GameRes 但文件已不存在的条目。\n\n确定要继续吗？", "确定", "取消"))
            {
                return;
            }

            int removedCount = 0;
            var groups = settings.groups.Where(g => g.Name != BuiltInDataGroupName).ToList();
            if(groups.Count == 0)
            {
                EditorUtility.DisplayDialog("完成", "未找到可清理的 Addressable 组", "确定");
                return;
            }

            EditorUtility.DisplayProgressBar("清理 Addressable", "正在检查文件...", 0);

            try
            {
                var entriesToRemove = new List<AddressableAssetEntry>();

                foreach(var group in groups)
                foreach(var entry in group.entries.ToList())
                {
                    var assetPath = AssetDatabase.GUIDToAssetPath(entry.guid);
                    if(string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith(GameResPath) || !File.Exists(assetPath))
                        entriesToRemove.Add(entry);
                }

                for(int i = 0; i < entriesToRemove.Count; i++)
                {
                    float progress = (float)i / entriesToRemove.Count;
                    EditorUtility.DisplayProgressBar("清理 Addressable", $"正在删除: {i + 1}/{entriesToRemove.Count}", progress);
                    settings.RemoveAssetEntry(entriesToRemove[i].guid);
                    removedCount++;
                }

                AssetDatabase.SaveAssets();
                EditorUtility.ClearProgressBar();
                Debug.Log($"清理完成：已删除 {removedCount} 个不存在的 Addressable 条目");
                EditorUtility.DisplayDialog("完成", $"已删除 {removedCount} 个不存在的 Addressable 条目", "确定");
            }
            catch(System.Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogError($"清理时出错: {e.Message}");
            }
        }

        [MenuItem("Tools/将 GameRes 所有文件添加到 Addressable")]
        public static void AddAllGameResToAddressable()
        {
            var gameResFolder = new DirectoryInfo(GameResPath);
            if (!gameResFolder.Exists)
            {
                Debug.LogWarning($"GameRes 文件夹不存在: {GameResPath}");
                return;
            }

            // 使用 AssetDatabase 获取所有资产，避免路径问题
            var allAssetPaths = AssetDatabase.FindAssets("", new[] { GameResPath })
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .Where(path => !string.IsNullOrEmpty(path) &&
                               path.StartsWith(GameResPath) &&
                               !path.EndsWith(".meta") &&
                               !Directory.Exists(path) &&
                               !IsIgnoreMarkerPath(path) &&
                               !IsInIgnoredFolder(path))
                .ToArray();

            int totalCount = allAssetPaths.Length;
            int processedCount = 0;
            int skippedCount = 0;
            int errorCount = 0;

            // 显示进度条
            EditorUtility.DisplayProgressBar("添加到 Addressable", "正在扫描文件...", 0);

            try
            {
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                if (settings == null)
                {
                    EditorUtility.ClearProgressBar();
                    EditorUtility.DisplayDialog("错误", "Addressable Asset Settings 未找到，请先创建 Addressable 配置", "确定");
                    return;
                }

                for (int i = 0; i < totalCount; i++)
                {
                    var assetPath = allAssetPaths[i];

                    // 更新进度条
                    float progress = (float)i / totalCount;
                    EditorUtility.DisplayProgressBar("添加到 Addressable", $"正在处理: {Path.GetFileName(assetPath)} ({i + 1}/{totalCount})", progress);

                    // 已存在时也重新核对分组，避免后续导入把条目留在旧默认组。
                    bool existed = settings.FindAssetEntry(assetPath) != null;
                    if(AddToAddressable(assetPath))
                    {
                        if(existed) skippedCount++;
                        else processedCount++;
                    }
                    else
                    {
                        errorCount++;
                    }
                }

                AssetDatabase.SaveAssets();

                // 显示结果
                string message = $"处理完成！\n总计: {totalCount} 个文件\n";
                message += $"新添加: {processedCount} 个\n";
                message += $"已存在(跳过): {skippedCount} 个\n";
                if (errorCount > 0)
                {
                    message += $"失败: {errorCount} 个";
                }

                Debug.Log(message);
                EditorUtility.DisplayDialog("完成", message, "确定");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void GenerateAddressableKeys()
        {
            try
            {
                var gameResFolder = new DirectoryInfo(GameResPath);
                if (!gameResFolder.Exists)
                {
                    Debug.LogWarning($"GameRes 文件夹不存在: {GameResPath}");
                    return;
                }

                EditorUtility.DisplayProgressBar("生成 AddressableKeys", "正在扫描文件结构...", 0.1f);

                var sb = new StringBuilder();
                sb.AppendLine(AutoGenHeader);
                sb.AppendLine("public static class AddressableKeys");
                sb.AppendLine("{");

                var allAssetPaths = AssetDatabase.FindAssets("", new[] { GameResPath })
                    .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                    .Where(path => !string.IsNullOrEmpty(path) &&
                                   path.StartsWith(GameResPath) &&
                                   !path.EndsWith(".meta") &&
                                   !Directory.Exists(path) &&
                                   !IsIgnoreMarkerPath(path) &&
                                   !IsInIgnoredFolder(path))
                    .OrderBy(path => path)
                    .ToArray();

                var sequenceFramePaths = DetectSequenceFrames(allAssetPaths);

                foreach (var assetPath in allAssetPaths)
                {
                    if (sequenceFramePaths.Contains(assetPath)) continue;
                    AddIndent(sb, 1);
                    sb.AppendLine($"public const string {BuildFlatMemberName(assetPath)} = \"{assetPath}\";");
                }

                sb.AppendLine("}");

                var outputDir = Path.GetDirectoryName(OutputPath);
                if (!Directory.Exists(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                }

                EditorUtility.DisplayProgressBar("生成 AddressableKeys", "正在写入文件...", 0.9f);
                var outputPath = Path.GetFullPath(OutputPath);
                File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);

                AssetDatabase.Refresh();
                Debug.Log($"AddressableKeys 已生成: {outputPath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"生成 AddressableKeys 时出错: {e.Message}\n{e.StackTrace}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static bool IsIgnoreMarkerPath(string assetPath)
        {
            return string.Equals(Path.GetFileName(assetPath), IgnoreMarkerFileName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsInIgnoredFolder(string assetPath)
        {
            var fullAssetPath = Path.GetFullPath(assetPath);
            var dir = Path.GetDirectoryName(fullAssetPath);

            while (!string.IsNullOrEmpty(dir))
            {
                var markerPath = Path.Combine(dir, IgnoreMarkerFileName);
                if (File.Exists(markerPath))
                    return true;

                var normalizedDir = dir.Replace("\\", "/");
                var normalizedGameResPath = Path.GetFullPath(GameResPath).Replace("\\", "/");
                if (string.Equals(normalizedDir, normalizedGameResPath, StringComparison.OrdinalIgnoreCase))
                    break;

                var parent = Path.GetDirectoryName(dir);
                if (string.IsNullOrEmpty(parent) || string.Equals(parent, dir, StringComparison.OrdinalIgnoreCase))
                    break;

                dir = parent;
            }

            return false;
        }

        private static HashSet<string> DetectSequenceFrames(IEnumerable<string> assetPaths)
        {
            var result = new HashSet<string>();
            var groups = new Dictionary<(string dir, string baseName), List<string>>();

            foreach (var path in assetPaths)
            {
                var relativePath = path.Substring(GameResPath.Length + 1).Replace("\\", "/");
                var dir = Path.GetDirectoryName(relativePath) ?? "";
                var fileName = Path.GetFileNameWithoutExtension(relativePath);

                var idx = fileName.LastIndexOf('_');
                if (idx < 0) continue;
                var baseName = fileName.Substring(0, idx);
                var suffix = fileName.Substring(idx + 1);
                if (!suffix.All(char.IsDigit)) continue;

                var key = (dir, baseName);
                if (!groups.TryGetValue(key, out var list))
                    groups[key] = list = new List<string>();
                list.Add(path);
            }

            foreach (var kv in groups)
            {
                if (kv.Value.Count < SequenceFrameMinCount) continue;
                foreach (var path in kv.Value)
                    result.Add(path);
            }

            return result;
        }

        private static string BuildFlatMemberName(string assetPath)
        {
            var relativePath = assetPath.Substring(GameResPath.Length + 1).Replace("\\", "/");
            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(relativePath);
            var extension = NormalizeExtension(Path.GetExtension(relativePath));

            return $"{SanitizePathSegment(fileNameWithoutExtension)}_{extension}";
        }

        private static string NormalizeExtension(string extension)
        {
            var trimmed = extension.TrimStart('.');
            if (string.IsNullOrEmpty(trimmed))
            {
                return "File";
            }

            var sanitized = SanitizeClassName(trimmed);
            return char.ToUpper(sanitized[0]) + sanitized.Substring(1);
        }

        private static string SanitizePathSegment(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "Empty";

            var result = System.Text.RegularExpressions.Regex.Replace(name, "[^a-zA-Z0-9_]", "_");
            if (string.IsNullOrWhiteSpace(result) || result.All(c => c == '_'))
                return "Empty";

            return result.TrimStart('_');
        }

        private static void AddIndent(StringBuilder sb, int count)
        {
            sb.Append(new string(' ', count * 4));
        }
        private static string SanitizeClassName(string name)
        {
            // 清理类名，移除无效字符
            if (string.IsNullOrEmpty(name))
                return "Empty";

            var result = System.Text.RegularExpressions.Regex.Replace(name, "[^a-zA-Z0-9_]", "_");

            // 如果结果为空或全是下划线，返回默认名称
            if (string.IsNullOrWhiteSpace(result) || result.All(c => c == '_'))
                return "Empty";

            if (char.IsDigit(result[0]))
                result = "_" + result;

            return result;
        }

        private static string SanitizeVariableName(string name)
        {
            // 清理变量名，移除无效字符
            if (string.IsNullOrEmpty(name))
                return "empty";

            var result = System.Text.RegularExpressions.Regex.Replace(name, "[^a-zA-Z0-9_]", "_");

            // 如果结果为空或全是下划线，返回默认名称
            if (string.IsNullOrWhiteSpace(result) || result.All(c => c == '_'))
                return "empty";

            if (char.IsDigit(result[0]))
                result = "_" + result;

            return result;
        }

        /// <summary>
        /// 将资产添加到 Addressable 系统
        /// </summary>
        /// <returns>是否确保资产已登记且位于目标分组</returns>
        private static bool AddToAddressable(string assetPath, bool showLog = false)
        {
            try
            {
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                if (settings == null)
                {
                    if (showLog) Debug.LogWarning("Addressable Asset Settings 未找到，请先创建 Addressable 配置");
                    return false;
                }

                var guid = AssetDatabase.AssetPathToGUID(assetPath);
                if(string.IsNullOrEmpty(guid)) return false;

                var group = GetOrCreateGroup(settings, ResolveGroupName(assetPath));
                var entry = settings.FindAssetEntry(assetPath);
                if(entry == null)
                {
                    entry = settings.CreateOrMoveEntry(guid, group);
                    if(entry == null) return false;
                    entry.SetAddress(assetPath);
                    if(showLog) Debug.Log($"已添加到 Addressable: {assetPath} -> {group.Name}");
                    return true;
                }

                if(!ReferenceEquals(entry.parentGroup, group))
                {
                    string address = entry.address;
                    entry = settings.CreateOrMoveEntry(entry.guid, group);
                    if(entry == null) return false;
                    if(!string.IsNullOrEmpty(address)) entry.SetAddress(address);
                }
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"添加到 Addressable 失败 ({assetPath}): {e.Message}");
            }
            return false;
        }

        /// <summary>
        /// 从 Addressable 系统中移除资产
        /// </summary>
        private static void RemoveFromAddressable(string assetPath)
        {
            try
            {
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                if (settings == null)
                    return;

                var entry = settings.FindAssetEntry(assetPath);
                if (entry != null)
                {
                    settings.RemoveAssetEntry(entry.guid);
                    Debug.Log($"已从 Addressable 移除: {assetPath}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"从 Addressable 移除失败 ({assetPath}): {e.Message}");
            }
        }
    }
}
