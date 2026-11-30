#if USE_UC_IDENTITY && USE_UC_ASSETS
using Unity.Cloud.Identity;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Samples.SceneState
{
    public class SerializedDataController : InputControllerBase
    {
        [SerializeField]
        Toggle m_Toggle;

        [SerializeField]
        Slider m_Slider;

        [SerializeField]
        Dropdown m_Dropdown;

        [SerializeField]
        InputField m_InputField;

#if USE_UC_IDENTITY && USE_UC_ASSETS
        readonly SceneStateSerializedControllerData m_DefaultControllerData = SceneStateSerializedControllerData.CreateDefaults();

        QueryArgumentHandler<SceneStateSerializedControllerData> m_ControllerDataHandler;
        IAuthenticationStateProvider m_AuthenticationStateProvider;
        IQueryArgumentsProcessor m_QueryArgumentsProcessor;

        void Awake()
        {
            m_AuthenticationStateProvider = PlatformServices.AuthenticationStateProvider;
            m_AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor = PlatformServices.QueryArgumentsProcessor;

            m_ControllerDataHandler = new QueryArgumentHandler<SceneStateSerializedControllerData>(
                SceneStateSerializedControllerData.HandlerUniqueName,
                GetControllerData,
                SetControllerData
            );
            m_QueryArgumentsProcessor.Register(m_ControllerDataHandler, DeepLinkResourceType.Dataset);
            SetControllerData(m_DefaultControllerData);
        }

        SceneStateSerializedControllerData GetControllerData() => new SceneStateSerializedControllerData
        {
            ToggleValue = m_Toggle.isOn,
            SliderValue = m_Slider.value,
            DropdownValue = m_Dropdown.value,
            InputFieldValue = m_InputField.text
        };

        void SetControllerData(SceneStateSerializedControllerData data)
        {
            m_Toggle.isOn = data.ToggleValue;
            m_Dropdown.value = data.DropdownValue;
            m_Slider.value = data.SliderValue;
            m_InputField.text = data.InputFieldValue;
        }

        void OnAuthenticationStateChanged(AuthenticationState state)
        {
            if (state.Equals(AuthenticationState.LoggedOut))
                SetControllerData(m_DefaultControllerData);
        }

        void OnDestroy()
        {
            m_AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
            m_QueryArgumentsProcessor.Unregister(m_ControllerDataHandler, DeepLinkResourceType.Dataset);
        }

        public override void ResetValue() => SetControllerData(m_DefaultControllerData);
#else
        public override void ResetValue() { }
#endif
    }
}
