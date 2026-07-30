using UnityEngine;

namespace ZTFramework.Core
{
    public static class ComponentExtensions
    {
        public static T AddMissingComponent<T>(this GameObject gameObject) where T : Component
        {
            if (gameObject == null)
            {
                return null;
            }

            var component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        public static Component AddMissingComponent(this GameObject gameObject, System.Type componentType)
        {
            if (gameObject == null || componentType == null || !typeof(Component).IsAssignableFrom(componentType))
            {
                return null;
            }

            var component = gameObject.GetComponent(componentType);
            return component != null ? component : gameObject.AddComponent(componentType);
        }
    }
}