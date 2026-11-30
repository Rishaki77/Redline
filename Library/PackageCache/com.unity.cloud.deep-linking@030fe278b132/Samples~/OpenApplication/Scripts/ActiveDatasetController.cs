using System;
#if USE_UC_ASSETS
using Unity.Cloud.Assets;
#endif
using Unity.Cloud.Common;
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.OpenApplication
{
    public class ActiveDatasetController : MonoBehaviour
    {
        [SerializeField]
        Text m_DatasetText;

        [SerializeField]
        Button m_CloseDatasetButton;

        [SerializeField]
        UIController m_UIController;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        public event Action ActiveDatasetChanged;

        public IDataset ActiveDataset { get; private set; }

        public void SetDataset(IDataset dataset)
        {
            ActiveDataset = dataset;
            ActiveDatasetChanged?.Invoke();
#pragma warning disable CS0618
            m_DatasetText.text = dataset != null ? dataset.Name : "no dataset";
#pragma warning restore CS0618
        }

        void Start()
        {
            m_CloseDatasetButton?.onClick.AddListener(OnCloseDatasetButtonClick);
        }

        void OnDestroy()
        {
            m_CloseDatasetButton?.onClick.RemoveListener(OnCloseDatasetButtonClick);
        }

        void OnCloseDatasetButtonClick()
        {
            m_UIController.OnCloseDataset();
        }
#else
        void Awake() { enabled = false; }
#endif
    }
}
