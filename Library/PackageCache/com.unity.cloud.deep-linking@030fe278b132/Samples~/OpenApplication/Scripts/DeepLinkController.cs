using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Unity.Cloud.AppLinking;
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
    public class DeepLinkController : MonoBehaviour
    {
        [SerializeField]
        protected StatusBarController m_StatusBarController;

        [FormerlySerializedAs("m_ActiveSceneController")] [SerializeField]
        protected ActiveDatasetController m_ActiveDatasetController;

        [SerializeField]
        protected ActiveProjectController m_ActiveProjectController;

        [SerializeField]
        protected UIController m_UIController;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        protected IQueryArgumentsProcessor m_QueryArgumentsProcessor;
        protected IUrlRedirectionInterceptor m_UrlRedirectionInterceptor;
        protected IDeepLinkProvider m_DeepLinkProvider;
        protected IAuthenticationStateProvider m_AuthenticationStateProvider;
        protected IAssetRepository m_AssetRepository;
        protected IOrganizationRepository m_OrganizationRepository;

        protected IDataset m_ActiveDataset => m_ActiveDatasetController?.ActiveDataset;
        protected IProject m_ActiveProject => m_ActiveProjectController?.ActiveProject;
        Uri m_CurrentDeepLinkUri;

        protected virtual void Awake()
        {
            m_QueryArgumentsProcessor = PlatformServices.QueryArgumentsProcessor;
            m_UrlRedirectionInterceptor = PlatformServices.UrlRedirectionInterceptor;
            m_DeepLinkProvider = PlatformServices.DeepLinkProvider;
            m_AuthenticationStateProvider = PlatformServices.AuthenticationStateProvider;
            m_AssetRepository = PlatformServices.AssetRepository;
            m_OrganizationRepository = PlatformServices.OrganizationRepository;

            m_UrlRedirectionInterceptor.DeepLinkForwarded += OnDeepLinkForwarded;
            if (m_ActiveDatasetController != null)
                m_ActiveDatasetController.ActiveDatasetChanged += OnActiveDatasetChanged;
            if (m_ActiveProjectController != null)
                m_ActiveProjectController.ActiveProjectChanged += OnActiveProjectChanged;
            m_AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
        }

        protected virtual void Start()
        {
            OnAuthenticationStateChanged(m_AuthenticationStateProvider.AuthenticationState);
        }

        protected virtual void OnDestroy()
        {
            m_UrlRedirectionInterceptor.DeepLinkForwarded -= OnDeepLinkForwarded;
            if (m_ActiveDatasetController != null)
                m_ActiveDatasetController.ActiveDatasetChanged -= OnActiveDatasetChanged;
            if (m_ActiveProjectController != null)
                m_ActiveProjectController.ActiveProjectChanged -= OnActiveProjectChanged;
            m_AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        }

        void OnActiveDatasetChanged()
        {
            m_StatusBarController.SetStatusText(string.Empty);
        }

        void OnActiveProjectChanged()
        {
            m_StatusBarController.SetStatusText(string.Empty);
        }

        async void OnAuthenticationStateChanged(AuthenticationState state)
        {
            switch (state)
            {
                case AuthenticationState.LoggedIn:
                    await TryConsumeDeepLink();
                    break;
            }
        }

        async void OnDeepLinkForwarded(Uri uri)
        {
            Debug.Log($"A link was received '{uri}'.");
            m_CurrentDeepLinkUri = uri;
            if (m_ActiveDataset == null)
            {
                await TryConsumeDeepLink();
            }
            else
            {
                Debug.Log("A link was received when a scene is already opened.");
                var closeMessage = "A link was received. Close currently opened scene and try to open it?";
                m_StatusBarController.SetStatusText(closeMessage, OnCloseSceneAndOpenDeepLink);
            }
        }

        async Task OnCloseSceneAndOpenDeepLink()
        {
            if (m_CurrentDeepLinkUri != null)
                await TryConsumeDeepLink();
            m_StatusBarController.SetStatusText(string.Empty);
        }

        async Task<IDataset> GetDatasetAsync(ResourceId resourceId)
        {
            var datasetDescriptor = resourceId.ToDatasetDescriptor();
            var dataset = await m_AssetRepository.GetDatasetAsync(datasetDescriptor, default)
                          ?? throw new InvalidArgumentException("Dataset not found.");
            return dataset;
        }

        async Task<IProject> GetProjectAsync(ResourceId resourceId)
        {
            var splitId = resourceId.ToString().Split(',');
            var orgId = new OrganizationId(splitId[0]);
            var projectId = new ProjectId(splitId[1]);

            var organizations = new List<IOrganization>();
            var organizationsAsyncEnumerable = m_OrganizationRepository.ListOrganizationsAsync(Range.All);
            await foreach (var organization in organizationsAsyncEnumerable)
                organizations.Add(organization);

            var linkedOrganization = organizations.FirstOrDefault(o => o.Id.Equals(orgId));
            if (linkedOrganization == null) return null;

            var projectsList = await linkedOrganization.ListProjectsAsync(Range.All).ToList();
            return projectsList.FirstOrDefault(p => p.Descriptor.ProjectId.Equals(projectId));
        }

        async Task LaunchDatasetFromDeepLinkInfo(DeepLinkInfo deepLinkInfo)
        {
            var dataset = await GetDatasetAsync(deepLinkInfo.ResourceId);
            m_UIController.OnLaunchDataset(dataset);
            if (!string.IsNullOrEmpty(deepLinkInfo.QueryArguments))
                m_QueryArgumentsProcessor.Process(deepLinkInfo);
            m_CurrentDeepLinkUri = null;
        }

        async Task LaunchProjectFromDeepLinkInfo(DeepLinkInfo deepLinkInfo)
        {
            var project = await GetProjectAsync(deepLinkInfo.ResourceId);
            if (project != null)
            {
                m_UIController.OnLaunchProject(project);
                if (!string.IsNullOrEmpty(deepLinkInfo.QueryArguments))
                    m_QueryArgumentsProcessor.Process(deepLinkInfo);
            }
            m_CurrentDeepLinkUri = null;
        }

        protected async Task TryConsumeDeepLink()
        {
            if (m_CurrentDeepLinkUri != null)
            {
                var statusMessage = "Cannot access link as guest. Awaiting login to try again.";
                m_UIController.OnProcessingDeepLink(true);
                try
                {
                    var deepLinkInfo = await m_DeepLinkProvider.GetDeepLinkInfoAsync(m_CurrentDeepLinkUri);
                    if (deepLinkInfo != null && deepLinkInfo.ResourceType.Equals(DeepLinkResourceType.Dataset))
                        await LaunchDatasetFromDeepLinkInfo(deepLinkInfo);
                    else if (deepLinkInfo != null && deepLinkInfo.ResourceType.Equals(DeepLinkResourceType.Project))
                        await LaunchProjectFromDeepLinkInfo(deepLinkInfo);
                    else
                    {
                        if (!m_AuthenticationStateProvider.AuthenticationState.Equals(AuthenticationState.LoggedIn))
                            statusMessage = "Cannot access link.";
                        Debug.LogWarning(statusMessage);
                    }
                }
                catch (Exception ex)
                {
                    if (!m_AuthenticationStateProvider.AuthenticationState.Equals(AuthenticationState.LoggedIn))
                        statusMessage = "Cannot access link.";
                    Debug.LogWarning($"{statusMessage}. {ex.Message}");
                }
                finally
                {
                    m_UIController.OnProcessingDeepLink(false);
                }
            }
        }
#else
        protected virtual void Awake() { }
        protected virtual void OnDestroy() { }
#endif
    }
}
