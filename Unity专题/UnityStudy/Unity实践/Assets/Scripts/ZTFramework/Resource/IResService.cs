using System.Collections.Generic;
using UnityEngine;

namespace ZTFramework.Resource
{
    public interface IResService : IResLoader
    {
        bool Preload(IReadOnlyList<string> resPaths);
        void ReleaseInstance(GameObject instance, bool immediate = false);
        void Clear(string resPath);
        void ClearAll(bool includePreloaded = true);
    }
}