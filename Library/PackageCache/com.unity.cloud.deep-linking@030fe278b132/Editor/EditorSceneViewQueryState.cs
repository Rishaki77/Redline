using System;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Editor deep-link query payload for Scene view: active scene asset path, viewport-center world focus (normalized 0.5,0.5 ray),
    /// and Scene view camera fields. Use with <see cref="EditorSceneViewQueryUtility"/> and a
    /// <see cref="QueryArgumentHandler{T}"/> on your <see cref="IQueryArgumentsProcessor"/>.
    /// </summary>
    [Serializable]
    public class EditorSceneViewQueryState
    {
        /// <summary>
        /// Default <see cref="QueryArgumentHandler{T}.UniqueName"/> for serialization in query strings.
        /// </summary>
        public const string HandlerUniqueName = "Editor scene view state";

        /// <summary>
        /// Version of the focus rule: <c>1</c> = center viewport ray, Physics raycast then pivot projection fallback.
        /// </summary>
        internal const int CurrentFocusPolicyVersion = 1;

        /// <summary>
        /// Project-relative path of the scene asset to open in the Editor (for example under <c>Assets/</c>), matching <see cref="UnityEngine.SceneManagement.Scene.path"/>.
        /// When applied, the scene is opened with <c>EditorSceneManager.OpenScene</c> if it differs from the active scene.
        /// </summary>
        public string ScenePath { get; set; }

        /// <summary>
        /// World-space X component of the Scene view framing point (viewport center), passed as the pivot to <see cref="UnityEditor.SceneView.LookAt(UnityEngine.Vector3,UnityEngine.Quaternion,float,bool,bool)"/>.
        /// </summary>
        public float FocusX { get; set; }

        /// <summary>
        /// World-space Y component of the Scene view framing point (viewport center), passed as the pivot to <see cref="UnityEditor.SceneView.LookAt(UnityEngine.Vector3,UnityEngine.Quaternion,float,bool,bool)"/>.
        /// </summary>
        public float FocusY { get; set; }

        /// <summary>
        /// World-space Z component of the Scene view framing point (viewport center), passed as the pivot to <see cref="UnityEditor.SceneView.LookAt(UnityEngine.Vector3,UnityEngine.Quaternion,float,bool,bool)"/>.
        /// </summary>
        public float FocusZ { get; set; }

        /// <summary>
        /// X component of the Scene view camera rotation quaternion; corresponds to <see cref="UnityEditor.SceneView.rotation"/>.
        /// </summary>
        public float RotationX { get; set; }

        /// <summary>
        /// Y component of the Scene view camera rotation quaternion; corresponds to <see cref="UnityEditor.SceneView.rotation"/>.
        /// </summary>
        public float RotationY { get; set; }

        /// <summary>
        /// Z component of the Scene view camera rotation quaternion; corresponds to <see cref="UnityEditor.SceneView.rotation"/>.
        /// </summary>
        public float RotationZ { get; set; }

        /// <summary>
        /// W component of the Scene view camera rotation quaternion; corresponds to <see cref="UnityEditor.SceneView.rotation"/>.
        /// </summary>
        public float RotationW { get; set; }

        /// <summary>
        /// Scene view camera size: orthographic size when <see cref="Orthographic"/> is <see langword="true"/>, otherwise the perspective camera distance from the pivot; matches <see cref="UnityEditor.SceneView.size"/>.
        /// </summary>
        public float Size { get; set; }

        /// <summary>
        /// Whether the Scene view uses an orthographic projection; matches <see cref="UnityEditor.SceneView.orthographic"/>.
        /// </summary>
        public bool Orthographic { get; set; }

        /// <summary>
        /// Whether the Scene view is in 2D mode; matches <see cref="UnityEditor.SceneView.in2DMode"/>.
        /// </summary>
        public bool In2DMode { get; set; }

        /// <summary>
        /// Version of how <see cref="FocusX"/>, <see cref="FocusY"/>, and <see cref="FocusZ"/> were derived (see <see cref="CurrentFocusPolicyVersion"/>). Lets consumers interpret older links if the viewport-center focus rule changes.
        /// </summary>
        public int FocusPolicyVersion { get; set; } = CurrentFocusPolicyVersion;

        /// <summary>
        /// Empty path, identity rotation, default size; used when no Scene view is available at capture time.
        /// </summary>
        /// <returns>A new instance with default scene path and camera fields.</returns>
        internal static EditorSceneViewQueryState CreateEmpty() =>
            new EditorSceneViewQueryState
            {
                ScenePath = string.Empty,
                RotationW = 1f,
                Size = 10f,
                Orthographic = false,
                In2DMode = false,
                FocusPolicyVersion = CurrentFocusPolicyVersion
            };
    }
}
