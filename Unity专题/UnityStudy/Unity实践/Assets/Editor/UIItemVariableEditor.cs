using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ZTFramework.UI;

namespace ZTFramework.EditorTools
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(UIItemVariable), true)]
    public sealed class UIItemVariableEditor : Editor
    {
        private readonly List<Component> _components = new List<Component>();
        private readonly List<string> _typeNames = new List<string>();

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.Space();
            DrawExportType();
            EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(UIItemVariable.ExportName)));

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawExportType()
        {
            var exportTypeProperty = serializedObject.FindProperty(nameof(UIItemVariable.CustomExportTypeName));
            var currentTypeName = exportTypeProperty.stringValue;
            var itemVariable = target as UIItemVariable;
            if (itemVariable == null)
            {
                return;
            }

            _typeNames.Clear();
            _typeNames.Add(nameof(GameObject));

            var selectedIndex = string.IsNullOrWhiteSpace(currentTypeName) || currentTypeName == nameof(GameObject) ? 0 : -1;

            _components.Clear();
            itemVariable.GetComponents(_components);
            foreach (var component in _components)
            {
                if (component == null || component is UIItemVariable)
                {
                    continue;
                }

                var componentTypeName = component.GetType().Name;
                if (_typeNames.Contains(componentTypeName))
                {
                    continue;
                }

                _typeNames.Add(componentTypeName);
                if (componentTypeName == currentTypeName)
                {
                    selectedIndex = _typeNames.Count - 1;
                }
            }

            var oldColor = GUI.color;
            if (selectedIndex < 0 && !string.IsNullOrWhiteSpace(currentTypeName))
            {
                selectedIndex = _typeNames.Count;
                _typeNames.Add(currentTypeName);
                GUI.color = Color.red;
            }

            if (selectedIndex < 0)
            {
                selectedIndex = 0;
            }

            var newIndex = EditorGUILayout.Popup("Export Type", selectedIndex, _typeNames.ToArray());
            GUI.color = oldColor;
            exportTypeProperty.stringValue = _typeNames[newIndex];
        }
    }
}