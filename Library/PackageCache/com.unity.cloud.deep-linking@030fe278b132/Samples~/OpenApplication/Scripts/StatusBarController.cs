using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.OpenApplication
{
    public class StatusBarController : MonoBehaviour
    {
        [SerializeField]
        Text m_StatusText;

        [SerializeField]
        Button m_OkButton;

        [SerializeField]
        Button m_DismissButton;

        Func<Task> m_OkButtonAction;

        void Start()
        {
            m_OkButton.onClick.AddListener(OnOkButtonClick);
            m_OkButton.gameObject.SetActive(false);

            m_DismissButton.onClick.AddListener(OnDismissButtonClick);
            m_DismissButton.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            m_OkButton.onClick.RemoveListener(OnOkButtonClick);
            m_DismissButton.onClick.RemoveListener(OnDismissButtonClick);
        }

        public void SetStatusText(string status, Func<Task> okButtonAction = null)
        {
            m_StatusText.text = string.IsNullOrEmpty(status) ? string.Empty : status;
            m_OkButtonAction = okButtonAction;
            m_OkButton.gameObject.SetActive(okButtonAction != null);
            m_DismissButton.gameObject.SetActive(okButtonAction != null);
        }

        async void OnOkButtonClick()
        {
            Debug.Log("OnOkButtonClick");
            await m_OkButtonAction();
        }

        void OnDismissButtonClick()
        {
            Debug.Log("OnDismissButtonClick");
            SetStatusText(null);
        }
    }
}
