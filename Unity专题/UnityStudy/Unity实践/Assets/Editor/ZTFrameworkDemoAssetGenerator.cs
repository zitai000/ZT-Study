using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ZTGame.Demo;
using ZTFramework.UI;

namespace ZTFramework.EditorTools
{
    public static class ZTFrameworkDemoAssetGenerator
    {
        private const string DemoPrefabPath = "Assets/Resources/UI/Demo/DemoPanel.prefab";
        private const string DemoScenePath = "Assets/Scenes/DemoScene.unity";

        [MenuItem("ZT Framework/Create Demo Assets")]
        public static void CreateDemoAssets()
        {
            CreateDemoPrefab();
            CreateDemoScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ZTFrameworkDemoAssetGenerator] Demo assets created.");
        }

        private static void CreateDemoPrefab()
        {
            Directory.CreateDirectory("Assets/Resources/UI/Demo");

            var root = new GameObject("DemoPanel", typeof(RectTransform), typeof(DemoPanelController));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            var panel = CreateRect("Panel", root.transform, new Vector2(0.5f, 0.5f), new Vector2(640, 360));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.1f, 0.14f, 0.96f);

            var title = CreateText("TitleText", panel, "ZT UI Framework", 36, TextAnchor.MiddleCenter);
            title.anchorMin = new Vector2(0.08f, 0.68f);
            title.anchorMax = new Vector2(0.92f, 0.88f);
            title.offsetMin = Vector2.zero;
            title.offsetMax = Vector2.zero;
            MarkExport(title.gameObject, nameof(Text), "TitleText");

            var hint = CreateText("HintText", panel, "Loaded by BaseResLoader -> ResourcesResService", 22, TextAnchor.MiddleCenter);
            hint.anchorMin = new Vector2(0.08f, 0.38f);
            hint.anchorMax = new Vector2(0.92f, 0.58f);
            hint.offsetMin = Vector2.zero;
            hint.offsetMax = Vector2.zero;
            MarkExport(hint.gameObject, nameof(Text), "HintText");

            var buttonRect = CreateRect("CloseButton", panel, new Vector2(0.5f, 0.18f), new Vector2(180, 52));
            var buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.color = new Color(0.25f, 0.5f, 0.9f, 1f);
            buttonRect.gameObject.AddComponent<Button>();
            MarkExport(buttonRect.gameObject, nameof(Button), "CloseButton");

            var buttonText = CreateText("Text", buttonRect, "Close", 22, TextAnchor.MiddleCenter);
            buttonText.anchorMin = Vector2.zero;
            buttonText.anchorMax = Vector2.one;
            buttonText.offsetMin = Vector2.zero;
            buttonText.offsetMax = Vector2.zero;

            ZTViewExporter.ExportView(root, DemoPrefabPath);
            PrefabUtility.SaveAsPrefabAsset(root, DemoPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void CreateDemoScene()
        {
            Directory.CreateDirectory("Assets/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("GameBootstrap");
            bootstrap.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, DemoScenePath);
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchor, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private static RectTransform CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment)
        {
            var rect = CreateRect(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero);
            var text = rect.gameObject.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            return rect;
        }

        private static void MarkExport(GameObject gameObject, string exportTypeName, string exportName)
        {
            var itemVariable = gameObject.AddComponent<UIItemVariable>();
            itemVariable.CustomExportTypeName = exportTypeName;
            itemVariable.ExportName = exportName;
            itemVariable.TryToAttachObject();
        }
    }
}