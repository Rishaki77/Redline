# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

## [1.3.0] - 2026-07-30

### Added
- `EditorSettingsQueryUtility` — consume-side handler that opens a Project Settings panel via `SettingsService.OpenProjectSettings` when an incoming Editor deep link carries the `Editor settings path` query argument (e.g. `Project/Services/Diagnostics`). Producer is the Unity Cloud dashboard; the SDK does not generate Settings deep links from the Editor.
- Support for Unity LTS `6000.0.74f1+` via a new `UC_DEEPLINKING_HAS_DEEPLINK_ATTRIBUTE` versionDefine in the Editor asmdef. `EditorDeeplink` is backported to that LTS patch, so the `[DeeplinkHandler]` attribute is now applied on `[6000.0.74, 6000.1) || [6000.3, )`. Unity `6000.1.x` and `6000.2.x` remain unsupported (no engine-side backport on those branches).

### Changed
- Replaced the `#if UNITY_6000_3_OR_NEWER` guard around `[DeeplinkHandler]` in `EditorAssetDeeplinkHandler.HandleDeepLink` with `#if UC_DEEPLINKING_HAS_DEEPLINK_ATTRIBUTE`, defined by the Editor asmdef `versionDefines`.

## [1.2.0] - 2026-07-15

### Changed
- Unity Cloud Deep Linking Package renamed to Unity Deep Linking.
- Sample import path now `Assets/Samples/Unity Deep Linking/<version>/...` (previously `Assets/Samples/Unity Cloud Deep Linking/<version>/...`).

## [1.1.0] - 2026-06-25

### Changed
- Update Unity.Cloud.Common dependency package version.
- Editor sample now available from `Samples/Unity Cloud Deep Linking/Editor Deeplink Sample` top menu.

## [1.1.0-exp.1] - 2026-05-25

### Added
- `DeepLinkInfoHttpDataSource` constructor overload taking only `IServiceHttpClient`, `IServiceHostResolver`, and `IQueryArgumentsProvider`.
- `IQueryArgumentsProvider` with `GetQueryArguments` overloads for project, asset, and dataset link creation; `QueryArgumentsProcessor` implements the full interface.
- `Unity.Cloud.DeepLinking.Editor` assembly with `EditorDeeplinkProvider`, `EditorSceneViewQueryState`, `EditorSceneViewQueryUtility` and `LinkSharingServiceAuthorizer` classes.
- `Assets > Copy Link > to Editor` and `Assets > Copy Link > to Web` menu items for sharing asset links from the Editor.

## [1.0.3] - 2025-10-15

### Added
- VPC support

### Changed
- Documentation to reference WebGL support

## [1.0.2] - 2024-05-02

### Added
- Added Apple Privacy Manifest documentation.

## [1.0.1] - 2024-04-05

### Added
- Added Apple Privacy Manifest file to `/Plugins` directory.

### Changed
- Manual documentation code-snippets set to compile only in editor.

## [1.0.0] - 2024-02-26

### Changed
- Update com.unity.cloud.common dependency to 1.0.0.

## [1.0.0-pre.6] - 2024-02-13

### Changed
- Update com.unity.cloud.common dependency to 1.0.0-pre.6.

## [1.0.0-pre.5] - 2024-01-15

### Changed
- [Breaking] Changed `IUriActivationPlatformSupport` reference in `DeepLinkProvider` constructor for an `IUrlProcessor` reference.
- Update com.unity.cloud.common dependency to 1.0.0-pre.5.

### Removed
- [Breaking] Removed `IUriActivationPlatformSupport` interface and `UriActivationPlatformSupport` implementation.
- [Breaking] Removed `TargetId` struct.

## [1.0.0-pre.4] - 2023-12-20

### Changed
- Updating sample after url redirection code migrated to Identity.

## [1.0.0-pre.3] - 2023-12-07

### Changed
- UCLogger's LogInfo extension method was renamed to LogInformation.
- Changed documentation related to App ID to instead explain App Namespace

### Removed
- [Breaking] Removed `IAppNameProvider` reference injection in `DeepLinkProvider` constructor.
- [Breaking] Removed public references to Newtonsoft JsonConverters

## [1.0.0-pre.2] - 2023-11-23

### Changed
- Improved manual documentation and scripting API.
- Switched from multiple asmef files to one asmdef file in Samples/Shared and multiple asmref files in each sample folder.
- Added the !UC_EXCLUDE_SAMPLES constraint to the asmdef file in Samples/Shared and removed the conditional compilation code in the sample scripts.

### Removed
- Removed mocking code for assets.

## [1.0.0-pre.1] - 2023-11-07

### Changed
- Updated LICENSE.md file.
- Improved information in README
- Reviewed manual & scripting documentation

## [1.0.0-exp.1] - 2023-10-26

### Added
- `ResourceIdExtensions` class to convert `ResourceId` to `DatasetDescriptor`, `AssetDescriptor` and `ProjectDescriptor`.

### Changed
- Fixed SceneState sample deep link creation from selected datatset.
- Modified support for `IOrganization.ListProjectsAsync()`.

## [0.9.0] - 2023-10-18

### Added
- `DeepLinkResourceType` enum contains `Dataset`, `Asset` and `Project` members.
- `IDeepLinkProvider` interface has CreateDeepLinkAsync method overrides to support `DatasetDescriptor`, `AssetDescriptor` and `ProjectDescriptor`.
- `IApplicationActivator` interface has ActivateDataset, ActivateAsset and ActivateProject methods.
- [Breaking] Added TokenId, TargetId and ResourceId classes to replace string IDs.

### Changed
- `QueryArgumentsProcessor` class GetQueryArguments method supports `DatasetDescriptor`, `AssetDescriptor` and `ProjectDescriptor` as linkedResource argument.
- [Breaking] `DeepLinkProvider` requires additional `IAppNameProvider` and `IAppNamespaceProvider` parameters in the constructor method.
- [Breaking] Samples uses `DatasetDescriptor` and `ProjectDescriptor`  instead of `IScene`.

### Removed
- [Breaking] `DeepLinkResourceType.Scene` enum member.
- Removed all dependencies to `com.unity.cloud.storage`.

## [0.8.1] - 2023-09-15

### Changed
- Converting instances of `IAccessTokenProvider` to `IServiceAuthorizer` in samples and tests.

## [0.8.0] - 2023-08-31

### Changed
- [Breaking] Update to latest LTS Editor - Version 2022.3

## [0.7.0] - 2023-08-03

### Fixed
- SceneState sample resets input values when a new scene is selected.
- [Breaking] `DeepLinkProvider` no longer throws an exception if it cannot be parsed; it logs this information instead.

## [0.6.0] - 2023-07-07

### Changed
- [Breaking] Uses of `ServiceHostConfiguration` have been replaced for `IServiceHostResolver`.
- Updated all references to Common's IHttpClient.SendAsync to match its new signature.

## [0.5.6] - 2023-06-22

### Changed
- Update to latest common dependency

## [0.5.5] - 2023-05-25

### Changed
- Renamed all instances of `dt.unity.com` in test cases to `mock.unity.com`.
- `CompositeAuthenticator` in samples now takes `ServiceHostConfiguration` as a parameter.

## [0.5.4] - 2023-05-11

### Changed
- Upgrade to Moq 2.0.0-pre.2

## [0.5.3] - 2023-04-27

### Added
- Added a documentation section on `Managed Stripping Level` for build settings.

## [0.5.2] - 2023-04-13

### Changed
- Update to latest common dependency

## [0.5.1] - 2023-03-30

### Added
- Added Api version info to package
- Added scripting API code samples

### Changed
- Change identifier types from Guid to SceneId, WorkspaceId, DatasetId, OrganizationId and VersionId in samples.

### Fixed
- Disable code using Moq when the package is not present.

## [0.5.0] - 2023-03-16

### Changed
- [Breaking] All mentions of "Digital Twins" and "DT" renamed to their "Unity Cloud" equivalent, or removed altogether
- Changed direct use of obsolete `Clipboard` for use of `IClipboard` created via `ClipboardFactory`

## [0.4.2] - 2023-03-02

### Changed
- Update to latest common dependency

## [0.4.1] - 2023-02-24

### Removed
- `com.unity.inputsystem` dependency in Samples.

## [0.4.0] - 2023-02-16

### Added
- `OpenApplication` sample that uses the `ApplicationActivator` class to open an `IScene` in an external application.
- `IApplicationActivator` and `IUriActivationPlatformSupport` interface.
- `UriActivationPlatformSupport` runtime implementation of `IUriActivationPlatformSupport` interface.

### Changed
- `DeepLinkProvider` implements `IApplicationActivator`.
- [Breaking] `DeepLinkProvider` constructor accepts an `IUriActivationPlatformSupport` for last argument instead of a string.
- [Breaking] `LinkUtils` class is now internal.

### Removed
- [Breaking] `AppLauncher` class is now internal.
- [Breaking] `UnityDeepLinkProviderFactory`.

## [0.3.2] - 2023-02-02

### Changed
- Fix WebGL copy to clipboard functionnality in sample
- Samples updated to match Identity API breaking changes

## [0.3.1] - 2023-01-25

### Changed
- Resolve issues with importing samples

## [0.3.0] - 2023-01-19

### Added
- `UnityDeepLinkProviderFactory` runtime class to support contextual deep link creation.
- [Breaking] `QueryArgumentHandler<T>` class supports additional `ISerializable` type.
- [Breaking] `DeepLinkResourceType` enum.
- [Breaking] `QueryArgumentsProcessor.Unregister` override that expects a `QueryArgumentHandler<T>` and an additional `DeepLinkResourceType` argument.
- Scene State sample code and documentation.

### Changed
- [Breaking] `QueryArgumentHandler<T>` class `KeyName` and `KeyNameFamily` properties replace by a single `UniqueName` property.
- [Breaking] `QueryArgumentsProcessor` class is no longer static and requires instantiation.
- [Breaking] `DeepLinkProvider` constructor requires a `QueryArgumentsProcessor` instance and an optional `HostUrl` string value.
- [Breaking] `DeepLinkProvider.CreateDeepLinkAsync` method now expects an `IScene` argument instead of a `DeepLinkInfo` and returns a contextual deep link as a `Uri`.
- [Breaking] `QueryArgumentsProcessor.GetQueryArguments` method is now internal.
- [Breaking] `QueryArgumentsProcessor.Register` and `QueryArgumentsProcessor.Unregister` methods now require an additional `DeepLinkResourceType` argument.
- [Breaking] `QueryArgumentsProcessor.Process` method now requires a `DeepLinkInfo` argument.
- [Breaking] `IDeepLinkProvider.CreateDeepLinkAsync` method adds an optional `List<string>` argument for filtering.

### Removed
- Removed Link Creation and Link Consumption sample code and documentation.
- [Breaking] `QueryArgumentsProcessor.GetKeyNameFamilyAsDictionary()`
- [Breaking] `QueryArgumentsProcessor.Unregister` override accepting a KeyNameFamily string argument.

## [0.2.1] - 2022-12-08

### Changed
- Removed warnings from package

## [0.2.0] - 2022-11-24

### Added
- LinkUtils.TryChangeDeepLinkTarget method.

### Changed
- Manual documentation updates
- [Breaking] All DeepLinkProvider public methods now throw appropriate Exceptions.
- Renamed the samples' `Common` directory to `Shared`
- Updated the naming convention for the sample configuration and removed the doc-link field
- Updated samples to use latest API changes

## [0.1.0] - 2022-10-05

### Added
- Link Creation and Link Consumption samples.
- Manual documentation

### Changed
- [Breaking] IDeepLinkProvider doesn't implement IDisposable anymore

## [0.0.1] - 2022-09-22

### Added
- IDeepLinkProvider, DeepLinkProvider, AppLauncher, DeepLinkInfo, QueryArgumentHandler, QueryArgumentsProcessor and LinkUtils.
- README.md, LICENSE.md.
