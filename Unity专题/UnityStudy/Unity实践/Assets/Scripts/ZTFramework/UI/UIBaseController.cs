using System.Collections.Generic;
using UnityEngine;
using ZTFramework.Core;
using ZTFramework.Resource;

namespace ZTFramework.UI
{
    public abstract class UIBaseController : MonoBehaviour
    {
        private readonly List<UIBaseController> _children = new List<UIBaseController>();
        private bool _initialized;
        private bool _opened;
        private IUIBindingData _bindingData;

        public IUIBindingData BindingData => _bindingData;
        public bool IsOpened => _opened;

        public void CheckInit()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            OnUIInit();
        }

        internal void InternalOpen(IUIBindingData bindingData)
        {
            CheckInit();
            _bindingData = bindingData;
            _opened = true;
            gameObject.SetActiveSafe(true);
            OnUIOpen(bindingData);
            OnUIShow();
        }

        internal void InternalHide()
        {
            if (!_opened)
            {
                return;
            }

            OnUIHide();
            gameObject.SetActiveSafe(false);
        }

        public void CloseUI(bool immediateDestroy = false)
        {
            if (!_initialized)
            {
                Destroy(gameObject);
                return;
            }

            for (var i = _children.Count - 1; i >= 0; i--)
            {
                if (_children[i] != null)
                {
                    _children[i].CloseUI(immediateDestroy);
                }
            }

            _children.Clear();

            if (_opened)
            {
                OnUIHide();
                OnUIClose();
            }

            _opened = false;
            _bindingData = null;
            ReleaseSelf(immediateDestroy);
        }

        protected T OpenChildUI<T>(Transform parent, IUIBindingData bindingData = null) where T : UIBaseController
        {
            var child = UICreation.OpenUI<T>(parent, bindingData);
            if (child != null && !_children.Contains(child))
            {
                _children.Add(child);
            }

            return child;
        }

        protected T CreateView<T>() where T : UIBaseView
        {
            var view = gameObject.GetComponent<T>();
            if (view == null)
            {
                view = gameObject.AddComponent<T>();
            }

            view.Init(this);
            return view;
        }

        private void ReleaseSelf(bool immediateDestroy)
        {
            var service = BaseResLoader.CurrentService;
            if (service != null)
            {
                service.ReleaseInstance(gameObject, immediateDestroy);
                return;
            }

            Destroy(gameObject);
        }

        protected virtual void OnUIInit()
        {
        }

        protected virtual void OnUIOpen(IUIBindingData bindingData)
        {
        }

        protected virtual void OnUIShow()
        {
        }

        protected virtual void OnUIHide()
        {
        }

        protected virtual void OnUIClose()
        {
        }
    }
}