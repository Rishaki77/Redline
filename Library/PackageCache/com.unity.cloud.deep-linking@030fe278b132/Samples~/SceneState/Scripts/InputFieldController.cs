using System;
#if USE_UC_IDENTITY && USE_UC_ASSETS
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.SceneState
{
    public class InputFieldController : InputControllerBase
    {
        [SerializeField]
        InputField m_InputField;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        readonly string m_DefaultValue = string.Empty;

        QueryArgumentHandler<string> m_ValueHandler;
        IAuthenticationStateProvider m_AuthenticationStateProvider;
        IQueryArgumentsProcessor m_QueryArgumentsProcessor;

        void Awake()
        {
            m_AuthenticationStateProvider = PlatformServices.AuthenticationStateProvider;
            m_AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor = PlatformServices.QueryArgumentsProcessor;

            m_ValueHandler = new QueryArgumentHandler<string>(
                "My InputField",
                GetInputFieldValue,
                SetInputFieldValue
            );
            m_QueryArgumentsProcessor.Register(m_ValueHandler, DeepLinkResourceType.Dataset);
            SetInputFieldValue(m_DefaultValue);
        }

        string GetInputFieldValue() => m_InputField.text;

        void SetInputFieldValue(string value) { m_InputField.text = value; }

        void OnAuthenticationStateChanged(AuthenticationState state)
        {
            if (state.Equals(AuthenticationState.LoggedOut))
                SetInputFieldValue(m_DefaultValue);
        }

        void OnDestroy()
        {
            m_AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor.Unregister(m_ValueHandler, DeepLinkResourceType.Dataset);
        }

        public override void ResetValue() => SetInputFieldValue(m_DefaultValue);
#else
        public override void ResetValue() { }
#endif
    }
}
