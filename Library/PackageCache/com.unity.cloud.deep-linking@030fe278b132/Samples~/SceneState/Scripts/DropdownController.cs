using System;
#if USE_UC_IDENTITY && USE_UC_ASSETS
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.SceneState
{
    public class DropdownController : InputControllerBase
    {
        [SerializeField]
        Dropdown m_Dropdown;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        readonly int m_DefaultValue = 0;

        QueryArgumentHandler<int> m_ValueHandler;
        IAuthenticationStateProvider m_AuthenticationStateProvider;
        IQueryArgumentsProcessor m_QueryArgumentsProcessor;

        void Awake()
        {
            m_AuthenticationStateProvider = PlatformServices.AuthenticationStateProvider;
            m_AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor = PlatformServices.QueryArgumentsProcessor;

            m_ValueHandler = new QueryArgumentHandler<int>(
                "My Dropdown",
                GetDropdownValue,
                SetDropdownValue
            );
            m_QueryArgumentsProcessor.Register(m_ValueHandler, DeepLinkResourceType.Dataset);
            SetDropdownValue(m_DefaultValue);
        }

        int GetDropdownValue() => m_Dropdown.value;

        void SetDropdownValue(int value) { m_Dropdown.value = value; }

        void OnAuthenticationStateChanged(AuthenticationState state)
        {
            if (state.Equals(AuthenticationState.LoggedOut))
                SetDropdownValue(m_DefaultValue);
        }

        void OnDestroy()
        {
            m_AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor.Unregister(m_ValueHandler, DeepLinkResourceType.Dataset);
        }

        public override void ResetValue() => SetDropdownValue(m_DefaultValue);
#else
        public override void ResetValue() { }
#endif
    }
}
