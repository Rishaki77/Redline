using UnityEditor;

namespace Unity.Cloud.DeepLinking.Samples.EditorDeeplink.Editor
{
    /// <summary>
    /// Creation (see <see cref="SampleEditorWindow"/>) and consumption of Scene State sample Hub / Editor deeplinks.
    /// The <c>DeeplinkHandlerAttribute</c> target lives in this sample Editor assembly with namespace segment <see cref="HandlerNamespace"/>.
    /// </summary>
    /// <remarks>
    /// This assembly is built when <c>UC_DEEPLINKING_EDITOR_UNITY_6000_0_OR_NEWER</c> is defined (Unity 6000.0+).
    /// The <c>[DeeplinkHandler]</c> attribute itself is further gated on <c>UC_DEEPLINKING_HAS_DEEPLINK_ATTRIBUTE</c>
    /// (Unity 6000.0.74f1+ LTS backport, or 6000.3+), matching the Deep Linking Editor package gate so importing the
    /// sample does not break compilation on Unity versions 6000.1.x / 6000.2.x that don't include the backport.
    /// </remarks>
    public static class EditorDeeplinkHandler
    {
        /// <summary>
        /// Segment in <c>https://link.unity.com/hub/editor/{namespace}/{token}</c> and <c>com.unity.editor://editor/{namespace}/{token}</c>.
        /// Aligns with this assembly root namespace so links are clearly tied to the sample.
        /// </summary>
        public const string HandlerNamespace = "Unity.Cloud.DeepLinking.Samples.EditorDeeplink.Editor";

#if UC_DEEPLINKING_HAS_DEEPLINK_ATTRIBUTE
        [DeeplinkHandler(HandlerNamespace)]
#endif
        public static void HandleDeepLink(System.Uri uri)
        {
            if (uri == null)
                return;
            RunAsync(uri);
        }

        static async void RunAsync(System.Uri uri)
        {
            try
            {
                await EditorDeepLinkSession.GetOrCreateEditorDeeplinkProvider().TryConsumeEditorDeeplinkAsync(uri);
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogError($"Scene State sample editor deeplink failed: {ex.Message}");
            }

            EditorApplication.delayCall += () =>
            {
                var w = EditorWindow.GetWindow<SampleEditorWindow>();
                w.Show();
                w.Focus();
            };
        }
    }
}
