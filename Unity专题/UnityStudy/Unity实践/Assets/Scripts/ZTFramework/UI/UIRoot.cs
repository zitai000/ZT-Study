using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZTFramework.UI
{
    public sealed class UIRoot : MonoBehaviour
    {
        private static UIRoot s_instance;

        [SerializeField] private RectTransform _normalLayer;

        public static UIRoot Instance => s_instance;
        public RectTransform NormalLayer => _normalLayer;

        public static UIRoot Ensure()
        {
            if (s_instance != null)
            {
                return s_instance;
            }

            var go = new GameObject("UIRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UIRoot));
            var root = go.GetComponent<UIRoot>();
            root.BuildDefaultLayers();
            DontDestroyOnLoad(go);
            EnsureEventSystem();
            return root;
        }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_instance = this;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            if (_normalLayer == null)
            {
                BuildDefaultLayers();
            }
        }

        private void BuildDefaultLayers()
        {
            if (_normalLayer != null)
            {
                return;
            }

            var layerGo = new GameObject("NormalLayer", typeof(RectTransform));
            _normalLayer = layerGo.GetComponent<RectTransform>();
            _normalLayer.SetParent(transform, false);
            _normalLayer.anchorMin = Vector2.zero;
            _normalLayer.anchorMax = Vector2.one;
            _normalLayer.offsetMin = Vector2.zero;
            _normalLayer.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }
}