using System.Collections.Generic;
using UnityEngine;
using ZTFramework.Core;

namespace ZTFramework.Resource
{
    public class ResourcesResService : IResService, IReusableObjectPool
    {
        private readonly Dictionary<string, Object> _loadedResources = new Dictionary<string, Object>();
        private readonly Dictionary<string, Queue<GameObject>> _pooledInstances = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<GameObject, string> _instancePaths = new Dictionary<GameObject, string>();
        private readonly HashSet<string> _preloadedResources = new HashSet<string>();

        private Transform _poolRoot;

        public T GetRes<T>(string resPath) where T : class
        {
            return LoadAsset<Object>(resPath) as T;
        }

        public T GetResInstance<T>(string resPath) where T : class
        {
            if (string.IsNullOrWhiteSpace(resPath))
            {
                Debug.LogError("[ResourcesResService] Empty resource path.");
                return null;
            }

            var instance = GetOrCreateInstance(resPath);
            if (instance == null)
            {
                return null;
            }

            if (typeof(T) == typeof(GameObject))
            {
                return instance as T;
            }

            if (typeof(Component).IsAssignableFrom(typeof(T)))
            {
                var component = instance.GetComponent(typeof(T)) ?? instance.AddMissingComponent(typeof(T));
                if (component == null)
                {
                    Debug.LogError($"[ResourcesResService] Cannot attach component {typeof(T).Name}: {resPath}");
                    Object.Destroy(instance);
                    return null;
                }

                if (component is ReusableObject reusableObject)
                {
                    reusableObject.Spawn(resPath, this);
                }
                else
                {
                    var reusable = instance.GetComponent<ReusableObject>();
                    if (reusable != null)
                    {
                        reusable.Spawn(resPath, this);
                    }
                }

                return component as T;
            }

            Debug.LogError($"[ResourcesResService] Unsupported instance type: {typeof(T).Name}");
            Object.Destroy(instance);
            return null;
        }

        public bool Preload(IReadOnlyList<string> resPaths)
        {
            if (resPaths == null)
            {
                return true;
            }

            var success = true;
            foreach (var resPath in resPaths)
            {
                if (string.IsNullOrWhiteSpace(resPath))
                {
                    continue;
                }

                var asset = LoadAsset<Object>(resPath);
                if (asset == null)
                {
                    success = false;
                }
                else
                {
                    _preloadedResources.Add(resPath);
                }
            }

            return success;
        }

        public void ReleaseInstance(GameObject instance, bool immediate = false)
        {
            if (instance == null)
            {
                return;
            }

            var reusableObject = instance.GetComponent<ReusableObject>();
            if (reusableObject != null)
            {
                reusableObject.Release(immediate);
                return;
            }

            if (immediate || !_instancePaths.TryGetValue(instance, out var resPath))
            {
                _instancePaths.Remove(instance);
                Object.Destroy(instance);
                return;
            }

            ReturnToPool(instance, resPath);
        }

        public void Clear(string resPath)
        {
            if (string.IsNullOrWhiteSpace(resPath))
            {
                return;
            }

            if (_pooledInstances.TryGetValue(resPath, out var queue))
            {
                while (queue.Count > 0)
                {
                    var instance = queue.Dequeue();
                    if (instance != null)
                    {
                        _instancePaths.Remove(instance);
                        Object.Destroy(instance);
                    }
                }

                _pooledInstances.Remove(resPath);
            }

            if (_loadedResources.Remove(resPath))
            {
                _preloadedResources.Remove(resPath);
                Resources.UnloadUnusedAssets();
            }
        }

        public void ClearAll(bool includePreloaded = true)
        {
            foreach (var pair in _pooledInstances)
            {
                var queue = pair.Value;
                while (queue.Count > 0)
                {
                    var instance = queue.Dequeue();
                    if (instance != null)
                    {
                        Object.Destroy(instance);
                    }
                }
            }

            _pooledInstances.Clear();
            _instancePaths.Clear();

            if (includePreloaded)
            {
                _loadedResources.Clear();
                _preloadedResources.Clear();
            }
            else
            {
                var keep = new Dictionary<string, Object>();
                foreach (var resPath in _preloadedResources)
                {
                    if (_loadedResources.TryGetValue(resPath, out var asset))
                    {
                        keep[resPath] = asset;
                    }
                }

                _loadedResources.Clear();
                foreach (var pair in keep)
                {
                    _loadedResources[pair.Key] = pair.Value;
                }
            }

            Resources.UnloadUnusedAssets();
        }

        bool IReusableObjectPool.Collect(ReusableObject reusableObject, bool immediate)
        {
            if (reusableObject == null)
            {
                return false;
            }

            if (immediate || string.IsNullOrWhiteSpace(reusableObject.ResPath))
            {
                _instancePaths.Remove(reusableObject.gameObject);
                Object.Destroy(reusableObject.gameObject);
                return true;
            }

            ReturnToPool(reusableObject.gameObject, reusableObject.ResPath);
            return true;
        }

        private T LoadAsset<T>(string resPath) where T : Object
        {
            if (string.IsNullOrWhiteSpace(resPath))
            {
                Debug.LogError("[ResourcesResService] Empty resource path.");
                return null;
            }

            if (_loadedResources.TryGetValue(resPath, out var cached))
            {
                return cached as T;
            }

            var asset = Resources.Load<T>(resPath);
            if (asset == null)
            {
                Debug.LogError($"[ResourcesResService] Resource not found: {resPath}");
                return null;
            }

            _loadedResources[resPath] = asset;
            return asset;
        }

        private GameObject GetOrCreateInstance(string resPath)
        {
            if (_pooledInstances.TryGetValue(resPath, out var queue))
            {
                while (queue.Count > 0)
                {
                    var pooled = queue.Dequeue();
                    if (pooled != null)
                    {
                        pooled.transform.SetParent(null, false);
                        pooled.SetActive(true);
                        return pooled;
                    }
                }
            }

            var prefab = LoadAsset<GameObject>(resPath);
            if (prefab == null)
            {
                return null;
            }

            var instance = Object.Instantiate(prefab);
            _instancePaths[instance] = resPath;
            return instance;
        }

        private void ReturnToPool(GameObject instance, string resPath)
        {
            EnsurePoolRoot();
            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);

            if (!_pooledInstances.TryGetValue(resPath, out var queue))
            {
                queue = new Queue<GameObject>();
                _pooledInstances[resPath] = queue;
            }

            _instancePaths[instance] = resPath;
            queue.Enqueue(instance);
        }

        private void EnsurePoolRoot()
        {
            if (_poolRoot != null)
            {
                return;
            }

            var go = new GameObject("ResourcePoolRoot");
            Object.DontDestroyOnLoad(go);
            _poolRoot = go.transform;
        }
    }
}