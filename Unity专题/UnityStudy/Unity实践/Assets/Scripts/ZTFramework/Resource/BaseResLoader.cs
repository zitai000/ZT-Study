using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZTFramework.Resource
{
    public static class BaseResLoader
    {
        private static IResLoader s_resLoader;

        public static bool IsRegistered => s_resLoader != null;
        public static IResLoader Current => s_resLoader;
        public static IResService CurrentService => s_resLoader as IResService;

        public static void Register(IResLoader resLoader)
        {
            s_resLoader = resLoader ?? throw new ArgumentNullException(nameof(resLoader));
        }

        public static void Unregister(IResLoader resLoader)
        {
            if (ReferenceEquals(s_resLoader, resLoader))
            {
                s_resLoader = null;
            }
        }

        public static T GetRes<T>(string resPath) where T : class
        {
            EnsureRegistered();
            return s_resLoader.GetRes<T>(resPath);
        }

        public static T GetResInstance<T>(string resPath) where T : class
        {
            EnsureRegistered();
            return s_resLoader.GetResInstance<T>(resPath);
        }

        public static bool Preload(IReadOnlyList<string> resPaths)
        {
            var service = EnsureService();
            return service.Preload(resPaths);
        }

        public static void ReleaseInstance(GameObject instance, bool immediate = false)
        {
            var service = EnsureService();
            service.ReleaseInstance(instance, immediate);
        }

        public static void Clear(string resPath)
        {
            var service = EnsureService();
            service.Clear(resPath);
        }

        public static void ClearAll(bool includePreloaded = true)
        {
            var service = EnsureService();
            service.ClearAll(includePreloaded);
        }

        private static void EnsureRegistered()
        {
            if (s_resLoader == null)
            {
                throw new InvalidOperationException("Resource loader is not registered. Register an IResLoader before opening UI.");
            }
        }

        private static IResService EnsureService()
        {
            EnsureRegistered();
            if (s_resLoader is IResService service)
            {
                return service;
            }

            throw new InvalidOperationException("Registered resource loader does not implement IResService.");
        }
    }
}