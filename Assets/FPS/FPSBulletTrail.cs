using UnityEngine;

/// <summary>Shared orange tracer visuals for instantaneous hitscan bullets.</summary>
public sealed class FPSBulletTrail : MonoBehaviour
{
    private static Material _sharedMaterial;
    private static readonly Color TrailColor = new Color(1f, 0.67f, 0.18f, 0.95f);

    private LineRenderer _line;
    private Vector3 _start;
    private Vector3 _end;
    private float _travelTime;
    private float _lingerTime;
    private float _elapsed;

    public static void SpawnHitscan(Vector3 start, Vector3 end)
    {
        GameObject trailObject = new GameObject("Bullet Trail");
        FPSBulletTrail tracer = trailObject.AddComponent<FPSBulletTrail>();
        tracer.Initialize(start, end);
    }

    private void Initialize(Vector3 start, Vector3 end)
    {
        _start = start;
        _end = end;
        _travelTime = Mathf.Clamp(Vector3.Distance(start, end) / 3600f, 0.004f, 0.025f);
        _lingerTime = 0.07f;

        _line = gameObject.AddComponent<LineRenderer>();
        _line.useWorldSpace = true;
        _line.positionCount = 2;
        _line.startWidth = 0.045f;
        _line.endWidth = 0.006f;
        _line.numCapVertices = 2;
        _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _line.receiveShadows = false;
        _line.sharedMaterial = SharedMaterial;
        _line.startColor = TrailColor;
        _line.endColor = new Color(1f, 0.22f, 0.035f, 0.35f);
        _line.SetPosition(0, start);
        _line.SetPosition(1, start);
    }

    private void Update()
    {
        _elapsed += Time.deltaTime;
        float travelProgress = Mathf.Clamp01(_elapsed / _travelTime);
        _line.SetPosition(0, _start);
        _line.SetPosition(1, Vector3.Lerp(_start, _end, travelProgress));

        if (travelProgress >= 1f)
        {
            float fade = 1f - Mathf.Clamp01((_elapsed - _travelTime) / _lingerTime);
            Color startColor = TrailColor;
            Color endColor = new Color(1f, 0.22f, 0.035f, 0.35f);
            startColor.a *= fade;
            endColor.a *= fade;
            _line.startColor = startColor;
            _line.endColor = endColor;
            if (fade <= 0f) Destroy(gameObject);
        }
    }

    public static Material SharedMaterial
    {
        get
        {
            if (_sharedMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) _sharedMaterial = new Material(shader);
            }
            return _sharedMaterial;
        }
    }
}
