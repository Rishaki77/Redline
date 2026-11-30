using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Cloud.AppLinking.Runtime;
using Unity.Cloud.Common;
using Unity.Cloud.Common.Runtime;
using Unity.Cloud.DeepLinking;
using Unity.Cloud.DeepLinking.Editor;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Samples.SettingsPageDeeplink.Editor
{
    /// <summary>
    /// Self-contained deep-link session for the Settings Page sample. It owns its own
    /// <see cref="QueryArgumentsProcessor"/> and <see cref="EditorDeeplinkProvider"/> and registers a
    /// single string handler that carries the settings-page path (using the same "Editor settings
    /// path" key the Unity Cloud dashboard uses).
    /// </summary>
    /// <remarks>
    /// This sample builds its own session rather than reusing the package's internal shared handler,
    /// so it depends only on the public deep-linking API. Because the sample has exactly one page with
    /// a fixed path, the producer side is a constant getter — no attach/detach bookkeeping is needed.
    /// </remarks>
    static class SettingsPageDeeplinkSession
    {
        /// <summary>Project Settings panel path this sample page registers at and links to.</summary>
        public const string SettingsPath = "Project/Deep Linking Samples/Settings Page";

        /// <summary>Namespace segment for this sample's Editor deep links (routes consume back here).</summary>
        public const string HandlerNamespace = "Unity.Cloud.DeepLinking.Samples.SettingsPageDeeplink.Editor";

        /// <summary>Query-argument key. Matches the dashboard's Settings deep-link contract.</summary>
        public const string SettingsPathHandlerName = "Editor settings path";

        /// <summary>Query-argument key for the sample's example boolean value.</summary>
        public const string ExampleToggleHandlerName = "Settings page example toggle";

        const string k_ExampleTogglePrefKey =
            "UnityCloud.DeepLinking.Samples.SettingsPage.ExampleToggle";

        /// <summary>
        /// Example page value carried by the deep link. Persisted in <see cref="EditorPrefs"/> so a
        /// restored value survives domain reloads and is visible when the page reopens on consume.
        /// </summary>
        internal static bool ExampleToggle
        {
            get => EditorPrefs.GetBool(k_ExampleTogglePrefKey, false);
            set => EditorPrefs.SetBool(k_ExampleTogglePrefKey, value);
        }

        static readonly object s_InitLock = new object();
        static bool s_Initialized;

        static QueryArgumentsProcessor s_Processor;
        static IEditorDeeplinkProvider s_Provider;

        internal static IEditorDeeplinkProvider GetOrCreateProvider()
        {
            EnsureInitialized();
            return s_Provider;
        }

        static void EnsureInitialized()
        {
            if (s_Initialized)
                return;

            lock (s_InitLock)
            {
                if (s_Initialized)
                    return;

                s_Processor = new QueryArgumentsProcessor();

                // Carries which page to open.
                s_Processor.Register(
                    new QueryArgumentHandler<string>(
                        SettingsPathHandlerName,
                        // Producer: this sample has one page, so it always shares its own path.
                        () => SettingsPath,
                        // Consumer: open the named page once the Editor is idle.
                        ApplyDeferred),
                    DeepLinkResourceType.Project);

                // Carries the example boolean value.
                s_Processor.Register(
                    new QueryArgumentHandler<bool>(
                        ExampleToggleHandlerName,
                        // Producer: capture the current value when the link is created.
                        () => ExampleToggle,
                        // Consumer: restore the value when the link is consumed.
                        value => ExampleToggle = value),
                    DeepLinkResourceType.Project);

                var httpClient = new UnityHttpClient();
                var serviceHttpClient = new ServiceHttpClient(
                    httpClient, LinkSharingServiceAuthorizer.instance, UnityCloudPlayerSettings.Instance);
                var hostResolver = ServiceHostResolverFactory.Create();

                s_Provider = new EditorDeeplinkProvider(serviceHttpClient, hostResolver, s_Processor, s_Processor);
                s_Initialized = true;
            }
        }

        /// <summary>Creates a sharable Editor deep link that reopens <see cref="SettingsPath"/>.</summary>
        internal static async Task<Uri> CreateLinkAsync()
        {
            var provider = GetOrCreateProvider();

            ProjectDescriptor? project = null;
            if (provider.TryCreateProjectDescriptorFromLinkedCloudProject(out var descriptor))
                project = descriptor;

            return await provider.CreateEditorDeeplinkAsync(
                HandlerNamespace,
                project,
                new List<string> { SettingsPathHandlerName, ExampleToggleHandlerName });
        }

        static void ApplyDeferred(string settingsPath)
        {
            if (string.IsNullOrEmpty(settingsPath))
                return;

            EditorApplication.delayCall += () => SettingsService.OpenProjectSettings(settingsPath);
        }

        /// <summary>Consume entry point for Editor deep links produced by this sample.</summary>
#if UC_DEEPLINKING_HAS_DEEPLINK_ATTRIBUTE
        [DeeplinkHandler(HandlerNamespace)]
#endif
        public static void HandleDeepLink(Uri uri)
        {
            if (uri == null)
                return;

            ConsumeAsync(uri);
        }

        static async void ConsumeAsync(Uri uri)
        {
            try
            {
                await GetOrCreateProvider().TryConsumeEditorDeeplinkAsync(uri);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Settings Page sample: failed to consume deep link. Details: {ex.Message}");
            }
        }
    }
}
