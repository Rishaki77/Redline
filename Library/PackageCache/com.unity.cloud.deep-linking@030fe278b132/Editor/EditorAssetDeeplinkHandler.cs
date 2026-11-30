using System;
using Unity.Cloud.AppLinking.Runtime;
using Unity.Cloud.Common;
using Unity.Cloud.Common.Runtime;
using Unity.Cloud.DeepLinking;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Handles incoming <c>com.unity.editor://editor/unity.cloud.deeplinking.editor/…</c> deep links,
    /// resolving tokenized links via the cloud API.
    /// </summary>
    internal static class EditorAssetDeeplinkHandler
    {
        /// <summary>
        /// Handler namespace registered with the Engine's <c>DeeplinkHandler</c> mechanism.
        /// Matches the <see cref="Unity.Cloud.DeepLinking.Editor"/> assembly root namespace.
        /// </summary>
        public const string HandlerNamespace = "Unity.Cloud.DeepLinking.Editor";

        static readonly object s_InitLock = new object();
        static bool s_QuerySessionInitialized;

        static QueryArgumentsProcessor s_QueryArgumentsProcessor;
        static IEditorDeeplinkProvider s_EditorDeeplinkProvider;

        /// <summary>
        /// Ensures the shared <see cref="QueryArgumentsProcessor"/> exists and default asset-editor query handlers are registered.
        /// Safe to call before creating <see cref="EditorDeeplinkProvider"/> (for example from <see cref="GetOrCreateEditorDeeplinkProvider"/>).
        /// </summary>
        internal static void EnsureQuerySessionInitialized()
        {
            if (s_QuerySessionInitialized)
                return;

            lock (s_InitLock)
            {
                if (s_QuerySessionInitialized)
                    return;

                s_QueryArgumentsProcessor = new QueryArgumentsProcessor();

                s_QueryArgumentsProcessor.Register(
                    EditorVcsQueryUtility.CreateQueryArgumentHandler(),
                    DeepLinkResourceType.Project);

                s_QueryArgumentsProcessor.Register(
                    EditorAssetQueryUtility.CreateQueryArgumentHandler(),
                    DeepLinkResourceType.Project);

                s_QueryArgumentsProcessor.Register(
                    EditorSceneViewQueryUtility.CreateQueryArgumentHandler(),
                    DeepLinkResourceType.Project);

                s_QueryArgumentsProcessor.Register(
                    EditorSettingsQueryUtility.CreateQueryArgumentHandler(),
                    DeepLinkResourceType.Project);

                s_QuerySessionInitialized = true;
            }
        }

        /// <summary>
        /// Returns the shared <see cref="IEditorDeeplinkProvider"/> used for both link creation and consumption.
        /// </summary>
        internal static IEditorDeeplinkProvider GetOrCreateEditorDeeplinkProvider()
        {
            EnsureQuerySessionInitialized();

            if (s_EditorDeeplinkProvider != null)
                return s_EditorDeeplinkProvider;

            var httpClient = new UnityHttpClient();
            var serviceHttpClient = new ServiceHttpClient(
                httpClient,
                LinkSharingServiceAuthorizer.instance,
                UnityCloudPlayerSettings.Instance);
            var serviceHostResolver = ServiceHostResolverFactory.Create();

            s_EditorDeeplinkProvider = new EditorDeeplinkProvider(
                serviceHttpClient,
                serviceHostResolver,
                s_QueryArgumentsProcessor,
                s_QueryArgumentsProcessor);

            return s_EditorDeeplinkProvider;
        }

        /// <summary>
        /// Entry point called by the Engine when a <c>com.unity.editor://editor/unity.cloud.deeplinking.editor/…</c>
        /// URI is received from Unity Hub.
        /// </summary>
        /// <param name="uri">The full deep link URI.</param>
#if UC_DEEPLINKING_HAS_DEEPLINK_ATTRIBUTE
        [DeeplinkHandler(HandlerNamespace)]
#endif
        public static void HandleDeepLink(Uri uri)
        {
            if (uri == null)
                return;

            if (EditorDeeplinkProvider.TryGetTokenIdFromEditorDeeplink(uri, out _))
            {
                RunTokenFlowAsync(uri);
            }
            else
            {
                Debug.LogWarning($"Unity Deep Linking: unrecognized deep link format: {uri.AbsoluteUri}");
            }
        }

        static async void RunTokenFlowAsync(Uri uri)
        {
            try
            {
                var result = await GetOrCreateEditorDeeplinkProvider().TryConsumeEditorDeeplinkAsync(uri);

                if (result == null)
                    Debug.LogWarning("Unity Deep Linking: TryConsumeEditorDeeplinkAsync returned null.");
                else
                    Debug.Log($"Unity Deep Linking: consumed link — ResourceType={result.ResourceType}, QueryArguments={result.QueryArguments}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Unity Deep Linking: failed to consume tokenized deep link: {ex.Message}");
            }
        }
    }
}
