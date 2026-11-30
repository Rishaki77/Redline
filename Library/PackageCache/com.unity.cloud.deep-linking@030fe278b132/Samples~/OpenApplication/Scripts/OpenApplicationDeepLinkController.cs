using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Cloud.AppLinking;
using Unity.Cloud.Common;
#if USE_UC_IDENTITY && USE_UC_ASSETS
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.OpenApplication
{
    public class OpenApplicationDeepLinkController : DeepLinkController
    {
        [SerializeField]
        Button m_OpenInStandaloneButton;

        [SerializeField]
        InputField m_NamespaceInputField;

        [SerializeField]
        Button m_OpenInURLButton;

        [SerializeField]
        InputField m_URLInputField;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        IApplicationActivator m_ApplicationActivator;

        protected override void Awake()
        {
            base.Awake();

            m_ApplicationActivator = PlatformServices.ApplicationActivator;

            m_OpenInStandaloneButton.onClick.AddListener(OnOpenInStandaloneButtonClick);
            m_OpenInStandaloneButton.interactable = false;
            m_OpenInURLButton.onClick.AddListener(OnOpenInURLButtonClick);
            m_OpenInURLButton.interactable = false;

            m_NamespaceInputField.onValueChanged.AddListener(ApplyNamespaceInputFieldValueChanged);
            m_URLInputField.onValueChanged.AddListener(ApplyURLInputFieldValueChanged);

            m_AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
        }

        protected override void OnDestroy()
        {
            m_OpenInStandaloneButton.onClick.RemoveListener(OnOpenInStandaloneButtonClick);
            m_OpenInURLButton.onClick.RemoveListener(OnOpenInURLButtonClick);
            m_NamespaceInputField.onValueChanged.RemoveListener(ApplyNamespaceInputFieldValueChanged);
            m_URLInputField.onValueChanged.RemoveListener(ApplyURLInputFieldValueChanged);
            m_AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
            base.OnDestroy();
        }

        void ApplyURLInputFieldValueChanged(string value)
        {
            m_OpenInURLButton.interactable = !string.IsNullOrEmpty(value) && Uri.TryCreate(value, UriKind.Absolute, out _);
        }

        void ApplyNamespaceInputFieldValueChanged(string value)
        {
            m_OpenInStandaloneButton.interactable = !string.IsNullOrEmpty(value);
        }

        async void OnOpenInStandaloneButtonClick()
        {
            var targetAppNamespace = m_NamespaceInputField.text;
            Debug.Log($"Start open current project using '{targetAppNamespace}' application namespace");
            await m_ApplicationActivator.ActivateProject(targetAppNamespace, m_ActiveProject.Descriptor);
            Debug.Log($"End open current project in '{targetAppNamespace}' application namespace");
        }

        async void OnOpenInURLButtonClick()
        {
            var targetAppURL = m_URLInputField.text;
            Debug.Log($"Start open current project in '{targetAppURL}'");
            await m_ApplicationActivator.ActivateProject(targetAppURL, m_ActiveProject.Descriptor);
            Debug.Log($"End open current project in '{targetAppURL}'");
        }

        async Task<OrganizationId> GetUserPrimaryOrgId()
        {
            var organizations = new List<IOrganization>();
            var organizationsAsyncEnumerable = m_OrganizationRepository.ListOrganizationsAsync(Range.All);
            await foreach (var organization in organizationsAsyncEnumerable)
                organizations.Add(organization);
            var primaryOrg = organizations.FirstOrDefault(p => p.Role.Equals("owner")) ?? organizations.ElementAt(0);
            return primaryOrg.Id;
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
#else
        protected override void Awake() { enabled = false; }
#endif
    }
}
