using System;
using System.Collections.Generic;
using Unity.Cloud.Common;
using Unity.Cloud.DeepLinking.Editor;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Samples.EditorDeeplink.Editor
{
    /// <summary>
    /// A sample Editor Window to demonstrate Editor Deeplink capabilities of the Unity.Cloud.DeepLinking.Editor namespace.
    /// </summary>
    public class SampleEditorWindow : EditorWindow
    {
        static readonly string[] s_DropdownOptions = { "Light", "Medium", "Heavy" };

        bool m_ToggleValue = true;
        float m_SliderValue = 0.5f;
        int m_DropdownIndex;
        string m_TextValue = string.Empty;

        string m_ActivateFromUrlText = string.Empty;

        bool m_IncludeSceneView;
        bool m_TargetCloudConnectedProject;

        bool m_ShareInProgress;

        [MenuItem("Samples/Unity Deep Linking/Editor Deeplink Sample")]
        static void Open()
        {
            var window = GetWindow<SampleEditorWindow>();
            window.titleContent = new GUIContent("Editor Deeplink Sample");
            window.Show();
        }

        void OnEnable()
        {
            EditorDeepLinkSession.EnsureQuerySessionInitialized();
            ApplyDefaults();
            EditorDeepLinkSession.Attach(this, BuildDataFromFields, ApplyDataToFields);
        }

        void OnDisable()
        {
            EditorDeepLinkSession.Detach(this);
        }

        EditorToolSerializedControllerData BuildDataFromFields()
        {
            return new EditorToolSerializedControllerData
            {
                ToggleValue = m_ToggleValue,
                SliderValue = m_SliderValue,
                DropdownValue = Mathf.Clamp(m_DropdownIndex, 0, s_DropdownOptions.Length - 1),
                InputFieldValue = m_TextValue ?? string.Empty
            };
        }

        void ApplyDataToFields(EditorToolSerializedControllerData data)
        {
            if (data == null)
            {
                ApplyDefaults();
                return;
            }

            m_ToggleValue = data.ToggleValue;
            m_SliderValue = data.SliderValue;
            m_DropdownIndex = Mathf.Clamp(data.DropdownValue, 0, s_DropdownOptions.Length - 1);
            m_TextValue = data.InputFieldValue ?? string.Empty;
        }

        void ApplyDefaults()
        {
            ApplyDataToFields(EditorToolSerializedControllerData.CreateDefaults());
        }

        void OnGUI()
        {
            const float borderPadH = 10f;
            const float borderPadV = 8f;

            using (new EditorGUILayout.VerticalScope(GUI.skin.box, GUILayout.ExpandWidth(true)))
            {
                EditorGUILayout.Space(borderPadV);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(borderPadH);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        DrawWindowBody();
                    }

                    GUILayout.Space(borderPadH);
                }

                EditorGUILayout.Space(borderPadV);
            }
        }

        void DrawWindowBody()
        {
            EditorGUILayout.LabelField("Editor Deeplink Sample", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Click 'Share' to capture the state of the Editor Tool Configuration and generate an Editor Deeplink. " +
                "Click 'Restore to default' to reset the configuration. " +
                "Check 'Include Editor Scene View' option to add the Editor Scene view state in the Editor Deeplink. " +
                "Check 'Add linked cloud project' option to include the current linked cloud project id in the URL.",
                MessageType.Info);

            EditorGUILayout.Space(12f);

            EditorGUILayout.LabelField("My Editor Tool Configuration", EditorStyles.boldLabel);

            m_ToggleValue = EditorGUILayout.Toggle("Ready for action", m_ToggleValue);
            m_SliderValue = EditorGUILayout.Slider("Intensity Level", m_SliderValue, 0f, 1f);
            m_DropdownIndex = EditorGUILayout.Popup("Estimated Effort", m_DropdownIndex, s_DropdownOptions);
            m_TextValue = EditorGUILayout.TextField("Additional Note", m_TextValue);

            EditorGUILayout.Space(12f);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(m_ShareInProgress))
                {
                    if (GUILayout.Button(m_ShareInProgress ? "Sharing…" : "Share", GUILayout.Height(28f)))
                    {
                        ShareEditorDeepLinkAsync();
                    }

                    if (GUILayout.Button("Restore to default", GUILayout.Height(28f)))
                    {
                        ApplyDefaults();
                    }
                }
            }

            m_IncludeSceneView = EditorGUILayout.Toggle(
                new GUIContent(
                    "Include Editor Scene View",
                    "When enabled, inject the Editor Scene view information to the Editor Deeplink. The Editor Scene View information includes active scene path, viewport focus, camera fields, etc."),
                m_IncludeSceneView,
                GUILayout.ExpandWidth(false));

            var hasLinkedCloudProject =
                EditorDeepLinkSession.GetOrCreateEditorDeeplinkProvider().TryCreateProjectDescriptorFromLinkedCloudProject(out _);
            if (!hasLinkedCloudProject)
                m_TargetCloudConnectedProject = false;

            using (new EditorGUI.DisabledScope(!hasLinkedCloudProject))
            {
                m_TargetCloudConnectedProject = EditorGUILayout.Toggle(
                    new GUIContent(
                        "Add linked cloud project",
                        "When enabled, the generated Editor Deeplink will include the /project/{cloudProjectId}/ segments to the URL."),
                    m_TargetCloudConnectedProject);
            }

            DrawSectionSeparator();

            EditorGUILayout.LabelField("Activate from URL", EditorStyles.boldLabel);
            m_ActivateFromUrlText = EditorGUILayout.TextField("URL", m_ActivateFromUrlText);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Activate from URL", GUILayout.Height(22f)))
                {
                    OnActivateFromUrlClicked();
                }
            }
        }

        static void DrawSectionSeparator()
        {
            EditorGUILayout.Space(10f);
            var line = EditorGUILayout.GetControlRect(false, 1f, GUILayout.ExpandWidth(true));
            var c = EditorGUIUtility.isProSkin
                ? new Color(1f, 1f, 1f, 0.12f)
                : new Color(0f, 0f, 0f, 0.12f);
            EditorGUI.DrawRect(line, c);
            EditorGUILayout.Space(10f);
        }

        void OnActivateFromUrlClicked()
        {
            var cleanUrl = m_ActivateFromUrlText?.Trim();
            if (string.IsNullOrEmpty(cleanUrl))
            {
                EditorUtility.DisplayDialog("Activate from URL", "URL is empty.", "OK");
                return;
            }

            Application.OpenURL(cleanUrl);
        }

        async void ShareEditorDeepLinkAsync()
        {
            if (m_ShareInProgress)
                return;

            m_ShareInProgress = true;
            Repaint();

            try
            {
                var includeNames = new List<string> { EditorToolSerializedControllerData.HandlerUniqueName };
                if (m_IncludeSceneView)
                    includeNames.Add(EditorSceneViewQueryState.HandlerUniqueName);

                var editorDeeplinkProvider = EditorDeepLinkSession.GetOrCreateEditorDeeplinkProvider();
                ProjectDescriptor? shareProject = null;
                if (m_TargetCloudConnectedProject &&
                    editorDeeplinkProvider.TryCreateProjectDescriptorFromLinkedCloudProject(out var linkedDescriptor))
                {
                    shareProject = linkedDescriptor;
                }

                var editorDeeplink = await editorDeeplinkProvider.CreateEditorDeeplinkAsync(
                    EditorDeeplinkHandler.HandlerNamespace,
                    shareProject,
                    includeNames);

                EditorGUIUtility.systemCopyBuffer = editorDeeplink.AbsoluteUri;
                var shareMessage = m_TargetCloudConnectedProject
                    ? "Copied Editor Deeplink with cloud project id to the clipboard."
                    : "Copied Editor Deeplink to the clipboard.";
                EditorUtility.DisplayDialog(
                    "URL Copied to Clipboard",
                    shareMessage,
                    "OK");
            }
            catch (System.Exception ex)
            {
                EditorUtility.DisplayDialog("Shared link creation failed", ex.Message, "OK");
            }
            finally
            {
                m_ShareInProgress = false;
                Repaint();
            }
        }
    }
}
