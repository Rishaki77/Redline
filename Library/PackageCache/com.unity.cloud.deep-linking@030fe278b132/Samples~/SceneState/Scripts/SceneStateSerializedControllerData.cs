using System;

namespace Unity.Cloud.DeepLinking.Samples.SceneState
{
    /// <summary>
    /// Serializable state bundled into a single dataset query argument, shared by the Scene State sample
    /// (<see cref="SerializedDataController"/>) and the Scene State editor window.
    /// </summary>
    [Serializable]
    public class SceneStateSerializedControllerData
    {
        /// <summary>
        /// Unique query key for query-argument handlers; must stay in sync with deep links.
        /// </summary>
        public const string HandlerUniqueName = "My controller";

        public bool ToggleValue { get; set; }

        public float SliderValue { get; set; }

        public int DropdownValue { get; set; }

        public string InputFieldValue { get; set; }

        public static SceneStateSerializedControllerData CreateDefaults() =>
            new SceneStateSerializedControllerData
            {
                ToggleValue = true,
                SliderValue = 0.5f,
                DropdownValue = 0,
                InputFieldValue = string.Empty
            };
    }
}
