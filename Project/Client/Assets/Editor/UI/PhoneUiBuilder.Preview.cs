using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HotUpdate.Utility.Editor
{
    public static partial class PhoneUiBuilder
    {
        private static readonly List<PhonePreview.OrderView> PreviewOrders = new List<PhonePreview.OrderView>();
        private static readonly List<PhonePreview.ProductView> PreviewProducts = new List<PhonePreview.ProductView>();
        private static readonly List<PhonePreview.Conversation> PreviewConversations = new List<PhonePreview.Conversation>();
        private static readonly List<TMP_Text> PreviewWallets = new List<TMP_Text>();
        private static RectTransform _previewNewOrders;
        private static RectTransform _previewQueuedOrders;
        private static RectTransform _previewLedgerList;
        private static TMP_Text _previewNewCount;
        private static TMP_Text _previewQueuedCount;
        private static TMP_Text _previewOrderSummary;
        private static TMP_Text _previewCapacityCount;
        private static TMP_Text _previewCapacityHint;
        private static TMP_Text _previewBalance;
        private static TMP_Text _previewPending;
        private static TMP_Text _previewIncome;
        private static TMP_Text _previewSpending;
        private static TMP_InputField _previewSearch;
        private static PhonePreview.EquipmentView _previewCapacitySlot;
        private static PhonePreview.EquipmentView _previewMoveSlot;

        private static void ResetPreviewBindings()
        {
            PreviewOrders.Clear();
            PreviewProducts.Clear();
            PreviewConversations.Clear();
            PreviewWallets.Clear();
        }

        private static void RegisterPreviewProduct(Product product, Button buy)
        {
            PreviewProducts.Add(new PhonePreview.ProductView
            {
                Id = product.id,
                Buy = buy,
                Label = buy.GetComponentInChildren<TMP_Text>()
            });
        }

        private static void BuildPhonePreview(Scene scene)
        {
            PhoneChatBuilder.Build();
            GameObject cameraObject = new GameObject("PhonePreviewCamera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            camera.orthographic = true;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject controls = new GameObject("PhonePreview");
            PhonePreview preview = controls.AddComponent<PhonePreview>();
            RectTransform templates = Node(controls.transform, "Templates");
            templates.gameObject.SetActive(false);
            RectTransform landing = PreviewCanvas("PreviewLauncher", 0);
            FillImage(landing, Background);
            RectTransform body = Vertical(landing, "Controls", 12f, 24);
            Inset(body, 0f, 130f, 0f, 60f);
            Text(body, "Title", "校园跑演示", 26f, Ink, true);
            Text(body, "Description", "打开手机接单、聊天，收起手机后模拟领取与结算。", 13f, Muted);
            RectTransform status = Card(body, "Status", 8f);
            TMP_Text landingStatus = Text(status, "Value", "携带 2 / 4 部 · 待取 3 部", 15f, Green, true);
            Button open = TextButton(body, "OpenPhone", "打开手机", Green, Color.white, 52f, 16f);
            Click(open, _panel.Open);
            RectTransform actions = Row(body, "RunActions", 10f, 48f);
            Click(TextButton(actions, "PickupPhone", "领取下一部", Color.white, Green, 48f), preview.PickupPhone);
            Click(TextButton(actions, "FinishLap", "完成委托一圈", Color.white, Green, 48f), preview.FinishLap);
            Click(TextButton(body, "ResetDemo", "重置演示", Pale, Green, 48f), preview.ResetDemo);
            PhonePreviewBuilder.Bind(preview, _panel, landingStatus);
            GameObject playerShow = new GameObject("PlayerShow");
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameRes/Prefabs/Characters/Player.prefab"), playerShow.transform);
            player.name = "Player";
            player.transform.localPosition = Vector3.zero;
            player.transform.localRotation = Quaternion.identity;
            PhonePlayerPreviewBuilder.Build(scene);
        }

        private static RectTransform PreviewCanvas(string name, int order)
        {
            RectTransform root = Node(null, name);
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(375f, 812f);
            scaler.matchWidthOrHeight = 0f;
            canvas.scaleFactor = 1f;
            root.gameObject.AddComponent<GraphicRaycaster>();
            return root;
        }

        private static void BindPreviewEquipment(SerializedProperty property, PhonePreview.EquipmentView view)
        {
            property.FindPropertyRelative("Name").objectReferenceValue = view.Name;
            property.FindPropertyRelative("Effect").objectReferenceValue = view.Effect;
            property.FindPropertyRelative("Artwork").objectReferenceValue = view.Artwork;
        }
    }
}
