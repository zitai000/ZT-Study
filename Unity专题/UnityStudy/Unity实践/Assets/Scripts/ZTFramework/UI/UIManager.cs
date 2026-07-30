using System;
using System.Collections.Generic;

namespace ZTFramework.UI
{
    public static class UIManager
    {
        private static readonly Dictionary<Type, UIBaseController> OpenedControllers = new Dictionary<Type, UIBaseController>();

        public static bool IsOpen<T>() where T : UIBaseController
        {
            return OpenedControllers.TryGetValue(typeof(T), out var controller) && controller != null;
        }

        public static T Open<T>(IUIBindingData bindingData = null) where T : UIBaseController
        {
            var root = UIRoot.Ensure();
            var type = typeof(T);
            if (OpenedControllers.TryGetValue(type, out var existing) && existing != null)
            {
                return (T)existing;
            }

            var controller = UICreation.OpenUI<T>(root.NormalLayer, bindingData);
            if (controller != null)
            {
                OpenedControllers[type] = controller;
            }

            return controller;
        }

        public static void Toggle<T>(IUIBindingData bindingData = null) where T : UIBaseController
        {
            if (IsOpen<T>())
            {
                Close<T>();
            }
            else
            {
                Open<T>(bindingData);
            }
        }

        public static void Close<T>(bool immediateDestroy = false) where T : UIBaseController
        {
            var type = typeof(T);
            if (!OpenedControllers.TryGetValue(type, out var controller))
            {
                return;
            }

            OpenedControllers.Remove(type);
            if (controller != null)
            {
                controller.CloseUI(immediateDestroy);
            }
        }

        public static void CloseAll(bool immediateDestroy = false)
        {
            var controllers = new List<UIBaseController>(OpenedControllers.Values);
            OpenedControllers.Clear();
            foreach (var controller in controllers)
            {
                if (controller != null)
                {
                    controller.CloseUI(immediateDestroy);
                }
            }
        }
    }
}