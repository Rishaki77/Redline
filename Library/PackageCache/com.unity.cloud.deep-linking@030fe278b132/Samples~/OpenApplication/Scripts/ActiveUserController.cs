using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Unity.Cloud.Common;
#if USE_UC_IDENTITY
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.OpenApplication
{
    public class ActiveUserController : MonoBehaviour
    {
        [SerializeField]
        Button m_LoginButton;

        [SerializeField]
        Button m_LogoutButton;

        [SerializeField]
        UIController m_UIController;

        [SerializeField]
        Text m_UserNameText;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        ICompositeAuthenticator m_CompositeAuthenticator;
        IUserInfoProvider m_UserInfoProvider => m_CompositeAuthenticator;
        IUserInfo m_UserInfo;

        async Task Start()
        {
            RegisterButtons();

            if (m_CompositeAuthenticator == null)
            {
                m_CompositeAuthenticator = PlatformServices.CompositeAuthenticator;
                m_CompositeAuthenticator.AuthenticationStateChanged += OnAuthenticationStateChanged;
                await ApplyAuthenticationState(m_CompositeAuthenticator.AuthenticationState);
            }
        }

        void OnDestroy()
        {
            UnregisterButtons();
        }

        public void Login()
        {
            try { m_CompositeAuthenticator.LoginAsync(); }
            catch (Exception ex)
            {
                if (ex is InvalidOperationException or AuthenticationFailedException)
                    Debug.LogError(ex.Message);
                throw;
            }
        }

        public void Logout()
        {
            m_UIController.OnCloseDataset();
            m_UIController.OnCloseProject();
            try { m_CompositeAuthenticator.LogoutAsync(); }
            catch (Exception ex)
            {
                if (ex is InvalidOperationException or AuthenticationFailedException)
                    Debug.LogError(ex.Message);
                throw;
            }
        }

        async void OnAuthenticationStateChanged(AuthenticationState newAuthenticationState)
        {
            await ApplyAuthenticationState(newAuthenticationState);
        }

        async Task ApplyAuthenticationState(AuthenticationState state)
        {
            m_UserNameText.text = string.Empty;

            switch (state)
            {
                case AuthenticationState.AwaitingInitialization:
                case AuthenticationState.AwaitingLogin:
                case AuthenticationState.AwaitingLogout:
                    UpdateButton(m_LoginButton, false);
                    UpdateButton(m_LogoutButton, false);
                    break;
                case AuthenticationState.LoggedIn:
                    UpdateButton(m_LoginButton, false);
                    UpdateButton(m_LogoutButton, m_CompositeAuthenticator.RequiresGUI);
                    m_UserInfo = await m_UserInfoProvider.GetUserInfoAsync();
                    m_UserNameText.text = GetUserInfo();
                    break;
                case AuthenticationState.LoggedOut:
                    UpdateButton(m_LoginButton, m_CompositeAuthenticator.RequiresGUI);
                    UpdateButton(m_LogoutButton, false);
                    m_UserNameText.text = "No User";
                    break;
            }
        }

        string GetUserInfo()
        {
            try
            {
                var username = m_UserInfo.Name;
                return !string.IsNullOrEmpty(username) ? username : "No User";
            }
            catch (Exception ex)
            {
                if (ex is HttpRequestException or UnauthorizedException or ConnectionException or ForbiddenException)
                    Debug.LogError(ex.Message);
                throw;
            }
        }

        static void UpdateButton(Button button, bool enabled)
        {
            if (button != null) button.interactable = enabled;
        }

        void RegisterButtons()
        {
            if (m_LoginButton != null) m_LoginButton.onClick.AddListener(Login);
            if (m_LogoutButton != null) m_LogoutButton.onClick.AddListener(Logout);
        }

        void UnregisterButtons()
        {
            if (m_LoginButton != null) m_LoginButton.onClick.RemoveListener(Login);
            if (m_LogoutButton != null) m_LogoutButton.onClick.RemoveListener(Logout);
        }
#else
        void Awake() { enabled = false; }
#endif
    }
}
