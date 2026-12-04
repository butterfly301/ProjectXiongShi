using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HotUpdate.Utility.Editor
{
    public static class PhonePreviewBuilder
    {
        public static string UpdateCurrentScene()
        {
            Scene scene = SceneManager.GetSceneByPath(PhoneUiBuilder.PreviewPath);
            GameObject[] roots = scene.GetRootGameObjects();
            PhonePreview preview = roots.Single(root => root.name == "PhonePreview").GetComponent<PhonePreview>();
            PhonePanel panel = roots.Single(root => root.name == "PhonePanel").GetComponent<PhonePanel>();
            RectTransform status = Named<RectTransform>(roots.Single(root => root.name == "PreviewLauncher").transform, "Status");
            Bind(preview, panel, Named<TMP_Text>(status, "Value"));

            Transform templates = roots.Single(root => root.name == "PhonePreview").transform.Find("Templates");
            Transform content = templates == null ? null : templates.Find("PhonePreviewContent");
            if(content != null) Object.DestroyImmediate(content.gameObject);

            SerializedObject serialized = new SerializedObject(panel);
            SerializedProperty pages = serialized.FindProperty("_pages");
            if(pages.prefabOverride)
                PrefabUtility.RevertPropertyOverride(pages, InteractionMode.AutomatedAction);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "手机预览绑定已更新：" + scene.path;
        }

        public static void Bind(PhonePreview preview, PhonePanel panel, TMP_Text landingStatus)
        {
            SerializedObject binding = new SerializedObject(preview);
            Set(binding, "_panel", panel);
            Set(binding, "_data", AssetDatabase.LoadAssetAtPath<TextAsset>(PhoneUiBuilder.RootPath + "/PhonePreviewData.json"));
            Set(binding, "_landingStatus", landingStatus);
            Set(binding, "_chatUnread", Named<RectTransform>(Named<RectTransform>(panel, "Tab_聊天"), "Unread").gameObject);
            binding.FindProperty("_baseDistance").floatValue = 46.82f;
            binding.FindProperty("_lapDistance").floatValue = 0.4f;
            binding.FindProperty("_capacity").intValue = 4;
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Named<T>(Component parent, string name) where T : Component
        {
            return parent.GetComponentsInChildren<T>(true).Single(component => component.name == name);
        }

        private static void Set(SerializedObject binding, string name, Object value)
        {
            binding.FindProperty(name).objectReferenceValue = value;
        }
    }
}
