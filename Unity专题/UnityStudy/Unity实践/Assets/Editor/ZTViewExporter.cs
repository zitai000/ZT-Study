using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using ZTFramework.UI;

namespace ZTFramework.EditorTools
{
    public static class ZTViewExporter
    {
        private const string DefaultOutputDirectory = "Assets/Scripts/Game/Generated/UIViews";
        private const string GeneratedNamespace = "ZTGame.Generated.UIViews";

        private static readonly HashSet<string> CSharpKeywords = new HashSet<string>
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
            "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
            "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
            "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
            "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
            "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
            "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
            "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual",
            "void", "volatile", "while"
        };

        [MenuItem("ZT Framework/UI/Export Selected View", false, 0)]
        public static void ExportSelectedView()
        {
            var targets = Selection.objects;
            if (targets == null || targets.Length == 0)
            {
                EditorUtility.DisplayDialog("Export View", "Please select a UI prefab, scene root GameObject, or folder.", "OK");
                return;
            }

            var context = new ExportBatchContext();
            foreach (var target in targets)
            {
                ExportSelectionTarget(target, context);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[ZTViewExporter] Export finished. exported={context.Exported}, skipped={context.Skipped}, failed={context.Failed}.");
            if (context.Failed > 0)
            {
                EditorUtility.DisplayDialog(
                    "Export View",
                    $"Export finished with errors.\nExported: {context.Exported}\nSkipped: {context.Skipped}\nFailed: {context.Failed}\n\nSee Console for details.",
                    "OK");
            }
        }

        [MenuItem("ZT Framework/UI/Export Selected View", true)]
        private static bool CanExportSelectedView()
        {
            var targets = Selection.objects;
            if (targets == null || targets.Length == 0)
            {
                return false;
            }

            foreach (var target in targets)
            {
                if (IsExportTarget(target))
                {
                    return true;
                }
            }

            return false;
        }

        public static string ExportView(
            GameObject root,
            string prefabAssetPath,
            string outputDirectory = DefaultOutputDirectory,
            bool logWhenNoVariables = true)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            var itemVariables = root.GetComponentsInChildren<UIItemVariable>(true);
            if (itemVariables == null || itemVariables.Length == 0)
            {
                if (logWhenNoVariables)
                {
                    Debug.LogWarning($"[ZTViewExporter] {root.name} has no UIItemVariable to export.", root);
                }

                return string.Empty;
            }

            var className = MakeIdentifier($"{root.name}View");
            var exportedObjects = new List<UnityEngine.Object>();
            var entries = CollectEntries(root.transform, itemVariables, exportedObjects);
            BindItemReference(root, exportedObjects);

            var code = GenerateCode(className, GetResourceId(prefabAssetPath), entries);

            Directory.CreateDirectory(outputDirectory);
            var outputPath = $"{outputDirectory}/{className}.cs";
            File.WriteAllText(outputPath, code, new UTF8Encoding(false));

            AssetDatabase.ImportAsset(outputPath);
            Debug.Log($"[ZTViewExporter] Exported {className} to {outputPath}.", root);
            return outputPath;
        }

        private static void ExportSelectionTarget(UnityEngine.Object target, ExportBatchContext context)
        {
            if (target == null)
            {
                return;
            }

            var assetPath = AssetDatabase.GetAssetPath(target);
            if (!string.IsNullOrEmpty(assetPath) && AssetDatabase.IsValidFolder(assetPath))
            {
                ExportFolder(assetPath, context);
                return;
            }

            if (target is GameObject selectedGameObject)
            {
                if (!string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    ExportPrefabAsset(assetPath, context, true);
                    return;
                }

                var sceneSourcePath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(selectedGameObject);
                try
                {
                    var exportedPath = ExportView(selectedGameObject, sceneSourcePath);
                    if (string.IsNullOrEmpty(exportedPath))
                    {
                        context.Skipped++;
                    }
                    else
                    {
                        context.Exported++;
                        Debug.Log($"[ZTViewExporter] Export success. source={(string.IsNullOrEmpty(sceneSourcePath) ? selectedGameObject.name : sceneSourcePath)}, view={exportedPath}.", selectedGameObject);
                    }
                }
                catch (Exception exception)
                {
                    context.Failed++;
                    Debug.LogError($"[ZTViewExporter] Export failed. source={(string.IsNullOrEmpty(sceneSourcePath) ? selectedGameObject.name : sceneSourcePath)}\n{exception}", selectedGameObject);
                }

                return;
            }

            context.Skipped++;
        }

        private static void ExportFolder(string folderPath, ExportBatchContext context)
        {
            var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
            var prefabPaths = new List<string>();
            var uniquePaths = new HashSet<string>();

            foreach (var guid in prefabGuids)
            {
                var prefabPath = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(prefabPath) || !uniquePaths.Add(prefabPath))
                {
                    continue;
                }

                prefabPaths.Add(prefabPath);
            }

            try
            {
                for (var i = 0; i < prefabPaths.Count; i++)
                {
                    var prefabPath = prefabPaths[i];
                    EditorUtility.DisplayProgressBar(
                        "Export UI Views",
                        prefabPath,
                        prefabPaths.Count == 0 ? 1f : (float)i / prefabPaths.Count);
                    ExportPrefabAsset(prefabPath, context, false);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void ExportPrefabAsset(string assetPath, ExportBatchContext context, bool logWhenNoVariables)
        {
            if (context.VisitedPrefabPaths.Contains(assetPath))
            {
                return;
            }

            context.VisitedPrefabPaths.Add(assetPath);
            GameObject prefabRoot = null;
            try
            {
                prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);
                var exportedPath = ExportView(prefabRoot, assetPath, DefaultOutputDirectory, logWhenNoVariables);
                if (string.IsNullOrEmpty(exportedPath))
                {
                    context.Skipped++;
                    Debug.Log($"[ZTViewExporter] Export skipped. prefab={assetPath}, reason=no UIItemVariable.", prefabRoot);
                    return;
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
                context.Exported++;
                Debug.Log($"[ZTViewExporter] Export success. prefab={assetPath}, view={exportedPath}.", prefabRoot);
            }
            catch (Exception exception)
            {
                context.Failed++;
                Debug.LogError($"[ZTViewExporter] Export failed. prefab={assetPath}\n{exception}", prefabRoot);
            }
            finally
            {
                if (prefabRoot != null)
                {
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }
        }

        private static bool IsExportTarget(UnityEngine.Object target)
        {
            if (target == null)
            {
                return false;
            }

            var assetPath = AssetDatabase.GetAssetPath(target);
            if (!string.IsNullOrEmpty(assetPath) && AssetDatabase.IsValidFolder(assetPath))
            {
                return true;
            }

            return target is GameObject;
        }

        private static List<ExportEntry> CollectEntries(
            Transform root,
            UIItemVariable[] itemVariables,
            List<UnityEngine.Object> exportedObjects)
        {
            var entries = new List<ExportEntry>();
            var usedNames = new HashSet<string>();

            foreach (var itemVariable in itemVariables)
            {
                if (itemVariable == null)
                {
                    continue;
                }

                itemVariable.TryToAttachObject();
                if (itemVariable.ExportObject == null)
                {
                    throw new InvalidOperationException(
                        $"Export failed: {GetTransformPath(root, itemVariable.transform)} cannot find component {itemVariable.CustomExportTypeName}.");
                }

                var exportName = MakeIdentifier(itemVariable.GetExportedName());
                if (!usedNames.Add(exportName))
                {
                    throw new InvalidOperationException($"Export failed: duplicate UI export name {exportName}.");
                }

                var exportType = itemVariable.GetExportObjectType();
                if (exportType == null)
                {
                    throw new InvalidOperationException($"Export failed: {exportName} has no export type.");
                }

                var objectIndex = exportedObjects.Count;
                exportedObjects.Add(itemVariable.ExportObject);
                entries.Add(new ExportEntry(exportName, ToCodeTypeName(exportType), objectIndex));
            }

            return entries;
        }

        private static void BindItemReference(GameObject root, IList<UnityEngine.Object> exportedObjects)
        {
            var itemReference = root.GetComponent<UIItemReference>();
            if (itemReference == null)
            {
                itemReference = root.AddComponent<UIItemReference>();
            }

            itemReference.SetItems(exportedObjects);
            EditorUtility.SetDirty(itemReference);
            EditorUtility.SetDirty(root);
        }

        private static string GenerateCode(string className, string resourceId, List<ExportEntry> entries)
        {
            var builder = new StringBuilder();
            builder.AppendLine("// <auto-generated />");
            builder.AppendLine("// Generated by ZTViewExporter. Re-run the exporter instead of editing this file by hand.");
            builder.AppendLine("using ZTFramework.UI;");
            builder.AppendLine();
            builder.AppendLine($"namespace {GeneratedNamespace}");
            builder.AppendLine("{");
            builder.AppendLine($"    public sealed class {className} : UIBaseView");
            builder.AppendLine("    {");
            builder.AppendLine($"        public const string C_ResID = \"{EscapeString(resourceId)}\";");
            builder.AppendLine();

            foreach (var entry in entries)
            {
                builder.AppendLine($"        public {entry.TypeName} {entry.Name} {{ get; private set; }}");
            }

            builder.AppendLine();
            builder.AppendLine("        protected override void OnInit(UIBaseController holder)");
            builder.AppendLine("        {");
            builder.AppendLine("            base.OnInit(holder);");
            builder.AppendLine("            var itemRefMap = GetComponent<UIItemReference>();");
            builder.AppendLine("            if (itemRefMap == null)");
            builder.AppendLine("            {");
            builder.AppendLine($"                UnityEngine.Debug.LogError(\"[{className}] Missing UIItemReference.\", this);");
            builder.AppendLine("                return;");
            builder.AppendLine("            }");
            builder.AppendLine();

            foreach (var entry in entries)
            {
                builder.AppendLine($"            {entry.Name} = itemRefMap.GetItem<{entry.TypeName}>({entry.ObjectIndex});");
            }

            builder.AppendLine("        }");
            builder.AppendLine("    }");
            builder.AppendLine("}");
            return builder.ToString();
        }

        private static string GetTransformPath(Transform root, Transform target)
        {
            if (root == null || target == null || root == target)
            {
                return string.Empty;
            }

            var names = new Stack<string>();
            var current = target;
            while (current != null && current != root)
            {
                names.Push(current.name);
                current = current.parent;
            }

            if (current != root)
            {
                throw new InvalidOperationException($"{target.name} is not a child of {root.name}.");
            }

            return string.Join("/", names.ToArray());
        }

        private static string GetResourceId(string prefabAssetPath)
        {
            if (string.IsNullOrWhiteSpace(prefabAssetPath))
            {
                return string.Empty;
            }

            var normalizedPath = prefabAssetPath.Replace('\\', '/');
            const string resourcesMarker = "/Resources/";
            var resourcesIndex = normalizedPath.LastIndexOf(resourcesMarker, StringComparison.OrdinalIgnoreCase);
            if (resourcesIndex < 0)
            {
                const string resourcesPrefix = "Assets/Resources/";
                if (!normalizedPath.StartsWith(resourcesPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    return string.Empty;
                }

                normalizedPath = normalizedPath.Substring(resourcesPrefix.Length);
            }
            else
            {
                normalizedPath = normalizedPath.Substring(resourcesIndex + resourcesMarker.Length);
            }

            return normalizedPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)
                ? normalizedPath.Substring(0, normalizedPath.Length - ".prefab".Length)
                : normalizedPath;
        }

        private static string MakeIdentifier(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Unnamed";
            }

            var builder = new StringBuilder(value.Length + 1);
            for (var i = 0; i < value.Length; i++)
            {
                var character = value[i];
                if (i == 0 && !IsIdentifierStart(character))
                {
                    builder.Append('_');
                }

                builder.Append(IsIdentifierPart(character) ? character : '_');
            }

            var identifier = builder.ToString();
            return CSharpKeywords.Contains(identifier) ? $"_{identifier}" : identifier;
        }

        private static bool IsIdentifierStart(char character)
        {
            return character == '_' || char.IsLetter(character);
        }

        private static bool IsIdentifierPart(char character)
        {
            return character == '_' || char.IsLetterOrDigit(character);
        }

        private static string ToCodeTypeName(Type type)
        {
            if (type == typeof(void))
            {
                return "void";
            }

            if (type.FullName == null)
            {
                return type.Name;
            }

            return type.FullName.Replace('+', '.');
        }

        private static string EscapeString(string value)
        {
            return (value ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"");
        }

        private sealed class ExportBatchContext
        {
            public readonly HashSet<string> VisitedPrefabPaths = new HashSet<string>();
            public int Exported;
            public int Skipped;
            public int Failed;
        }

        private readonly struct ExportEntry
        {
            public readonly string Name;
            public readonly string TypeName;
            public readonly int ObjectIndex;

            public ExportEntry(string name, string typeName, int objectIndex)
            {
                Name = name;
                TypeName = typeName;
                ObjectIndex = objectIndex;
            }
        }
    }
}