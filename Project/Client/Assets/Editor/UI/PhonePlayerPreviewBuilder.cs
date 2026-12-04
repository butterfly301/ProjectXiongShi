using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HotUpdate.Utility.Editor
{
    public static class PhonePlayerPreviewBuilder
    {
        public const string TexturePath = "Assets/UI/Phone/PlayerPortrait.renderTexture";

        public static string UpdateCurrentScene()
        {
            Scene scene = SceneManager.GetSceneByPath(PhoneUiBuilder.PreviewPath);
            Camera camera = Build(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Render(camera);
            return "玩家展示摄像机已配置，输出 " + TexturePath;
        }

        public static Camera Build(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            Transform show = roots.Single(root => root.name == "PlayerShow").transform;
            Transform player = show.Cast<Transform>().Single(child => child.name == "Player");
            string[] owned = { "PortraitCamera", "PortraitKeyLight", "PortraitFillLight" };
            foreach(Transform previous in show.Cast<Transform>().Where(child => owned.Contains(child.name)).ToArray())
                Object.DestroyImmediate(previous.gameObject);

            int layer = LayerMask.NameToLayer("Player");
            int mask = 1 << layer;
            foreach(Transform node in player.GetComponentsInChildren<Transform>(true))
            {
                node.gameObject.layer = layer;
                PrefabUtility.RecordPrefabInstancePropertyModifications(node.gameObject);
            }
            Animator animator = player.GetComponentInChildren<Animator>(true);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

            Renderer[] renderers = player.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.bounds.size.sqrMagnitude > 0f).ToArray();
            Bounds bounds = renderers[0].bounds;
            foreach(Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            RenderTexture texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(TexturePath);
            GameObject cameraObject = new GameObject("PortraitCamera", typeof(Camera), typeof(UniversalAdditionalCameraData));
            cameraObject.transform.SetParent(show, false);
            Camera camera = cameraObject.GetComponent<Camera>();
            Vector3 forward = player.forward;
            float distance = Mathf.Max(3f, bounds.size.magnitude * 2f);
            camera.transform.position = bounds.center + forward * distance;
            camera.transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);
            Vector3 right = camera.transform.right;
            float width = 2f * Vector3.Dot(bounds.extents, new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y), Mathf.Abs(right.z)));
            camera.orthographic = true;
            camera.aspect = (float)texture.width / texture.height;
            camera.orthographicSize = Mathf.Max(bounds.extents.y, width * 0.5f / camera.aspect) * 1.08f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = distance + bounds.size.magnitude * 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask = mask;
            camera.targetTexture = texture;
            camera.depth = -10f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.useOcclusionCulling = false;
            UniversalAdditionalCameraData data = cameraObject.GetComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresColorTexture = false;
            data.requiresDepthTexture = false;

            AddLight(show, "PortraitKeyLight", bounds.center, bounds.center + forward * 3f - right * 2f + Vector3.up * 3f,
                new Color(1f, 0.96f, 0.9f), 1.25f, mask);
            AddLight(show, "PortraitFillLight", bounds.center, bounds.center + forward * 2f + right * 3f + Vector3.up,
                new Color(0.84f, 0.92f, 1f), 0.65f, mask);
            Camera background = roots.Single(root => root.name == "PhonePreviewCamera").GetComponent<Camera>();
            background.cullingMask &= ~mask;
            EditorUtility.SetDirty(background);
            return camera;
        }

        public static void Render(Camera camera)
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = camera.targetTexture };
            RenderPipeline.SubmitRenderRequest(camera, request);
        }

        private static void AddLight(Transform parent, string name, Vector3 target, Vector3 position, Color color, float intensity, int mask)
        {
            GameObject node = new GameObject(name, typeof(Light));
            node.transform.SetParent(parent, false);
            node.transform.position = position;
            node.transform.rotation = Quaternion.LookRotation(target - position, Vector3.up);
            Light light = node.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.cullingMask = mask;
        }
    }
}
