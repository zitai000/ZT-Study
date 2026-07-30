using System;
using System.Reflection;
using UnityEngine;
using ZTFramework.Resource;

namespace ZTFramework.UI
{
    public static class UICreation
    {
        public static T OpenUI<T>(Transform parent, IUIBindingData bindingData = null) where T : UIBaseController
        {
            var controller = CreateController<T>();
            if (controller == null)
            {
                return null;
            }

            AttachToParent(controller.transform, parent);
            controller.InternalOpen(bindingData);
            return controller;
        }

        public static T CreateController<T>() where T : UIBaseController
        {
            var type = typeof(T);
            var resPath = GetResourcePath(type);
            if (string.IsNullOrWhiteSpace(resPath))
            {
                Debug.LogError($"[UICreation] Empty resource path: {type.Name}");
                return null;
            }

            var controller = BaseResLoader.GetResInstance<T>(resPath);
            if (controller == null)
            {
                Debug.LogError($"[UICreation] Failed to create controller: {type.Name}, path={resPath}");
                return null;
            }

            controller.gameObject.name = type.Name;
            controller.CheckInit();
            return controller;
        }

        private static string GetResourcePath(Type controllerType)
        {
            var method = controllerType.GetMethod("GetResource", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            if (method == null || method.ReturnType != typeof(string))
            {
                Debug.LogError($"[UICreation] Controller must define public static string GetResource(): {controllerType.Name}");
                return string.Empty;
            }

            return method.Invoke(null, null) as string;
        }

        private static void AttachToParent(Transform transform, Transform parent)
        {
            if (transform == null || parent == null)
            {
                return;
            }

            transform.SetParent(parent, false);
            transform.localScale = Vector3.one;
            transform.localPosition = Vector3.zero;

            if (transform is RectTransform rectTransform)
            {
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
            }
        }
    }
}