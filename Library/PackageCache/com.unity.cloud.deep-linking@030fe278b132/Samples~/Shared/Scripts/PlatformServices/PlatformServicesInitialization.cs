using System.Threading.Tasks;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Samples
{
    [DefaultExecutionOrder(int.MinValue)]
    public class PlatformServicesInitialization : MonoBehaviour
    {
        void Awake()
        {
            DontDestroyOnLoad(gameObject);
#if USE_UC_IDENTITY && USE_UC_ASSETS
            PlatformServices.Create();
#else
            Debug.LogError(
                "[DeepLinking Sample] This sample requires com.unity.cloud.identity and com.unity.cloud.assets.\n"
                + "Install them via Unity Hub: "
                + " <a href=\"https://link.unity.com/hub/package-manager/install/com.unity.cloud.identity\">com.unity.cloud.identity</a> | "
                + "<a href=\"https://link.unity.com/hub/package-manager/install/com.unity.cloud.assets\">com.unity.cloud.assets</a>",
                this);
#endif
        }

        async Task Start()
        {
#if USE_UC_IDENTITY && USE_UC_ASSETS
            await PlatformServices.InitializeAsync();
#else
            await Task.CompletedTask;
#endif
        }
    }
}
