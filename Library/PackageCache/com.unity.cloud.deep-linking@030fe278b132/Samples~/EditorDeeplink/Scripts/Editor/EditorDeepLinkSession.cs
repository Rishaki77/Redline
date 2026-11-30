using System;
using Unity.Cloud.AppLinking.Runtime;
using Unity.Cloud.Common;
using Unity.Cloud.Common.Runtime;
using Unity.Cloud.DeepLinking.Editor;

namespace Unity.Cloud.DeepLinking.Samples.EditorDeeplink.Editor
{
    /// <summary>
    /// Shared <see cref="QueryArgumentsProcessor"/> and <see cref="EditorDeeplinkProvider"/> for the Editor Deeplink sample.
    /// Share, cloud link resolution, and <see cref="EditorDeeplinkHandler"/> use the same query-argument registration as the UI.
    /// </summary>
    static class EditorDeepLinkSession
    {
        static readonly object s_InitLock = new object();
        static bool s_QuerySessionInitialized;

        static QueryArgumentsProcessor s_QueryArgumentsProcessor;
        static QueryArgumentHandler<EditorToolSerializedControllerData> s_Handler;
        static QueryArgumentHandler<EditorSceneViewQueryState> s_SceneViewQueryHandler;
        static IEditorDeeplinkProvider s_EditorDeeplinkProvider;

        static Func<EditorToolSerializedControllerData> s_Getter;
        static Action<EditorToolSerializedControllerData> s_Setter;
        static EditorToolSerializedControllerData s_PendingData;

        static SampleEditorWindow s_BoundWindow;

        /// <summary>
        /// Ensures the shared <see cref="QueryArgumentsProcessor"/> exists and default query handlers are registered.
        /// Safe to call from <see cref="SampleEditorWindow.OnEnable"/> and before creating <see cref="EditorDeeplinkProvider"/>.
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

                s_Handler = new QueryArgumentHandler<EditorToolSerializedControllerData>(
                    EditorToolSerializedControllerData.HandlerUniqueName,
                    () => s_Getter != null ? s_Getter() : EditorToolSerializedControllerData.CreateDefaults(),
                    data =>
                    {
                        if (s_Setter != null)
                            s_Setter(data);
                        else
                            s_PendingData = data;
                    });
                s_QueryArgumentsProcessor.Register(s_Handler, DeepLinkResourceType.Project);

                s_SceneViewQueryHandler = EditorSceneViewQueryUtility.CreateQueryArgumentHandler();
                s_QueryArgumentsProcessor.Register(s_SceneViewQueryHandler, DeepLinkResourceType.Project);

                s_QuerySessionInitialized = true;
            }
        }

        internal static IEditorDeeplinkProvider GetOrCreateEditorDeeplinkProvider()
        {
            EnsureQuerySessionInitialized();

            if (s_EditorDeeplinkProvider != null)
                return s_EditorDeeplinkProvider;

            var httpClient = new UnityHttpClient();
            var serviceHttpClient = new ServiceHttpClient(httpClient, LinkSharingServiceAuthorizer.instance, UnityCloudPlayerSettings.Instance);
            var serviceHostResolver = ServiceHostResolverFactory.Create();
            s_EditorDeeplinkProvider = new EditorDeeplinkProvider(serviceHttpClient, serviceHostResolver, s_QueryArgumentsProcessor, s_QueryArgumentsProcessor);
            return s_EditorDeeplinkProvider;
        }

        internal static void Attach(
            SampleEditorWindow window,
            Func<EditorToolSerializedControllerData> getData,
            Action<EditorToolSerializedControllerData> setData)
        {
            if (window == null)
                throw new ArgumentNullException(nameof(window));
            if (getData == null)
                throw new ArgumentNullException(nameof(getData));
            if (setData == null)
                throw new ArgumentNullException(nameof(setData));

            s_BoundWindow = window;
            s_Getter = getData;
            s_Setter = data =>
            {
                setData(data);
                window.Repaint();
            };

            if (s_PendingData != null)
            {
                var pending = s_PendingData;
                s_PendingData = null;
                setData(pending);
            }
        }

        internal static void Detach(SampleEditorWindow window)
        {
            if (window == null || s_BoundWindow != window)
                return;

            s_BoundWindow = null;
            s_Getter = null;
            s_Setter = null;
        }
    }
}
