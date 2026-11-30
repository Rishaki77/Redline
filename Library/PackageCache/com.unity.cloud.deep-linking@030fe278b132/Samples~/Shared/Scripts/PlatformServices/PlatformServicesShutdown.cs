using UnityEngine;

namespace Unity.Cloud.DeepLinking.Samples
{
    [DefaultExecutionOrder(int.MaxValue)]
    public class PlatformServicesShutdown : MonoBehaviour
    {
        void OnDestroy()
        {
#if USE_UC_IDENTITY && USE_UC_ASSETS
            PlatformServices.Shutdown();
#endif
        }
    }
}
