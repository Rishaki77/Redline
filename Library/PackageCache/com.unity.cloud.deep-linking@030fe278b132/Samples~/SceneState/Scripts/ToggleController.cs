using System;
#if USE_UC_IDENTITY && USE_UC_ASSETS
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.SceneState
{
    public class ToggleController : InputControllerBase
    {
        [SerializeField]
        Toggle m_Toggle;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        readonly bool m_DefaultValue = true;

        QueryArgumentHandler<bool> m_ValueHandler;
        IAuthenticationStateProvider m_AuthenticationStateProvider;
        IQueryArgumentsProcessor m_QueryArgumentsProcessor;

        void Awake()
        {
            m_AuthenticationStateProvider = PlatformServices.AuthenticationStateProvider;
            m_AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor = PlatformServices.QueryArgumentsProcessor;

            m_ValueHandler = new QueryArgumentHandler<bool>(
                "My Toggle",
                GetToogleValue,
                SetToggleValue
            );
            m_QueryArgumentsProcessor.Register(m_ValueHandler, DeepLinkResourceType.Dataset);
            SetToggleValue(m_DefaultValue);
        }

        bool GetToogleValue() => m_Toggle.isOn;

        void SetToggleValue(bool value) { m_Toggle.isOn = value; }

        void OnAuthenticationStateChanged(AuthenticationState state)
        {
            if (state.Equals(AuthenticationState.LoggedOut))
                SetToggleValue(m_DefaultValue);
        }

        void OnDestroy()
        {
            m_AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor.Unregister(m_ValueHandler, DeepLinkResourceType.Dataset);
        }

        public override void ResetValue() => SetToggleValue(m_DefaultValue);
#else
        public override void ResetValue() { }
#endif
    }
}
