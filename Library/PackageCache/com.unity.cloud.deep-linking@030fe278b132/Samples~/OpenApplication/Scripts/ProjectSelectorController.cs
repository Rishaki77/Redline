using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.OpenApplication
{
    using System.Linq;
#if USE_UC_IDENTITY && USE_UC_ASSETS
    using Identity;

    public class ProjectSelectorController : MonoBehaviour
    {
        public event Action<IProject> LaunchProject;

        [SerializeField]
        Button m_LaunchProjectButton;

        [SerializeField]
        Dropdown m_OrganizationDropdown;

        [SerializeField]
        Dropdown m_ProjectDropdown;

        ICompositeAuthenticator m_CompositeAuthenticator;

        List<IOrganization> m_CurrentOrganizations;
        List<IProject> m_CurrentProjects;
        IProject m_CurrentProject;

        void Start()
        {
            RegisterButtons();
            UpdateButton(m_LaunchProjectButton, false);

            if (m_CompositeAuthenticator == null)
            {
                m_CompositeAuthenticator = PlatformServices.CompositeAuthenticator;
                m_CompositeAuthenticator.AuthenticationStateChanged += OnAuthenticationStateChanged;

                // Update UI with current state
                _ = ApplyAuthenticationState(m_CompositeAuthenticator.AuthenticationState);
            }

            m_OrganizationDropdown.onValueChanged.AddListener(OnOrganizationOptionChanged);
            m_ProjectDropdown.onValueChanged.AddListener(OnProjectOptionChanged);
        }

        void OnDestroy()
        {
            UnregisterButtons();

            ClearDropdown(m_OrganizationDropdown);
            m_OrganizationDropdown.onValueChanged.RemoveAllListeners();

            ClearDropdown(m_ProjectDropdown);
            m_ProjectDropdown.onValueChanged.RemoveAllListeners();

        }

        void LaunchProjectClicked()
        {
            LaunchProject?.Invoke(m_CurrentProject);
        }

        void OnAuthenticationStateChanged(AuthenticationState newAuthenticationState)
        {
            _ = ApplyAuthenticationState(newAuthenticationState);
        }

        async Task ApplyAuthenticationState(AuthenticationState state)
        {
            switch (state)
            {
                case AuthenticationState.AwaitingInitialization:
                    break;
                case AuthenticationState.LoggedIn:
                    await PopulateOrganizationsAsync();
                    UpdateDropdowns(true);
                    break;
                case AuthenticationState.LoggedOut:
                    UpdateButton(m_LaunchProjectButton, false);
                    UpdateDropdowns(false);
                    break;
            }
        }

        static void UpdateButton(Button button, bool enabled)
        {
            if (button != null)
                button.interactable = enabled;
        }

        void UpdateDropdowns(bool enabled)
        {
            if (m_OrganizationDropdown != null)
               m_OrganizationDropdown.interactable = enabled;

            if (m_ProjectDropdown != null)
               m_ProjectDropdown.interactable = enabled;
        }

        void RegisterButtons()
        {
            if (m_LaunchProjectButton != null)
            {
                m_LaunchProjectButton.onClick.AddListener(LaunchProjectClicked);
                UpdateButton(m_LaunchProjectButton, false);
            }
        }

        void UnregisterButtons()
        {
            if (m_LaunchProjectButton != null)
                m_LaunchProjectButton.onClick.RemoveListener(LaunchProjectClicked);
        }

        async Task PopulateOrganizationsAsync(CancellationToken cancellationToken = default)
        {
            var organizations = new List<IOrganization>();
            var organizationsAsyncEnumerable = PlatformServices.OrganizationRepository.ListOrganizationsAsync(Range.All, cancellationToken);
            await foreach (var organization in organizationsAsyncEnumerable)
            {
                organizations.Add(organization);
            }

            await SetOrganizationsAsync(organizations, cancellationToken);
        }

        async Task SetOrganizationsAsync(List<IOrganization> organizations, CancellationToken cancellationToken = default)
        {
            ClearDropdown(m_OrganizationDropdown);
            ClearDropdown(m_ProjectDropdown);

            m_CurrentOrganizations = organizations;

            var organizationOptions = new List<Dropdown.OptionData>();
            foreach (var organization in m_CurrentOrganizations)
            {
                organizationOptions.Add(new Dropdown.OptionData(organization.Name));
            }

            PopulateDropdown(m_OrganizationDropdown, organizationOptions);

            if (m_CurrentOrganizations.Count > 0)
            {
                var selectedOrganization = m_CurrentOrganizations[m_OrganizationDropdown.value];
                var projects = selectedOrganization.ListProjectsAsync(Range.All);
                SetProjects(await projects.ToList());
            }
        }

        void SetProjects(List<IProject> projects)
        {
            ClearDropdown(m_ProjectDropdown);

            m_CurrentProjects = new List<IProject>();

            var projectOptions = new List<Dropdown.OptionData>();
            foreach(var project in projects)
            {
                projectOptions.Add(new Dropdown.OptionData(project.Name));
                m_CurrentProjects.Add(project);
            }

            PopulateDropdown(m_ProjectDropdown, projectOptions);
            OnProjectOptionChanged(m_ProjectDropdown.value);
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

       void OnOrganizationOptionChanged(int index)
       {
            _ = PopulateProjects(index);
       }

        async Task PopulateProjects(int index)
        {
            if (m_CurrentOrganizations.Count > 0)
            {
                var projects = m_CurrentOrganizations[index].ListProjectsAsync(Range.All);
                SetProjects(await projects.ToList());
            }
        }

        void OnProjectOptionChanged(int index)
        {
            if (m_CurrentProjects.Count > 0)
            {
                var project = m_CurrentProjects[index];

                if(project != null)
                {
                    m_CurrentProject = project;
                    UpdateButton(m_LaunchProjectButton, true);
                }
            }
        }
    }

#else
    public class ProjectSelectorController : MonoBehaviour
    {
        void Awake()
        {
            enabled = false;
        }
    }
#endif
}
