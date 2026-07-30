using UnityEngine;

namespace ZTFramework.Resource
{
    public class ReusableObject : MonoBehaviour
    {
        private IReusableObjectPool _pool;

        public string ResPath { get; private set; }
        public bool IsAlive { get; private set; }

        internal void Spawn(string resPath, IReusableObjectPool pool)
        {
            ResPath = resPath;
            _pool = pool;
            IsAlive = true;
            gameObject.SetActive(true);
            OnSpawn();
        }

        public void Release(bool immediate = false)
        {
            if (!IsAlive && !immediate)
            {
                return;
            }

            IsAlive = false;
            OnDespawn();

            if (_pool != null && _pool.Collect(this, immediate))
            {
                return;
            }

            Destroy(gameObject);
        }

        protected virtual void OnSpawn()
        {
        }

        protected virtual void OnDespawn()
        {
        }
    }
}