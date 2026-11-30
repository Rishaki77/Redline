using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

public static class FPSArenaBuilder
{
    private const string ActionsAssetPath = "Assets/InputSystem_Actions.inputactions";
    private const string MaterialsFolder   = "Assets/FPS/Materials";
    private const string PrefabsFolder     = "Assets/FPS/Prefabs";

    [MenuItem("Tools/FPS/Build Complete FPS Arena")]
    public static void BuildArena()
    {
        Debug.Log("[FPSArenaBuilder] Starting FPS Placeholder Arena build...");

        // 1. Materials
        var materials = CreateOrLoadMaterials();

        // 2. Base Prefabs (Decal, Weapons, Pickups, Doors, Enemies)
        var bulletHolePrefab = CreateBulletHolePrefab(materials);
        var riflePrefab      = CreateRiflePrefab(materials, bulletHolePrefab);
        var pistolPrefab     = CreatePistolPrefab(materials, bulletHolePrefab);
        var keyPrefab        = CreateKeycardPrefab(materials);
        var ammoPrefab       = CreateAmmoPrefab(materials);
        var pickupGunPrefab  = CreatePickupWeaponPrefab(materials, pistolPrefab);
        var targetPrefab     = CreateTargetEnemyPrefab(materials);
        var doorUnlocked     = CreateDoorPrefab(materials, false, "Security Door", "");
        var doorLocked       = CreateDoorPrefab(materials, true, "Armory Vault Door", "key_armory");

        // 3. Clear existing scene geometry if present (except light/camera if needed)
        ClearOldSceneObjects();

        // 4. Build Environment (Arena, Corridor, Obstacles, Signs)
        BuildEnvironment(materials, targetPrefab, keyPrefab, ammoPrefab, pickupGunPrefab, doorUnlocked, doorLocked);

        // 5. Build UI Canvas (HUD + Inventory UI)
        var canvasGo = BuildCanvasUI();

        // 6. Build / Configure Player
        var playerGo = SetupPlayer(riflePrefab, canvasGo);

        // 7. Wire UI references
        WireUIAndPlayer(canvasGo, playerGo);

        // Save scene & assets
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene()
        );
        AssetDatabase.SaveAssets();

        Debug.Log("[FPSArenaBuilder] Complete FPS Placeholder Arena built successfully!");
    }

    // ── 1. Materials ─────────────────────────────────────────────────────────
    private static Dictionary<string, Material> CreateOrLoadMaterials()
    {
        Shader std = Shader.Find("Standard");
        var mats = new Dictionary<string, Material>();

        mats["Floor"]      = GetOrCreateMat("Mat_Floor",      new Color(0.12f, 0.14f, 0.17f), 0.1f, 0.35f, std);
        mats["Wall"]       = GetOrCreateMat("Mat_Wall",       new Color(0.35f, 0.39f, 0.45f), 0.15f, 0.25f, std);
        mats["WallAccent"] = GetOrCreateMat("Mat_WallAccent", new Color(0.18f, 0.22f, 0.27f), 0.2f, 0.4f, std);
        mats["Pillar"]     = GetOrCreateMat("Mat_Pillar",     new Color(0.24f, 0.27f, 0.32f), 0.2f, 0.3f, std);
        mats["Platform"]   = GetOrCreateMat("Mat_Platform",   new Color(0.55f, 0.60f, 0.68f), 0.05f, 0.4f, std);
        mats["AccentRed"]  = GetOrCreateMat("Mat_AccentRed",  new Color(0.90f, 0.15f, 0.20f), 0.1f, 0.5f, std);
        mats["AccentBlue"] = GetOrCreateMat("Mat_AccentBlue", new Color(0.12f, 0.45f, 0.90f), 0.2f, 0.5f, std);
        mats["AccentGold"] = GetOrCreateMat("Mat_AccentGold", new Color(1.00f, 0.75f, 0.10f), 0.3f, 0.6f, std);
        mats["AmmoGreen"]  = GetOrCreateMat("Mat_AmmoGreen",  new Color(0.18f, 0.55f, 0.32f), 0.1f, 0.3f, std);
        mats["Enemy"]      = GetOrCreateMat("Mat_Enemy",      new Color(0.92f, 0.20f, 0.35f), 0.1f, 0.4f, std);
        mats["GunMetal"]   = GetOrCreateMat("Mat_GunMetal",   new Color(0.08f, 0.09f, 0.10f), 0.5f, 0.6f, std);
        mats["GunTrim"]    = GetOrCreateMat("Mat_GunTrim",    new Color(0.95f, 0.25f, 0.15f), 0.3f, 0.7f, std);
        mats["Decal"]      = GetOrCreateMat("Mat_BulletDecal",new Color(0.05f, 0.05f, 0.05f), 0.0f, 0.1f, std);

        return mats;
    }

    private static Material GetOrCreateMat(string name, Color color, float metallic, float smoothness, Shader shader)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smoothness);
            AssetDatabase.CreateAsset(m, path);
        }
        else
        {
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(m);
        }
        return m;
    }

    // ── 2. Prefabs ───────────────────────────────────────────────────────────
    private static GameObject CreateBulletHolePrefab(Dictionary<string, Material> mats)
    {
        string path = "Assets/hole.prefab";
        GameObject root = new GameObject("hole");
        var mf = root.AddComponent<MeshFilter>();
        var mr = root.AddComponent<MeshRenderer>();
        mf.sharedMesh = GetPrimitiveMesh(PrimitiveType.Cube);
        mr.sharedMaterial = mats["Decal"];
        root.transform.localScale = new Vector3(0.08f, 0.08f, 0.002f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateRiflePrefab(Dictionary<string, Material> mats, GameObject bulletHolePrefab)
    {
        string path = "Assets/Weapon.prefab";
        GameObject root = new GameObject("Weapon");
        var weapon = root.AddComponent<FPSWeapon>();

        // Build stylish low-poly assault rifle model (no colliders!)
        GameObject model = new GameObject("Model");
        model.transform.SetParent(root.transform, false);

        // Receiver / Body
        CreateGunBox(model, "Receiver", mats["GunMetal"], new Vector3(0f, 0f, 0.15f), new Vector3(0.07f, 0.10f, 0.35f));
        // Barrel
        CreateGunBox(model, "Barrel", mats["GunMetal"], new Vector3(0f, 0.02f, 0.40f), new Vector3(0.03f, 0.03f, 0.30f));
        // Handguard
        CreateGunBox(model, "Handguard", mats["GunTrim"], new Vector3(0f, 0.015f, 0.35f), new Vector3(0.06f, 0.07f, 0.20f));
        // Magazine
        CreateGunBox(model, "Magazine", mats["GunTrim"], new Vector3(0f, -0.12f, 0.15f), new Vector3(0.05f, 0.15f, 0.08f), new Vector3(15f, 0f, 0f));
        // Grip
        CreateGunBox(model, "Grip", mats["GunMetal"], new Vector3(0f, -0.09f, -0.02f), new Vector3(0.05f, 0.12f, 0.06f), new Vector3(-20f, 0f, 0f));
        // Stock
        CreateGunBox(model, "Stock", mats["GunMetal"], new Vector3(0f, -0.01f, -0.15f), new Vector3(0.06f, 0.08f, 0.25f));
        // Sights
        CreateGunBox(model, "FrontSight", mats["GunTrim"], new Vector3(0f, 0.055f, 0.50f), new Vector3(0.015f, 0.04f, 0.02f));
        CreateGunBox(model, "RearSight", mats["GunTrim"], new Vector3(0f, 0.065f, 0.02f), new Vector3(0.03f, 0.03f, 0.02f));

        // Muzzle point
        GameObject muzzle = new GameObject("MuzzlePoint");
        muzzle.transform.SetParent(root.transform, false);
        muzzle.transform.localPosition = new Vector3(0f, 0.02f, 0.56f);

        // Muzzle flash particle
        var flashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleFX/Prefabs/FX_Fireworks_Yellow_Small.prefab");
        ParticleSystem flashPs = null;
        if (flashPrefab != null)
        {
            var flashObj = Object.Instantiate(flashPrefab, muzzle.transform);
            flashObj.name = "MuzzleFlashFX";
            flashObj.transform.localPosition = Vector3.zero;
            flashObj.transform.localRotation = Quaternion.identity;
            flashPs = flashObj.GetComponent<ParticleSystem>();
        }

        // Configure FPSWeapon
        var so = new SerializedObject(weapon);
        so.FindProperty("weaponName").stringValue       = "Assault Rifle";
        so.FindProperty("damage").floatValue           = 25f;
        so.FindProperty("range").floatValue            = 120f;
        so.FindProperty("fireRate").floatValue         = 0.1f;
        so.FindProperty("isAutomatic").boolValue       = true;
        so.FindProperty("reloadTime").floatValue       = 1.8f;
        so.FindProperty("magazineSize").intValue       = 30;
        so.FindProperty("maxReserveAmmo").intValue     = 180;
        so.FindProperty("baseSpread").floatValue       = 0.01f;
        so.FindProperty("sprintSpreadMulti").floatValue= 2.5f;
        so.FindProperty("recoilX").floatValue          = -1.4f;
        so.FindProperty("recoilY").floatValue          = 0.35f;
        so.FindProperty("recoilReturnSpeed").floatValue= 8f;
        so.FindProperty("muzzlePoint").objectReferenceValue = muzzle.transform;
        so.FindProperty("muzzleFlashFX").objectReferenceValue = flashPs;
        so.FindProperty("bulletHolePrefab").objectReferenceValue = bulletHolePrefab;
        so.FindProperty("inputActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsAssetPath);
        so.ApplyModifiedProperties();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreatePistolPrefab(Dictionary<string, Material> mats, GameObject bulletHolePrefab)
    {
        string path = $"{PrefabsFolder}/Pistol.prefab";
        GameObject root = new GameObject("Pistol");
        var weapon = root.AddComponent<FPSWeapon>();

        GameObject model = new GameObject("Model");
        model.transform.SetParent(root.transform, false);

        // Slide
        CreateGunBox(model, "Slide", mats["GunTrim"], new Vector3(0f, 0.04f, 0.10f), new Vector3(0.06f, 0.06f, 0.28f));
        // Frame
        CreateGunBox(model, "Frame", mats["GunMetal"], new Vector3(0f, 0.01f, 0.08f), new Vector3(0.055f, 0.04f, 0.24f));
        // Barrel Tip
        CreateGunBox(model, "Barrel", mats["GunMetal"], new Vector3(0f, 0.04f, 0.23f), new Vector3(0.035f, 0.035f, 0.08f));
        // Grip
        CreateGunBox(model, "Grip", mats["GunMetal"], new Vector3(0f, -0.06f, 0.02f), new Vector3(0.05f, 0.13f, 0.07f), new Vector3(-18f, 0f, 0f));
        // Trigger Guard
        CreateGunBox(model, "TriggerGuard", mats["GunTrim"], new Vector3(0f, -0.02f, 0.08f), new Vector3(0.03f, 0.04f, 0.05f));
        // Front Sight
        CreateGunBox(model, "FrontSight", mats["AccentGold"], new Vector3(0f, 0.075f, 0.22f), new Vector3(0.012f, 0.02f, 0.015f));

        GameObject muzzle = new GameObject("MuzzlePoint");
        muzzle.transform.SetParent(root.transform, false);
        muzzle.transform.localPosition = new Vector3(0f, 0.04f, 0.26f);

        var flashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleFX/Prefabs/FX_Fireworks_Yellow_Small.prefab");
        ParticleSystem flashPs = null;
        if (flashPrefab != null)
        {
            var flashObj = Object.Instantiate(flashPrefab, muzzle.transform);
            flashObj.name = "MuzzleFlashFX";
            flashObj.transform.localPosition = Vector3.zero;
            flashObj.transform.localRotation = Quaternion.identity;
            flashPs = flashObj.GetComponent<ParticleSystem>();
        }

        var so = new SerializedObject(weapon);
        so.FindProperty("weaponName").stringValue       = "Heavy Pistol";
        so.FindProperty("damage").floatValue           = 65f;
        so.FindProperty("range").floatValue            = 80f;
        so.FindProperty("fireRate").floatValue         = 0.28f;
        so.FindProperty("isAutomatic").boolValue       = false;
        so.FindProperty("reloadTime").floatValue       = 1.4f;
        so.FindProperty("magazineSize").intValue       = 8;
        so.FindProperty("maxReserveAmmo").intValue     = 48;
        so.FindProperty("baseSpread").floatValue       = 0.006f;
        so.FindProperty("sprintSpreadMulti").floatValue= 2.0f;
        so.FindProperty("recoilX").floatValue          = -3.0f;
        so.FindProperty("recoilY").floatValue          = 0.6f;
        so.FindProperty("recoilReturnSpeed").floatValue= 7f;
        so.FindProperty("muzzlePoint").objectReferenceValue = muzzle.transform;
        so.FindProperty("muzzleFlashFX").objectReferenceValue = flashPs;
        so.FindProperty("bulletHolePrefab").objectReferenceValue = bulletHolePrefab;
        so.FindProperty("inputActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsAssetPath);
        so.ApplyModifiedProperties();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void CreateGunBox(GameObject parent, string name, Material mat, Vector3 pos, Vector3 scale, Vector3? rot = null)
    {
        GameObject box = new GameObject(name);
        box.transform.SetParent(parent.transform, false);
        box.transform.localPosition = pos;
        if (rot.HasValue) box.transform.localEulerAngles = rot.Value;
        box.transform.localScale = scale;

        var mf = box.AddComponent<MeshFilter>();
        var mr = box.AddComponent<MeshRenderer>();
        mf.sharedMesh = GetPrimitiveMesh(PrimitiveType.Cube);
        mr.sharedMaterial = mat;
        // NO COLLIDER ON GUN VIEWMODEL!
    }

    private static GameObject CreateTargetEnemyPrefab(Dictionary<string, Material> mats)
    {
        string path = $"{PrefabsFolder}/TargetEnemy.prefab";
        GameObject root = new GameObject("TargetEnemy");
        root.layer = 0; // Default

        // Torso capsule
        var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        torso.name = "Body";
        torso.transform.SetParent(root.transform, false);
        torso.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        torso.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
        torso.GetComponent<MeshRenderer>().sharedMaterial = mats["Enemy"];
        Object.DestroyImmediate(torso.GetComponent<Collider>());

        // Stand / Base
        var stand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stand.name = "Stand";
        stand.transform.SetParent(root.transform, false);
        stand.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        stand.transform.localScale = new Vector3(0.8f, 0.15f, 0.8f);
        stand.GetComponent<MeshRenderer>().sharedMaterial = mats["WallAccent"];
        Object.DestroyImmediate(stand.GetComponent<Collider>());

        // Root collider for hit detection
        var col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.1f, 0f);
        col.radius = 0.45f;
        col.height = 2.1f;

        // FPSEnemy component
        var enemy = root.AddComponent<FPSEnemy>();
        var hitVFX = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleFX/Prefabs/FX_BloodSplatter.prefab");
        var so = new SerializedObject(enemy);
        so.FindProperty("maxHealth").floatValue = 100f;
        so.FindProperty("destroyDelay").floatValue = 4f;
        so.FindProperty("hitEffectPrefab").objectReferenceValue = hitVFX;
        so.ApplyModifiedProperties();

        // 3D Billboard Label
        AttachWorldLabel(root, "TARGET  100 HP", new Vector3(0f, 2.3f, 0f), 12f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateKeycardPrefab(Dictionary<string, Material> mats)
    {
        string path = $"{PrefabsFolder}/Pickup_Keycard.prefab";
        GameObject root = new GameObject("Pickup_Keycard");

        // Keycard body
        var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
        card.name = "KeycardVisual";
        card.transform.SetParent(root.transform, false);
        card.transform.localScale = new Vector3(0.35f, 0.05f, 0.5f);
        card.GetComponent<MeshRenderer>().sharedMaterial = mats["AccentGold"];
        Object.DestroyImmediate(card.GetComponent<Collider>());

        // Trigger collider
        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(0.8f, 0.8f, 0.8f);

        // PickupItem script
        var pickup = root.AddComponent<PickupItem>();
        var so = new SerializedObject(pickup);
        so.FindProperty("itemId").stringValue      = "key_armory";
        so.FindProperty("displayName").stringValue = "Armory Keycard";
        so.FindProperty("quantity").intValue       = 1;
        so.FindProperty("destroyOnPickup").boolValue= true;
        so.ApplyModifiedProperties();

        AttachWorldLabel(root, "ARMORY KEYCARD", new Vector3(0f, 0.5f, 0f), 8f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateAmmoPrefab(Dictionary<string, Material> mats)
    {
        string path = $"{PrefabsFolder}/Pickup_Ammo.prefab";
        GameObject root = new GameObject("Pickup_Ammo");

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "AmmoBox";
        box.transform.SetParent(root.transform, false);
        box.transform.localScale = new Vector3(0.45f, 0.35f, 0.65f);
        box.GetComponent<MeshRenderer>().sharedMaterial = mats["AmmoGreen"];
        Object.DestroyImmediate(box.GetComponent<Collider>());

        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(0.8f, 0.8f, 0.8f);

        var pickup = root.AddComponent<PickupAmmo>();
        var so = new SerializedObject(pickup);
        so.FindProperty("ammoAmount").intValue     = 60;
        so.FindProperty("displayName").stringValue = "Rifle Ammo";
        so.FindProperty("destroyOnPickup").boolValue = true;
        so.ApplyModifiedProperties();

        AttachWorldLabel(root, "+60 AMMO", new Vector3(0f, 0.5f, 0f), 8f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreatePickupWeaponPrefab(Dictionary<string, Material> mats, GameObject weaponPrefab)
    {
        string path = $"{PrefabsFolder}/Pickup_HeavyPistol.prefab";
        GameObject root = new GameObject("Pickup_HeavyPistol");

        // Display Gun Model
        var gunBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gunBody.name = "GunVisual";
        gunBody.transform.SetParent(root.transform, false);
        gunBody.transform.localScale = new Vector3(0.1f, 0.2f, 0.45f);
        gunBody.GetComponent<MeshRenderer>().sharedMaterial = mats["GunTrim"];
        Object.DestroyImmediate(gunBody.GetComponent<Collider>());

        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(1f, 0.8f, 1f);

        var pickup = root.AddComponent<PickupWeapon>();
        var so = new SerializedObject(pickup);
        so.FindProperty("weaponPrefab").objectReferenceValue = weaponPrefab;
        so.FindProperty("displayName").stringValue          = "Heavy Pistol";
        so.FindProperty("destroyOnPickup").boolValue        = true;
        so.ApplyModifiedProperties();

        AttachWorldLabel(root, "HEAVY PISTOL", new Vector3(0f, 0.5f, 0f), 8f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateDoorPrefab(Dictionary<string, Material> mats, bool isLocked, string doorName, string keyId)
    {
        string path = $"{PrefabsFolder}/{(isLocked ? "Door_Locked" : "Door_Unlocked")}.prefab";
        GameObject root = new GameObject(doorName);

        // Frame
        var frameLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frameLeft.name = "FrameLeft";
        frameLeft.transform.SetParent(root.transform, false);
        frameLeft.transform.localPosition = new Vector3(-1.15f, 1.75f, 0f);
        frameLeft.transform.localScale = new Vector3(0.3f, 3.5f, 0.3f);
        frameLeft.GetComponent<MeshRenderer>().sharedMaterial = mats["Pillar"];

        var frameRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frameRight.name = "FrameRight";
        frameRight.transform.SetParent(root.transform, false);
        frameRight.transform.localPosition = new Vector3(1.15f, 1.75f, 0f);
        frameRight.transform.localScale = new Vector3(0.3f, 3.5f, 0.3f);
        frameRight.GetComponent<MeshRenderer>().sharedMaterial = mats["Pillar"];

        var frameTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frameTop.name = "FrameTop";
        frameTop.transform.SetParent(root.transform, false);
        frameTop.transform.localPosition = new Vector3(0f, 3.35f, 0f);
        frameTop.transform.localScale = new Vector3(2.6f, 0.3f, 0.3f);
        frameTop.GetComponent<MeshRenderer>().sharedMaterial = mats["Pillar"];

        // Hinge Anchor for rotation
        GameObject hinge = new GameObject("Hinge");
        hinge.transform.SetParent(root.transform, false);
        hinge.transform.localPosition = new Vector3(-1.0f, 0f, 0f);

        // Door Slab
        var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = "DoorSlab";
        slab.transform.SetParent(hinge.transform, false);
        slab.transform.localPosition = new Vector3(1.0f, 1.6f, 0f);
        slab.transform.localScale = new Vector3(2.0f, 3.2f, 0.12f);
        slab.GetComponent<MeshRenderer>().sharedMaterial = isLocked ? mats["AccentRed"] : mats["AccentBlue"];

        // InteractableDoor on Hinge
        var doorComp = hinge.AddComponent<InteractableDoor>();
        var so = new SerializedObject(doorComp);
        so.FindProperty("displayName").stringValue    = doorName;
        so.FindProperty("requiredItemId").stringValue = keyId;
        so.FindProperty("requiredItemName").stringValue = "Armory Keycard";
        so.FindProperty("proceduralMotion").boolValue = true;
        so.FindProperty("openEulerOffset").vector3Value = new Vector3(0f, -90f, 0f);
        so.FindProperty("motionSpeed").floatValue = 3.5f;
        so.ApplyModifiedProperties();

        AttachWorldLabel(hinge, isLocked ? "[LOCKED DOOR]" : "[CORRIDOR DOOR]", new Vector3(1f, 3.1f, 0f), 8f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void AttachWorldLabel(GameObject parent, string text, Vector3 localPos, float range = 8f)
    {
        GameObject labelGo = new GameObject("WorldLabel");
        labelGo.transform.SetParent(parent.transform, false);
        labelGo.transform.localPosition = localPos;

        var tmp = labelGo.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 4f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.font = TMP_Settings.defaultFontAsset;

        var wl = labelGo.AddComponent<WorldLabel>();
        var so = new SerializedObject(wl);
        so.FindProperty("visibleRange").floatValue = range;
        so.FindProperty("floatSpeed").floatValue   = 0.8f;
        so.FindProperty("floatAmount").floatValue  = 0.08f;
        so.ApplyModifiedProperties();
    }

    // ── 3. Clear Scene ───────────────────────────────────────────────────────
    private static void ClearOldSceneObjects()
    {
        string[] namesToDelete = { "Plane", "Arena", "hole", "Canvas", "EventSystem" };
        foreach (var n in namesToDelete)
        {
            var go = GameObject.Find(n);
            if (go != null) Object.DestroyImmediate(go);
        }
    }

    // ── 4. Build Environment ─────────────────────────────────────────────────
    private static void BuildEnvironment(
        Dictionary<string, Material> mats,
        GameObject targetPrefab,
        GameObject keyPrefab,
        GameObject ammoPrefab,
        GameObject gunPickupPrefab,
        GameObject doorUnlocked,
        GameObject doorLocked)
    {
        GameObject arenaRoot = new GameObject("Arena");

        // 4.1 Main Floor (Terrain layer: 6 for FPS ground check)
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor_Main";
        floor.layer = 6;
        floor.transform.SetParent(arenaRoot.transform, false);
        floor.transform.position = new Vector3(0f, -0.5f, 0f);
        floor.transform.localScale = new Vector3(44f, 1f, 44f);
        floor.GetComponent<MeshRenderer>().sharedMaterial = mats["Floor"];

        // 4.2 Perimeter Walls (4m high)
        CreateWall(arenaRoot, "Wall_North", mats["Wall"], new Vector3(0f, 2f, 22f), new Vector3(44f, 5f, 1f));
        CreateWall(arenaRoot, "Wall_South", mats["Wall"], new Vector3(0f, 2f, -22f), new Vector3(44f, 5f, 1f));
        CreateWall(arenaRoot, "Wall_East",  mats["Wall"], new Vector3(22f, 2f, 0f), new Vector3(1f, 5f, 44f));
        CreateWall(arenaRoot, "Wall_West",  mats["Wall"], new Vector3(-22f, 2f, 0f), new Vector3(1f, 5f, 44f));

        // Wall Accent Strips
        CreateWall(arenaRoot, "Trim_North", mats["AccentRed"], new Vector3(0f, 0.2f, 21.4f), new Vector3(44f, 0.4f, 0.2f));
        CreateWall(arenaRoot, "Trim_South", mats["AccentRed"], new Vector3(0f, 0.2f, -21.4f), new Vector3(44f, 0.4f, 0.2f));

        // 4.3 Spawn Platform & Controls Billboard
        var spawnPad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        spawnPad.name = "SpawnPad";
        spawnPad.layer = 6;
        spawnPad.transform.SetParent(arenaRoot.transform, false);
        spawnPad.transform.position = new Vector3(0f, 0.05f, -15f);
        spawnPad.transform.localScale = new Vector3(6f, 0.1f, 6f);
        spawnPad.GetComponent<MeshRenderer>().sharedMaterial = mats["Platform"];

        // 3D Controls Sign on South Wall
        CreateControlsSign(arenaRoot, new Vector3(0f, 3.2f, -21.3f));

        // 4.4 Shooting Range Lane (Center-North: z=4 to z=18)
        // Range Divider Pillars
        CreatePillar(arenaRoot, mats["Pillar"], new Vector3(-9f, 2f, 5f));
        CreatePillar(arenaRoot, mats["Pillar"], new Vector3(9f, 2f, 5f));
        CreatePillar(arenaRoot, mats["Pillar"], new Vector3(-9f, 2f, 18f));
        CreatePillar(arenaRoot, mats["Pillar"], new Vector3(9f, 2f, 18f));

        // Range Banner
        Create3DText(arenaRoot, "SHOOTING RANGE", new Vector3(0f, 4f, 5f), 5f, Color.cyan);

        // Target Dummies at various distances
        SpawnTarget(targetPrefab, arenaRoot, new Vector3(-4f, 0f, 8f), "Target_Near_Left");
        SpawnTarget(targetPrefab, arenaRoot, new Vector3(4f, 0f, 10f), "Target_Near_Right");
        SpawnTarget(targetPrefab, arenaRoot, new Vector3(0f, 0f, 15f), "Target_Mid");
        SpawnTarget(targetPrefab, arenaRoot, new Vector3(-5f, 1.2f, 19f), "Target_Elevated_Far");

        // Target Platform for the far elevated target
        var targetPlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        targetPlatform.layer = 6;
        targetPlatform.name = "TargetPlat";
        targetPlatform.transform.SetParent(arenaRoot.transform, false);
        targetPlatform.transform.position = new Vector3(-5f, 0.6f, 19f);
        targetPlatform.transform.localScale = new Vector3(3f, 1.2f, 3f);
        targetPlatform.GetComponent<MeshRenderer>().sharedMaterial = mats["Platform"];

        // 4.5 Parkour / Agility Course (West Side: x = -15)
        Create3DText(arenaRoot, "AGILITY & CROUCH COURSE", new Vector3(-15f, 4f, -4f), 4f, Color.yellow);

        // Low Clearance Tunnel (Requires Crouch!)
        var tunnelL = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tunnelL.layer = 6;
        tunnelL.transform.SetParent(arenaRoot.transform, false);
        tunnelL.transform.position = new Vector3(-17f, 1f, -4f);
        tunnelL.transform.localScale = new Vector3(1f, 2f, 6f);
        tunnelL.GetComponent<MeshRenderer>().sharedMaterial = mats["Wall"];

        var tunnelR = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tunnelR.layer = 6;
        tunnelR.transform.SetParent(arenaRoot.transform, false);
        tunnelR.transform.position = new Vector3(-13f, 1f, -4f);
        tunnelR.transform.localScale = new Vector3(1f, 2f, 6f);
        tunnelR.GetComponent<MeshRenderer>().sharedMaterial = mats["Wall"];

        var tunnelRoof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tunnelRoof.transform.SetParent(arenaRoot.transform, false);
        tunnelRoof.transform.position = new Vector3(-15f, 1.55f, -4f); // 1.55m height: standing is 2m so must crouch!
        tunnelRoof.transform.localScale = new Vector3(4f, 0.3f, 6f);
        tunnelRoof.GetComponent<MeshRenderer>().sharedMaterial = mats["AccentRed"];

        Create3DText(arenaRoot, "CROUCH UNDER [CTRL]", new Vector3(-15f, 1.9f, -7.1f), 3f, Color.white);

        // Jumping Step Boxes (Leading up to observation deck)
        CreateJumpBox(arenaRoot, mats["Platform"], new Vector3(-15f, 0.4f, 2f), new Vector3(2.5f, 0.8f, 2.5f));
        CreateJumpBox(arenaRoot, mats["Platform"], new Vector3(-15f, 0.9f, 6f), new Vector3(2.5f, 1.8f, 2.5f));
        CreateJumpBox(arenaRoot, mats["Platform"], new Vector3(-15f, 1.4f, 10f), new Vector3(2.5f, 2.8f, 2.5f));

        // Observation Deck
        var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
        deck.layer = 6;
        deck.transform.SetParent(arenaRoot.transform, false);
        deck.transform.position = new Vector3(-15f, 2.6f, 16f);
        deck.transform.localScale = new Vector3(6f, 0.4f, 6f);
        deck.GetComponent<MeshRenderer>().sharedMaterial = mats["Platform"];

        // 4.6 Interactive Corridor & Armory (East Side: x = 12 to 21)
        // Partition wall separating arena from corridor
        CreateWall(arenaRoot, "CorridorWall_South", mats["Wall"], new Vector3(12f, 2f, -12f), new Vector3(0.5f, 4f, 18f));
        CreateWall(arenaRoot, "CorridorWall_North", mats["Wall"], new Vector3(12f, 2f, 11f), new Vector3(0.5f, 4f, 18f));

        // Door 1: Unlocked Corridor Entry Door at (12, 0, -3)
        var door1 = (GameObject)PrefabUtility.InstantiatePrefab(doorUnlocked);
        door1.transform.SetParent(arenaRoot.transform, false);
        door1.transform.position = new Vector3(12f, 0f, -3f);
        door1.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        Create3DText(arenaRoot, "CORRIDOR ENTRANCE [E]", new Vector3(11.6f, 3.8f, -3f), 3.5f, Color.green);

        // Inside Corridor: Pedestal with Keycard
        var keyPedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        keyPedestal.layer = 6;
        keyPedestal.transform.SetParent(arenaRoot.transform, false);
        keyPedestal.transform.position = new Vector3(17f, 0.45f, -3f);
        keyPedestal.transform.localScale = new Vector3(0.9f, 0.45f, 0.9f);
        keyPedestal.GetComponent<MeshRenderer>().sharedMaterial = mats["Pillar"];

        var keycard = (GameObject)PrefabUtility.InstantiatePrefab(keyPrefab);
        keycard.transform.SetParent(arenaRoot.transform, false);
        keycard.transform.position = new Vector3(17f, 1.05f, -3f);

        // Ammo Pickups in corridor
        var ammo1 = (GameObject)PrefabUtility.InstantiatePrefab(ammoPrefab);
        ammo1.transform.SetParent(arenaRoot.transform, false);
        ammo1.transform.position = new Vector3(17f, 0.2f, -8f);

        var ammo2 = (GameObject)PrefabUtility.InstantiatePrefab(ammoPrefab);
        ammo2.transform.SetParent(arenaRoot.transform, false);
        ammo2.transform.position = new Vector3(17f, 0.2f, -10f);

        // Partition dividing Corridor from Locked Armory at z = 2
        CreateWall(arenaRoot, "ArmoryPartition", mats["Wall"], new Vector3(17f, 2f, 2f), new Vector3(9f, 4f, 0.5f));

        // Door 2: Locked Armory Door at (17, 0, 2)
        var door2 = (GameObject)PrefabUtility.InstantiatePrefab(doorLocked);
        door2.transform.SetParent(arenaRoot.transform, false);
        door2.transform.position = new Vector3(17f, 0f, 2f);

        Create3DText(arenaRoot, "LOCKED ARMORY [KEY REQUIRED]", new Vector3(17f, 3.8f, 1.6f), 3.5f, Color.red);

        // Inside Locked Armory (z = 4 to 18):
        // Weapon Display Pedestal with Heavy Pistol
        var gunPedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gunPedestal.layer = 6;
        gunPedestal.transform.SetParent(arenaRoot.transform, false);
        gunPedestal.transform.position = new Vector3(17f, 0.5f, 8f);
        gunPedestal.transform.localScale = new Vector3(1.2f, 1.0f, 1.2f);
        gunPedestal.GetComponent<MeshRenderer>().sharedMaterial = mats["AccentGold"];

        var gunPickup = (GameObject)PrefabUtility.InstantiatePrefab(gunPickupPrefab);
        gunPickup.transform.SetParent(arenaRoot.transform, false);
        gunPickup.transform.position = new Vector3(17f, 1.15f, 8f);

        // Heavy Target inside armory to test new gun
        SpawnTarget(targetPrefab, arenaRoot, new Vector3(17f, 0f, 14f), "Armory_Heavy_Target");

        // Extra ammo in armory
        var ammo3 = (GameObject)PrefabUtility.InstantiatePrefab(ammoPrefab);
        ammo3.transform.SetParent(arenaRoot.transform, false);
        ammo3.transform.position = new Vector3(19f, 0.2f, 8f);
    }

    private static void CreateWall(GameObject parent, string name, Material mat, Vector3 pos, Vector3 scale)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.layer = 6; // Terrain/solid
        wall.transform.SetParent(parent.transform, false);
        wall.transform.position = pos;
        wall.transform.localScale = scale;
        wall.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void CreatePillar(GameObject parent, Material mat, Vector3 pos)
    {
        var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pillar.layer = 6;
        pillar.transform.SetParent(parent.transform, false);
        pillar.transform.position = pos;
        pillar.transform.localScale = new Vector3(0.8f, 2f, 0.8f);
        pillar.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void CreateJumpBox(GameObject parent, Material mat, Vector3 pos, Vector3 scale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.layer = 6;
        box.transform.SetParent(parent.transform, false);
        box.transform.position = pos;
        box.transform.localScale = scale;
        box.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void SpawnTarget(GameObject prefab, GameObject parent, Vector3 pos, string name)
    {
        var target = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        target.name = name;
        target.transform.SetParent(parent.transform, false);
        target.transform.position = pos;
    }

    private static void Create3DText(GameObject parent, string text, Vector3 pos, float size, Color color)
    {
        GameObject go = new GameObject("Text3D_" + text);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.font = TMP_Settings.defaultFontAsset;
    }

    private static void CreateControlsSign(GameObject parent, Vector3 pos)
    {
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "ControlsBoard";
        board.transform.SetParent(parent.transform, false);
        board.transform.position = pos;
        board.transform.localScale = new Vector3(16f, 3.2f, 0.1f);
        board.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_WallAccent.mat");

        GameObject textGo = new GameObject("ControlsText");
        textGo.transform.SetParent(board.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 0f, -0.6f);

        var tmp = textGo.AddComponent<TextMeshPro>();
        tmp.text = "<b><color=#FFD166>REDLINE FPS PLACEHOLDER ARENA</color></b>\n" +
                   "<size=65%>[<b>W A S D</b>] Move    [<b>L-SHIFT</b>] Sprint    [<b>L-CTRL</b>] Crouch    [<b>SPACE</b>] Jump\n" +
                   "[<b>LMB</b>] Fire Gun    [<b>R</b>] Reload    [<b>MOUSE SCROLL</b>] Switch Weapon\n" +
                   "[<b>E</b>] Interact (Doors/Pickups)    [<b>TAB</b>] Key Items Inventory</size>";
        tmp.fontSize = 3.6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.font = TMP_Settings.defaultFontAsset;
    }

    // ── 5. Build UI Canvas ───────────────────────────────────────────────────
    private static GameObject BuildCanvasUI()
    {
        // Event System
        var esGo = GameObject.Find("EventSystem");
        if (esGo == null) esGo = new GameObject("EventSystem");
        if (esGo.GetComponent<EventSystem>() == null) esGo.AddComponent<EventSystem>();
        var uiModule = esGo.GetComponent<InputSystemUIInputModule>();
        if (uiModule == null) uiModule = esGo.AddComponent<InputSystemUIInputModule>();
        uiModule.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsAssetPath);

        // Canvas
        GameObject canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();

        // 5.1 FPS HUD
        var hud = canvasGo.AddComponent<FPSHUD>();

        // Crosshair
        GameObject crosshairRoot = new GameObject("CrosshairRoot", typeof(RectTransform));
        crosshairRoot.transform.SetParent(canvasGo.transform, false);
        var xhairRt = crosshairRoot.GetComponent<RectTransform>();
        xhairRt.sizeDelta = new Vector2(30, 30);
        xhairRt.anchoredPosition = Vector2.zero;

        // Crosshair center dot
        CreateUIDot(crosshairRoot, "Dot", Vector2.zero, new Vector2(4, 4), new Color(1, 1, 1, 0.8f));
        // Crosshair 4 bars
        CreateUIBar(crosshairRoot, "Top",    new Vector2(0, 12),  new Vector2(2, 10), Color.white);
        CreateUIBar(crosshairRoot, "Bottom", new Vector2(0, -12), new Vector2(2, 10), Color.white);
        CreateUIBar(crosshairRoot, "Left",   new Vector2(-12, 0), new Vector2(10, 2), Color.white);
        CreateUIBar(crosshairRoot, "Right",  new Vector2(12, 0),  new Vector2(10, 2), Color.white);

        // Hit Marker (centered)
        GameObject hitMarkerGo = new GameObject("HitMarker", typeof(RectTransform), typeof(Image));
        hitMarkerGo.transform.SetParent(canvasGo.transform, false);
        var hitRt = hitMarkerGo.GetComponent<RectTransform>();
        hitRt.sizeDelta = new Vector2(24, 24);
        hitRt.anchoredPosition = Vector2.zero;
        var hitImg = hitMarkerGo.GetComponent<Image>();
        hitImg.color = new Color(1f, 0.2f, 0.2f, 0.9f);
        hitImg.enabled = false;

        // Bottom-Right Ammo Panel
        GameObject ammoPanel = new GameObject("AmmoPanel", typeof(RectTransform), typeof(Image));
        ammoPanel.transform.SetParent(canvasGo.transform, false);
        var ammoRt = ammoPanel.GetComponent<RectTransform>();
        ammoRt.anchorMin = new Vector2(1, 0);
        ammoRt.anchorMax = new Vector2(1, 0);
        ammoRt.pivot     = new Vector2(1, 0);
        ammoRt.anchoredPosition = new Vector2(-40, 40);
        ammoRt.sizeDelta = new Vector2(240, 90);
        ammoPanel.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.14f, 0.85f);

        // Ammo Text
        GameObject ammoTextGo = new GameObject("AmmoText", typeof(RectTransform), typeof(TextMeshProUGUI));
        ammoTextGo.transform.SetParent(ammoPanel.transform, false);
        var ammoTextRt = ammoTextGo.GetComponent<RectTransform>();
        ammoTextRt.anchorMin = Vector2.zero;
        ammoTextRt.anchorMax = Vector2.one;
        ammoTextRt.offsetMin = new Vector2(15, 15);
        ammoTextRt.offsetMax = new Vector2(-15, -15);
        var ammoTmp = ammoTextGo.GetComponent<TextMeshProUGUI>();
        ammoTmp.text = "30 <size=60%>/ 180</size>";
        ammoTmp.fontSize = 42;
        ammoTmp.alignment = TextAlignmentOptions.Right;
        ammoTmp.color = Color.white;
        ammoTmp.font = TMP_Settings.defaultFontAsset;

        // Reload Prompt (Center-Low)
        GameObject reloadGo = new GameObject("ReloadPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
        reloadGo.transform.SetParent(canvasGo.transform, false);
        var reloadRt = reloadGo.GetComponent<RectTransform>();
        reloadRt.anchoredPosition = new Vector2(0, -110);
        reloadRt.sizeDelta = new Vector2(300, 50);
        var reloadTmp = reloadGo.GetComponent<TextMeshProUGUI>();
        reloadTmp.text = "<b>RELOADING...</b>";
        reloadTmp.fontSize = 26;
        reloadTmp.alignment = TextAlignmentOptions.Center;
        reloadTmp.color = new Color(1f, 0.75f, 0.1f);
        reloadTmp.font = TMP_Settings.defaultFontAsset;
        reloadGo.SetActive(false);

        // Wire FPSHUD SerializedObject
        var soHud = new SerializedObject(hud);
        soHud.FindProperty("crosshairRoot").objectReferenceValue       = xhairRt;
        soHud.FindProperty("ammoText").objectReferenceValue            = ammoTmp;
        soHud.FindProperty("reloadPromptText").objectReferenceValue    = reloadTmp;
        soHud.FindProperty("hitMarkerImage").objectReferenceValue      = hitImg;
        soHud.ApplyModifiedProperties();

        // 5.2 FPS Inventory UI
        var invUI = canvasGo.AddComponent<FPSInventoryUI>();

        // Interact Prompt Panel (Center-Low: y = -65)
        GameObject promptRoot = new GameObject("InteractPrompt", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        promptRoot.transform.SetParent(canvasGo.transform, false);
        var promptRt = promptRoot.GetComponent<RectTransform>();
        promptRt.anchoredPosition = new Vector2(0, -65);
        promptRt.sizeDelta = new Vector2(400, 50);
        promptRoot.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.12f, 0.9f);
        var promptCg = promptRoot.GetComponent<CanvasGroup>();

        // Key Hint "[E]"
        GameObject keyHintGo = new GameObject("KeyHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        keyHintGo.transform.SetParent(promptRoot.transform, false);
        var keyHintRt = keyHintGo.GetComponent<RectTransform>();
        keyHintRt.anchorMin = new Vector2(0, 0);
        keyHintRt.anchorMax = new Vector2(0.2f, 1);
        keyHintRt.offsetMin = Vector2.zero;
        keyHintRt.offsetMax = Vector2.zero;
        var keyHintTmp = keyHintGo.GetComponent<TextMeshProUGUI>();
        keyHintTmp.text = "[E]";
        keyHintTmp.fontSize = 24;
        keyHintTmp.alignment = TextAlignmentOptions.Center;
        keyHintTmp.color = new Color(1f, 0.85f, 0.2f);
        keyHintTmp.font = TMP_Settings.defaultFontAsset;

        // Prompt Text
        GameObject promptTextGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
        promptTextGo.transform.SetParent(promptRoot.transform, false);
        var promptTextRt = promptTextGo.GetComponent<RectTransform>();
        promptTextRt.anchorMin = new Vector2(0.2f, 0);
        promptTextRt.anchorMax = new Vector2(1, 1);
        promptTextRt.offsetMin = Vector2.zero;
        promptTextRt.offsetMax = Vector2.zero;
        var promptTextTmp = promptTextGo.GetComponent<TextMeshProUGUI>();
        promptTextTmp.text = "Interact";
        promptTextTmp.fontSize = 20;
        promptTextTmp.alignment = TextAlignmentOptions.Left;
        promptTextTmp.color = Color.white;
        promptTextTmp.font = TMP_Settings.defaultFontAsset;

        // Pickup Notification (Top-Center)
        GameObject notifRoot = new GameObject("Notification", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        notifRoot.transform.SetParent(canvasGo.transform, false);
        var notifRt = notifRoot.GetComponent<RectTransform>();
        notifRt.anchorMin = new Vector2(0.5f, 1f);
        notifRt.anchorMax = new Vector2(0.5f, 1f);
        notifRt.pivot     = new Vector2(0.5f, 1f);
        notifRt.anchoredPosition = new Vector2(0, -60);
        notifRt.sizeDelta = new Vector2(450, 48);
        notifRoot.GetComponent<Image>().color = new Color(0.12f, 0.35f, 0.2f, 0.9f);

        GameObject notifTextGo = new GameObject("NotifText", typeof(RectTransform), typeof(TextMeshProUGUI));
        notifTextGo.transform.SetParent(notifRoot.transform, false);
        var notifTextRt = notifTextGo.GetComponent<RectTransform>();
        notifTextRt.anchorMin = Vector2.zero;
        notifTextRt.anchorMax = Vector2.one;
        notifTextRt.offsetMin = Vector2.zero;
        notifTextRt.offsetMax = Vector2.zero;
        var notifTmp = notifTextGo.GetComponent<TextMeshProUGUI>();
        notifTmp.text = "Picked up item";
        notifTmp.fontSize = 20;
        notifTmp.alignment = TextAlignmentOptions.Center;
        notifTmp.color = Color.white;
        notifTmp.font = TMP_Settings.defaultFontAsset;
        notifRoot.SetActive(false);

        // Inventory Panel (TAB Modal)
        GameObject invPanel = new GameObject("InventoryPanel", typeof(RectTransform), typeof(Image));
        invPanel.transform.SetParent(canvasGo.transform, false);
        var invPanelRt = invPanel.GetComponent<RectTransform>();
        invPanelRt.sizeDelta = new Vector2(480, 520);
        invPanelRt.anchoredPosition = Vector2.zero;
        invPanel.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.12f, 0.95f);

        // Header Title
        GameObject invTitleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        invTitleGo.transform.SetParent(invPanel.transform, false);
        var invTitleRt = invTitleGo.GetComponent<RectTransform>();
        invTitleRt.anchorMin = new Vector2(0, 1);
        invTitleRt.anchorMax = new Vector2(1, 1);
        invTitleRt.pivot     = new Vector2(0.5f, 1);
        invTitleRt.sizeDelta = new Vector2(0, 60);
        invTitleRt.anchoredPosition = Vector2.zero;
        var invTitleTmp = invTitleGo.GetComponent<TextMeshProUGUI>();
        invTitleTmp.text = "<b>KEY ITEMS INVENTORY</b>\n<size=50%>[TAB] to Close</size>";
        invTitleTmp.fontSize = 22;
        invTitleTmp.alignment = TextAlignmentOptions.Center;
        invTitleTmp.color = Color.white;
        invTitleTmp.font = TMP_Settings.defaultFontAsset;

        // Item List Parent (Vertical layout)
        GameObject listParent = new GameObject("ItemList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        listParent.transform.SetParent(invPanel.transform, false);
        var listRt = listParent.GetComponent<RectTransform>();
        listRt.anchorMin = Vector2.zero;
        listRt.anchorMax = Vector2.one;
        listRt.offsetMin = new Vector2(20, 20);
        listRt.offsetMax = new Vector2(-20, -70);
        var vlg = listParent.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;

        // Item Entry Prefab
        GameObject entryPrefab = CreateItemEntryPrefab();

        // Wire FPSInventoryUI
        var soInv = new SerializedObject(invUI);
        soInv.FindProperty("interactPromptRoot").objectReferenceValue  = promptRoot;
        soInv.FindProperty("interactPromptText").objectReferenceValue  = promptTextTmp;
        soInv.FindProperty("interactKeyHint").objectReferenceValue     = keyHintTmp;
        soInv.FindProperty("interactPromptGroup").objectReferenceValue = promptCg;
        soInv.FindProperty("inventoryPanel").objectReferenceValue      = invPanel;
        soInv.FindProperty("itemListParent").objectReferenceValue      = listParent.transform;
        soInv.FindProperty("itemEntryPrefab").objectReferenceValue     = entryPrefab;
        soInv.FindProperty("notificationRoot").objectReferenceValue    = notifRoot;
        soInv.FindProperty("notificationText").objectReferenceValue    = notifTmp;
        soInv.ApplyModifiedProperties();

        return canvasGo;
    }

    private static void CreateUIDot(GameObject parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
    }

    private static void CreateUIBar(GameObject parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
    }

    private static GameObject CreateItemEntryPrefab()
    {
        string path = $"{PrefabsFolder}/UI_ItemEntry.prefab";
        GameObject root = new GameObject("UI_ItemEntry", typeof(RectTransform), typeof(Image));
        var rt = root.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0, 44);
        root.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.22f, 0.9f);

        // Name
        GameObject nameGo = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
        nameGo.transform.SetParent(root.transform, false);
        var nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(0, 0);
        nameRt.anchorMax = new Vector2(0.8f, 1);
        nameRt.offsetMin = new Vector2(15, 0);
        nameRt.offsetMax = Vector2.zero;
        var nameTmp = nameGo.GetComponent<TextMeshProUGUI>();
        nameTmp.fontSize = 18;
        nameTmp.alignment = TextAlignmentOptions.MidlineLeft;
        nameTmp.color = Color.white;
        nameTmp.font = TMP_Settings.defaultFontAsset;

        // Count
        GameObject countGo = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
        countGo.transform.SetParent(root.transform, false);
        var countRt = countGo.GetComponent<RectTransform>();
        countRt.anchorMin = new Vector2(0.8f, 0);
        countRt.anchorMax = new Vector2(1, 1);
        countRt.offsetMin = Vector2.zero;
        countRt.offsetMax = new Vector2(-15, 0);
        var countTmp = countGo.GetComponent<TextMeshProUGUI>();
        countTmp.fontSize = 18;
        countTmp.alignment = TextAlignmentOptions.MidlineRight;
        countTmp.color = new Color(1f, 0.8f, 0.2f);
        countTmp.font = TMP_Settings.defaultFontAsset;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ── 6. Setup Player ──────────────────────────────────────────────────────
    private static GameObject SetupPlayer(GameObject riflePrefab, GameObject canvasGo)
    {
        GameObject player = GameObject.Find("Capsule");
        if (player == null) player = GameObject.Find("Player");
        if (player == null)
        {
            player = new GameObject("Player");
            player.AddComponent<CharacterController>();
        }
        player.name = "Player";
        player.layer = 0; // Default

        // Position at spawn point
        player.transform.position = new Vector3(0f, 1.1f, -15f);
        player.transform.rotation = Quaternion.identity;

        // Remove old CapsuleCollider & MeshRenderer so body is invisible/non-blocking
        var capCol = player.GetComponent<CapsuleCollider>();
        if (capCol != null) Object.DestroyImmediate(capCol);

        var mr = player.GetComponent<MeshRenderer>();
        if (mr != null) Object.DestroyImmediate(mr);
        var mf = player.GetComponent<MeshFilter>();
        if (mf != null) Object.DestroyImmediate(mf);

        // CharacterController
        var cc = player.GetComponent<CharacterController>();
        if (cc == null) cc = player.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.5f;
        cc.center = Vector3.zero;

        // Camera
        Transform camTransform = player.transform.Find("Camera");
        Camera cam;
        if (camTransform == null)
        {
            GameObject camGo = new GameObject("Camera");
            camGo.transform.SetParent(player.transform, false);
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";
            camTransform = camGo.transform;
        }
        else
        {
            cam = camTransform.GetComponent<Camera>();
            if (cam == null) cam = camTransform.gameObject.AddComponent<Camera>();
            camTransform.gameObject.tag = "MainCamera";
        }
        camTransform.localPosition = new Vector3(0f, 0.78f, 0.42f);
        camTransform.localRotation = Quaternion.identity;

        // WeaponHolder under Camera
        Transform holderTransform = camTransform.Find("WeaponHolder");
        if (holderTransform == null)
        {
            // Check if there was an old child named "GameObject"
            Transform oldGo = camTransform.Find("GameObject");
            if (oldGo != null)
            {
                oldGo.name = "WeaponHolder";
                holderTransform = oldGo;
            }
            else
            {
                GameObject holderGo = new GameObject("WeaponHolder");
                holderGo.transform.SetParent(camTransform, false);
                holderTransform = holderGo.transform;
            }
        }
        // Classic lower-right hip position
        holderTransform.localPosition = new Vector3(0.28f, -0.24f, 0.45f);
        holderTransform.localRotation = Quaternion.identity;

        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsAssetPath);

        // FPSController
        var ctrl = player.GetComponent<FPSController>();
        if (ctrl == null) ctrl = player.AddComponent<FPSController>();
        var soCtrl = new SerializedObject(ctrl);
        soCtrl.FindProperty("walkSpeed").floatValue          = 5.5f;
        soCtrl.FindProperty("sprintSpeed").floatValue        = 9.5f;
        soCtrl.FindProperty("crouchSpeed").floatValue        = 2.6f;
        soCtrl.FindProperty("jumpHeight").floatValue         = 1.5f;
        soCtrl.FindProperty("gravity").floatValue            = -20f;
        soCtrl.FindProperty("groundDistance").floatValue     = 0.35f;
        soCtrl.FindProperty("groundMask").intValue           = LayerMask.GetMask("Default", "terrain");
        soCtrl.FindProperty("playerCamera").objectReferenceValue   = cam;
        soCtrl.FindProperty("mouseSensitivity").floatValue   = 0.1f;
        soCtrl.FindProperty("weaponHolder").objectReferenceValue   = holderTransform;
        soCtrl.FindProperty("inputActions").objectReferenceValue   = inputAsset;
        soCtrl.ApplyModifiedProperties();

        // PlayerHealth (HP + contact damage + IDamageable)
        var ph = player.GetComponent<PlayerHealth>();
        if (ph == null) ph = player.AddComponent<PlayerHealth>();

        // FPSWeaponManager
        var wm = player.GetComponent<FPSWeaponManager>();
        if (wm == null) wm = player.AddComponent<FPSWeaponManager>();
        var soWm = new SerializedObject(wm);
        var prefabsProp = soWm.FindProperty("weaponPrefabs");
        prefabsProp.ClearArray();
        prefabsProp.InsertArrayElementAtIndex(0);
        prefabsProp.GetArrayElementAtIndex(0).objectReferenceValue = riflePrefab;
        soWm.FindProperty("startingWeaponIndex").intValue = 0;
        soWm.FindProperty("inputActions").objectReferenceValue = inputAsset;
        soWm.ApplyModifiedProperties();

        // FPSInventory
        var inv = player.GetComponent<FPSInventory>();
        if (inv == null) inv = player.AddComponent<FPSInventory>();

        // FPSInteractor
        var interactor = player.GetComponent<FPSInteractor>();
        if (interactor == null) interactor = player.AddComponent<FPSInteractor>();
        var soInt = new SerializedObject(interactor);
        soInt.FindProperty("interactRange").floatValue        = 3.5f;
        soInt.FindProperty("interactLayers").intValue         = ~0;
        soInt.FindProperty("inputActions").objectReferenceValue = inputAsset;
        soInt.FindProperty("inventoryUI").objectReferenceValue  = canvasGo.GetComponent<FPSInventoryUI>();
        soInt.ApplyModifiedProperties();

        return player;
    }

    private static void WireUIAndPlayer(GameObject canvasGo, GameObject playerGo)
    {
        var hud = canvasGo.GetComponent<FPSHUD>();
        var soHud = new SerializedObject(hud);
        soHud.FindProperty("weaponManager").objectReferenceValue = playerGo.GetComponent<FPSWeaponManager>();
        soHud.FindProperty("fpsController").objectReferenceValue = playerGo.GetComponent<FPSController>();
        soHud.ApplyModifiedProperties();

        var invUI = canvasGo.GetComponent<FPSInventoryUI>();
        var soInv = new SerializedObject(invUI);
        soInv.FindProperty("inventory").objectReferenceValue = playerGo.GetComponent<FPSInventory>();
        soInv.ApplyModifiedProperties();
    }

    private static Mesh GetPrimitiveMesh(PrimitiveType type)
    {
        var temp = GameObject.CreatePrimitive(type);
        Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(temp);
        return mesh;
    }
}
