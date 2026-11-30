# Troubleshooting

This section describes errors or problems you can encounter when you use the Deep Linking package.

## Getting started issues

**Runtime errors appeared when building the package**

To avoid runtime errors when building with this package, follow these steps:

1. In your Unity Editor Project window, go to **Edit** > **Project settings**. <br/> The Project setting window opens.
2. Select the **Player** option.
3. Scroll to the **Additional Compiler Arguments** section.
4. Set the **Managed stripping level** option to:

- **Disabled**
<br/> or
- **Minimal** (if the **Disabled** option isn't available)

![Managed Stripping Level dropdown](images/stripping-level.png)

## Editor deeplink issues

**I clicked an Editor deeplink, Unity Hub focused the Editor window, but nothing happened — no logs, no asset selected, no panel opened**

Unity's `EditorDeeplink` IPC mechanism is only present in `6000.3` and newer, and in the LTS backport at `6000.0.74f1` and newer. On any other Unity version (including `6000.1.x` and `6000.2.x`, which did not receive the backport), Unity Hub can focus the Editor but the running Editor cannot receive the deeplink URI from Hub. There is no in-Editor signal — no `Missing handler` warning, no error — because the engine endpoint that listens for `com.unity.editor://...` URIs does not exist on those versions.

To check whether your Editor version supports deeplinks:

1. Open **Help** > **About Unity** (or check `ProjectSettings/ProjectVersion.txt`).
2. Confirm the version is **6000.3.x** or newer, or **6000.0.74f1** or newer (LTS).
3. If you are on `6000.1.x`, `6000.2.x`, or an older `6000.0.x` patch, upgrade to one of the supported versions.

## Sample issues

### General sample issues

**Nothing happens when I select something**

This sample isn't created to run with the [Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@latest) package. If you're using this package in your Unity Editor Project, your mouse selections may not be detected.

To fix this, set your Unity Editor Project to support both the built-in input system and the [Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@latest) package:

1. Go to **Edit** > **Project Settings** > **Player**.
2. Set Active Input Handling to **Both**.

![Screenshot of the Active Input Handling setting](images/input-handling-both.png)
