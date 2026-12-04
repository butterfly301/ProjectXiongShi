using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HotUpdate.Utility.Editor
{
    /// <summary>
    /// NPC 外观变体装配，和 CampusNpcSetup 同一套路：实例化 Base_Mesh，把槽位
    /// SkinnedMeshRenderer 的 mesh 换成包里其他部件，材质留在调色板 Color.mat 上。
    ///
    /// 与 CampusNpcSetup 的两点差别：
    ///   1. 换色不换材质类型，改的是调色板贴图采样偏移。包里 Textures.png 的横轴是色相环、
    ///      纵轴是明度分带，所以给材质一个 _BaseMap 横向偏移就等于整片旋转色相，
    ///      明暗渐变和贴图细节全部保留。偏移由部件自身的 UV 中心和目标色相算出，不写死。
    ///   2. Base_Mesh 的槽位只是网格容器（44 根骨骼、44 个 bindpose 全包一致），
    ///      可以互换。整套衣服占一个槽、袜子借用空槽，槽位名按实际内容改名，预制体层级自解释。
    ///
    /// 生成六个预制体（Assets/GameRes/Prefabs/Characters/）：
    ///   npc_running_student_b   青绿T + 灰短裤 + 白球鞋 + 侧分 + 入耳耳机             跑步
    ///   npc_running_student_c   紫连帽衫 + 靛蓝长裤 + 白球鞋 + 深灰短发 + 金框眼镜   跑步
    ///   npc_couple_female_b     樱粉浴衣 + 拖鞋 + 长发                                走路
    ///   npc_couple_male_b       绿V领T + 卡其工装裤 + 白球鞋 + 侧分                   走路
    ///   npc_couple_female_c     玫红V领T + 靛蓝长裤 + 白球鞋 + 卷发                   走路
    ///   npc_couple_male_c       多彩马甲 + 浅蓝长裤 + 白球鞋 + 深灰短发 + 蓝墨镜       走路
    ///
    /// 菜单：Jianghu/NPC/初始化 NPC 变体
    /// 可重复执行，每次重建预制体和调色板材质。日志写到 Library/CampusNpcVariants.log。
    /// </summary>
    public static class CampusNpcVariants
    {
        private const string LogPath = "Library/CampusNpcVariants.log";

        private const string BaseMeshPath =
            "Assets/ithappy/Creative_Characters_FREE/Meshes/Base_Mesh.fbx";

        private const string ColorMatPath =
            "Assets/ithappy/Creative_Characters_FREE/Materials/Color.mat";

        private const string LongHairPath = "Assets/GameRes/Models/Hairstyle_Long_001.fbx";

        private const string MatDir = "Assets/GameRes/Materials";

        private const string PrefabDir = "Assets/GameRes/Prefabs/Characters";

        private const string PackPrefabs = "Assets/ithappy/Creative_Characters_FREE/Prefabs/";

        /// <summary>调色板横向偏移的目标区间。两端是贴图留白和灰色带，落进去会掉色。</summary>
        private const float HueMin = 0.02f;

        private const float HueMax = 0.87f;

        private static readonly StringBuilder Log = new StringBuilder();

        /// <summary>一个部件：槽位、部件预制体、可选的色相目标（null 表示保留原色）。</summary>
        private sealed class Part
        {
            public string Slot;
            public string Path;
            public float? Hue;

            /// <summary>槽位名与内容不符时改掉，让预制体层级自解释。</summary>
            public string RenameSlot;
        }

        private static Part P(string slot, string rel, float? hue = null, string renameSlot = null)
        {
            return new Part
            {
                Slot = slot,
                Path = PackPrefabs + rel + ".prefab",
                Hue = hue,
                RenameSlot = renameSlot,
            };
        }

        private sealed class Profile
        {
            public string Name;
            public string PrefabName;
            public bool LongHair;
            public Part[] Parts;
        }

        /// <summary>
        /// 色相目标按调色板实测取值：0.05 玫红、0.10 品红、0.14 紫、0.21 靛蓝、0.30 天蓝、
        /// 0.40 青绿、0.50 绿、0.62 卡其、0.70 橙。
        /// </summary>
        private static readonly Profile[] Profiles =
        {
            new Profile
            {
                Name = "跑步同学·田径队",
                PrefabName = "npc_running_student_b",
                Parts = new[]
                {
                    P("Body", "Body/Body_010"),
                    P("Faces", "Faces/Male_emotion_happy_002"),
                    P("Hairstyle", "Hairstyle/Hairstyle_Male_001"),
                    P("Accessories", "Face Accessories/Headphones_002"),
                    P("T_Shirt", "Outwear/Outwear_004", 0.40f),
                    P("Pants", "Shorts/Shorts_003"),
                    P("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
            new Profile
            {
                Name = "跑步同学·夜跑",
                PrefabName = "npc_running_student_c",
                Parts = new[]
                {
                    P("Body", "Body/Body_010"),
                    P("Faces", "Faces/Male_emotion_usual_001"),
                    P("Hairstyle", "Hairstyle/Hairstyle_Male_005"),
                    P("Glasses", "Glasses/Glasses_006"),
                    P("Outerwear", "Outwear/Outwear_050", 0.14f),
                    P("Pants", "Pants/Pants_009"),
                    P("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
            new Profile
            {
                Name = "情侣女生·浴衣",
                PrefabName = "npc_couple_female_b",
                LongHair = true,
                Parts = new[]
                {
                    P("Body", "Body/Body_010"),
                    P("Faces", "Faces/Male_emotion_happy_002"),
                    P("Full_body", "Outfit/Outfit_010", 0.06f),
                    P("Shoes", "Shoes/Shoe_Slippers_002"),
                },
            },
            new Profile
            {
                Name = "情侣男生·绿T",
                PrefabName = "npc_couple_male_b",
                Parts = new[]
                {
                    P("Body", "Body/Body_010"),
                    P("Faces", "Faces/Male_emotion_usual_001"),
                    P("Hairstyle", "Hairstyle/Hairstyle_Male_001"),
                    P("T_Shirt", "Outwear/Outwear_004", 0.50f),
                    P("Pants", "Pants/Pants_010", 0.62f),
                    P("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
            new Profile
            {
                Name = "情侣女生·玫红T",
                PrefabName = "npc_couple_female_c",
                Parts = new[]
                {
                    P("Body", "Body/Body_010"),
                    P("Faces", "Faces/Male_emotion_happy_002"),
                    P("Hairstyle", "Hairstyle Single/Hairstyle_Male_Single_006"),
                    P("T_Shirt", "Outwear/Outwear_004", 0.05f),
                    P("Pants", "Pants/Pants_009", 0.21f),
                    P("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
            new Profile
            {
                Name = "情侣男生·马甲",
                PrefabName = "npc_couple_male_c",
                Parts = new[]
                {
                    P("Body", "Body/Body_010"),
                    P("Faces", "Faces/Male_emotion_usual_001"),
                    P("Hairstyle", "Hairstyle/Hairstyle_Male_005"),
                    P("Glasses", "Glasses/Glasses_006"),
                    P("Outerwear", "Outwear/Outwear_043"),
                    P("Pants", "Pants/Pants_009"),
                    P("Shoes", "Shoes/Shoe_Sneakers_009"),
                },
            },
        };

        [MenuItem("Jianghu/NPC/初始化 NPC 变体", false, 23)]
        public static void Run()
        {
            Log.Clear();
            try
            {
                Line("=== CampusNpcVariants start " + DateTime.Now.ToString("HH:mm:ss") + " ===");
                AssetDatabase.Refresh();

                var baseMesh = AssetDatabase.LoadAssetAtPath<GameObject>(BaseMeshPath);
                var colorMat = AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
                var controller =
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CampusNpcSetup.ControllerPath);
                if (baseMesh == null) throw new InvalidOperationException("找不到 Base_Mesh " + BaseMeshPath);
                if (colorMat == null) throw new InvalidOperationException("找不到材质 " + ColorMatPath);
                if (controller == null) throw new InvalidOperationException("找不到控制器 " + CampusNpcSetup.ControllerPath);

                foreach (var profile in Profiles)
                {
                    Build(profile, baseMesh, colorMat, controller);
                }

                CampusNpcSetup.WireObstacles();
                Line("=== CampusNpcVariants done ===");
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
                Debug.Log("[CampusNpcVariants] 完成，日志: " + LogPath);
            }
        }

        private static void Build(
            Profile profile,
            GameObject baseMesh,
            Material colorMat,
            RuntimeAnimatorController controller)
        {
            var character = UnityEngine.Object.Instantiate(baseMesh);
            character.name = profile.PrefabName;
            ClearSlots(character);

            foreach (var part in profile.Parts)
            {
                var material = part.Hue.HasValue
                    ? EnsurePaletteMaterial(part.Path, part.Hue.Value)
                    : colorMat;
                if (!ApplyPart(character, part, material)) continue;

                // 槽位名按实际内容改名，之后连查三个预制体也看得懂
                if (part.RenameSlot != null)
                {
                    var smr = FindSlotRenderer(character.transform, part.Slot);
                    if (smr != null) smr.name = part.RenameSlot;
                }
            }

            if (profile.LongHair) AttachLongHair(character, colorMat);

            CampusNpcSetup.ConfigureAnimation(character, controller);

            if (!AssetDatabase.IsValidFolder(PrefabDir))
            {
                AssetDatabase.CreateFolder("Assets/GameRes/Prefabs", "Characters");
            }

            var path = PrefabDir + "/" + profile.PrefabName + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(character, path);
            Line("预制体已保存: " + path + "  (" + profile.Name + ")");
            UnityEngine.Object.DestroyImmediate(character);
        }

        /// <summary>
        /// 取出部件的 UV 横向中心，算出到目标色相的距离，做成 Color.mat 的副本，
        /// 只改 _BaseMap 的横向偏移。偏移按三位小数取整，同一色相的部件共用一个材质。
        /// </summary>
        private static Material EnsurePaletteMaterial(string partPath, float hueTarget)
        {
            var partGo = AssetDatabase.LoadAssetAtPath<GameObject>(partPath);
            var partSmr = partGo != null ? partGo.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (partSmr == null || partSmr.sharedMesh == null || partSmr.sharedMesh.uv.Length == 0)
            {
                Line("警告：部件没有 UV，无法换色，改用原色 " + partPath);
                return AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
            }

            var uv = partSmr.sharedMesh.uv;
            var min = uv[0].x;
            var max = uv[0].x;
            foreach (var t in uv)
            {
                if (t.x < min) min = t.x;
                if (t.x > max) max = t.x;
            }

            var center = (min + max) * 0.5f;
            var offset = Mathf.Repeat(hueTarget - center, 1f);
            if (offset > 0.5f) offset -= 1f;
            offset = Mathf.Round(offset * 1000f) / 1000f;

            var landed = Mathf.Repeat(center + offset, 1f);
            if (landed < HueMin || landed > HueMax)
            {
                Line("警告：色相偏移后落在留白带，颜色会发灰 " + partPath +
                     " landed=" + landed.ToString("F3"));
            }

            var key = Mathf.RoundToInt(offset * 1000f).ToString("0000");
            var name = "Palette_" + key;
            var path = MatDir + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                Line("复用材质 " + name + "  (" + Path.GetFileName(partPath) +
                     " u " + min.ToString("F3") + ".." + max.ToString("F3") +
                     " → 偏移 " + offset.ToString("F3") + ")");
                return existing;
            }

            var colorMat = AssetDatabase.LoadAssetAtPath<Material>(ColorMatPath);
            var mat = new Material(colorMat) { name = name };
            mat.SetTextureOffset("_BaseMap", new Vector2(offset, 0f));

            if (!AssetDatabase.IsValidFolder(MatDir))
            {
                AssetDatabase.CreateFolder("Assets/GameRes", "Materials");
            }

            AssetDatabase.CreateAsset(mat, path);
            Line("材质已创建 " + path + "  (" + Path.GetFileName(partPath) +
                 " u " + min.ToString("F3") + ".." + max.ToString("F3") +
                 " → 偏移 " + offset.ToString("F3") + ")");
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        /// <summary>清掉 Base_Mesh 自带的槽位网格，避免残留部位互相穿模。</summary>
        private static void ClearSlots(GameObject character)
        {
            foreach (var smr in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMesh = null;
                smr.enabled = false;
            }
        }

        private static bool ApplyPart(GameObject character, Part part, Material material)
        {
            var partGo = AssetDatabase.LoadAssetAtPath<GameObject>(part.Path);
            if (partGo == null)
            {
                Line("警告：找不到部件 " + part.Path);
                return false;
            }

            var partSmr = partGo.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (partSmr == null || partSmr.sharedMesh == null)
            {
                Line("警告：部件没有 SkinnedMeshRenderer/mesh " + part.Path);
                return false;
            }

            var target = FindSlotRenderer(character.transform, part.Slot);
            if (target == null)
            {
                Line("警告：Base_Mesh 上找不到槽位 " + part.Slot);
                return false;
            }

            target.sharedMesh = partSmr.sharedMesh;
            target.sharedMaterial = material;
            target.localBounds = partSmr.sharedMesh.bounds;
            target.enabled = true;
            Line("槽位 " + part.Slot + " ← " + partSmr.sharedMesh.name +
                 "  (材质 " + material.name + ")");
            return true;
        }

        /// <summary>
        /// 自建长发：网格顶点在 Body 的网格空间里，挂到 Head 骨骼下之后，
        /// 局部矩阵必须设成 Head 的 bindpose，才会正好套在头上并随头部动作一起走。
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
            Line("长发已挂到 Head 骨骼，bindpose 平移 " + bind.GetColumn(3));
        }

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

        /// <summary>槽位在 FBX 里是嵌套层级的子物体，按名字前缀在整棵树里找带 SMR 的那个节点。</summary>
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

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith(slot, StringComparison.Ordinal))
                {
                    var smr = t.GetComponent<SkinnedMeshRenderer>();
                    if (smr != null) return smr;
                }
            }

            return null;
        }

        private static void Line(string s)
        {
            Log.AppendLine(s);
            Debug.Log("[CampusNpcVariants] " + s);
        }
    }
}
