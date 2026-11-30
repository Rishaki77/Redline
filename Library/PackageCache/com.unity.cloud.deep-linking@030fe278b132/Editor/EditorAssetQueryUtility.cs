using System;
using Unity.Cloud.DeepLinking;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Capture and apply the selected asset path for Hub / Editor deep links.
    /// </summary>
    internal static class EditorAssetQueryUtility
    {
        /// <summary>
        /// Default unique name for <see cref="QueryArgumentHandler{T}"/> registration.
        /// </summary>
        public const string HandlerUniqueName = "Editor asset path";

        /// <summary>
        /// Builds a <see cref="QueryArgumentHandler{T}"/> that serializes the selected asset path
        /// on share and opens the asset on consume (via <see cref="ApplyDeferred"/> unless
        /// <paramref name="onConsumed"/> overrides).
        /// </summary>
        /// <param name="onConsumed">Optional callback invoked with the asset path when a link is consumed;
        /// when <see langword="null"/>, <see cref="ApplyDeferred"/> is used.</param>
        /// <returns>A <see cref="QueryArgumentHandler{T}"/> registered with <see cref="HandlerUniqueName"/>.</returns>
        public static QueryArgumentHandler<string> CreateQueryArgumentHandler(
            Action<string> onConsumed = null)
        {
            return new QueryArgumentHandler<string>(
                HandlerUniqueName,
                Capture,
                data =>
                {
                    if (string.IsNullOrEmpty(data))
                        return;
                    if (onConsumed != null)
                        onConsumed(data);
                    else
                        ApplyDeferred(data);
                });
        }

        /// <summary>
        /// Returns the project-relative path of the currently selected asset,
        /// or <see cref="string.Empty"/> when nothing is selected.
        /// </summary>
        public static string Capture()
        {
            var guids = Selection.assetGUIDs;
            if (guids == null || guids.Length == 0)
                return string.Empty;

            return AssetDatabase.GUIDToAssetPath(guids[0]) ?? string.Empty;
        }

        /// <summary>
        /// Queues <see cref="Apply"/> on the next <see cref="EditorApplication.delayCall"/>
        /// so the Editor can finish loading.
        /// </summary>
        /// <param name="assetPath">Project-relative asset path to open; no-op when null or empty.</param>
        public static void ApplyDeferred(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            EditorApplication.delayCall += () => Apply(assetPath);
        }

        /// <summary>
        /// Loads the asset at <paramref name="assetPath"/>, selects it in the Project view,
        /// highlights it and opens it. For scenes this opens the scene; for scripts it opens the IDE.
        /// </summary>
        /// <param name="assetPath">Project-relative asset path (e.g. <c>Assets/Scenes/Main.unity</c>);
        /// no-op when null or empty.</param>
        public static void Apply(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (asset == null)
            {
                Debug.LogWarning($"Unity Deep Linking: asset not found at '{assetPath}'.");
                return;
            }

            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }
    }
}
