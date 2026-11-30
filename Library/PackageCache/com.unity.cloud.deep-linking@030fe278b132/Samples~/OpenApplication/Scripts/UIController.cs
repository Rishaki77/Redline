using System;
using System.Collections.Generic;
#if USE_UC_ASSETS
using Unity.Cloud.Assets;
#endif
using Unity.Cloud.Common;
#if USE_UC_IDENTITY
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cloud.DeepLinking.Samples.OpenApplication
{
    public class UIController : MonoBehaviour
    {
        [FormerlySerializedAs("m_SceneSelectorController")] [SerializeField]
        DatasetSelectorController m_DatasetSelectorController;

        [FormerlySerializedAs("m_ActiveSceneController")] [SerializeField]
        ActiveDatasetController m_ActiveDatasetController;

        [SerializeField]
        ProjectSelectorController m_ProjectSelectorController;

        [SerializeField]
        ActiveProjectController m_ActiveProjectController;

        [SerializeField, Tooltip("UI Elements to activate at start up.")]
        List<GameObject> m_AwaitingAuthenticationInitializedUIElements = new();

        [SerializeField, Tooltip("UI Elements required for manual login.")]
        List<GameObject> m_ManualLoginUIElements = new();

        [SerializeField, Tooltip("UI Elements required for manual logout.")]
        List<GameObject> m_ManualLogoutUIElements = new();

        [SerializeField, Tooltip("UI Elements required to select a scene.")]
        List<GameObject> m_SceneSelectionUIElements = new();

        [SerializeField, Tooltip("UI Elements required to open a scene from a URL.")]
        List<GameObject> m_SceneInputUIElements = new();

        [SerializeField, Tooltip("UI Elements required to view a scene.")]
        List<GameObject> m_SceneViewUIElements = new();

        [SerializeField, Tooltip("UI Elements required to close a scene view.")]
        List<GameObject> m_CloseSceneViewUIElements = new();

        [SerializeField, Tooltip("UI Elements to reset when a new scene is selected.")]
        List<InputControllerBase> m_ResetOnSceneSelectedUIElements = new();

#if USE_UC_IDENTITY && USE_UC_ASSETS
        IAuthenticationStateProvider m_AuthenticationStateProvider;
        ICompositeAuthenticator m_CompositeAuthenticator;
        AuthenticationState m_AuthenticationState;

        IDataset m_ActiveDataset => m_ActiveDatasetController?.ActiveDataset;
        IProject m_ActiveProject => m_ActiveProjectController?.ActiveProject;
        bool m_ProcessingDeepLink = false;

        void Awake()
        {
            if (m_DatasetSelectorController != null)
                m_DatasetSelectorController.LaunchDataset += OnLaunchDataset;
            if (m_ProjectSelectorController != null)
                m_ProjectSelectorController.LaunchProject += OnLaunchProject;

            m_CompositeAuthenticator = PlatformServices.CompositeAuthenticator;
            m_AuthenticationStateProvider = PlatformServices.AuthenticationStateProvider;
            m_AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
        }

        void Start()
        {
            // Update UI with current state
            OnAuthenticationStateChanged(m_AuthenticationStateProvider.AuthenticationState);
        }

        void OnDestroy()
        {
            if (m_DatasetSelectorController != null)
                m_DatasetSelectorController.LaunchDataset -= OnLaunchDataset;
            if (m_ProjectSelectorController != null)
                m_ProjectSelectorController.LaunchProject -= OnLaunchProject;
            m_AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        }

        void OnAuthenticationStateChanged(AuthenticationState state)
        {
            m_AuthenticationState = state;
            OnResourceConsumptionContextChanged();
        }

        void OnResourceConsumptionContextChanged()
        {
            var hasActiveResource = m_ActiveDataset != null || m_ActiveProject != null;
            var requiresGUI = m_CompositeAuthenticator.RequiresGUI;

            switch (m_AuthenticationState)
            {
                case AuthenticationState.AwaitingInitialization:
                    ShowUIElements(m_AwaitingAuthenticationInitializedUIElements, true);

                    ShowUIElements(m_ManualLoginUIElements, false);
                    ShowUIElements(m_ManualLogoutUIElements, false);
                    ShowUIElements(m_SceneSelectionUIElements, false);
                    ShowUIElements(m_SceneInputUIElements, false);
                    ShowUIElements(m_SceneViewUIElements, false);
                    ShowUIElements(m_CloseSceneViewUIElements, false);
                    break;
                case AuthenticationState.LoggedIn:
                    ShowUIElements(m_AwaitingAuthenticationInitializedUIElements, false);

                    ShowUIElements(m_ManualLoginUIElements, false);
                    ShowUIElements(m_ManualLogoutUIElements, requiresGUI);
                    ShowUIElements(m_SceneSelectionUIElements, !(hasActiveResource || m_ProcessingDeepLink));
                    ShowUIElements(m_SceneInputUIElements, false);
                    ShowUIElements(m_SceneViewUIElements, hasActiveResource);
                    ShowUIElements(m_CloseSceneViewUIElements, hasActiveResource);
                    break;
                case AuthenticationState.LoggedOut:
                    ShowUIElements(m_AwaitingAuthenticationInitializedUIElements, false);

                    ShowUIElements(m_ManualLoginUIElements, requiresGUI);
                    ShowUIElements(m_ManualLogoutUIElements, false);
                    ShowUIElements(m_SceneSelectionUIElements, false);
                    ShowUIElements(m_SceneInputUIElements, !hasActiveResource);
                    ShowUIElements(m_SceneViewUIElements, hasActiveResource);
                    ShowUIElements(m_CloseSceneViewUIElements, hasActiveResource);
                    break;
            }
        }

        public void OnCloseDataset()
        {
            if (m_ActiveDatasetController != null)
            {
                m_ActiveDatasetController.SetDataset(null);
                OnResourceConsumptionContextChanged();
            }
        }

        public void OnCloseProject()
        {
            if (m_ActiveProjectController != null)
            {
                m_ActiveProjectController.SetProject(null);
                OnResourceConsumptionContextChanged();
            }
        }

        public void OnLaunchDataset(IDataset scene)
        {
            m_ActiveDatasetController.SetDataset(scene);

            OnResourceConsumptionContextChanged();

            ResetUIElements(m_ResetOnSceneSelectedUIElements);
        }

        public void OnLaunchProject(IProject project)
        {
            m_ActiveProjectController.SetProject(project);

            OnResourceConsumptionContextChanged();

            ResetUIElements(m_ResetOnSceneSelectedUIElements);
        }

        public void OnProcessingDeepLink(bool processing)
        {
            m_ProcessingDeepLink = processing;

            OnResourceConsumptionContextChanged();
        }

        void ShowUIElements(List<GameObject> gameObjects, bool visible)
        {
            gameObjects.ForEach(go => go.SetActive(visible));
        }

        void ResetUIElements(List<InputControllerBase> inputControllers)
        {
            inputControllers.ForEach(controller => controller.ResetValue());
        }

#else
        void Awake()
        {
            enabled = false;
        }
#endif
    }
}
