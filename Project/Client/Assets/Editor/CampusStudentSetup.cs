using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HotUpdate.Utility.Editor
{
    /// <summary>
    /// 校园男学生一键装配：基于 ithappy Creative_Characters_FREE 模块化角色系统。
    /// 逻辑复刻资产官方 CharacterCustomizationWindow.SavePrefab：
    /// 实例化 Base_Mesh.fbx，把各槽位 SkinnedMeshRenderer 的 mesh 换成所选部件，
    /// 材质统一用资产自带的 Color.mat（URP Lit + 共享图集），挂官方 Character_Movement 控制器。
    ///
    /// 装配清单：Body_010 / Male_emotion_usual_001 常规脸 / Hairstyle_Male_005 黑短发 /
    /// Outwear_043 橙袖红白条纹长袖衫 / Pants_009 蓝长裤 / Shoe_Sneakers_009 白运动鞋 /
    /// Glasses_004 红框圆眼镜。
    ///
    /// 菜单：Jianghu/主角/初始化校园男学生
    /// 可重复执行，每次重建预制体。执行日志写到 Library/CampusStudentSetup.log。
    /// 未挂移动脚本（CharacterMover/MovePlayerInput），移动由项目自己的系统接入。
    /// </summary>
    public static class CampusStudentSetup
    {
        private const string LogPath = "Library/CampusStudentSetup.log";

        private const string BaseMeshPath =
            "Assets/ithappy/Creative_Characters_FREE/Meshes/Base_Mesh.fbx";

        private const string ColorMatPath =
            "Assets/ithappy/Creative_Characters_FREE/Materials/Color.mat";

        private const string ControllerPath =
            "Assets/ithappy/Creative_Characters_FREE/Animations/Animation_Controllers/Character_Movement.controller";

        private const string PrefabPath =
            "Assets/GameRes/Prefabs/Characters/campus_male_student.prefab";

        private const string PrefabName = "campus_male_student";

        /// <summary>槽位名（Base_Mesh 直接子物体名前缀，对应 SlotType 枚举）→ 部件 prefab 路径。</summary>
        private static readonly Tuple<string, string>[] Parts =
        {
            Tuple.Create("Body", "Assets/ithappy/Creative_Characters_FREE/Prefabs/Body/Body_010.prefab"),
            Tuple.Create("Faces", "Assets/ithappy/Creative_Characters_FREE/Prefabs/Faces/Male_emotion_usual_001.prefab"),
            Tuple.Create("Hairstyle", "Assets/ithappy/Creative_Characters_FREE/Prefabs/Hairstyle/Hairstyle_Male_005.prefab"),
            Tuple.Create("Outerwear", "Assets/ithappy/Creative_Characters_FREE/Prefabs/Outwear/Outwear_043.prefab"),
            Tuple.Create("Pants", "Assets/ithappy/Creative_Characters_FREE/Prefabs/Pants/Pants_009.prefab"),
            Tuple.Create("Shoes", "Assets/ithappy/Creative_Characters_FREE/Prefabs/Shoes/Shoe_Sneakers_009.prefab"),
            Tuple.Create("Glasses", "Assets/ithappy/Creative_Characters_FREE/Prefabs/Glasses/Glasses_004.prefab"),
        };

        private static readonly StringBuilder Log = new StringBuilder();

        [MenuItem("Jianghu/主角/初始化校园男学生", false, 20)]
        public static void Run()
        {
            Log.Clear();
            try
            {
                Line("=== CampusStudentSetup start " + DateTime.Now.ToString("HH:mm:ss") + " ===");
                AssetDatabase.Refresh();

                BuildPrefab();

                Line("=== CampusStudentSetup done ===");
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
                Debug.Log("[CampusStudentSetup] 完成，日志: " + LogPath);
            }
        }

        private static void BuildPrefab()
        {
            var baseMesh = AssetDatabase.LoadAssetAtPath<GameObject>(BaseMeshPath);
            if (baseMesh == null)
            {
                Line("失败：找不到 Base_Mesh " + BaseMeshPath);
                return;
            }

            var colorMat = AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
            if (colorMat == null)
            {
                Line("失败：找不到材质 " + ColorMatPath);
                return;
            }

            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (controller == null)
            {
                Line("失败：找不到动画控制器 " + ControllerPath);
                return;
            }

            var character = UnityEngine.Object.Instantiate(baseMesh);
            character.name = PrefabName;

            foreach (var part in Parts)
            {
                ApplyPart(character, part.Item1, part.Item2, colorMat);
            }

            var animator = character.GetComponent<Animator>();
            if (animator == null) animator = character.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;

            EnsureDir(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(character, PrefabPath);
            Line("预制体已保存: " + PrefabPath);
            UnityEngine.Object.DestroyImmediate(character);
        }

        /// <summary>把部件 mesh 换到 Base_Mesh 上以槽位名开头的子物体。</summary>
        private static void ApplyPart(GameObject character, string slot, string partPath, Material colorMat)
        {
            var partGo = AssetDatabase.LoadAssetAtPath<GameObject>(partPath);
            if (partGo == null)
            {
                Line("警告：找不到部件 " + partPath);
                return;
            }

            var partSmr = partGo.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (partSmr == null || partSmr.sharedMesh == null)
            {
                Line("警告：部件没有 SkinnedMeshRenderer/mesh " + partPath);
                return;
            }

            var target = FindSlotRenderer(character.transform, slot);
            if (target == null)
            {
                Line("警告：Base_Mesh 上找不到槽位 " + slot);
                return;
            }

            target.sharedMesh = partSmr.sharedMesh;
            target.sharedMaterial = colorMat;
            target.localBounds = partSmr.sharedMesh.bounds;
            Line("槽位 " + slot + " ← " + partSmr.sharedMesh.name + " (" + partPath + ")");
        }

        /// <summary>先在直接子物体里找，找不到再递归整棵树。</summary>
        private static SkinnedMeshRenderer FindSlotRenderer(Transform root, string slot)
        {
            foreach (Transform t in root)
            {
                if (t.name.StartsWith(slot, StringComparison.Ordinal))
                {
                    var smr = t.GetComponent<SkinnedMeshRenderer>();
                    if (smr != null) return smr;
                }
            }

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith(slot, StringComparison.Ordinal))
                {
                    var smr = t.GetComponent<SkinnedMeshRenderer>();
                    if (smr != null) return smr;
                }
            }

            return null;
        }

        private static void EnsureDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }

        private static void Line(string s)
        {
            Log.AppendLine(s);
            Debug.Log("[CampusStudentSetup] " + s);
        }
    }
}
