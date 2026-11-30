using System;
using System.Collections.Generic;
using Unity.Cloud.AppLinking;
using Unity.Cloud.Common;
using Unity.Cloud.Common.Runtime;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Editor
{
    // TODO: Menu structure and position pending Product team approval.
    // Current layout: Assets > Copy Link > to Editor / to Web.
    static class CopyLinkMenuItems
    {
        static IWebAppUrlComposer s_WebAppUrlComposer;

        // The query-argument handlers an asset Copy Link should carry. Passed explicitly to
        // CreateEditorDeeplinkAsync so these links are isolated from other handlers registered on the
        // shared session (for example "Editor settings path"), regardless of what those produce.
        static readonly List<string> s_AssetLinkQueryArgumentNames = new List<string>
        {
            EditorVcsQueryState.HandlerUniqueName,
            EditorAssetQueryUtility.HandlerUniqueName,
            EditorSceneViewQueryState.HandlerUniqueName,
        };

        // ── Validation ───────────────────────────────────────────────────

        static bool HasAssetSelected()
        {
            return Selection.assetGUIDs != null && Selection.assetGUIDs.Length > 0;
        }

        static bool IsEditorLinkEnabled()
        {
            // Hot check: cloud project can be connected/disconnected at any time.
            return !string.IsNullOrEmpty(CloudProjectSettings.projectId);
        }

        static bool IsWebLinkEnabled()
        {
            // Cached check: VCS detection only re-runs on domain reload.
            if (EditorVcsQueryUtility.Detect() == null)
                return false;

            // Hot check: cloud project can be connected/disconnected at any time.
            return !string.IsNullOrEmpty(CloudProjectSettings.projectId);
        }

        // ── Copy Link to Editor ──────────────────────────────────────────

        [MenuItem("Assets/Copy Link/to Editor", true)]
        static bool ValidateCopyLinkToEditor()
        {
            return HasAssetSelected() && IsEditorLinkEnabled();
        }

        [MenuItem("Assets/Copy Link/to Editor", false, 24)]
        static void CopyLinkToEditor()
        {
            CopyLinkToEditorAsync();
        }

        static async void CopyLinkToEditorAsync()
        {
            try
            {
                if (EditorVcsQueryUtility.HasEmbeddedHttpCredentials(EditorVcsQueryUtility.Detect()))
                {
                    LogEmbeddedCredentialsRefusal();
                    return;
                }

                var provider = EditorAssetDeeplinkHandler.GetOrCreateEditorDeeplinkProvider();
                ProjectDescriptor? project = null;
                if (provider.TryCreateProjectDescriptorFromLinkedCloudProject(out var descriptor))
                    project = descriptor;

                var editorDeeplink = await provider.CreateEditorDeeplinkAsync(
                    EditorAssetDeeplinkHandler.HandlerNamespace,
                    project,
                    s_AssetLinkQueryArgumentNames);

                var link = editorDeeplink.AbsoluteUri;
                EditorGUIUtility.systemCopyBuffer = link;
                Debug.Log($"Unity Deep Linking: Editor link copied to clipboard: {link}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Unity Deep Linking: failed to create Editor link. " +
                    $"Check that you have access to the linked Unity Cloud organization. Details: {ex.Message}");
            }
        }

        // ── Copy Link to Web ─────────────────────────────────────────────

        [MenuItem("Assets/Copy Link/to Web", true)]
        static bool ValidateCopyLinkToWeb()
        {
            return HasAssetSelected() && IsWebLinkEnabled();
        }

        [MenuItem("Assets/Copy Link/to Web", false, 25)]
        static void CopyLinkToWeb()
        {
            CopyLinkToWebAsync();
        }

        static async void CopyLinkToWebAsync()
        {
            try
            {
                if (EditorVcsQueryUtility.HasEmbeddedHttpCredentials(EditorVcsQueryUtility.Detect()))
                {
                    LogEmbeddedCredentialsRefusal();
                    return;
                }

                var editorDeeplinkProvider = EditorAssetDeeplinkHandler.GetOrCreateEditorDeeplinkProvider();
                if (!editorDeeplinkProvider.TryCreateProjectDescriptorFromLinkedCloudProject(out var descriptor))
                {
                    Debug.LogWarning("Unity Deep Linking: project is not linked to Unity Cloud.");
                    return;
                }

                var editorDeeplink = await editorDeeplinkProvider.CreateEditorDeeplinkAsync(
                    EditorAssetDeeplinkHandler.HandlerNamespace,
                    descriptor,
                    s_AssetLinkQueryArgumentNames);

                var token = ExtractTokenFromUri(editorDeeplink);
                if (string.IsNullOrEmpty(token))
                {
                    Debug.LogWarning("Unity Deep Linking: failed to extract token from created link.");
                    return;
                }

                var pathAndQuery = $"/unity-pipeline/project-assets-link/{token}";

                var composer = GetOrCreateWebAppUrlComposer();
                var link = await composer.ComposeUrlAsync(WebAppNames.AssetManager, pathAndQuery);

                EditorGUIUtility.systemCopyBuffer = link;
                Debug.Log($"Unity Deep Linking: Web link copied to clipboard: {link}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Unity Deep Linking: failed to create Web link. " +
                    $"Check that you have access to the linked Unity Cloud organization. Details: {ex.Message}");
            }
        }

        static IWebAppUrlComposer GetOrCreateWebAppUrlComposer()
        {
            if (s_WebAppUrlComposer != null)
                return s_WebAppUrlComposer;

            var httpClient = new UnityHttpClient();
            var serviceHostResolver = ServiceHostResolverFactory.Create();
            s_WebAppUrlComposer = new WebAppUrlComposer(serviceHostResolver, httpClient);
            return s_WebAppUrlComposer;
        }

        /// <summary>
        /// Logs the actionable error shown when a "Copy Link" menu refuses to create the link
        /// because the active Git remote URL embeds HTTP credentials.
        /// </summary>
        static void LogEmbeddedCredentialsRefusal()
        {
            Debug.LogError(
                "Unity Deep Linking: cannot create deep link because your Git remote URL " +
                "contains embedded credentials (username and/or token). Sharing this link would " +
                "expose those credentials to anyone the link is shared with. Edit your repository's " +
                ".git/config to remove the credentials from the remote URL — switch to SSH " +
                "(`git remote set-url origin git@host:owner/repo.git`) or rely on a Git credential " +
                "helper (`git config --global credential.helper osxkeychain` on macOS, equivalent on " +
                "other platforms) — then try again.");
        }

        /// <summary>
        /// Extracts the link token (last path segment) from an Editor deeplink
        /// returned by <see cref="EditorDeeplinkProvider.CreateEditorDeeplinkAsync"/>.
        /// </summary>
        internal static string ExtractTokenFromUri(Uri uri)
        {
            if (uri == null || string.IsNullOrEmpty(uri.AbsolutePath))
                return null;

            var segments = uri.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            return segments.Length > 0 ? segments[segments.Length - 1] : null;
        }
    }
}
