using System;
using Unity.Cloud.DeepLinking;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Apply a Project Settings panel path on consume of a tokenized Editor deep link.
    /// </summary>
    /// <remarks>
    /// This handler is consume-side only. The producer for Settings deep links is the Unity Cloud
    /// dashboard, which sets the <see cref="HandlerUniqueName"/> query argument when creating a link
    /// via <c>POST /app-linking/v1/links</c>. The SDK does not produce Settings deep links from the
    /// Editor, so the share-side capture is a no-op and contributes nothing to outgoing
    /// <c>QueryArguments</c>.
    /// </remarks>
    internal static class EditorSettingsQueryUtility
    {
        /// <summary>
        /// Default unique name for <see cref="QueryArgumentHandler{T}"/> registration. Matches the
        /// query argument key used by the dashboard when creating Settings deep links
        /// (e.g. <c>Editor settings path = Project/Services/Diagnostics</c>).
        /// </summary>
        public const string HandlerUniqueName = "Editor settings path";

        /// <summary>
        /// Builds a <see cref="QueryArgumentHandler{T}"/> that opens the named Project Settings panel
        /// on consume (via <see cref="ApplyDeferred"/> unless <paramref name="onConsumed"/> overrides).
        /// Share-side capture is a no-op (this handler has no producer in the SDK).
        /// </summary>
        /// <param name="onConsumed">Optional callback invoked with the settings path when a link is
        /// consumed; when <see langword="null"/>, <see cref="ApplyDeferred"/> is used.</param>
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
        /// Share-side capture for the Settings handler. Always returns <see cref="string.Empty"/>
        /// because the SDK does not produce Settings deep links.
        /// </summary>
        public static string Capture() => string.Empty;

        /// <summary>
        /// Queues <see cref="Apply"/> on the next <see cref="EditorApplication.delayCall"/> so the
        /// Editor can finish loading before the Project Settings window is opened.
        /// </summary>
        /// <param name="settingsPath">Project Settings panel path (e.g. <c>Project/Services/Diagnostics</c>);
        /// no-op when null or empty.</param>
        public static void ApplyDeferred(string settingsPath)
        {
            if (string.IsNullOrEmpty(settingsPath))
                return;

            EditorApplication.delayCall += () => Apply(settingsPath);
        }

        /// <summary>
        /// The real settings-panel opener. Wrapped in a lambda because
        /// <see cref="SettingsService.OpenProjectSettings"/> returns an <c>EditorWindow</c> and so
        /// cannot bind directly to an <see cref="Action{T}"/>.
        /// </summary>
        static readonly Action<string> k_ProjectSettingsOpenerLambda =
            settingsPath => SettingsService.OpenProjectSettings(settingsPath);

        /// <summary>
        /// Seam for opening the Project Settings panel. Defaults to
        /// <see cref="SettingsService.OpenProjectSettings"/>; tests substitute it via
        /// <see cref="SetOpenProjectSettingsForTests"/> to avoid opening a real window.
        /// </summary>
        static Action<string> s_ProjectSettingsOpener = k_ProjectSettingsOpenerLambda;

        /// <summary>
        /// Test hook: overrides the settings-panel opener used by <see cref="Apply"/>. Passing
        /// <see langword="null"/> restores the real <see cref="SettingsService.OpenProjectSettings"/>.
        /// Tests must reset in teardown to avoid leaking the override across tests.
        /// </summary>
        internal static void SetOpenProjectSettingsForTests(Action<string> opener)
        {
            s_ProjectSettingsOpener = opener ?? k_ProjectSettingsOpenerLambda;
        }

        /// <summary>
        /// Opens the Project Settings window at the named panel via
        /// <see cref="SettingsService.OpenProjectSettings"/>.
        /// </summary>
        /// <param name="settingsPath">Project Settings panel path (e.g. <c>Project/Services/Diagnostics</c>);
        /// no-op when null or empty. A failure to open is logged as a warning but does not throw.</param>
        public static void Apply(string settingsPath)
        {
            if (string.IsNullOrEmpty(settingsPath))
                return;

            try
            {
                s_ProjectSettingsOpener(settingsPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning(
                    $"Unity Cloud Deep Linking: failed to open Project Settings panel at " +
                    $"'{settingsPath}'. Details: {ex.Message}");
            }
        }
    }
}
