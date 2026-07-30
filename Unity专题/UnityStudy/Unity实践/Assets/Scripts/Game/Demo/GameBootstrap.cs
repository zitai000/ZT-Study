using UnityEngine;
using ZTFramework.Resource;
using ZTFramework.UI;

namespace ZTGame.Demo
{
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            if (!BaseResLoader.IsRegistered)
            {
                BaseResLoader.Register(new ResourcesResService());
            }

            BaseResLoader.Preload(new[] { DemoPanelController.GetResource() });
            UIRoot.Ensure();
        }

        private void Start()
        {
            UIManager.Open<DemoPanelController>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                UIManager.Toggle<DemoPanelController>();
            }
        }
    }
}