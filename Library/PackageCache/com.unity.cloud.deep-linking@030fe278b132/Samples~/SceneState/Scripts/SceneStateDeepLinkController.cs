using System;
using Unity.Cloud.Common;
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.SceneState
{
    public class SceneStateDeepLinkController : DeepLinkController
    {
        [SerializeField]
        Button m_ShareLink;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        IClipboard m_Clipboard;

        protected override void Awake()
        {
            base.Awake();

            m_Clipboard = PlatformServices.Clipboard;

            m_ShareLink.onClick.AddListener(OnShareButtonClick);
        }

        protected override void OnDestroy()
        {
            m_ShareLink.onClick.RemoveListener(OnShareButtonClick);
            base.OnDestroy();
        }

        async void OnShareButtonClick()
        {
            try
            {
                var uri = await m_DeepLinkProvider.CreateDeepLinkAsync(m_ActiveDatasetController.ActiveDataset.Descriptor);
                var copyOperationSuccess = m_Clipboard.CopyText(uri.ToString());
                var logMessage = copyOperationSuccess ? "A link has been copied to your clipboard." : $"'{uri}' failed to be copied to clipboard.";
                Debug.Log(logMessage);
                m_StatusBarController.SetStatusText(logMessage);
            }
            catch (Exception ex)
            {
                var errorMessage = "An error occured while trying to create a deep link.";
                Debug.LogError($"{errorMessage} {ex.Message}.");
                m_StatusBarController.SetStatusText(errorMessage);
            }
        }
#else
        protected override void Awake() { enabled = false; }
#endif
    }
}
