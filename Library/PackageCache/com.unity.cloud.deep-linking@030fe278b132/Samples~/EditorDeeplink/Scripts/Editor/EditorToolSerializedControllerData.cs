using System;

namespace Unity.Cloud.DeepLinking.Samples.EditorDeeplink.Editor
{
    /// <summary>
    /// Serializable state bundled into a single dataset query argument.
    /// </summary>
    [Serializable]
    public class EditorToolSerializedControllerData
    {
        /// <summary>
        /// Unique query key for query-argument handlers.
        /// </summary>
        public const string HandlerUniqueName = "My Editor Tool Controller";

        public bool ToggleValue { get; set; }

        public float SliderValue { get; set; }

        public int DropdownValue { get; set; }

        public string InputFieldValue { get; set; }

        public static EditorToolSerializedControllerData CreateDefaults() =>
            new EditorToolSerializedControllerData
            {
                ToggleValue = true,
                SliderValue = 0.5f,
                DropdownValue = 0,
                InputFieldValue = string.Empty
            };
    }
}
