# Sample: Integrate the Scene State sample in a Unity project

To copy a deep link containing a dataset state to your clipboard, use the Scene State sample. You can also simulate activating an application from a deep link to restore a saved state.

## Before you start

To use the sample, you must have the following:

* Installed [Deep Linking](installation.md) package
* Installed [Identity](https://docs.unity3d.com/Packages/com.unity.cloud.identity@latest) package
* Installed [Assets](https://docs.unity3d.com/Packages/com.unity.cloud.assets@latest) package
* A valid [Unity ID](https://id.unity.com/)
* A published [Unity Cloud Dataset](https://dashboard.unity3d.com/asset-manager) associated with your Unity ID

>[!NOTE] 
>The Deep Linking package doesn't depend on the Identity or the Assets package but this sample relies on them to control the authentication flow and the dataset selector for the logged in user.

## Install the sample

To install the sample, follow these steps:

1. In your Unity Editor Project, go to **Window** > **Package Manager** > **Unity Deep Linking**.
2. Expand the **Samples** section.
3. On the right of the Scene State sample, select **Import**.
   After the import process completes, you can view the imported assets under the `Assets/Samples/Unity Deep Linking` folder.

## Run the sample

Perform the following procedures to run the sample:

<ol>
   <li> Create a link. </li>
   <li> Consume a link in one of the following ways: </li>
      <ol type="a">
         <li> Consume a link in the Unity Editor's play mode </li>
         <li> Consume a link in a standalone build </li>
      </ol>
</ol>

### Create a link

To create a link, follow these steps:

1. Go to **File** > **Open Scene** in your Unity Editor Project.
2. Go to `Assets/Samples/Unity Deep Linking/<package-version>/Scene State/Scenes/SceneState.unity` and run the scene.
3. In the Game view, select **Login** if you're logged out. Log into the browser window that launches with your Unity ID account and then return to the sample scene.
4. Select a dataset from the Dataset dropdown.
5. Select **Launch Dataset**.
6. Configure the built-in C# Types and Custom ISerializable properties to define the dataset state data.
  ![Screenshot of an example dataset state data configuration](images/scenestate-scenestatedata.png)
7. Select **Share** to generate a link that includes the dataset state data. The link copies to your clipboard.
8. Exit Play mode.

### Consume a link in the Unity Editor's play mode

To consume a link in the Unity Editor's play mode, follow these steps:

1. Select the **DeepLinkManager** GameObject in the Hierarchy window.
2. Expand the Activate App From Url component in the Inspector window.
3. Paste the copied link in the **Activation Url** property.
4. Enable **Activate At Start Up**.
  ![Screenshot of the Activate App From Url component in the Inspector window.](images/ActivateAppFromUrl.png)
5. Enter Play mode so the link is consumed during start up.
   When the authentication finishes, the dataset state data in the deep link is restored.

### Consume a link in a standalone build

To consume a link in a standalone build, follow these steps:

1. Go to **File** > **Build Settings...** to generate a standalone build.
2. Configure the build settings and select **Build**.
3. Launch the generated standalone build.
4. Select **Login** and complete the authentication process in the browser window. This gives you an active session in the standalone build.
5. Open a new browser tab and paste the copied link in the Address bar.
6. Press **Enter** to go to the copied link. The **dt.unity.com** URL redirection service converts the link and redirects to the standalone build using the build's unique URL scheme. The operating system (OS) recognizes the URL scheme's association to the standalone build. For more information, refer to the **URL redirection flows** page in the [Identity package documentation](https://docs.unity3d.com/Packages/com.unity.cloud.identity@latest).
7. Accept the OS prompt to launch the standalone build and consume the link. If you have access to the resource obtained from the link, the dataset state data in the deep link is restored.

## Main components

This section describes the scripts that make up the main components of the sample.

### Platform Services script

The `PlatformServices` class initializes and disposes of all Unity Cloud services and dependencies in the application.

The `PlatformServices` class has two accompanying classes called `PlatformServicesInitialization` and `PlatformServicesShutdown` that call the initialization and shutdown methods through Unity's standard `Monobehaviour` methods `Awake()`, `Start()`, and `OnDestroy()`.

To open the Platform Services script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/PlatformServices/PlatformServices.cs` file.

### Active User Controller script

The `ActiveUserController` class manages the authentication of a user. Refer to the [Identity package](https://docs.unity3d.com/Packages/com.unity.cloud.identity@latest) documentation for more information about authentication.

To open the Active User Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/ActiveUserController.cs` file.

### Active Dataset Controller script

The `ActiveDatasetController` class manages the active dataset. It displays the name of the active dataset and a button to close it. 

To open the Active Dataset Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/ActiveDatasetController.cs` file.

### Dataset Selector Controller script

The `DatasetSelectorController` class manages the active user available datasets in dropdown menus.

To open the Dataset Selector Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/DatasetSelectorController.cs` file.

### Status Bar Controller script

The `StatusBarController` class manages the status bar message and buttons. The main role of the status bar is to give a visual feedback to the user when a deep link is received while there is already an active dataset. User needs to decide then if they allow the consumption of the incoming deep link to replace the active dataset.

To open the Status Bar controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/StatusBarController.cs` file.

### Deep link controller base script

This script shows you how to do the following:

* Listen to a `IUrlRedirectionInterceptor.DeepLinkForwarded` event to receive the incoming deep link as a URI.
* Listen to an `IAuthenticationStateProvider.OnAuthenticationStateChanged` event to retry the consumption of a deep link when a user logs in.
* Validate that the `DeepLinkInfo.DeepLinkResourceType` obtained from the URI is a `DeepLinkResourceType.Dataset` and activate it.

To open the Deep Link Controller base script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/Shared/Scripts/UIController/DeepLinkController.cs` file.

### Dataset State Deep link Controller derived script

This script is derived from the Deep Link Controller base script. It contains additional code relating to deep link for the Scene State sample. It shows you how to do the following:

* Use an `IClipboard` to manage the copy/paste operation of a generated deep link on all platform.
* Use the `IDeepLinkProvider.CreateDeepLinkAsync` method to generate a deep link from the active dataset.

### UnityEngine.UI component state controller scripts

The sample includes classes that use `QueryArgumentHandler<T>` instances to control `UnityEngine.UI` component states such as Toggle, Slider, Dropdown, Input Field, and Serialized Data. To open these scripts, go to the `Assets/Samples/Unity Deep Linking/<package-version>/SceneState/Scripts` directory.

#### Toggle Controller script

The `ToggleController` script shows you how to do the following:

* Create a `QueryArgumentHandler<bool>` instance that has a get and set function to control the `UnityEngine.UI.Toggle.isOn` property.
* Use the `QueryArgumentsProcessor` to register and unregister the instance.

To open the Toggle Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/SceneState/Scripts/ToggleController.cs` file.

#### Slider Controller script

The `SliderController` script shows you how to do the following:

* Create a `QueryArgumentHandler<float>` instance that has a get and set function to control the `UnityEngine.UI.Slider.value` property.
* Use the `QueryArgumentsProcessor` to register and unregister the instance.

To open the Slider Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/SceneState/Scripts/SliderController.cs` file.

#### Dropdown Controller script

The `DropdownController` script shows you how to do the following:

* Create a `QueryArgumentHandler<int>` instance that has a get and set function to control the `UnityEngine.UI.Dropdown.value` property.
* Use the `QueryArgumentsProcessor` to register and unregister the instance.

To open the Dropdown Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/SceneState/Scripts/DropdownController.cs` file.

#### Input Field Controller script

The `InputFieldController` script shows you how to do the following:

* Create a `QueryArgumentHandler<string>` instance that has a get and set function to control the `UnityEngine.UI.InputField.text` property.
* Use the `QueryArgumentsProcessor` to register and unregister the instance.

To open the Input Field Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/SceneState/Scripts/InputFieldController.cs` file.

### Serialized Data Controller script

The `SerializedDataController` script shows you how to do the following:

* Create a custom `ControllerData` class with the `SerializableAttribute`.
* Create a `QueryArgumentHandler<ControllerData>` instance that has a get and set function to control all four `UnityEngine.UI.*` properties.
* Use the `QueryArgumentsProcessor` to register and unregister the instance.

To open the Serialized Data Controller script, go to the `Assets/Samples/Unity Deep Linking/<package-version>/SceneState/Scripts/SerializedDataController.cs` file.

## Troubleshooting

Refer to the [troubleshooting](troubleshooting.md#sample-issues) section for help with the Scene State sample.
