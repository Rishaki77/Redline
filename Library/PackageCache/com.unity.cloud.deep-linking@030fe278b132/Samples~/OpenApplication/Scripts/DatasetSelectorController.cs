using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
    public class DatasetSelectorController : MonoBehaviour
    {
        [SerializeField]
        Button m_LaunchDatasetButton;

        [SerializeField]
        Dropdown m_OrganizationDropdown;

        [SerializeField]
        Dropdown m_ProjectDropdown;

        [SerializeField]
        Dropdown m_AssetDropdown;

        [SerializeField]
        Dropdown m_DatasetDropdown;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        public event Action<IDataset> LaunchDataset;

        ICompositeAuthenticator m_CompositeAuthenticator;
        List<IOrganization> m_CurrentOrganizations;
        List<IProject> m_CurrentProjects;
        List<IAsset> m_CurrentAssets;
        List<IDataset> m_CurrentDatasets;
        IDataset m_CurrentDataset;

        void Start()
        {
            RegisterButtons();
            UpdateButton(m_LaunchDatasetButton, false);

            if (m_CompositeAuthenticator == null)
            {
                m_CompositeAuthenticator = PlatformServices.CompositeAuthenticator;
                m_CompositeAuthenticator.AuthenticationStateChanged += OnAuthenticationStateChanged;
                _ = ApplyAuthenticationState(m_CompositeAuthenticator.AuthenticationState);
            }

            m_OrganizationDropdown.onValueChanged.AddListener(OnOrganizationOptionChanged);
            m_ProjectDropdown.onValueChanged.AddListener(OnProjectOptionChanged);
            m_AssetDropdown.onValueChanged.AddListener(OnAssetOptionChanged);
            m_DatasetDropdown.onValueChanged.AddListener(OnDatasetOptionChanged);
        }

        void OnDestroy()
        {
            UnregisterButtons();
            ClearDropdown(m_OrganizationDropdown);
            m_OrganizationDropdown.onValueChanged.RemoveAllListeners();
            ClearDropdown(m_ProjectDropdown);
            m_ProjectDropdown.onValueChanged.RemoveAllListeners();
            ClearDropdown(m_AssetDropdown);
            m_AssetDropdown.onValueChanged.RemoveAllListeners();
        }

        void LaunchDatasetClicked() { LaunchDataset?.Invoke(m_CurrentDataset); }

        void OnAuthenticationStateChanged(AuthenticationState newAuthenticationState)
        {
            _ = ApplyAuthenticationState(newAuthenticationState);
        }

        async Task ApplyAuthenticationState(AuthenticationState state)
        {
            switch (state)
            {
                case AuthenticationState.LoggedIn:
                    await PopulateOrganizationsAsync();
                    UpdateDropdowns(true);
                    break;
                case AuthenticationState.LoggedOut:
                    UpdateButton(m_LaunchDatasetButton, false);
                    UpdateDropdowns(false);
                    break;
            }
        }

        static void UpdateButton(Button button, bool enabled)
        {
            if (button != null) button.interactable = enabled;
        }

        void UpdateDropdowns(bool enabled)
        {
            if (m_OrganizationDropdown != null) m_OrganizationDropdown.interactable = enabled;
            if (m_ProjectDropdown != null) m_ProjectDropdown.interactable = enabled;
            if (m_AssetDropdown != null) m_AssetDropdown.interactable = enabled;
        }

        void RegisterButtons()
        {
            if (m_LaunchDatasetButton != null)
            {
                m_LaunchDatasetButton.onClick.AddListener(LaunchDatasetClicked);
                UpdateButton(m_LaunchDatasetButton, false);
            }
        }

        void UnregisterButtons()
        {
            if (m_LaunchDatasetButton != null)
                m_LaunchDatasetButton.onClick.RemoveListener(LaunchDatasetClicked);
        }

        async Task PopulateOrganizationsAsync(CancellationToken cancellationToken = default)
        {
            var organizations = new List<IOrganization>();
            await foreach (var organization in PlatformServices.OrganizationRepository.ListOrganizationsAsync(Range.All, cancellationToken))
                organizations.Add(organization);
            await SetOrganizationsAsync(organizations, cancellationToken);
        }

        async Task SetOrganizationsAsync(List<IOrganization> organizations, CancellationToken cancellationToken = default)
        {
            ClearDropdown(m_OrganizationDropdown);
            ClearDropdown(m_ProjectDropdown);
            ClearDropdown(m_AssetDropdown);
            ClearDropdown(m_DatasetDropdown);

            m_CurrentOrganizations = organizations;
            var organizationOptions = new List<Dropdown.OptionData>();
            foreach (var organization in m_CurrentOrganizations)
                organizationOptions.Add(new Dropdown.OptionData(organization.Name));
            PopulateDropdown(m_OrganizationDropdown, organizationOptions);

            if (m_CurrentOrganizations.Count > 0)
            {
                var selectedOrganization = m_CurrentOrganizations[m_OrganizationDropdown.value];
                SetProjects(await selectedOrganization.ListProjectsAsync(Range.All).ToList());
            }
        }

        void SetProjects(List<IProject> projects)
        {
            ClearDropdown(m_ProjectDropdown);
            ClearDropdown(m_AssetDropdown);
            ClearDropdown(m_DatasetDropdown);
            m_CurrentProjects = new List<IProject>();
            var projectOptions = new List<Dropdown.OptionData>();
            foreach (var project in projects)
            {
                projectOptions.Add(new Dropdown.OptionData(project.Name));
                m_CurrentProjects.Add(project);
            }
            PopulateDropdown(m_ProjectDropdown, projectOptions);
            OnProjectOptionChanged(m_ProjectDropdown.value);
        }

        async Task SetAssetsAsync(IAsyncEnumerable<IAsset> assets, CancellationToken cancellationToken = default)
        {
            ClearDropdown(m_AssetDropdown);
            ClearDropdown(m_DatasetDropdown);
            m_CurrentAssets = new List<IAsset>();
            var assetOptions = new List<Dropdown.OptionData>();
            await foreach (var asset in assets.WithCancellation(cancellationToken))
            {
                var assetProperties = await asset.GetPropertiesAsync(cancellationToken);
                assetOptions.Add(new Dropdown.OptionData(assetProperties.Name));
                m_CurrentAssets.Add(asset);
            }
            PopulateDropdown(m_AssetDropdown, assetOptions);
            OnAssetOptionChanged(m_AssetDropdown.value);
        }

        async Task SetDatasetsAsync(IAsyncEnumerable<IDataset> datasets, CancellationToken cancellationToken = default)
        {
            ClearDropdown(m_DatasetDropdown);
            m_CurrentDatasets = new List<IDataset>();
            var datasetOptions = new List<Dropdown.OptionData>();
            await foreach (var dataset in datasets.WithCancellation(cancellationToken))
            {
                var datasetProperties = await dataset.GetPropertiesAsync(cancellationToken);
                datasetOptions.Add(new Dropdown.OptionData(datasetProperties.Name));
                m_CurrentDatasets.Add(dataset);
            }
            PopulateDropdown(m_DatasetDropdown, datasetOptions);
            OnDatasetOptionChanged(m_DatasetDropdown.value);
        }

        static void PopulateDropdown(Dropdown dropdown, List<Dropdown.OptionData> options)
        {
            dropdown.options = options;
            dropdown.interactable = true;
            dropdown.value = 0;
        }

        static void ClearDropdown(Dropdown dropdown)
        {
            dropdown.ClearOptions();
            dropdown.interactable = false;
            dropdown.value = 0;
        }

        void OnOrganizationOptionChanged(int index) { _ = PopulateProjects(index); }

        async Task PopulateProjects(int index)
        {
            if (m_CurrentOrganizations.Count > 0)
                SetProjects(await m_CurrentOrganizations[index].ListProjectsAsync(Range.All).ToList());
        }

        void OnProjectOptionChanged(int index) { _ = PopulateAssets(index); }

        async Task PopulateAssets(int index, CancellationToken cancellationToken = default)
        {
            UpdateButton(m_LaunchDatasetButton, false);
            if (m_CurrentProjects.Count > 0)
            {
                var project = await PlatformServices.AssetRepository.GetAssetProjectAsync(m_CurrentProjects[index].Descriptor, cancellationToken);
                await SetAssetsAsync(project.QueryAssets().ExecuteAsync(cancellationToken), cancellationToken);
            }
        }

        void OnAssetOptionChanged(int index) { _ = PopulateDatasets(index); }

        async Task PopulateDatasets(int index, CancellationToken cancellationToken = default)
        {
            m_CurrentDataset = null;
            UpdateButton(m_LaunchDatasetButton, false);
            if (m_CurrentAssets.Count > 0)
                await SetDatasetsAsync(m_CurrentAssets[index].ListDatasetsAsync(Range.All, cancellationToken), cancellationToken);
        }

        void OnDatasetOptionChanged(int index)
        {
            if (m_CurrentDatasets.Count > 0)
            {
                var dataset = m_CurrentDatasets[index];
                if (dataset != null)
                {
                    m_CurrentDataset = dataset;
                    UpdateButton(m_LaunchDatasetButton, true);
                }
            }
        }
#else
        void Awake() { enabled = false; }
#endif
    }
}
