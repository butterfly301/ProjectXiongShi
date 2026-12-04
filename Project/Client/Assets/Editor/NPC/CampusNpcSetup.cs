using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HotUpdate.Utility.Editor
{
    /// <summary>
    /// NPC 角色一键装配，沿用 CampusStudentSetup 的做法：实例化 Base_Mesh，
    /// 把各槽位 SkinnedMeshRenderer 的 mesh 换成所选部件，材质用资产自带的 Color.mat，
    /// 挂 NPC 动作控制器和 AnimExpand，由障碍物状态机选择动作。
    ///
    /// 生成四个预制体（Assets/GameRes/Prefabs/Characters/）：
    ///   npc_running_student   橙连帽衫 + 绿工装裤 + 白球鞋 + 蓬松短发          跑步
    ///   npc_couple_female     自建长发 + 微笑脸 + 蓝V领T + 灰短裤 + 白鞋        走路
    ///   npc_couple_male       侧分短发 + 蓝墨镜 + 同款蓝V领T + 浅蓝长裤 + 白鞋  走路
    ///   npc_security_guard    深藏青制服 + 护目镜头盔 + 深色鞋                 巡逻走/追逐跑
    ///
    /// 菜单：Jianghu/NPC/初始化 NPC 角色
    /// 可重复执行，每次重建预制体。日志写到 Library/CampusNpcSetup.log。
    /// </summary>
    public static class CampusNpcSetup
    {
        private const string LogPath = "Library/CampusNpcSetup.log";

        private const string BaseMeshPath =
            "Assets/ithappy/Creative_Characters_FREE/Meshes/Base_Mesh.fbx";

        private const string ColorMatPath =
            "Assets/ithappy/Creative_Characters_FREE/Materials/Color.mat";

        internal const string ControllerPath = "Assets/GameRes/Animations/NpcMotion.controller";

        private const string LongHairPath =
            "Assets/GameRes/Models/Hairstyle_Long_001.fbx";

        private const string MatDir = "Assets/GameRes/Materials";

        private const string PrefabDir = "Assets/GameRes/Prefabs/Characters";

        private const string StudentObstaclePath = PrefabDir + "/RunningStudentObstacle.prefab";

        private const string CoupleObstaclePath = PrefabDir + "/WalkingCoupleObstacle.prefab";

        private const string PackPrefabs = "Assets/ithappy/Creative_Characters_FREE/Prefabs/";

        private static readonly StringBuilder Log = new StringBuilder();

        /// <summary>一套外观：槽位 → 部件预制体。<c>null</c> 表示该部位留空。</summary>
        private sealed class Profile
        {
            public string Name;
            public string PrefabName;
            public bool LongHair;
            public bool Uniform;
            public Tuple<string, string>[] Parts;
        }

        private static readonly Profile[] Profiles =
        {
            new Profile
            {
                Name = "跑步同学",
                PrefabName = "npc_running_student",
                Parts = new[]
                {
                    Part("Body", "Body/Body_010"),
                    Part("Faces", "Faces/Male_emotion_happy_002"),
                    Part("Hairstyle", "Hairstyle Single/Hairstyle_Male_Single_006"),
                    Part("Outerwear", "Outwear/Outwear_050"),
                    Part("Pants", "Pants/Pants_010"),
                    Part("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
            new Profile
            {
                Name = "情侣女生",
                PrefabName = "npc_couple_female",
                LongHair = true,
                Parts = new[]
                {
                    Part("Body", "Body/Body_010"),
                    Part("Faces", "Faces/Male_emotion_happy_002"),
                    Part("Outerwear", "Outwear/Outwear_004"),
                    Part("Pants", "Shorts/Shorts_003"),
                    Part("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
            new Profile
            {
                Name = "情侣男生",
                PrefabName = "npc_couple_male",
                Parts = new[]
                {
                    Part("Body", "Body/Body_010"),
                    Part("Faces", "Faces/Male_emotion_usual_001"),
                    Part("Hairstyle", "Hairstyle/Hairstyle_Male_001"),
                    Part("Glasses", "Glasses/Glasses_006"),
                    Part("Outerwear", "Outwear/Outwear_004"),
                    Part("Pants", "Pants/Pants_009"),
                    Part("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
            new Profile
            {
                Name = "保安",
                PrefabName = "npc_security_guard",
                Uniform = true,
                Parts = new[]
                {
                    Part("Body", "Body/Body_010"),
                    Part("Faces", "Faces/Male_emotion_angry_003"),
                    Part("Hat", "Hat Single/Hat_Single_013"),
                    Part("Outerwear", "Outwear/Outwear_043"),
                    Part("Pants", "Pants/Pants_009"),
                    Part("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
        };

        private static Tuple<string, string> Part(string slot, string rel)
        {
            return Tuple.Create(slot, PackPrefabs + rel + ".prefab");
        }

        [MenuItem("Jianghu/NPC/初始化 NPC 角色", false, 21)]
        public static void Run()
        {
            Log.Clear();
            try
            {
                Line("=== CampusNpcSetup start " + DateTime.Now.ToString("HH:mm:ss") + " ===");
                AssetDatabase.Refresh();

                var baseMesh = AssetDatabase.LoadAssetAtPath<GameObject>(BaseMeshPath);
                var colorMat = AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
                var controller =
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
                if (baseMesh == null) throw new InvalidOperationException("找不到 Base_Mesh " + BaseMeshPath);
                if (colorMat == null) throw new InvalidOperationException("找不到材质 " + ColorMatPath);
                if (controller == null) throw new InvalidOperationException("找不到控制器 " + ControllerPath);

                var guardMat = EnsureMaterial("GuardNavy", new Color(0.090f, 0.125f, 0.215f), 0.55f);
                var pantsMat = EnsureMaterial("GuardPants", new Color(0.045f, 0.060f, 0.110f), 0.50f);
                var bootMat = EnsureMaterial("GuardBoot", new Color(0.030f, 0.032f, 0.038f), 0.45f);

                foreach (var profile in Profiles)
                {
                    Build(profile, baseMesh, colorMat, controller, guardMat, pantsMat, bootMat);
                }

                WireObstacles();

                Line("=== CampusNpcSetup done ===");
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
                Debug.Log("[CampusNpcSetup] 完成，日志: " + LogPath);
            }
        }

        private static void Build(
            Profile profile,
            GameObject baseMesh,
            Material colorMat,
            RuntimeAnimatorController controller,
            Material guardMat,
            Material pantsMat,
            Material bootMat)
        {
            var character = UnityEngine.Object.Instantiate(baseMesh);
            character.name = profile.PrefabName;

            // Base_Mesh 默认带的槽位占位网格先清空，避免残留部位互相穿模
            ClearSlots(character);

            foreach (var part in profile.Parts)
            {
                var material = colorMat;
                if (profile.Uniform)
                {
                    // 制服部位：上衣与长裤换深藏青，鞋换近黑；
                    // 头盔保留调色板材质，护目镜和束带的细节才看得见
                    if (part.Item1 == "Shoes") material = bootMat;
                    else if (part.Item1 == "Pants") material = pantsMat;
                    else if (part.Item1 == "Outerwear") material = guardMat;
                }

                ApplyPart(character, part.Item1, part.Item2, material);
            }

            if (profile.LongHair) AttachLongHair(character, colorMat);

            ConfigureAnimation(character, controller);

            var path = PrefabDir + "/" + profile.PrefabName + ".prefab";
            if (!AssetDatabase.IsValidFolder(PrefabDir))
            {
                AssetDatabase.CreateFolder("Assets/GameRes/Prefabs", "Characters");
            }
            PrefabUtility.SaveAsPrefabAsset(character, path);
            Line("预制体已保存: " + path + "  (" + profile.Name + ")");
            UnityEngine.Object.DestroyImmediate(character);
        }

        internal static void ConfigureAnimation(GameObject character, RuntimeAnimatorController controller)
        {
            var animator = character.GetComponent<Animator>();
            if (animator == null) animator = character.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var animation = new SerializedObject(character.AddComponent<AnimExpand>());
            animation.FindProperty("_anim").objectReferenceValue = animator;
            animation.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void WireObstacles()
        {
            Wire(StudentObstaclePath, new[] { "npc_running_student", "npc_running_student_b", "npc_running_student_c" });
            Wire(CoupleObstaclePath,
                new[] { "npc_couple_female", "npc_couple_female_b", "npc_couple_female_c" },
                new[] { "npc_couple_male", "npc_couple_male_b", "npc_couple_male_c" });
        }

        /// <summary>
        /// 在预制体配置的挂点上装配角色外观并绑定 AnimExpand。
        /// </summary>
        private static void Wire(string obstaclePath, params string[][] prefabNames)
        {
            var root = PrefabUtility.LoadPrefabContents(obstaclePath);
            try
            {
                var obstacle = new SerializedObject(root.GetComponent<NpcObstacle>());
                var slots = obstacle.FindProperty("_modelSlots");
                for (var i = 0; i < prefabNames.Length; i++)
                {
                    var slot = slots.GetArrayElementAtIndex(i);
                    var anchor = (Transform)slot.FindPropertyRelative("_anchor").objectReferenceValue;
                    var models = slot.FindPropertyRelative("_models");
                    var candidates = new List<AnimExpand>(prefabNames[i].Length);
                    foreach (var prefabName in prefabNames[i])
                    {
                        var modelPath = PrefabDir + "/" + prefabName + ".prefab";
                        GameObject instance = null;
                        foreach (Transform child in anchor)
                        {
                            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject) != modelPath) continue;
                            instance = child.gameObject;
                            break;
                        }

                        if (instance == null)
                        {
                            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, anchor);
                            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                            instance.transform.localScale = Vector3.one;
                        }

                        var animation = instance.GetComponent<AnimExpand>();
                        if (animation == null) throw new InvalidOperationException("角色模型缺少 AnimExpand：" + modelPath);
                        candidates.Add(animation);
                    }

                    for (var j = 0; j < models.arraySize; j++)
                    {
                        if (models.GetArrayElementAtIndex(j).objectReferenceValue is AnimExpand animation &&
                            animation.transform.parent == anchor && !candidates.Contains(animation))
                            candidates.Add(animation);
                    }

                    models.arraySize = candidates.Count;
                    for (var j = 0; j < candidates.Count; j++)
                    {
                        models.GetArrayElementAtIndex(j).objectReferenceValue = candidates[j];
                        candidates[j].gameObject.SetActive(j == 0);
                    }
                }

                obstacle.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, obstaclePath);
                Line("障碍物预制体已保存: " + obstaclePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>把 Base_Mesh 上所有槽位网格清掉，只保留骨架与槽位节点。</summary>
        private static void ClearSlots(GameObject character)
        {
            foreach (var smr in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMesh = null;
                smr.enabled = false;
            }
        }

        /// <summary>把部件 mesh 换到以槽位名开头的子物体上。</summary>
        private static void ApplyPart(GameObject character, string slot, string partPath, Material material)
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
            target.sharedMaterial = material;
            target.localBounds = partSmr.sharedMesh.bounds;
            target.enabled = true;
            Line("槽位 " + slot + " ← " + partSmr.sharedMesh.name + "  (" + partPath + ")");
        }

        /// <summary>
        /// 自建长发：网格顶点在 Body 的网格空间里，挂到 Head 骨骼下之后，
        /// 局部矩阵必须设成 Head 的 bindpose —— bindpose 正是「网格空间 → 骨骼局部空间」
        /// 的变换，这样才会正好套在头上，并随头部动作一起走。
        /// </summary>
        private static void AttachLongHair(GameObject character, Material colorMat)
        {
            var hairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LongHairPath);
            if (hairPrefab == null)
            {
                Line("警告：找不到长发模型 " + LongHairPath);
                return;
            }

            var head = FindBone(character.transform, "Head");
            if (head == null)
            {
                Line("警告：找不到 Head 骨骼，长发未挂载");
                return;
            }

            var source = UnityEngine.Object.Instantiate(hairPrefab);
            var filter = source.GetComponentInChildren<MeshFilter>(true);
            if (filter == null || filter.sharedMesh == null)
            {
                Line("警告：长发模型没有 MeshFilter/mesh");
                UnityEngine.Object.DestroyImmediate(source);
                return;
            }

            // 不搬动 FBX 预制体实例里的子节点（Unity 不允许重构预制体实例），
            // 改为新建节点、引用同一份 mesh
            var holder = new GameObject("HairLong");
            holder.transform.SetParent(head, false);

            var bind = FindBindPose(character.transform, "Head");
            holder.transform.localPosition = bind.GetColumn(3);
            holder.transform.localRotation = bind.rotation;
            holder.transform.localScale = Vector3.one;

            holder.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = colorMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            UnityEngine.Object.DestroyImmediate(source);
            Line("长发已挂到 Head 骨骼，bindpose 平移 " + bind.GetColumn(3) +
                 "，缩放 " + bind.lossyScale);
        }

        /// <summary>在角色的蒙皮网格里找指定骨骼的 bindpose 矩阵。</summary>
        private static Matrix4x4 FindBindPose(Transform root, string boneName)
        {
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;

                var bones = smr.bones;
                var bindposes = smr.sharedMesh.bindposes;
                for (var i = 0; i < bones.Length && i < bindposes.Length; i++)
                {
                    if (bones[i] != null && string.Equals(bones[i].name, boneName, StringComparison.Ordinal))
                        return bindposes[i];
                }
            }

            Line("警告：找不到 " + boneName + " 的 bindpose，长发会错位");
            return Matrix4x4.identity;
        }

        private static Transform FindBone(Transform root, string boneName)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(t.name, boneName, StringComparison.Ordinal)) return t;
            }

            return null;
        }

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

        private static Material EnsureMaterial(string name, Color color, float smoothness)
        {
            var path = MatDir + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Line("警告：找不到 URP Lit 着色器，退回默认材质");
                return AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
            }

            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            if (!AssetDatabase.IsValidFolder(MatDir))
            {
                AssetDatabase.CreateFolder("Assets/GameRes", "Materials");
            }

            AssetDatabase.CreateAsset(mat, path);
            Line("材质已创建: " + path);
            return mat;
        }

        private static void Line(string s)
        {
            Log.AppendLine(s);
            Debug.Log("[CampusNpcSetup] " + s);
        }
    }
}
