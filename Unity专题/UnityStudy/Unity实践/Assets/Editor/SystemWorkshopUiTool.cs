using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ZTFramework.UI;

namespace ZTFramework.EditorTools
{
    public static class SystemWorkshopUiTool
    {
        private const string GenerateMenuPath = "Tools/System Workshop/Generate UI Prefabs From Spec";
        private const string SnapshotMenuPath = "Tools/System Workshop/Export Implementation Snapshot";
        private const string DefaultPrefabRoot = "Assets/Resources/UI/";
        private const string DefaultViewOutputRoot = "Assets/Scripts/Game/Generated/UIViews";

        private static readonly HashSet<string> SupportedRoles = new HashSet<string>(
            new[]
            {
                "Group",
                "GameObject",
                "RectTransform",
                "Text",
                "Image",
                "Button",
                "Toggle",
                "ScrollRect",
                "Mask",
                "HorizontalLayoutGroup",
                "VerticalLayoutGroup",
                "GridLayoutGroup",
                "ContentSizeFitter",
                "LayoutElement"
            },
            StringComparer.OrdinalIgnoreCase);

        [MenuItem(GenerateMenuPath)]
        public static void GenerateFromSpecMenu()
        {
            var path = EditorUtility.OpenFilePanel(
                "Select System Workshop UI spec",
                GetDefaultSpecDirectory(),
                "json");
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            try
            {
                GenerateFromSpec(path, true);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("System Workshop UI", exception.Message, "OK");
            }
        }

        [MenuItem(SnapshotMenuPath)]
        public static void ExportImplementationSnapshotMenu()
        {
            try
            {
                var prefabPaths = CollectSelectedPrefabPaths();
                if (prefabPaths.Count == 0)
                {
                    var folder = EditorUtility.OpenFolderPanel(
                        "Select UI prefab folder",
                        Path.Combine(Application.dataPath, "Resources/UI"),
                        string.Empty);
                    if (string.IsNullOrWhiteSpace(folder))
                    {
                        return;
                    }

                    var assetFolder = AbsoluteToAssetPath(folder);
                    if (string.IsNullOrWhiteSpace(assetFolder) || !AssetDatabase.IsValidFolder(assetFolder))
                    {
                        EditorUtility.DisplayDialog(
                            "System Workshop Snapshot",
                            "The selected folder must be inside this Unity project.",
                            "OK");
                        return;
                    }

                    prefabPaths = CollectPrefabPathsInFolder(assetFolder);
                }

                if (prefabPaths.Count == 0)
                {
                    EditorUtility.DisplayDialog("System Workshop Snapshot", "No prefab assets found.", "OK");
                    return;
                }

                var outputDirectory = GetDefaultSnapshotDirectory();
                Directory.CreateDirectory(outputDirectory);
                var outputPath = EditorUtility.SaveFilePanel(
                    "Save implementation snapshot",
                    outputDirectory,
                    "implementation_snapshot.json",
                    "json");
                if (string.IsNullOrWhiteSpace(outputPath))
                {
                    return;
                }

                var snapshot = BuildImplementationSnapshot(prefabPaths);
                File.WriteAllText(outputPath, JsonUtility.ToJson(snapshot, true));
                Debug.Log($"[SystemWorkshop] Exported {snapshot.prefabs.Length} prefab snapshots: {outputPath}");
                EditorUtility.DisplayDialog(
                    "System Workshop Snapshot",
                    $"Exported {snapshot.prefabs.Length} prefabs.\n{outputPath}",
                    "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("System Workshop Snapshot", exception.Message, "OK");
            }
        }

        public static void GenerateFromSpec(string specFilePath, bool askBeforeOverwrite = false)
        {
            if (string.IsNullOrWhiteSpace(specFilePath) || !File.Exists(specFilePath))
            {
                throw new FileNotFoundException("UI spec file was not found.", specFilePath);
            }

            var json = File.ReadAllText(specFilePath);
            var spec = JsonUtility.FromJson<UiPrefabSpec>(json);
            ValidateSpec(spec);

            var overwritePaths = spec.prefabs
                .Where(prefab => prefab != null
                    && !IsGeneration(prefab, "reuse")
                    && prefab.overwrite
                    && AssetDatabase.LoadAssetAtPath<GameObject>(prefab.path) != null)
                .Select(prefab => prefab.path)
                .ToArray();

            if (askBeforeOverwrite && overwritePaths.Length > 0)
            {
                var message = "These prefab assets will be overwritten:\n\n"
                    + string.Join("\n", overwritePaths)
                    + "\n\nContinue?";
                if (!EditorUtility.DisplayDialog("System Workshop UI", message, "Continue", "Cancel"))
                {
                    return;
                }
            }

            var reports = new List<string>();
            foreach (var prefab in SortPrefabs(spec.prefabs))
            {
                reports.Add(GeneratePrefab(spec, prefab));
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var report = string.Join("\n", reports);
            Debug.Log("[SystemWorkshop] UI generation report:\n" + report);
            EditorUtility.DisplayDialog("System Workshop UI", report, "OK");
        }

        private static string GeneratePrefab(UiPrefabSpec spec, UiPrefab prefab)
        {
            GameObject root = null;
            try
            {
                ValidatePrefab(prefab);
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefab.path);

                if (IsGeneration(prefab, "reuse"))
                {
                    return existing != null
                        ? $"SKIPPED reuse: {prefab.path}"
                        : $"FAILED reuse missing: {prefab.path}";
                }

                if (existing != null && !prefab.overwrite)
                {
                    return $"SKIPPED exists overwrite=false: {prefab.path}";
                }

                EnsureAssetDirectory(Path.GetDirectoryName(prefab.path)?.Replace("\\", "/"));
                root = CreateRoot(prefab);
                if (prefab.nodes != null)
                {
                    foreach (var node in prefab.nodes)
                    {
                        CreateNode(node, root.transform);
                    }
                }

                ValidateExportMarkers(root);
                var warnings = BuildLayoutWarnings(root, prefab.type);
                var outputRoot = string.IsNullOrWhiteSpace(spec.viewOutputRoot)
                    ? DefaultViewOutputRoot
                    : spec.viewOutputRoot;

                ZTViewExporter.ExportView(root, prefab.path, outputRoot, false);
                var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefab.path);
                if (savedPrefab == null)
                {
                    throw new InvalidOperationException($"Unity failed to save prefab: {prefab.path}");
                }

                return $"CREATED {prefab.type}: {prefab.path}{FormatWarnings(warnings)}";
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SystemWorkshop] Failed to generate {prefab?.name}.\n{exception}");
                return $"FAILED {prefab?.name}: {exception.Message}";
            }
            finally
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static GameObject CreateRoot(UiPrefab prefab)
        {
            GameObject root;
            if (IsGeneration(prefab, "clone"))
            {
                if (string.IsNullOrWhiteSpace(prefab.templatePath))
                {
                    throw new InvalidOperationException($"{prefab.name} uses clone but templatePath is empty.");
                }

                var template = AssetDatabase.LoadAssetAtPath<GameObject>(prefab.templatePath);
                if (template == null)
                {
                    throw new InvalidOperationException($"Template prefab was not found: {prefab.templatePath}");
                }

                root = PrefabUtility.InstantiatePrefab(template) as GameObject;
                if (root == null)
                {
                    throw new InvalidOperationException($"Could not instantiate template: {prefab.templatePath}");
                }
                root.name = prefab.name;
            }
            else
            {
                root = CreateUiObject(prefab.name, null);
                ApplyRootSize(root.GetComponent<RectTransform>(), prefab.size);
            }

            return root;
        }

        private static GameObject CreateNode(UiNode node, Transform parent)
        {
            if (node == null || string.IsNullOrWhiteSpace(node.name))
            {
                throw new InvalidOperationException("Every UI node requires a name.");
            }

            var role = NormalizeRole(node.role);
            if (!SupportedRoles.Contains(role))
            {
                throw new InvalidOperationException(
                    $"Unsupported role '{node.role}' on {node.name}. Supported roles: {string.Join(", ", SupportedRoles)}");
            }

            var gameObject = CreateUiObject(node.name, parent);
            ApplyRect(gameObject.GetComponent<RectTransform>(), node.rect);
            AddRoleComponents(gameObject, role, node.text);
            AddExportMarker(gameObject, node, role);
            gameObject.SetActive(!node.inactive);

            if (node.children != null)
            {
                foreach (var child in node.children)
                {
                    CreateNode(child, gameObject.transform);
                }
            }

            return gameObject;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            if (parent != null)
            {
                gameObject.transform.SetParent(parent, false);
            }
            return gameObject;
        }

        private static void AddRoleComponents(GameObject gameObject, string role, string textValue)
        {
            if (RoleEquals(role, "Text"))
            {
                var text = gameObject.AddComponent<Text>();
                text.text = string.IsNullOrWhiteSpace(textValue) ? gameObject.name : textValue;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.black;
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return;
            }

            if (RoleEquals(role, "Image"))
            {
                gameObject.AddComponent<Image>();
                return;
            }

            if (RoleEquals(role, "Button"))
            {
                var image = gameObject.AddComponent<Image>();
                var button = gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                return;
            }

            if (RoleEquals(role, "Toggle"))
            {
                var image = gameObject.AddComponent<Image>();
                var toggle = gameObject.AddComponent<Toggle>();
                toggle.targetGraphic = image;
                toggle.graphic = image;
                return;
            }

            if (RoleEquals(role, "ScrollRect"))
            {
                gameObject.AddComponent<Image>();
                gameObject.AddComponent<ScrollRect>();
                return;
            }

            if (RoleEquals(role, "Mask"))
            {
                gameObject.AddComponent<Image>();
                gameObject.AddComponent<Mask>();
                return;
            }

            if (RoleEquals(role, "HorizontalLayoutGroup"))
            {
                gameObject.AddComponent<HorizontalLayoutGroup>();
                return;
            }

            if (RoleEquals(role, "VerticalLayoutGroup"))
            {
                gameObject.AddComponent<VerticalLayoutGroup>();
                return;
            }

            if (RoleEquals(role, "GridLayoutGroup"))
            {
                gameObject.AddComponent<GridLayoutGroup>();
                return;
            }

            if (RoleEquals(role, "ContentSizeFitter"))
            {
                gameObject.AddComponent<ContentSizeFitter>();
                return;
            }

            if (RoleEquals(role, "LayoutElement"))
            {
                gameObject.AddComponent<LayoutElement>();
            }
        }

        private static void AddExportMarker(GameObject gameObject, UiNode node, string role)
        {
            var hasName = !string.IsNullOrWhiteSpace(node.exportName);
            var hasType = !string.IsNullOrWhiteSpace(node.exportType);
            if (!hasName && !hasType)
            {
                return;
            }
            if (!hasName)
            {
                throw new InvalidOperationException($"{node.name} has exportType but no exportName.");
            }

            var marker = gameObject.AddComponent<UIItemVariable>();
            marker.ExportName = node.exportName.Trim();
            marker.CustomExportTypeName = hasType
                ? node.exportType.Trim()
                : DefaultExportType(role);
            marker.TryToAttachObject();
            if (marker.ExportObject == null)
            {
                throw new InvalidOperationException(
                    $"{node.name} cannot export type '{marker.CustomExportTypeName}'.");
            }
        }

        private static string DefaultExportType(string role)
        {
            if (RoleEquals(role, "Group") || RoleEquals(role, "GameObject"))
            {
                return nameof(GameObject);
            }
            if (RoleEquals(role, "RectTransform"))
            {
                return nameof(RectTransform);
            }
            return role;
        }

        private static void ValidateExportMarkers(GameObject root)
        {
            var usedNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var marker in root.GetComponentsInChildren<UIItemVariable>(true))
            {
                if (string.IsNullOrWhiteSpace(marker.ExportName))
                {
                    throw new InvalidOperationException(
                        $"{GetRelativePath(marker.transform, root.transform)} has an empty export name.");
                }
                if (!usedNames.Add(marker.ExportName))
                {
                    throw new InvalidOperationException(
                        $"Duplicate export name '{marker.ExportName}' in prefab {root.name}.");
                }

                marker.TryToAttachObject();
                if (marker.ExportObject == null)
                {
                    throw new InvalidOperationException(
                        $"{GetRelativePath(marker.transform, root.transform)} cannot export '{marker.CustomExportTypeName}'.");
                }
            }
        }

        private static List<string> BuildLayoutWarnings(GameObject root, string prefabType)
        {
            var warnings = new List<string>();
            if (!string.Equals(prefabType, "Panel", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(prefabType, "Popup", StringComparison.OrdinalIgnoreCase))
            {
                return warnings;
            }

            if (root.transform.Find("Window") == null)
            {
                warnings.Add("missing Window");
            }
            if (root.transform.Find("Safearea") == null)
            {
                warnings.Add("missing Safearea");
            }
            return warnings;
        }

        private static string FormatWarnings(IReadOnlyCollection<string> warnings)
        {
            return warnings.Count == 0 ? string.Empty : $" [warnings: {string.Join(", ", warnings)}]";
        }

        private static void ApplyRootSize(RectTransform rect, float[] size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = ReadVector(size, new Vector2(1920f, 1080f));
        }

        private static void ApplyRect(RectTransform rect, UiRect spec)
        {
            if (spec == null)
            {
                return;
            }

            rect.anchorMin = ReadVector(spec.anchorMin, rect.anchorMin);
            rect.anchorMax = ReadVector(spec.anchorMax, rect.anchorMax);
            rect.pivot = ReadVector(spec.pivot, rect.pivot);
            rect.sizeDelta = ReadVector(spec.size, rect.sizeDelta);
            rect.anchoredPosition = ReadVector(spec.pos, rect.anchoredPosition);
        }

        private static Vector2 ReadVector(float[] values, Vector2 fallback)
        {
            return values != null && values.Length >= 2
                ? new Vector2(values[0], values[1])
                : fallback;
        }

        private static void ValidateSpec(UiPrefabSpec spec)
        {
            if (spec == null)
            {
                throw new InvalidOperationException("The JSON file is not a valid UI prefab spec.");
            }
            if (spec.prefabs == null || spec.prefabs.Length == 0)
            {
                throw new InvalidOperationException("The UI prefab spec contains no prefabs.");
            }
            if (!string.IsNullOrWhiteSpace(spec.viewOutputRoot)
                && !spec.viewOutputRoot.StartsWith("Assets/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("viewOutputRoot must be inside Assets/.");
            }
            foreach (var prefab in spec.prefabs)
            {
                ValidatePrefab(prefab);
            }
        }

        private static void ValidatePrefab(UiPrefab prefab)
        {
            if (prefab == null || string.IsNullOrWhiteSpace(prefab.name))
            {
                throw new InvalidOperationException("Every prefab requires a name.");
            }
            if (string.IsNullOrWhiteSpace(prefab.path)
                || !prefab.path.StartsWith(DefaultPrefabRoot, StringComparison.Ordinal)
                || !prefab.path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"{prefab.name} path must be a .prefab under {DefaultPrefabRoot}");
            }

            var generation = string.IsNullOrWhiteSpace(prefab.generation)
                ? "new"
                : prefab.generation.Trim();
            if (!string.Equals(generation, "new", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(generation, "clone", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(generation, "reuse", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"{prefab.name} generation must be new, clone, or reuse.");
            }
        }

        private static IEnumerable<UiPrefab> SortPrefabs(IEnumerable<UiPrefab> prefabs)
        {
            return prefabs
                .Where(prefab => prefab != null)
                .OrderBy(prefab => IsGeneration(prefab, "reuse") ? 0 : 1)
                .ThenBy(prefab => prefab.path, StringComparer.Ordinal);
        }

        private static bool IsGeneration(UiPrefab prefab, string expected)
        {
            var value = string.IsNullOrWhiteSpace(prefab?.generation) ? "new" : prefab.generation.Trim();
            return string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeRole(string role)
        {
            return string.IsNullOrWhiteSpace(role) ? "Group" : role.Trim();
        }

        private static bool RoleEquals(string role, string expected)
        {
            return string.Equals(role, expected, StringComparison.OrdinalIgnoreCase);
        }

        private static void EnsureAssetDirectory(string assetDirectory)
        {
            if (string.IsNullOrWhiteSpace(assetDirectory)
                || !assetDirectory.StartsWith("Assets", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Invalid asset directory: {assetDirectory}");
            }

            var normalized = assetDirectory.Replace("\\", "/").TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalized))
            {
                return;
            }

            var parts = normalized.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }
                current = next;
            }
        }

        private static List<string> CollectSelectedPrefabPaths()
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var guid in Selection.assetGUIDs)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }
                if (AssetDatabase.IsValidFolder(path))
                {
                    foreach (var prefabPath in CollectPrefabPathsInFolder(path))
                    {
                        paths.Add(prefabPath);
                    }
                }
                else if (path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    paths.Add(path);
                }
            }
            return paths.ToList();
        }

        private static List<string> CollectPrefabPathsInFolder(string assetFolder)
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { assetFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => !string.IsNullOrWhiteSpace(path)
                    && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
        }

        private static ImplementationSnapshot BuildImplementationSnapshot(IEnumerable<string> prefabPaths)
        {
            var prefabs = new List<PrefabSnapshot>();
            foreach (var path in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogWarning($"[SystemWorkshop] Snapshot skipped missing prefab: {path}");
                    continue;
                }
                prefabs.Add(BuildPrefabSnapshot(prefab, path));
            }

            return new ImplementationSnapshot
            {
                version = 1,
                kind = "ztframework-ui-implementation-snapshot",
                unityProjectRoot = GetProjectRoot().Replace("\\", "/"),
                exportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                prefabs = prefabs.ToArray()
            };
        }

        private static PrefabSnapshot BuildPrefabSnapshot(GameObject prefab, string path)
        {
            return new PrefabSnapshot
            {
                name = prefab.name,
                type = InferPrefabType(prefab.name, path),
                path = path,
                nodeCount = prefab.GetComponentsInChildren<Transform>(true).Length,
                exportCount = prefab.GetComponentsInChildren<UIItemVariable>(true).Length,
                root = BuildSnapshotNode(prefab.transform, prefab.transform)
            };
        }

        private static SnapshotNode BuildSnapshotNode(Transform transform, Transform root)
        {
            var gameObject = transform.gameObject;
            var children = new List<SnapshotNode>();
            for (var index = 0; index < transform.childCount; index++)
            {
                children.Add(BuildSnapshotNode(transform.GetChild(index), root));
            }

            var marker = gameObject.GetComponent<UIItemVariable>();
            return new SnapshotNode
            {
                name = gameObject.name,
                path = GetRelativePath(transform, root),
                role = DetectRole(gameObject),
                active = gameObject.activeSelf,
                rect = BuildRect(gameObject.GetComponent<RectTransform>()),
                components = gameObject.GetComponents<Component>().Select(ComponentTypeName).ToArray(),
                export = marker == null
                    ? null
                    : new ExportSnapshot
                    {
                        name = marker.GetExportedName(),
                        type = marker.CustomExportTypeName
                    },
                children = children.ToArray()
            };
        }

        private static string DetectRole(GameObject gameObject)
        {
            if (gameObject.GetComponent<Button>() != null) return "Button";
            if (gameObject.GetComponent<Toggle>() != null) return "Toggle";
            if (gameObject.GetComponent<ScrollRect>() != null) return "ScrollRect";
            if (gameObject.GetComponent<Mask>() != null) return "Mask";
            if (gameObject.GetComponent<HorizontalLayoutGroup>() != null) return "HorizontalLayoutGroup";
            if (gameObject.GetComponent<VerticalLayoutGroup>() != null) return "VerticalLayoutGroup";
            if (gameObject.GetComponent<GridLayoutGroup>() != null) return "GridLayoutGroup";
            if (gameObject.GetComponent<ContentSizeFitter>() != null) return "ContentSizeFitter";
            if (gameObject.GetComponent<LayoutElement>() != null) return "LayoutElement";
            if (gameObject.GetComponent<Text>() != null) return "Text";
            if (gameObject.GetComponent<Image>() != null) return "Image";
            return "Group";
        }

        private static RectSnapshot BuildRect(RectTransform rect)
        {
            if (rect == null)
            {
                return null;
            }
            return new RectSnapshot
            {
                anchorMin = ToArray(rect.anchorMin),
                anchorMax = ToArray(rect.anchorMax),
                pivot = ToArray(rect.pivot),
                size = ToArray(rect.sizeDelta),
                pos = ToArray(rect.anchoredPosition)
            };
        }

        private static string ComponentTypeName(Component component)
        {
            if (component == null)
            {
                return "MissingScript";
            }
            var type = component.GetType();
            return type.Namespace == "UnityEngine" || type.Namespace == "UnityEngine.UI"
                ? type.Name
                : type.FullName ?? type.Name;
        }

        private static string InferPrefabType(string name, string path)
        {
            var value = name + " " + path;
            if (ContainsAny(value, "Item", "Cell")) return "Item";
            if (ContainsAny(value, "State")) return "State";
            if (ContainsAny(value, "Popup", "Dialog")) return "Popup";
            return "Panel";
        }

        private static bool ContainsAny(string value, params string[] terms)
        {
            return terms.Any(term => value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string GetRelativePath(Transform transform, Transform root)
        {
            var parts = new Stack<string>();
            while (transform != null)
            {
                parts.Push(transform.name);
                if (transform == root)
                {
                    break;
                }
                transform = transform.parent;
            }
            return string.Join("/", parts.ToArray());
        }

        private static float[] ToArray(Vector2 value)
        {
            return new[] { value.x, value.y };
        }

        private static string AbsoluteToAssetPath(string absolutePath)
        {
            var projectRoot = GetProjectRoot().Replace("\\", "/").TrimEnd('/');
            var normalized = absolutePath.Replace("\\", "/").TrimEnd('/');
            if (!normalized.StartsWith(projectRoot + "/", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            return normalized.Substring(projectRoot.Length + 1);
        }

        private static string GetProjectRoot()
        {
            var root = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrWhiteSpace(root))
            {
                throw new InvalidOperationException("Could not resolve the Unity project root.");
            }
            return root;
        }

        private static string GetDefaultSpecDirectory()
        {
            var parent = Directory.GetParent(GetProjectRoot())?.FullName;
            return parent == null ? GetProjectRoot() : Path.Combine(parent, "SystemWorkshop", "specs");
        }

        private static string GetDefaultSnapshotDirectory()
        {
            var parent = Directory.GetParent(GetProjectRoot())?.FullName;
            return parent == null ? GetProjectRoot() : Path.Combine(parent, "SystemWorkshop", "snapshots");
        }

        [Serializable]
        private sealed class UiPrefabSpec
        {
            public int version = 1;
            public string viewOutputRoot = DefaultViewOutputRoot;
            public UiPrefab[] prefabs;
        }

        [Serializable]
        private sealed class UiPrefab
        {
            public string name;
            public string type = "Panel";
            public string path;
            public string generation = "new";
            public string templatePath;
            public bool overwrite;
            public float[] size;
            public UiNode[] nodes;
        }

        [Serializable]
        private sealed class UiNode
        {
            public string name;
            public string role = "Group";
            public string exportName;
            public string exportType;
            public bool inactive;
            public string text;
            public UiRect rect;
            public UiNode[] children;
        }

        [Serializable]
        private sealed class UiRect
        {
            public float[] anchorMin;
            public float[] anchorMax;
            public float[] pivot;
            public float[] size;
            public float[] pos;
        }

        [Serializable]
        private sealed class ImplementationSnapshot
        {
            public int version;
            public string kind;
            public string unityProjectRoot;
            public string exportedAt;
            public PrefabSnapshot[] prefabs;
        }

        [Serializable]
        private sealed class PrefabSnapshot
        {
            public string name;
            public string type;
            public string path;
            public int nodeCount;
            public int exportCount;
            public SnapshotNode root;
        }

        [Serializable]
        private sealed class SnapshotNode
        {
            public string name;
            public string path;
            public string role;
            public bool active;
            public RectSnapshot rect;
            public string[] components;
            public ExportSnapshot export;
            public SnapshotNode[] children;
        }

        [Serializable]
        private sealed class RectSnapshot
        {
            public float[] anchorMin;
            public float[] anchorMax;
            public float[] pivot;
            public float[] size;
            public float[] pos;
        }

        [Serializable]
        private sealed class ExportSnapshot
        {
            public string name;
            public string type;
        }
    }
}
