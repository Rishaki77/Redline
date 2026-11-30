# Use case: Share and restore Editor state with Editor Deep links

This use case walks through the **Editor Deeplink** sample: encoding Editor window state into a shareable link, distributing it to a collaborator, and restoring that state in their Editor automatically when the link is opened.

For background on `EditorDeeplinkProvider`, URL formats, and `DeeplinkHandlerAttribute`, refer to [Editor deep linking](editor-deeplinking.md).

## Before you start

Complete the following:

* Install the **Unity Deep Linking** package. Refer to [Installation](installation.md).
* Use Unity **6.3** or newer to enable the `DeeplinkHandlerAttribute` required to receive incoming Editor Deeplinks.
* Link your Unity project to a Unity Cloud project if you want links to be scoped to a specific project.

## Import the sample

1. In the Unity Editor menu bar, select **Window** > **Package Manager**.
2. Select **Unity Deep Linking** from the package list.
3. Expand the **Samples** section and select **Import** next to **Editor Deeplink**.
   The imported assets appear under `Assets/Samples/Unity Deep Linking/<package-version>/EditorDeeplink/`.

## Open the sample window

In the Unity Editor menu bar, select **Window** > **Unity Deep Linking** > **Editor Deeplink Sample**.

## How do I...?

### Share Editor state as a deep link

To encode the current window state into a shareable link and copy it to the clipboard:

1. Open the **Editor Deeplink Sample** window.
2. Set the controls (toggle, slider, and custom text) to the state you want to share.
3. Optionally enable **Include Editor Scene View** to also encode the Scene view camera position and active scene path.
4. Optionally enable **Add linked cloud project** to scope the link to the current Unity Cloud project. Recipients must have the same project linked in their Editor to consume the link.
5. Select **Share**.
6. When the dialog confirms success, the `https://link.unity.com/hub/…` URL is on your clipboard. Send it to a collaborator or paste it into the **URL** field under **Activate from URL** to test it locally.

>[!NOTE]
>**Share** calls `EditorDeepLinkSession.GetOrCreateEditorDeeplinkProvider().CreateEditorDeeplinkAsync`. It requires an authenticated Unity Cloud session for the link-sharing HTTP call. Refer to `LinkSharingServiceAuthorizer` for authentication details.

### Receive and restore state from a deep link

When a collaborator opens the link through Unity Hub, Unity delivers a `com.unity.editor://editor/…` URI to the `[DeeplinkHandler]` registered in the sample. The handler:

1. Calls `EditorDeepLinkSession.GetOrCreateEditorDeeplinkProvider().TryConsumeEditorDeeplinkAsync(uri)`.
2. Resolves the encoded query arguments from the link token.
3. Applies them to the window controls, restoring the shared state.

No manual steps are required on the receiving end beyond having the sample imported and the Editor running.

### Activate a link by pasting its URL

To consume a link directly from the sample window without going through Unity Hub:

1. Paste the `https://link.unity.com/hub/…` URL into the **URL** field under **Activate from URL**.
2. Select **Activate from URL**.

The window resolves the link token and restores the encoded state, identical to Hub-delivered activation.

## Key scripts

| Script | Purpose |
|---|---|
| `EditorDeepLinkSession.cs` | Creates and caches the `EditorDeeplinkProvider` instance; exposes `GetOrCreateEditorDeeplinkProvider()`. |
| `SampleEditorWindow.cs` | The `EditorWindow` that drives the sample UI and calls share / consume operations. |
| `EditorDeeplinkHandler.cs` | The `[DeeplinkHandlerAttribute]` entry point that receives incoming `com.unity.editor://` URIs from Unity. |
| `EditorToolSerializedControllerData.cs` | Serializable data class encoding the window control state into a single query argument. |

## Additional resources

* [Editor deep linking](editor-deeplinking.md) — full API and URL format reference.
* [Basic concepts](basic-concepts.md) — link tokens, `DeepLinkInfo`, and `QueryArgumentHandler`.
