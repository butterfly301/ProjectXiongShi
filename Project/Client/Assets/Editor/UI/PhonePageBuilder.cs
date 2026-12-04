using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HotUpdate.Utility.Editor
{
    public static class PhonePageBuilder
    {
        public const string PagePath = "Assets/GameRes/UI/Phone/Pages";
        private const string AddressableGroup = "Default Local Group";

        [MenuItem("Jianghu/UI/拆分手机页面预制体", false, 41)]
        public static void ExtractFromScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            GameObject panelRoot = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PhonePanel>(true))
                .Single().gameObject;
            RectTransform pages = panelRoot.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Pages");

            EnsureFolder();
            foreach(RectTransform page in pages.Cast<Transform>().Cast<RectTransform>().ToArray())
                SavePage(page.gameObject, panelRoot);

            GameObject contents = PrefabUtility.LoadPrefabContents(PhoneUiBuilder.PrefabPath);
            try
            {
                RectTransform prefabPages = contents.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Pages");
                RewritePanel(contents, prefabPages);
                PrefabUtility.SaveAsPrefabAsset(contents, PhoneUiBuilder.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
            PhonePreviewBuilder.UpdateCurrentScene();
            AssetDatabase.SaveAssets();
        }

        public static void Extract(GameObject panelRoot)
        {
            EnsureFolder();
            RectTransform pages = panelRoot.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Pages");
            foreach(RectTransform page in pages.Cast<Transform>().Cast<RectTransform>().ToArray())
                SavePage(page.gameObject, panelRoot);
            RewritePanel(panelRoot, pages);
        }

        private static void EnsureFolder()
        {
            if(!AssetDatabase.IsValidFolder("Assets/GameRes/UI/Phone")) AssetDatabase.CreateFolder("Assets/GameRes/UI", "Phone");
            if(!AssetDatabase.IsValidFolder(PagePath)) AssetDatabase.CreateFolder("Assets/GameRes/UI/Phone", "Pages");
        }

        private static void SavePage(GameObject page, GameObject panelRoot)
        {
            GameObject copy = UnityEngine.Object.Instantiate(page);
            copy.name = page.name;
            StripExternalCalls(copy);
            BindView(copy, panelRoot);
            copy.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(copy, PageAsset(page.name));
            UnityEngine.Object.DestroyImmediate(copy);
        }

        private static void StripExternalCalls(GameObject page)
        {
            foreach(Button button in page.GetComponentsInChildren<Button>(true))
                Strip(button, "m_OnClick", page);
            foreach(Toggle toggle in page.GetComponentsInChildren<Toggle>(true))
                Strip(toggle, "onValueChanged", page);
        }

        private static void Strip(Component owner, string property, GameObject page)
        {
            SerializedObject serialized = new SerializedObject(owner);
            SerializedProperty calls = serialized.FindProperty(property + ".m_PersistentCalls.m_Calls");
            for(int i = calls.arraySize - 1; i >= 0; i--)
            {
                UnityEngine.Object target = calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target").objectReferenceValue;
                Transform targetTransform = target is Component component ? component.transform : (target as GameObject)?.transform;
                if(targetTransform == null || !targetTransform.IsChildOf(page.transform))
                    calls.DeleteArrayElementAtIndex(i);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindView(GameObject page, GameObject panelRoot)
        {
            switch(page.name)
            {
                case "Page_home": BindHome(page); break;
                case "Page_chats": BindChats(page); break;
                case "Page_orders": BindOrders(page, panelRoot); break;
                case "Page_orders-summary": BindSummary(page); break;
                case "Page_market": BindComposer(page); break;
                case "Page_zhang": BindConversation(page, "zhang"); break;
                case "Page_fei": BindConversation(page, "fei"); break;
                case "Page_sun": BindConversation(page, "sun"); break;
            }
        }

        private static void BindHome(GameObject page)
        {
            PhoneHomeView view = page.AddComponent<PhoneHomeView>();
            SerializedObject binding = new SerializedObject(view);
            Button start = Named<Button>(page, "StartRun");
            Set(binding, "_distance", Named<TMP_Text>(Named<RectTransform>(page, "Distance"), "Value"));
            Set(binding, "_runLabel", Named<TMP_Text>(start, "Label"));
            Set(binding, "_startRun", start);
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindOrders(GameObject page, GameObject panelRoot)
        {
            RectTransform templates = Templates(page);
            RectTransform market = panelRoot.GetComponentsInChildren<RectTransform>(true).Single(rect => rect.name == "Page_market");
            PhoneChatBubble source = Named<PhoneChatBubble>(market, "OutgoingTemplate");
            PhoneChatBubble message = UnityEngine.Object.Instantiate(source, templates, false);
            message.name = "OrderMessageTemplate";
            message.gameObject.SetActive(false);

            PhoneOrdersView view = page.AddComponent<PhoneOrdersView>();
            SerializedObject binding = new SerializedObject(view);
            ScrollRect scroll = Named<ScrollRect>(page, "ScrollView");
            RectTransform toolbar = Named<RectTransform>(page, "GroupToolbar");
            Set(binding, "_capacity", Named<TMP_Text>(toolbar, "Capacity"));
            Set(binding, "_summaryLink", Named<Button>(toolbar, "OrderSummary"));
            Set(binding, "_messages", scroll.content);
            Set(binding, "_scroll", scroll);
            Set(binding, "_template", message);
            SerializedProperty orders = binding.FindProperty("_orders");
            orders.arraySize = 7;
            for(int i = 0; i < orders.arraySize; i++)
            {
                string id = "a" + (i + 1);
                Button accept = Named<Button>(Named<RectTransform>(page, "Order_" + id), "Accept");
                SerializedProperty item = orders.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Id").stringValue = id;
                item.FindPropertyRelative("Accept").objectReferenceValue = accept;
                item.FindPropertyRelative("Status").objectReferenceValue = Named<TMP_Text>(accept, "Caption");
            }
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindSummary(GameObject page)
        {
            RectTransform queued = Named<RectTransform>(page, "Orders_queued");
            RectTransform carrying = Named<RectTransform>(page, "Orders_carrying");
            RectTransform done = Named<RectTransform>(page, "Orders_done");
            RectTransform templates = Templates(page);
            RectTransform row = UnityEngine.Object.Instantiate(Named<RectTransform>(queued, "Order_a3"), templates, false);
            row.name = "SummaryTemplate";
            row.gameObject.SetActive(false);
            PhonePreviewOrderRow template = row.gameObject.AddComponent<PhonePreviewOrderRow>();
            SerializedObject rowBinding = new SerializedObject(template);
            Set(rowBinding, "_name", Named<TMP_Text>(row, "Name"));
            Set(rowBinding, "_status", Named<TMP_Text>(row, "Status"));
            Set(rowBinding, "_price", Named<TMP_Text>(row, "Price"));
            Set(rowBinding, "_note", Named<TMP_Text>(row, "Note"));
            Set(rowBinding, "_avatar", Named<Image>(row, "avatar-guest"));
            rowBinding.ApplyModifiedPropertiesWithoutUndo();

            GameObject queuedEmpty = Empty(done, queued, "PhonePreviewQueuedEmpty", "还没有待取的手机");
            GameObject carryingEmpty = Empty(done, carrying, "PhonePreviewCarryingEmpty", "还没有携带手机");

            PhoneSummaryView view = page.AddComponent<PhoneSummaryView>();
            SerializedObject binding = new SerializedObject(view);
            Set(binding, "_template", template);
            SetArray(binding, "_staticRows", new UnityEngine.Object[]
            {
                Named<RectTransform>(queued, "Order_a3").gameObject,
                Named<RectTransform>(queued, "Order_a4").gameObject,
                Named<RectTransform>(queued, "Order_a5").gameObject,
                Named<RectTransform>(carrying, "Order_a1").gameObject,
                Named<RectTransform>(carrying, "Order_a2").gameObject
            });
            Set(binding, "_queued", queued);
            Set(binding, "_carrying", carrying);
            Set(binding, "_done", done);
            Set(binding, "_queuedEmpty", queuedEmpty);
            Set(binding, "_carryingEmpty", carryingEmpty);
            Set(binding, "_doneEmpty", Named<RectTransform>(done, "Empty").gameObject);

            RectTransform filters = Named<RectTransform>(page, "OrderFilters");
            Toggle queuedFilter = Named<Toggle>(filters, "Filter_待取 3");
            Toggle carryingFilter = Named<Toggle>(filters, "Filter_携带中 2");
            Toggle doneFilter = Named<Toggle>(filters, "Filter_已完成 0");
            SetArray(binding, "_filters", new UnityEngine.Object[] { queuedFilter, carryingFilter, doneFilter });
            SetArray(binding, "_filterLabels", new UnityEngine.Object[]
            {
                Named<TMP_Text>(queuedFilter, "Label"), Named<TMP_Text>(queuedFilter, "SelectedLabel"),
                Named<TMP_Text>(carryingFilter, "Label"), Named<TMP_Text>(carryingFilter, "SelectedLabel"),
                Named<TMP_Text>(doneFilter, "Label"), Named<TMP_Text>(doneFilter, "SelectedLabel")
            });

            SerializedProperty avatars = binding.FindProperty("_avatars");
            avatars.arraySize = 2;
            string[] people = { "zhang", "guest" };
            for(int i = 0; i < people.Length; i++)
            {
                SerializedProperty item = avatars.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Id").stringValue = people[i];
                item.FindPropertyRelative("Sprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(
                    PhoneUiBuilder.RootPath + "/Art/avatar-" + people[i] + ".png");
            }
            Set(binding, "_findOrders", Named<Button>(page, "FindOrders"));
            Set(binding, "_scroll", Named<ScrollRect>(page, "ScrollView"));
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindChats(GameObject page)
        {
            PhoneChatsView view = page.AddComponent<PhoneChatsView>();
            SerializedObject binding = new SerializedObject(view);
            Set(binding, "_orderSummary", Named<TMP_Text>(Named<RectTransform>(page, "Group_orders"), "Preview"));

            string[] groups = { "orders", "market" };
            SerializedProperty groupArray = binding.FindProperty("_groups");
            groupArray.arraySize = groups.Length;
            for(int i = 0; i < groups.Length; i++)
            {
                RectTransform row = Named<RectTransform>(page, "Group_" + groups[i]);
                SerializedProperty item = groupArray.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Id").stringValue = groups[i];
                item.FindPropertyRelative("Open").objectReferenceValue = row.GetComponent<Button>();
            }

            string[] people = { "zhang", "fei", "sun" };
            SerializedProperty conversations = binding.FindProperty("_conversations");
            conversations.arraySize = people.Length;
            for(int i = 0; i < people.Length; i++)
            {
                RectTransform row = Named<RectTransform>(page, "Conversation_" + people[i]);
                SerializedProperty item = conversations.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Id").stringValue = people[i];
                item.FindPropertyRelative("Open").objectReferenceValue = row.GetComponent<Button>();
                item.FindPropertyRelative("Preview").objectReferenceValue = Named<TMP_Text>(row, "Preview");
                item.FindPropertyRelative("Time").objectReferenceValue = Named<TMP_Text>(row, "Time");
            }
            Set(binding, "_scroll", Named<ScrollRect>(page, "ScrollView"));
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindComposer(GameObject page)
        {
            PhoneComposerView view = page.AddComponent<PhoneComposerView>();
            SerializedObject binding = new SerializedObject(view);
            Set(binding, "_composer", Named<PhoneChatComposer>(page, "Composer"));
            Set(binding, "_scroll", Named<ScrollRect>(page, "ScrollView"));
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindConversation(GameObject page, string contact)
        {
            PhoneConversationView view = page.AddComponent<PhoneConversationView>();
            SerializedObject binding = new SerializedObject(view);
            binding.FindProperty("_contact").stringValue = contact;
            Set(binding, "_composer", Named<PhoneChatComposer>(page, "Composer"));
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Templates(GameObject page)
        {
            Transform existing = page.transform.Find("Templates");
            if(existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            RectTransform templates = (RectTransform)new GameObject("Templates", typeof(RectTransform)).transform;
            templates.SetParent(page.transform, false);
            templates.gameObject.SetActive(false);
            return templates;
        }

        private static GameObject Empty(RectTransform source, RectTransform parent, string name, string caption)
        {
            Transform existing = parent.Find(name);
            if(existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            RectTransform empty = UnityEngine.Object.Instantiate(Named<RectTransform>(source, "Empty"), parent, false);
            empty.name = name;
            Named<TMP_Text>(empty, "Caption").text = caption;
            empty.gameObject.SetActive(false);
            return empty.gameObject;
        }

        private static void RewritePanel(GameObject panelRoot, RectTransform pages)
        {
            foreach(RectTransform page in pages.Cast<Transform>().Cast<RectTransform>().ToArray())
                UnityEngine.Object.DestroyImmediate(page.gameObject);

            SerializedObject panel = new SerializedObject(panelRoot.GetComponent<PhonePanel>());
            SerializedProperty entries = panel.FindProperty("_pages");
            for(int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty item = entries.GetArrayElementAtIndex(i);
                string id = item.FindPropertyRelative("Id").stringValue;
                item.FindPropertyRelative("PrefabKey").stringValue = EnsureAddressable(PageAsset("Page_" + id));
            }
            panel.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string EnsureAddressable(string assetPath)
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            AddressableAssetGroup group = settings.groups.Single(item => item.Name == AddressableGroup);
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group);
            if(entry.address != assetPath) entry.SetAddress(assetPath);
            return entry.address;
        }

        private static string PageAsset(string name)
        {
            return PagePath + "/" + name + ".prefab";
        }

        private static T Named<T>(Component parent, string name) where T : Component
        {
            return parent.GetComponentsInChildren<T>(true).Single(component => component.name == name);
        }

        private static T Named<T>(GameObject parent, string name) where T : Component
        {
            return parent.GetComponentsInChildren<T>(true).Single(component => component.name == name);
        }

        private static void Set(SerializedObject binding, string field, UnityEngine.Object value)
        {
            binding.FindProperty(field).objectReferenceValue = value;
        }

        private static void SetArray(SerializedObject binding, string field, UnityEngine.Object[] values)
        {
            SerializedProperty array = binding.FindProperty(field);
            array.arraySize = values.Length;
            for(int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
