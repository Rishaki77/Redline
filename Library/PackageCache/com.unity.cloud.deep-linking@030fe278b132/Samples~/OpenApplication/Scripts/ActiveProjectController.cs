using System;
#if USE_UC_ASSETS
using Unity.Cloud.Assets;
#endif
using Unity.Cloud.Common;
#if USE_UC_IDENTITY
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.OpenApplication
{
    public class ActiveProjectController : MonoBehaviour
    {
        [SerializeField]
        Text m_ProjectText;

        [SerializeField]
        Button m_CloseProjectButton;

        [SerializeField]
        UIController m_UIController;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        public event Action ActiveProjectChanged;

        public IProject ActiveProject { get; private set; }

        public void SetProject(IProject project)
        {
            ActiveProject = project;
            ActiveProjectChanged?.Invoke();
            m_ProjectText.text = project != null ? project.Name : "no project";
        }

        void Start()
        {
            m_CloseProjectButton?.onClick.AddListener(OnCloseProjectButtonClick);
        }

        void OnDestroy()
        {
            m_CloseProjectButton?.onClick.RemoveListener(OnCloseProjectButtonClick);
        }

        void OnCloseProjectButtonClick()
        {
            m_UIController.OnCloseProject();
        }
#else
        void Awake() { enabled = false; }
#endif
    }
}
