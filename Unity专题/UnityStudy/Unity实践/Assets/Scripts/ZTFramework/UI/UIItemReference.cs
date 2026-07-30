using System.Collections.Generic;
using UnityEngine;

namespace ZTFramework.UI
{
    [DisallowMultipleComponent]
    public sealed class UIItemReference : MonoBehaviour
    {
        [SerializeField]
        private List<UnityEngine.Object> _objects = new List<UnityEngine.Object>();

        public IReadOnlyList<UnityEngine.Object> Objects => _objects;

        public T GetItem<T>(int index) where T : UnityEngine.Object
        {
            if (_objects == null || index < 0 || index >= _objects.Count)
            {
                Debug.LogError($"[UIItemReference] Invalid item index {index} on {name}.", this);
                return null;
            }

            var item = _objects[index] as T;
            if (item == null && _objects[index] != null)
            {
                Debug.LogError($"[UIItemReference] Item {index} on {name} is {_objects[index].GetType().Name}, not {typeof(T).Name}.", this);
            }

            return item;
        }

        public void SetItems(IList<UnityEngine.Object> objects)
        {
            if (_objects == null)
            {
                _objects = new List<UnityEngine.Object>();
            }

            _objects.Clear();
            if (objects == null)
            {
                return;
            }

            for (var i = 0; i < objects.Count; i++)
            {
                _objects.Add(objects[i]);
            }
        }
    }
}