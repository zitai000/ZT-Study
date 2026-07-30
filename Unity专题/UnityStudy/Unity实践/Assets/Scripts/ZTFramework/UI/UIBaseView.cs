using UnityEngine;

namespace ZTFramework.UI
{
    public abstract class UIBaseView : MonoBehaviour
    {
        protected UIBaseController Holder { get; private set; }

        public void Init(UIBaseController holder)
        {
            Holder = holder;
            OnInit(holder);
        }

        protected virtual void OnInit(UIBaseController holder)
        {
        }
    }
}