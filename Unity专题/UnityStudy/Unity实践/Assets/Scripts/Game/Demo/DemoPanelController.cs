using UnityEngine;
using ZTFramework.UI;
using ZTGame.Generated.UIViews;

namespace ZTGame.Demo
{
    public sealed class DemoPanelController : UIBaseController
    {
        private DemoPanelView _view;

        public static string GetResource()
        {
            return DemoPanelView.C_ResID;
        }

        protected override void OnUIInit()
        {
            _view = CreateView<DemoPanelView>();
            BindViewEvents();
        }

        protected override void OnUIOpen(IUIBindingData bindingData)
        {
            Debug.Log("[DemoPanelController] OnUIOpen");
            RefreshView();
        }

        protected override void OnUIClose()
        {
            Debug.Log("[DemoPanelController] OnUIClose");
        }

        private void RefreshView()
        {
            if (_view == null)
            {
                return;
            }

            if (_view.TitleText != null)
            {
                _view.TitleText.text = "ZT UI Framework";
            }

            if (_view.HintText != null)
            {
                _view.HintText.text = "Loaded by BaseResLoader -> ResourcesResService";
            }
        }

        private void BindViewEvents()
        {
            if (_view != null && _view.CloseButton != null)
            {
                _view.CloseButton.onClick.AddListener(OnClickClose);
            }
        }

        private void OnClickClose()
        {
            UIManager.Close<DemoPanelController>();
        }
    }
}