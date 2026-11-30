# Sample: Integrate the Open Application sample in a Unity Project

To activate an external application with an asset manager project reference, use the Deep Linking feature in the Open Application sample.

The external application can be any application built with the Unity Deep Linking package that is installed as a standalone on a compatible device, or hosted in a browser.

>[!NOTE]
>An external application can only be activated if it's already built.

## Before you start

To use the sample, you must have the following:

* Installed [Deep Linking](installation.md) package
* Installed [Identity](https://docs.unity3d.com/Packages/com.unity.cloud.identity@latest) package
* Installed [Assets](https://docs.unity3d.com/Packages/com.unity.cloud.assets@latest) package
* A valid [Unity ID](https://id.unity.com/)
* A published [Unity Cloud Dataset](https://dashboard.unity3d.com/asset-manager) associated with your Unity ID

>[!NOTE]
>The Deep Linking package doesn't depend on the Identity or the Assets package but this sample relies on them to control the authentication flow and the scene selector for the logged in user.

## Install the sample

To install the sample, follow these steps:

1. In your Unity Editor Project, go to **Window** > **Package Manager** > **Unity Deep Linking**.
2. Expand the **Samples** section.
3. On the right of the Open Application sample, select **Import**.
   After the import process completes, you can view the imported assets under the `Assets/Samples/Unity Deep Linking` folder.

## Run the sample

Perform the following procedures to run the sample:

<ol>
   <li> Select and activate a scene. </li>
   <li> Activate an external application with the active dataset reference in one of the following ways: </li>
      <ol type="a">
         <li> Enter the namespace of an built application.</li> 
         <li> Select the <b>Open</b> button.</li>
         <li> Enter the URL of a known host of a WebGL build application. </li>
         <li> Select the <b>Open</b> button. </li> 
      </ol>
</ol>

>[!NOTE]
>A valid namespace is a dot separated string composed of the application namespace. See [Get started](getting-started.md) for details.

## Main components

This section describes the scripts that make up the main components of the sample.

### Platform services script

The `PlatformServices` class initializes and disposes of all Unity Cloud services and dependencies in the application.

The `PlatformServices` class has two accompanying classes called `PlatformServicesInitialization` and `PlatformServicesShutdown` that call the initialization and shutdown methods through Unity's standard `Monobehaviour` methods `Awake()`, `Start()`, and `OnDestroy()`.

To open the platform services script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/PlatformServices/PlatformServices.cs` file.

### Active User controller script

The `ActiveUserController` class manages the authentication of a user. Refer to the [Identity package](https://docs.unity3d.com/Packages/com.unity.cloud.identity@latest) documentation for more information about authentication.

To open the Active User controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/ActiveUserController.cs` file.

### Active Scene controller script

The `ActiveSceneController` class manages the active scene. It displays the name of the active scene and a button to close it.

To open the Active Scene controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/ActiveSceneController.cs` file.

### Scene Selector controller script

The `SceneSelectorController` class manages the active user available scenes in dropdown menus.

To open the Scene Selector controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/SceneSelectorController.cs` file.

### Status Bar Controller script

The `StatusBarController` class manages the status bar message and buttons. The main role of the status bar is to give a visual feedback to the user when a deep link is received while there is already an active scene. User needs to decide then if they allow the consumption of the incoming deep link to replace the active scene.

To open the Status Bar Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/StatusBarController.cs` file.

### Deep Link Controller base script

This script shows you how to do the following:

* Listen to a `IUrlRedirectionInterceptor.DeepLinkForwarded` event to receive the incoming deep link as a URI.
* Listen to an `IAuthenticationStateProvider.OnAuthenticationStateChanged` event to retry the consumption of a deep link when a user logs in.
* Validate that the `DeepLinkInfo.DeepLinkResourceType` obtained from the URI is a `DeepLinkResourceType.Scene` and activate it.

To open the Deep Link Controller base script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/DeepLinkController.cs` file.

### Open Application Deep Link Controller derived script

This script is derived from the Deep Link Controller base script. It contains additional code relating to deep link for the open application sample. It shows you how to do the following:

* Use an `IUserInfoProvider` to get the primary organization of a user.
* Use an `IAppInfoProvider` to get the list of all registered application on the primary org of a user.
* Use the `IApplicationActivator.ActivateScene` method to activate an external application with a scene reference.

## Troubleshooting

Refer to the [troubleshooting](troubleshooting.md#sample-issues) section for help with the Open Application sample.
