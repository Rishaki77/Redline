# Basic concepts

This section outlines basic concepts for the Deep Linking feature.

## Deep Linking

Deep Linking occurs when you activate an application from a link to restore the original viewing state of a resource.

## Data contained in a URL

Use the Deep Linking API to generate URLs that contain a resource reference, type, and optional state data.

To generate a URL, use the `DeepLinkProvider`'s `CreateDeepLinkAsync` method and pass that method an `IDataset`, `IAsset` or an `IProject` reference.

```csharp
    var link = await m_DeepLinkProvider.CreateDeepLinkAsync(m_ActiveDataset);
```

>[!NOTE]
>Deep Linking supports three different resource type to create a deep link: `IDataset`, `IAsset` and `IProject`.

## Listen to incoming deep link requests

Use the `UrlRedirectionInterceptor.DeepLinkForwarded` events to listen to incoming deep link requests.

```csharp
    UrlRedirectionInterceptor.DeepLinkForwarded += OnDeepLinkForwarded;
```

After a link forwards to the listener, use the API to convert the link into a `DeepLinkInfo` instance.

## Convert a URL

Send a received URI in the `DeepLinkProvider`'s `GetDeepLinkInfoAsync` method to convert a URL into a `DeepLinkInfo` instance.

```csharp
    var deepLinkInfo = await m_DeepLinkProvider.GetDeepLinkInfoAsync(DeepLinkUri);
```

This returns a `DeepLinkInfo` class with the following properties:

* `ResourceId`: The linked resource's list of Ids extracted from the resource Descriptor property.
* `DeepLinkResourceType`: Determines the type of resource referenced in the `ResourceId` property.
* `QueryArguments`: A standard `Uri.Query` string format with key and value pairs.

## QueryArgumentsProcessor class

The `QueryArgumentsProcessor` class manages registered `QueryArgumentHandler<T>` instances to generate and consume the key and value pairs that form the `DeepLinkInfo.QueryArguments` string.

Use the following code to register a `QueryArgumentHandler<T>` for an `IDataset`:

```csharp
    m_QueryArgumentsProcessor.Register(m_SomeQueryArgumentHandler, DeepLinkResourceType.Dataset);
```

Use the following code to unregister a `QueryArgumentHandler<T>`:

```csharp
    m_QueryArgumentsProcessor.Unregister(m_SomeQueryArgumentHandler, DeepLinkResourceType.Dataset);
```

Though the `QueryArgumentsProcessor` class automatically generates the `DeepLinkInfo.QueryArguments` string when calling the `DeepLinkProvider`'s `CreateDeepLinkAsync` method, the consumption phase requires you to call the `m_QueryArgumentsProcessor.Process` method. Register at least one instance of a `QueryArgumentHandler<T>` class to generate the `DeepLinkInfo.QueryArguments` string, otherwise this property is set to a null value.

## QueryArgumentHandler<T> class

The `QueryArgumentHandler<T>` class manages the referenced GET and SET methods of built-in C# value types (string, bool, int, double, and float) and `ISerializable` classes. A unique name identifies each `QueryArgumentHandler<T>` class.

The `QueryArgumentsProcessor` calls the GET method to record a value when generating a link. The `QueryArgumentsProcessor` calls the SET method with the recorded value that needs restoring when consuming a link.

For a sample code that demonstrates how to use the `QueryArgumentHandler<T>` class, refer to [Sample | Integrate the scene state sample in a Unity Project](scene-state-sample.md).

## Filter QueryArgumentHandler<T> on link creation

By default, all `QueryArgumentHandler<T>` classes for a `DeepLinkResourceType` contribute to the creation of the `DeepLinkInfo.QueryArguments` string. You can filter the `QueryArgumentHandler<T>` classes and customize the output by providing an optional `List<string>` value to the `DeepLinkProvider`'s `CreateDeepLinkAsync` method. Each item in the `List<string>` value must match a registered `QueryArgumentHandler<T>.UniqueName`, which lets you generate the `DeepLinkInfo.QueryArguments` string.

```csharp
    // Assume that "Sun study" and "Camera position" are UniqueNames of a registered QueryArgumentHandler<T>.
    var queryArgumentHandlers = new List<string>() { "Sun study", "Camera position" };
    var link = await m_DeepLinkProvider.CreateDeepLinkAsync(m_CurrentScene, queryArgumentHandlers);
```

The Deep Linking API provides a utility method to get the list of registered `QueryArgumentHandler<T>.UniqueName`s for a `DeepLinkResourceType`:

```csharp
    var uniqueNames = QueryArgumentsProcessor.GetUniqueNameList(DeepLinkResourceType.Dataset);
```

## Link sharing API

When a link generates from a browser, the link points to that URL. When a link generates from a desktop application, the link points to that application.

To allow link sharing between different installed applications or between an installed application and a hosted application on a website, the Deep Linking API exposes methods to redirect a deep link. Another application can then process the resource contained in the URL.

## Access control based feature

The Cloud API does not enforce access control when creating and managing a URL.
You need read access to the resource contained in the URL to [convert the link](#convert-a-shortened-url).

## Deep Linking schemas

The Deep Linking API uses the following schema to create links:

```csharp
    https://services.api.unity.com/app-linking/v1/link/{appNamespace}/{linkTokenId}
```

At the operating system (OS) level, the following schema automatically registers from your Unity Cloud application and binds to the application:

```csharp
    {appNamespace}://services.api.unity.com/app-linking/v1/link/{linkTokenId}
```

## Built-in platform support

The link mechanism is based on built-in platform features that manage schema-based link consumption. Though each platform has different levels of support, all platforms support unique binding between an application and a schema.

## URL redirection flows

Refer to the **URL redirection flows** page in the [Common package documentation](https://docs.unity3d.com/Packages/com.unity.cloud.common@latest) for information about how the API handles URL redirection.

## Editor deep linking

To share cloud deep links as **`https://link.unity.com/hub/editor/...`** URLs and handle **`com.unity.editor://editor/...`** URIs inside the Unity Editor (including **`DeeplinkHandler`** on Unity 6.3+), refer to [Editor deep linking](editor-deeplinking.md).

