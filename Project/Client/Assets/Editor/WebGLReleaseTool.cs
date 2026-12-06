using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.LowLevel;

public static class WebGLReleaseTool
{
    private const string PlayerPrefabPath = "Assets/GameRes/Prefabs/Characters/Player.prefab";
    private const string InputActionsPath = "Assets/GameRes/Input/Player.inputactions";
    private const string NuGetFolder = "Assets/Plugins/NuGet";
    private const string HudFolder = "Assets/UI/HUD";
    private const string PosterFolder = "Assets/GameRes/2D/Poster";
    private const string CharacterTexturesFolder = "Assets/ithappy/Creative_Characters_FREE/Textures";
    private const string CyclistTexturesFolder = "Assets/GameRes/Models/Characters/CyclistTextures";
    private const string BgmPath = "Assets/Audio/bgm_run.ogg";
    private const string SansFontAssetPath = "Assets/Fonts/SourceHanSans-Bold SDF.asset";
    private const string SansFontSourcePath = "Assets/Fonts/SourceHanSans-Bold.otf";
    private const string SerifFontAssetPath = "Assets/Fonts/SourceHanSerifSC-Regular SDF.asset";
    private const string SerifFontSourcePath = "Assets/Fonts/SourceHanSerifSC-Regular.otf";
    private const string ScenePath = "Assets/Scenes/RunTest.unity";

    private static readonly string[] LargeTextures =
    {
        "intro_bg",
        "certificate",
        "certificate_bg",
        "card_intro",
        "Environment_Poster_1"
    };

    [MenuItem("Tools/WebGL/1. 应用瘦身与修复配置")]
    public static void ApplyOptimizations()
    {
        BindPlayerInputActions();
        ExcludeNuGetPluginsFromWebGL();
        ConfigureWebGLPlayerSettings();
        CompressTexturesForWebGL();
        CompressAudioForWebGL();
        SubsetFontAsset(
            SansFontAssetPath,
            SansFontSourcePath,
            "0123456789+-.,:!%_ mM贴到骑车同学正后方，看准按钮亮灯点这里连人带车送他起飞左右滑动屏幕以切换跑道下载奖状再来一局是用来跑的不是骑福建师范大学操场总有人蹬着自行混校园既然保安管不过今天由你化身雄狮哥替伸张正义！开始整顿",
            48,
            5,
            1024,
            512);
        SubsetFontAsset(
            SerifFontAssetPath,
            SerifFontSourcePath,
            "0123456789 兹授予雄狮哥同学：在福建师范大学操场校园跑整治行动中，累计奔跑米果断清理违规自行车辆特发此状以资鼓励！",
            44,
            5,
            512,
            512);
        RemoveDuplicateAddressablesGroups();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("WebGL 瘦身与修复配置已全部应用");
    }

    [MenuItem("Tools/WebGL/2. 构建 WebGL 到打包目录")]
    public static void BuildWebGL()
    {
        string prevDefines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.WebGL);
        string tempDefines = prevDefines.Contains("UNITY_MCP_EXCLUDE_FROM_COMPILATION")
            ? prevDefines
            : prevDefines + ";UNITY_MCP_EXCLUDE_FROM_COMPILATION";
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.WebGL, tempDefines);
        try
        {
            AddressableAssetSettings.BuildPlayerContent(out var aaResult);
            if(!string.IsNullOrEmpty(aaResult.Error))
                throw new InvalidOperationException("Addressables 构建失败: " + aaResult.Error);

            string outputPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../打包/XiongShi"));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { "UNITY_MCP_EXCLUDE_FROM_COMPILATION" }
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if(report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("WebGL 构建失败: " + report.summary.result);

            PatchIndexHtml(outputPath);
            Debug.Log($"WebGL 构建成功，输出目录: {outputPath}，总耗时: {report.summary.totalTime.TotalSeconds:F1}s");
        }
        finally
        {
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.WebGL, prevDefines);
        }
    }

    public static void PatchIndexHtml(string outputPath)
    {
        string indexPath = Path.Combine(outputPath, "index.html");
        string buildDir = Path.Combine(outputPath, "Build");
        if(!File.Exists(indexPath) || !Directory.Exists(buildDir)) return;

        string html = File.ReadAllText(indexPath);
        html = html.Replace("<title>Unity WebGL Player | Jianghu</title>", "<title>雄狮哥操场扔车</title>");
        html = html.Replace("<div id=\"unity-build-title\">Jianghu</div>", "<div id=\"unity-build-title\">雄狮哥操场扔车</div>");

        if(!html.Contains("rel=\"preload\""))
        {
            string wasm = Directory.GetFiles(buildDir, "*.wasm.br").Select(Path.GetFileName).FirstOrDefault();
            string data = Directory.GetFiles(buildDir, "*.data.br").Select(Path.GetFileName).FirstOrDefault();
            string framework = Directory.GetFiles(buildDir, "*.framework.js.br").Select(Path.GetFileName).FirstOrDefault();
            var links = new List<string>();
            if(!string.IsNullOrEmpty(wasm)) links.Add($"    <link rel=\"preload\" href=\"Build/{wasm}\" as=\"fetch\" crossorigin>");
            if(!string.IsNullOrEmpty(data)) links.Add($"    <link rel=\"preload\" href=\"Build/{data}\" as=\"fetch\" crossorigin>");
            if(!string.IsNullOrEmpty(framework)) links.Add($"    <link rel=\"preload\" href=\"Build/{framework}\" as=\"script\" crossorigin>");
            if(links.Count > 0)
            {
                string inject = string.Join("\n", links) + "\n  </head>";
                html = html.Replace("  </head>", inject);
            }
        }

        File.WriteAllText(indexPath, html);
    }

    private static void BindPlayerInputActions()
    {
        InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if(inputAsset == null)
            throw new InvalidOperationException("未找到输入资产: " + InputActionsPath);

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            Player player = root.GetComponent<Player>();
            SerializedObject so = new SerializedObject(player);
            so.FindProperty("_inputActions").objectReferenceValue = inputAsset;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ExcludeNuGetPluginsFromWebGL()
    {
        string[] files = Directory.GetFiles(NuGetFolder, "*.dll", SearchOption.AllDirectories);
        foreach(string file in files)
        {
            string assetPath = file.Replace('\\', '/');
            PluginImporter importer = AssetImporter.GetAtPath(assetPath) as PluginImporter;
            if(importer == null) continue;

            importer.ClearSettings();
            importer.SetCompatibleWithAnyPlatform(false);
            importer.SetCompatibleWithEditor(true);
            importer.SetCompatibleWithPlatform(BuildTarget.WebGL, false);
            importer.SaveAndReimport();
        }
    }

    private static void ConfigureWebGLPlayerSettings()
    {
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.dataCaching = true;
    }

    private static void CompressTexturesForWebGL()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { HudFolder, PosterFolder, CharacterTexturesFolder, CyclistTexturesFolder });
        foreach(string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer == null) continue;

            string fileName = Path.GetFileNameWithoutExtension(path);
            int maxSize = LargeTextures.Contains(fileName) ? 1024 : 512;
            int quality = path.StartsWith(CharacterTexturesFolder) ? 70 : 65;

            TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings("WebGL");
            settings.name = "WebGL";
            settings.overridden = true;
            settings.maxTextureSize = maxSize;
            settings.textureCompression = TextureImporterCompression.Compressed;
            settings.crunchedCompression = true;
            settings.compressionQuality = quality;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }

    private static void CompressAudioForWebGL()
    {
        AudioImporter importer = AssetImporter.GetAtPath(BgmPath) as AudioImporter;
        if(importer == null) return;

        importer.forceToMono = true;
        AudioImporterSampleSettings settings = importer.GetOverrideSampleSettings("WebGL");
        settings.loadType = AudioClipLoadType.CompressedInMemory;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.45f;
        settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
        settings.sampleRateOverride = 22050;
        importer.SetOverrideSampleSettings("WebGL", settings);
        importer.SaveAndReimport();
    }

    private static void SubsetFontAsset(string fontAssetPath, string sourceFontPath, string rawCharacters, int samplingPointSize, int atlasPadding, int atlasWidth, int atlasHeight)
    {
        TMP_FontAsset targetFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontAssetPath);
        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(sourceFontPath);
        if(targetFont == null || sourceFont == null)
            throw new InvalidOperationException("字体资产缺失: " + fontAssetPath);

        string uniqueChars = new string(rawCharacters.Distinct().ToArray());
        TMP_FontAsset generated = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            samplingPointSize,
            atlasPadding,
            GlyphRenderMode.SDFAA,
            atlasWidth,
            atlasHeight,
            AtlasPopulationMode.Dynamic,
            false);

        try
        {
            if(!generated.TryAddCharacters(uniqueChars, out string missing) || !string.IsNullOrEmpty(missing))
                throw new InvalidOperationException($"字体 {fontAssetPath} 缺少字符或图集空间不足: {missing}");

            Texture2D generatedAtlas = generated.atlasTexture;
            Texture2D primaryAtlas = targetFont.atlasTexture;
            primaryAtlas.Reinitialize(generatedAtlas.width, generatedAtlas.height, generatedAtlas.format, false);
            primaryAtlas.SetPixels32(generatedAtlas.GetPixels32());
            primaryAtlas.Apply(false, false);

            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fontAssetPath);
            foreach(UnityEngine.Object sub in subAssets)
            {
                if(sub is Texture2D tex && tex != primaryAtlas)
                    UnityEngine.Object.DestroyImmediate(tex, true);
            }

            targetFont.faceInfo = generated.faceInfo;
            targetFont.glyphTable.Clear();
            targetFont.glyphTable.AddRange(generated.glyphTable);
            targetFont.characterTable.Clear();
            targetFont.characterTable.AddRange(generated.characterTable);
            targetFont.atlasPopulationMode = AtlasPopulationMode.Static;
            targetFont.atlasTextures = new[] { primaryAtlas };
            SerializedObject fontSo = new SerializedObject(targetFont);
            fontSo.FindProperty("m_AtlasWidth").intValue = generated.atlasWidth;
            fontSo.FindProperty("m_AtlasHeight").intValue = generated.atlasHeight;
            fontSo.FindProperty("m_AtlasPadding").intValue = generated.atlasPadding;
            fontSo.FindProperty("m_AtlasRenderMode").intValue = (int)generated.atlasRenderMode;
            fontSo.FindProperty("m_SourceFontFile").objectReferenceValue = null;
            fontSo.ApplyModifiedPropertiesWithoutUndo();
            targetFont.material.SetTexture(ShaderUtilities.ID_MainTex, primaryAtlas);
            targetFont.ReadFontAssetDefinition();

            EditorUtility.SetDirty(primaryAtlas);
            EditorUtility.SetDirty(targetFont.material);
            EditorUtility.SetDirty(targetFont);
        }
        finally
        {
            if(generated != null)
            {
                if(generated.atlasTexture != null)
                    UnityEngine.Object.DestroyImmediate(generated.atlasTexture);
                if(generated.material != null)
                    UnityEngine.Object.DestroyImmediate(generated.material);
                UnityEngine.Object.DestroyImmediate(generated);
            }
        }
    }

    private static void RemoveDuplicateAddressablesGroups()
    {
        File.WriteAllText("Assets/GameRes/UI/.ignore_addressable_keys", string.Empty);
        File.WriteAllText("Assets/GameRes/Input/.ignore_addressable_keys", string.Empty);

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if(settings == null) return;

        foreach(string groupName in new[] { "UI", "Bootstrap" })
        {
            AddressableAssetGroup group = settings.groups.FirstOrDefault(g => g.Name == groupName);
            if(group == null) continue;

            foreach(AddressableAssetEntry entry in new List<AddressableAssetEntry>(group.entries))
                settings.RemoveAssetEntry(entry.guid);
        }
    }
}
