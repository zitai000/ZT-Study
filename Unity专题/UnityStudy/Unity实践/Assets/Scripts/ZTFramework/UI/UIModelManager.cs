using System;
using System.Collections.Generic;

namespace ZTFramework.UI
{
    public static class UIModelManager
    {
        private static readonly Dictionary<Type, UIBaseModel> Models = new Dictionary<Type, UIBaseModel>();

        public static T GetModel<T>() where T : UIBaseModel, new()
        {
            var type = typeof(T);
            if (!Models.TryGetValue(type, out var model))
            {
                model = new T();
                Models[type] = model;
            }

            return (T)model;
        }

        public static void RemoveModel<T>() where T : UIBaseModel
        {
            Models.Remove(typeof(T));
        }

        public static void Clear()
        {
            Models.Clear();
        }
    }
}