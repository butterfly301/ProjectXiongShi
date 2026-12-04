using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HotUpdate.Utility.Editor
{
    /// <summary>
    /// 持手机学生一键装配。模型由 Project/Tools/art/build_phone_student.py 在 Blender 里生成，
    /// 本脚本把它接进工程：复制 FBX、配置导入、指定材质、建控制器、存预制体、挂进场景。
    ///
    /// 产物：
    ///   Assets/GameRes/Models/Characters/PhoneStudent.fbx
    ///   Assets/GameRes/Materials/PhoneBody.mat
    ///   Assets/GameRes/Materials/PhoneScreen.mat
    ///   Assets/GameRes/Animations/PhoneStudent_Idle.controller
    ///   Assets/GameRes/Prefabs/Characters/npc_phone_student.prefab
    ///   场景 RunTest 的 NormalStudent 挂上预制体，胶囊渲染关闭
    ///
    /// 菜单：Jianghu/NPC/初始化持手机学生
    /// 可重复执行，每次重建。日志写到 Library/PhoneStudentSetup.log。
    /// </summary>
    public static class PhoneStudentSetup
    {
        private const string LogPath = "Library/PhoneStudentSetup.log";

        private const string ColorMatPath =
            "Assets/ithappy/Creative_Characters_FREE/Materials/Color.mat";

        private const string MatDir = "Assets/GameRes/Materials";

        private const string AnimDir = "Assets/GameRes/Animations";

        private const string PrefabDir = "Assets/GameRes/Prefabs/Characters";

        private const string ClipName = "Idle_PhoneHold";

        private const string SceneName = "RunTest";

        private const string HostName = "NormalStudent";

        private const float VisualOffsetY = -1f;

        private static readonly StringBuilder Log = new StringBuilder();

        /// <summary>
        /// 造型变体。Tag 对应 Blender 产物的文件名后缀，空串是默认造型；
        /// 只有默认造型接进 RunTest 场景，变体只产预制体，由障碍物按需引用。
        /// </summary>
        private sealed class Variant
        {
            public string SourceFbx;
            public string FbxPath;
            public string ControllerPath;
            public string PrefabName;
            public string PrefabPath;
            public bool WireScene;
        }

        private static Variant V(string tag, string prefabName, bool wireScene)
        {
            return new Variant
            {
                SourceFbx = "ArtSource/NPC/PhoneStudent" + tag + ".fbx",
                FbxPath = "Assets/GameRes/Models/Characters/PhoneStudent" + tag + ".fbx",
                ControllerPath = AnimDir + "/PhoneStudent_Idle" + tag.ToLowerInvariant() + ".controller",
                PrefabName = prefabName,
                PrefabPath = PrefabDir + "/" + prefabName + ".prefab",
                WireScene = wireScene,
            };
        }

        private static readonly Variant[] Variants =
        {
            V("", "npc_phone_student", true),
            V("_B", "npc_phone_student_b", false),
            V("_C", "npc_phone_student_c", false),
        };

        [MenuItem("Jianghu/NPC/初始化持手机学生", false, 22)]
        public static void Run()
        {
            Log.Clear();
            try
            {
                Line("=== PhoneStudentSetup start " + DateTime.Now.ToString("HH:mm:ss") + " ===");
                AssetDatabase.Refresh();

                var colorMat = AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
                if (colorMat == null) throw new InvalidOperationException("找不到材质 " + ColorMatPath);

                var bodyMat = EnsureMaterial("PhoneBody", new Color(0.150f, 0.180f, 0.205f), 0.72f);
                var screenMat = EnsureMaterial("PhoneScreen", new Color(0.030f, 0.045f, 0.055f), 0.90f);

                foreach (var variant in Variants)
                {
                    Line("--- " + variant.PrefabName + " ← " + variant.SourceFbx);
                    CopySource(variant);
                    ConfigureImporter(variant);

                    var controller = EnsureController(variant);
                    BuildPrefab(variant, colorMat, bodyMat, screenMat, controller);
                    if (variant.WireScene) WireScene(variant);
                }

                Line("=== PhoneStudentSetup done ===");
            }
            catch (Exception e)
            {
                Line("ERROR: " + e.Message);
                Line(e.StackTrace ?? "");
            }
            finally
            {
                File.WriteAllText(LogPath, Log.ToString(), Encoding.UTF8);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[PhoneStudentSetup] 完成，日志: " + LogPath);
            }
        }

        /// <summary>Blender 的产物在 ArtSource 下，工程里用的是 Assets 下的副本。</summary>
        private static void CopySource(Variant variant)
        {
            var projectRoot = Directory.GetParent(Application.dataPath).Parent;
            if (projectRoot == null) throw new InvalidOperationException("定位不到 Project 目录");

            var source = Path.Combine(projectRoot.FullName, variant.SourceFbx);
            var target = Path.GetFullPath(variant.FbxPath);
            if (!File.Exists(source)) throw new InvalidOperationException("找不到源文件 " + source);

            if (File.Exists(target) &&
                File.GetLastWriteTimeUtc(target) >= File.GetLastWriteTimeUtc(source))
            {
                Line("FBX 已是最新: " + variant.FbxPath);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target) ?? "Assets");
            File.Copy(source, target, true);
            AssetDatabase.Refresh();
            Line("FBX 已复制: " + source + " → " + variant.FbxPath);
        }

        /// <summary>
        /// 材质导入模式关掉，避免工程里留一份粉色 URP 默认材质；
        /// 剪辑按 Generic 导入并改成循环。
        /// </summary>
        private static void ConfigureImporter(Variant variant)
        {
            var importer = AssetImporter.GetAtPath(variant.FbxPath) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("FBX 导入失败 " + variant.FbxPath);

            importer.globalScale = 1f;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;

            var clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                foreach (var clip in clips)
                {
                    clip.name = ClipName;
                    clip.loopTime = true;
                }

                importer.clipAnimations = clips;
            }

            importer.SaveAndReimport();
            Line("导入设置已应用，剪辑名 " + ClipName + "，循环开启");
        }

        private static RuntimeAnimatorController EnsureController(Variant variant)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(variant.FbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (clip == null) throw new InvalidOperationException("FBX 里没有动画剪辑 " + variant.FbxPath);

            if (!AssetDatabase.IsValidFolder(AnimDir))
            {
                AssetDatabase.CreateFolder("Assets/GameRes", "Animations");
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(variant.ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(variant.ControllerPath);
                Line("控制器已创建: " + variant.ControllerPath);
            }

            var machine = controller.layers[0].stateMachine;
            foreach (var state in machine.states.Select(s => s.state).ToArray())
            {
                machine.RemoveState(state);
            }

            var idle = machine.AddState(ClipName);
            idle.motion = clip;
            machine.defaultState = idle;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Line("控制器状态: " + ClipName + " ← " + clip.name);
            return controller;
        }

        private static void BuildPrefab(
            Variant variant,
            Material colorMat,
            Material bodyMat,
            Material screenMat,
            RuntimeAnimatorController controller)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(variant.FbxPath);
            if (model == null) throw new InvalidOperationException("找不到 FBX 预制体 " + variant.FbxPath);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                PrefabUtility.UnpackPrefabInstance(
                    instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var prefix = model.name + "_";
                instance.name = variant.PrefabName;
                StripNamePrefix(instance, prefix);

                AssignMaterials(instance, colorMat, bodyMat, screenMat);

                var animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                if (!AssetDatabase.IsValidFolder(PrefabDir))
                {
                    AssetDatabase.CreateFolder("Assets/GameRes/Prefabs", "Characters");
                }

                PrefabUtility.SaveAsPrefabAsset(instance, variant.PrefabPath);
                Line("预制体已保存: " + variant.PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        /// <summary>FBX 里子物体带模型名前缀，去掉后与其它角色预制体的命名一致。</summary>
        private static void StripNamePrefix(GameObject root, string prefix)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child == root.transform) continue;
                if (child.name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    child.name = child.name.Substring(prefix.Length);
                }
            }
        }

        private static void AssignMaterials(
            GameObject root,
            Material colorMat,
            Material bodyMat,
            Material screenMat)
        {
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var slots = renderer.sharedMaterials;
                var isPhone = renderer.name.EndsWith("_phone", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(renderer.name, "Phone", StringComparison.OrdinalIgnoreCase);

                for (var i = 0; i < slots.Length; i++)
                {
                    slots[i] = isPhone && i == 1 ? screenMat : isPhone ? bodyMat : colorMat;
                }

                renderer.sharedMaterials = slots;
                Line("材质 " + renderer.name + " ← " +
                     string.Join(",", slots.Select(m => m == null ? "null" : m.name)));
            }
        }

        /// <summary>
        /// 场景里的 NormalStudent 是占位胶囊，只看视觉：
        /// 删旧可视节点，挂预制体，局部下移一个单位让脚落在地面，胶囊渲染关闭、碰撞体保留。
        /// </summary>
        private static void WireScene(Variant variant)
        {
            var scene = SceneManager.GetActiveScene();
            if (!string.Equals(scene.name, SceneName, StringComparison.Ordinal))
            {
                Line("当前场景是 " + scene.name + "，不是 " + SceneName + "，跳过场景接入");
                return;
            }

            var host = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .FirstOrDefault(g => string.Equals(g.name, HostName, StringComparison.Ordinal));
            if (host == null)
            {
                Line("警告：场景里找不到 " + HostName + "，跳过场景接入");
                return;
            }

            var previous = host.transform.Find(variant.PrefabName);
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);

            var capsuleVisual = host.transform.Find("CapsuleVisual");
            if (capsuleVisual != null) UnityEngine.Object.DestroyImmediate(capsuleVisual.gameObject);

            var capsuleRenderer = host.GetComponent<MeshRenderer>();
            if (capsuleRenderer != null) capsuleRenderer.enabled = false;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(variant.PrefabPath);
            if (prefab == null) throw new InvalidOperationException("找不到预制体 " + variant.PrefabPath);

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, host.transform);
            visual.transform.localPosition = new Vector3(0f, VisualOffsetY, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Line("场景接入完成: " + HostName + " / " + variant.PrefabName + "，场景已保存");
        }

        private static Material EnsureMaterial(string name, Color color, float smoothness)
        {
            var path = MatDir + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.SetColor("_BaseColor", color);
                existing.SetFloat("_Smoothness", smoothness);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Line("警告：找不到 URP Lit 着色器，退回 Color.mat");
                return AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
            }

            if (!AssetDatabase.IsValidFolder(MatDir))
            {
                AssetDatabase.CreateFolder("Assets/GameRes", "Materials");
            }

            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            Line("材质已创建: " + path);
            return mat;
        }

        private static void Line(string text)
        {
            Log.AppendLine(text);
        }
    }
}
