# Sample: Integrate the Settings Page sample in a Unity project

The Settings Page sample adds a custom **Project Settings** page with a **Share** button. Selecting **Share** creates an Editor deep link that reopens this page and restores an example boolean value the link was created with. It shows how an Editor tool can produce and consume its own Settings deep link using only the public Deep Linking API.

Unlike the Scene State and Open Application samples, this sample is Editor-only: there is no scene, runtime component, or login UI. Creating a link still uses the Unity Cloud link-sharing service, so you must be signed in to Unity in the Editor.

## Before you start

To use the sample, you must have the following:

* Installed [Deep Linking](installation.md) package
* Signed in to Unity in the Editor (the Share action calls the cloud link-sharing service)

>[!NOTE]
>This sample builds its own `QueryArgumentsProcessor` and `EditorDeeplinkProvider` rather than reusing any package-internal handler, so it depends only on the public `Unity.Cloud.DeepLinking.Editor` API.

## Install the sample

To install the sample, follow these steps:

1. In your Unity Editor Project, go to **Window** > **Package Manager** > **Unity Cloud Deep Linking**.
2. Expand the **Samples** section.
3. On the right of the Settings Page Deeplink sample, select **Import**.
   After the import completes, the sample scripts are available under the `Assets/Samples/Unity Cloud Deep Linking` folder.

## Run the sample

### Create a link

1. Go to **Edit** > **Project Settings…**.
2. Select the **Deep Linking Samples** > **Settings Page** page.
3. Toggle the **Example toggle** value.
4. Select **Share**. An Editor deep link is created and copied to your clipboard, and a dialog shows the URL.

### Consume the link

1. Change the **Example toggle** value so you can see it get restored.
2. Copy the link in your browser address bar and open it, you will be redirected briefly to the Unity Hub and then to the Editor.
3. The Editor reopens the **Settings Page** and restores the toggle to the value the link was created with.

## How it works

The sample is made of two scripts under `Assets/Samples/Unity Cloud Deep Linking/<package-version>/Settings Page Deeplink/Scripts/Editor/`:

### Settings Page Deeplink Session script

The `SettingsPageDeeplinkSession` class owns the shared deep-link plumbing. It shows you how to do the following:

* Build a `QueryArgumentsProcessor` and an `EditorDeeplinkProvider` from public API.
* Register a `QueryArgumentHandler<string>` that carries the settings-page path and opens the page on consume via [`SettingsService.OpenProjectSettings`](https://docs.unity3d.com/ScriptReference/SettingsService.OpenProjectSettings.html).
* Register a `QueryArgumentHandler<bool>` that captures an example value when the link is created and restores it when the link is consumed.
* Create the link with `CreateEditorDeeplinkAsync`, passing both handler names in `includeUniqueNames`.
* Receive the link with a `[DeeplinkHandler]` method that calls `TryConsumeEditorDeeplinkAsync`.

### Settings Page Deeplink Provider script

The `SettingsPageDeeplinkProvider` class is a `SettingsProvider` registered with `[SettingsProvider]`. It draws the **Example toggle** and the **Share** button, and calls the session to create the link.

## Troubleshooting

Refer to the [troubleshooting](troubleshooting.md#sample-issues) section for help with the samples.
