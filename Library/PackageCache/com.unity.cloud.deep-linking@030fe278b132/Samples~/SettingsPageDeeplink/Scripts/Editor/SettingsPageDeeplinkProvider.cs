using System;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Samples.SettingsPageDeeplink.Editor
{
    /// <summary>
    /// Sample Project Settings page that demonstrates a "Share" button producing an Editor deep link
    /// which reopens this same page. Registered with Unity via <see cref="SettingsProviderAttribute"/>.
    /// </summary>
    class SettingsPageDeeplinkProvider : SettingsProvider
    {
        bool m_ShareInProgress;

        SettingsPageDeeplinkProvider()
            : base(SettingsPageDeeplinkSession.SettingsPath, SettingsScope.Project) { }

        [SettingsProvider]
        public static SettingsProvider Create()
        {
            return new SettingsPageDeeplinkProvider
            {
                keywords = new[] { "deep", "link", "deeplink", "share", "settings" }
            };
        }

        public override void OnGUI(string searchContext)
        {
            EditorGUILayout.HelpBox(
                "Toggle the value below, then click 'Share' to copy an Editor deep link to the " +
                "clipboard. Opening that link reopens this page and restores the toggle value the " +
                "link was created with.",
                MessageType.Info);

            EditorGUILayout.Space(8f);

            var current = SettingsPageDeeplinkSession.ExampleToggle;
            var updated = EditorGUILayout.Toggle("Example toggle", current);
            if (updated != current)
                SettingsPageDeeplinkSession.ExampleToggle = updated;

            EditorGUILayout.Space(8f);

            using (new EditorGUI.DisabledScope(m_ShareInProgress))
            {
                if (GUILayout.Button(m_ShareInProgress ? "Sharing…" : "Share",
                        GUILayout.Height(26f), GUILayout.Width(160f)))
                {
                    ShareAsync();
                }
            }
        }

        async void ShareAsync()
        {
            if (m_ShareInProgress)
                return;

            m_ShareInProgress = true;
            try
            {
                var uri = await SettingsPageDeeplinkSession.CreateLinkAsync();
                EditorGUIUtility.systemCopyBuffer = uri.AbsoluteUri;
                EditorUtility.DisplayDialog(
                    "Deep link copied",
                    $"Copied a deep link to this settings page:\n\n{uri.AbsoluteUri}",
                    "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("Share failed", ex.Message, "OK");
            }
            finally
            {
                m_ShareInProgress = false;
            }
        }
    }
}
