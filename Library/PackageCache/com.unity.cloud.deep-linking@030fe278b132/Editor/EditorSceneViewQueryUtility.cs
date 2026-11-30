using System;
using System.IO;
using Unity.Cloud.DeepLinking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Capture and apply <see cref="EditorSceneViewQueryState"/> for Hub / Editor deep links (viewport-center focus, camera, scene path).
    /// </summary>
    public static class EditorSceneViewQueryUtility
    {
        const float k_MaxRaycastDistance = 1e6f;

        /// <summary>
        /// Builds a <see cref="QueryArgumentHandler{T}"/> that serializes Scene view state on share and applies it on consume (via <see cref="ApplyDeferred"/> unless <paramref name="onConsumed"/> overrides).
        /// </summary>
        /// <param name="onConsumed">Optional callback invoked with deserialized state when a link is consumed; when <see langword="null"/>, <see cref="ApplyDeferred"/> is used.</param>
        /// <returns>A <see cref="QueryArgumentHandler{EditorSceneViewQueryState}"/> registered with <see cref="EditorSceneViewQueryState.HandlerUniqueName"/>.</returns>
        public static QueryArgumentHandler<EditorSceneViewQueryState> CreateQueryArgumentHandler(
            Action<EditorSceneViewQueryState> onConsumed = null)
        {
            return new QueryArgumentHandler<EditorSceneViewQueryState>(
                EditorSceneViewQueryState.HandlerUniqueName,
                Capture,
                data =>
                {
                    if (data == null)
                        return;
                    if (onConsumed != null)
                        onConsumed(data);
                    else
                        ApplyDeferred(data);
                });
        }

        /// <summary>
        /// Reads the active scene path and <see cref="SceneView.lastActiveSceneView"/> (if any) into a new query state.
        /// </summary>
        /// <returns>A new <see cref="EditorSceneViewQueryState"/>; when no Scene view is active, fields match <see cref="EditorSceneViewQueryState.CreateEmpty"/> except for <see cref="EditorSceneViewQueryState.ScenePath"/>.</returns>
        internal static EditorSceneViewQueryState Capture()
        {
            var data = EditorSceneViewQueryState.CreateEmpty();
            var scene = EditorSceneManager.GetActiveScene();
            data.ScenePath = scene.path ?? string.Empty;

            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null || sceneView.camera == null)
                return data;

            var ray = sceneView.camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            var focus = ResolveFocusWorldPoint(ray, sceneView.pivot);
            data.FocusX = focus.x;
            data.FocusY = focus.y;
            data.FocusZ = focus.z;

            var rot = sceneView.rotation;
            data.RotationX = rot.x;
            data.RotationY = rot.y;
            data.RotationZ = rot.z;
            data.RotationW = rot.w;

            data.Size = sceneView.size;
            data.Orthographic = sceneView.orthographic;
            data.In2DMode = sceneView.in2DMode;
            data.FocusPolicyVersion = EditorSceneViewQueryState.CurrentFocusPolicyVersion;
            return data;
        }

        static Vector3 ResolveFocusWorldPoint(Ray ray, Vector3 pivotFallback)
        {
            if (Physics.Raycast(ray, out var hit, k_MaxRaycastDistance))
                return hit.point;

            var dir = ray.direction;
            if (dir.sqrMagnitude < 1e-8f)
                return pivotFallback;

            dir.Normalize();
            var t = Vector3.Dot(pivotFallback - ray.origin, dir);
            if (t < 0f)
                t = 0f;
            return ray.origin + dir * t;
        }

        /// <summary>
        /// Queues <see cref="Apply"/> on the next <see cref="EditorApplication.delayCall"/> so the Editor can finish loading.
        /// </summary>
        /// <param name="data">Captured scene and Scene view state to apply; no-op when <see langword="null"/>.</param>
        internal static void ApplyDeferred(EditorSceneViewQueryState data)
        {
            if (data == null)
                return;

            EditorApplication.delayCall += () => Apply(data);
        }

        /// <summary>
        /// Opens the scene when <see cref="EditorSceneViewQueryState.ScenePath"/> is set and differs from the active scene, then restores the Scene view.
        /// </summary>
        /// <param name="data">Scene path and Scene view camera state to restore; no-op when <see langword="null"/>.</param>
        internal static void Apply(EditorSceneViewQueryState data)
        {
            if (data == null)
                return;

            if (!string.IsNullOrEmpty(data.ScenePath))
            {
                var active = EditorSceneManager.GetActiveScene();
                if (active.path != data.ScenePath)
                {
                    var projectRoot = Path.GetDirectoryName(Application.dataPath);
                    var fullPath = Path.GetFullPath(Path.Combine(projectRoot ?? string.Empty, data.ScenePath));
                    if (File.Exists(fullPath))
                    {
                        try
                        {
                            EditorSceneManager.OpenScene(data.ScenePath, OpenSceneMode.Single);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"Unity Deep Linking: could not open scene '{data.ScenePath}': {ex.Message}");
                        }
                    }
                }
            }

            var sceneView = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            if (sceneView == null)
                return;

            sceneView.in2DMode = data.In2DMode;

            var focus = new Vector3(data.FocusX, data.FocusY, data.FocusZ);
            var rotation = new Quaternion(data.RotationX, data.RotationY, data.RotationZ, data.RotationW);
            if (rotation.x == 0f && rotation.y == 0f && rotation.z == 0f && rotation.w == 0f)
                rotation = Quaternion.identity;
            else
                rotation.Normalize();

            sceneView.LookAt(focus, rotation, data.Size, data.Orthographic, true);
            sceneView.Repaint();
        }
    }
}
