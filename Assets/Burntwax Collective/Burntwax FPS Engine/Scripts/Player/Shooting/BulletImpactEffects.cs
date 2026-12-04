using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Burntwax
{

    public class BulletImpactEffects : MonoBehaviour
    {

        public static BulletImpactEffects Instance;
        public List<SurfaceEffectSO> surfaceEffects;
        [Header("Bullet Decals")]
        [Min(1)] public int maxBulletDecals = 200;
        [Min(0.01f)] public float bulletDecalSize = 0.075f;
        [Min(0.1f)] public float bulletDecalLifetime = 90f;

        private readonly Queue<GameObject> bulletDecals = new Queue<GameObject>();
        private Material bulletDecalMaterial;
        private Mesh bulletDecalMesh;

        void Awake()
        {
            // Do ntDestroyOnLoad(gameObject);
            if (Instance != null)
            {

                Destroy(gameObject);
            }
            Instance = this;
        }

        public void ImpactVFX(string tag, Vector3 position, Quaternion rotation, Transform surface = null)
        {
            SpawnBulletDecal(position, rotation, surface);

            var effect = surfaceEffects.Find(effect => effect.surfaceTag == tag);
            if (effect != null)
            {
                if (effect.vfxPrefab != null)
                    Instantiate(effect.vfxPrefab, position, rotation);


            }
            else
            {
                Debug.LogWarning($"No surface effect found for tag: {tag}");
            }
        }

        private void SpawnBulletDecal(Vector3 position, Quaternion rotation, Transform surface)
        {
            if (IsEntitySurface(surface))
                return;

            if (bulletDecalMaterial == null && !CreateBulletDecalAssets())
                return;

            while (bulletDecals.Count >= maxBulletDecals)
            {
                GameObject oldest = bulletDecals.Dequeue();
                if (oldest != null) Destroy(oldest);
            }

            float size = bulletDecalSize * Random.Range(0.8f, 1.2f);
            GameObject decal = new GameObject("Bullet Impact Decal");
            decal.transform.SetPositionAndRotation(position, rotation);
            decal.transform.localScale = new Vector3(size, size, 1f);
            if (surface != null)
                decal.transform.SetParent(surface, true);

            var filter = decal.AddComponent<MeshFilter>();
            filter.sharedMesh = bulletDecalMesh;
            var renderer = decal.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = bulletDecalMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            bulletDecals.Enqueue(decal);
            Destroy(decal, bulletDecalLifetime);
        }

        private static bool IsEntitySurface(Transform surface)
        {
            if (surface == null)
                return false;

            if (surface.GetComponentInParent<Rigidbody>() != null ||
                surface.GetComponentInParent<CharacterController>() != null ||
                surface.GetComponentInParent<Animator>() != null ||
                surface.GetComponentInParent<NavMeshAgent>() != null)
                return true;

            MonoBehaviour[] behaviours = surface.GetComponentsInParent<MonoBehaviour>(true);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null) continue;

                string typeName = behaviour.GetType().Name;
                if (typeName.Contains("Enemy") || typeName.Contains("NPC") ||
                    typeName.Contains("Player") || typeName.Contains("Character") ||
                    typeName.Contains("Health") || typeName.Contains("Hitbox") ||
                    typeName.Contains("Damageable") || typeName == "Target")
                    return true;
            }

            return surface.tag == "Player" || surface.tag == "Enemy";
        }

        private bool CreateBulletDecalAssets()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("Could not create bullet decals because the URP Unlit shader was not found.");
                return false;
            }

            const int textureSize = 32;
            var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "Runtime Bullet Hole Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float nx = (x + 0.5f) / textureSize * 2f - 1f;
                    float ny = (y + 0.5f) / textureSize * 2f - 1f;
                    float angle = Mathf.Atan2(ny, nx);
                    float radius = Mathf.Sqrt(nx * nx + ny * ny);
                    float edgeNoise = (Mathf.Sin(angle * 7f) + Mathf.Sin(angle * 13f + 1.4f)) * 0.025f;
                    float outerEdge = 0.78f + edgeNoise;
                    float alpha = Mathf.Clamp01((outerEdge - radius) * 14f);
                    float charRing = Mathf.InverseLerp(0.58f + edgeNoise, 0.2f, radius);
                    Color color = Color.Lerp(new Color(0.12f, 0.105f, 0.09f), new Color(0.025f, 0.022f, 0.02f), charRing);
                    color.a = alpha;
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();

            bulletDecalMaterial = new Material(shader) { name = "Runtime Bullet Decal Material" };
            bulletDecalMaterial.SetTexture("_BaseMap", texture);
            bulletDecalMaterial.SetFloat("_Surface", 1f);
            bulletDecalMaterial.SetFloat("_Blend", 0f);
            bulletDecalMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            bulletDecalMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            bulletDecalMaterial.SetFloat("_ZWrite", 0f);
            bulletDecalMaterial.SetOverrideTag("RenderType", "Transparent");
            bulletDecalMaterial.renderQueue = (int)RenderQueue.Transparent;
            bulletDecalMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            bulletDecalMesh = new Mesh { name = "Bullet Impact Decal Quad" };
            bulletDecalMesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f)
            };
            bulletDecalMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            bulletDecalMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            bulletDecalMesh.RecalculateNormals();
            return true;
        }

        public void ImpactAudio(string tag, Vector3 position, Quaternion rotation)
        {
            var effect = surfaceEffects.Find(effect => effect.surfaceTag == tag);

            if (effect != null)
            {
                if (effect.impactSounds != null && effect.impactSounds.Count > 0)
                {
                    AudioClip clip = effect.impactSounds[Random.Range(0, effect.impactSounds.Count)];
                    GameObject tempGO = new GameObject("ImpactAudio");
                    tempGO.transform.position = position;

                    AudioSource audioSource = tempGO.AddComponent<AudioSource>();

                    audioSource.clip = clip;
                    audioSource.volume = effect.volume;

                    audioSource.pitch = Random.Range(0.9f, 1.1f);

                    audioSource.spatialBlend = 1.0f;

                    audioSource.Play();

                    Destroy(tempGO, clip.length / audioSource.pitch);
                }
            }
            else
            {
                Debug.LogWarning($"No surface effect found for tag: {tag}");
            }
        }
    }

}
