# Contributing to Unity Deep Linking Samples

This document captures patterns introduced in this PR that improve the experience of working with Unity Cloud package samples. The goal is to start a conversation around making these guidelines available across the `digital-twins-sdk` repository.

---

## Graceful handling of optional package dependencies in samples

### The problem

Sample scripts that depend on optional packages (such as `com.unity.cloud.identity` or `com.unity.cloud.assets`) previously used `#error` directives when those packages were missing:

```csharp
#else
#error Missing dependency to com.cloud.identity package.
#endif
```

This blocked compilation entirely, preventing the user from opening their project or any scene until the dependency was resolved — with no guidance on how to fix it.

Additionally, wrapping the entire class in a `#if` guard caused Unity to lose serialized Inspector references whenever the guard condition changed (e.g. adding or removing a package). This forced users to manually re-assign all scene references after installing a dependency.

### The solution

Two complementary changes address this:

**1. Replace `#error` with a runtime stub and a single consolidated error message.**

Each class with optional dependencies now compiles in all configurations. When dependencies are missing, a single `Debug.LogError` fires from `PlatformServicesInitialization` (which runs first via `[DefaultExecutionOrder(int.MinValue)]`), directing the user to install the required packages via Unity Hub permalink:

```
https://link.unity.com/hub/package-manager/install/com.unity.cloud.identity
```

All other affected components silently disable themselves (`enabled = false`) without adding noise to the Console.

**2. Keep `[SerializeField]` fields outside the `#if` guard.**

Instead of wrapping the entire class in a compile guard, only the logic is guarded. The class declaration and all `[SerializeField]` fields are always compiled:

```csharp
// ✅ Do this — fields always compiled, serialization preserved
public class MyController : MonoBehaviour
{
    [SerializeField]
    Button m_MyButton;

#if USE_UC_IDENTITY && USE_UC_ASSETS
    void Awake() { /* full implementation */ }
#else
    void Awake() { enabled = false; }
#endif
}

// ❌ Not this — fields inside the guard, lost when packages change
#if USE_UC_IDENTITY && USE_UC_ASSETS
public class MyController : MonoBehaviour
{
    [SerializeField]
    Button m_MyButton;  // lost when guard is not met
    ...
}
#else
public class MyController : MonoBehaviour
{
    void Awake() { enabled = false; }
}
#endif
```

### Benefits

- **Project always compiles** — users can open their project and inspect scenes regardless of which packages are installed.
- **Scene references are preserved** — adding or removing a package no longer clears Inspector assignments.
- **One clear message** — a single `Debug.LogError` with direct install links replaces a wall of compiler errors.
- **No behavioral change** — when all dependencies are present, the sample works exactly as before.

### Applying this pattern to new sample scripts

When writing a new sample script that depends on an optional package:

1. Declare the class and all `[SerializeField]` fields unconditionally.
2. Wrap only the implementation (methods, non-serialized fields using guarded types) in `#if USE_UC_<PACKAGE>`.
3. Provide a minimal `#else` branch with just `void Awake() { enabled = false; }`.
4. Do not add a `Debug.LogError` to individual component stubs — the consolidated error from `PlatformServicesInitialization` covers the whole sample.

---

## Sample scene compatibility with the new Input System

New Unity projects default to **Input System Package (New)** as the active input handling. Sample scenes created with the legacy input system will throw `InvalidOperationException` at runtime when `StandaloneInputModule` tries to read `UnityEngine.Input.mousePosition`.

When creating or updating a sample scene:

1. Select the **EventSystem** GameObject in the scene.
2. In the Inspector, replace **Standalone Input Module** with **Input System UI Input Module** — Unity shows a **"Replace with InputSystemUIInputModule"** button automatically when the new Input System is active.
3. Save the scene.

This ensures the sample works out of the box for users on new Unity projects without requiring them to change their Player Settings.
