using System;
#if USE_UC_IDENTITY && USE_UC_ASSETS
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.SceneState
{
    public class SliderController : InputControllerBase
    {
        [SerializeField]
        Slider m_Slider;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        readonly float m_DefaultValue = 0.5f;

        QueryArgumentHandler<float> m_ValueHandler;
        IAuthenticationStateProvider m_AuthenticationStateProvider;
        IQueryArgumentsProcessor m_QueryArgumentsProcessor;

        void Awake()
        {
            m_AuthenticationStateProvider = PlatformServices.AuthenticationStateProvider;
            m_AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor = PlatformServices.QueryArgumentsProcessor;

            m_ValueHandler = new QueryArgumentHandler<float>(
                "My Slider",
                GetSliderValue,
                SetSliderValue
            );
            m_QueryArgumentsProcessor.Register(m_ValueHandler, DeepLinkResourceType.Dataset);
            SetSliderValue(m_DefaultValue);
        }

        float GetSliderValue() => m_Slider.value;

        void SetSliderValue(float value) { m_Slider.value = value; }

        void OnAuthenticationStateChanged(AuthenticationState state)
        {
            if (state.Equals(AuthenticationState.LoggedOut))
                SetSliderValue(m_DefaultValue);
        }

        void OnDestroy()
        {
            m_AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor.Unregister(m_ValueHandler, DeepLinkResourceType.Dataset);
        }

        public override void ResetValue() => SetSliderValue(m_DefaultValue);
#else
        public override void ResetValue() { }
#endif
    }
}
