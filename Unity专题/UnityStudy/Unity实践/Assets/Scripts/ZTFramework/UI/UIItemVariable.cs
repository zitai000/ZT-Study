using System;
using UnityEngine;

namespace ZTFramework.UI
{
    [DisallowMultipleComponent]
    public sealed class UIItemVariable : MonoBehaviour
    {
        [HideInInspector]
        [SerializeField]
        public string CustomExportTypeName = nameof(GameObject);

        public string ExportName;

        [HideInInspector]
        public UnityEngine.Object ExportObject;

        public void TryToAttachObject()
        {
            if (string.IsNullOrWhiteSpace(CustomExportTypeName) || CustomExportTypeName == nameof(GameObject))
            {
                ExportObject = gameObject;
                return;
            }

            ExportObject = null;
            var components = GetComponents<Component>();
            foreach (var component in components)
            {
                if (component == null)
                {
                    continue;
                }

                var componentType = component.GetType();
                if (componentType.Name == CustomExportTypeName || componentType.FullName == CustomExportTypeName)
                {
                    ExportObject = component;
                    return;
                }
            }
        }

        public string GetExportedName()
        {
            return string.IsNullOrWhiteSpace(ExportName) ? gameObject.name : ExportName;
        }

        public Type GetExportObjectType()
        {
            if (ExportObject == null)
            {
                return null;
            }

            var type = ExportObject.GetType();
            var exportTypes = type.GetCustomAttributes(typeof(UIItemVariableTypeExportAttribute), true);
            if (exportTypes == null || exportTypes.Length == 0)
            {
                return type;
            }

            foreach (var exportType in exportTypes)
            {
                var parentType = ((UIItemVariableTypeExportAttribute)exportType).ExportType;
                if (parentType == null)
                {
                    continue;
                }

                if (parentType.IsAssignableFrom(type))
                {
                    return parentType;
                }
            }

            return type;
        }

        public string GetExportedType()
        {
            return GetNameFromType(this);
        }

        public string GetEUIItemExportTypeCorrespondOriginTypeName(UIItemVariable itemVariable)
        {
            return GetNameFromType(itemVariable);
        }

        public static string GetNameFromType(UIItemVariable itemVariable)
        {
            return itemVariable == null ? string.Empty : itemVariable.CustomExportTypeName;
        }

#if UNITY_EDITOR
        private string _currentName = string.Empty;
        private bool _nameChangeLock;

        public bool ErrorState;

        public void PrePareInitNormalName()
        {
            if (_currentName == string.Empty && !CheckIllegalName())
            {
                _currentName = GetExportedName();
            }
        }

        public bool CheckNameChange(string name)
        {
            return _nameChangeLock && _currentName != name;
        }

        public bool CheckIllegalName()
        {
            var exportedName = GetExportedName();
            if (string.IsNullOrWhiteSpace(exportedName))
            {
                return true;
            }

            return exportedName.Contains(" ");
        }

        public void SetChangeNameLock()
        {
            _nameChangeLock = true;
        }
#endif
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class UIItemVariableTypeExportAttribute : Attribute
    {
        public Type ExportType { get; }

        public UIItemVariableTypeExportAttribute(Type exportType)
        {
            ExportType = exportType;
        }
    }
}