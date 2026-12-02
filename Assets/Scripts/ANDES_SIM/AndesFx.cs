using System.Collections.Generic;
using UnityEngine;

/// <summary>Hace que un objeto (halo, etiqueta) mire siempre a la cámara.</summary>
public class AndesBillboard : MonoBehaviour
{
    public bool yawOnly = false;
    static Camera _cam;

    void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;
        if (yawOnly)
        {
            Vector3 d = transform.position - _cam.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d);
        }
        else
        {
            transform.rotation = _cam.transform.rotation;
        }
    }
}

public class AndesSpin : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    public float speed = 30f;
    void Update() { transform.Rotate(axis, speed * Time.deltaTime, Space.Self); }
}

public class AndesBob : MonoBehaviour
{
    public float amplitude = 0.05f;
    public float speed = 1.5f;
    Vector3 _base;
    float _phase;
    void Awake() { _base = transform.localPosition; _phase = Random.value * 6.28f; }
    void Update() { transform.localPosition = _base + Vector3.up * (Mathf.Sin(Time.time * speed + _phase) * amplitude); }
}

/// <summary>Pulso de escala/alfa para elementos que "respiran".</summary>
public class AndesPulse : MonoBehaviour
{
    public float amount = 0.08f;
    public float speed = 2.4f;
    Vector3 _base;
    void Awake() { _base = transform.localScale; }
    void Update() { transform.localScale = _base * (1f + Mathf.Sin(Time.time * speed) * amount); }
}

/// <summary>Autodestrucción tras un tiempo (efectos puntuales).</summary>
public class AndesAutoDestroy : MonoBehaviour
{
    public float life = 2f;
    void Start() { Destroy(gameObject, life); }
}

/// <summary>
/// Trayecto luminoso (cable de red en el suelo) con pulsos de datos que viajan por él.
/// Se usa para el tráfico normal (azul), la infección (rojo) y la red protegida (verde).
/// </summary>
public class FlowPath : MonoBehaviour
{
    public List<Vector3> points = new List<Vector3>();   // posiciones locales al padre
    public Color color = new Color(0.35f, 0.72f, 1f, 1f);
    public float speed = 0.8f;
    public float intensity = 0.55f;
    public int pulseCount = 5;
    public float pulseSize = 0.32f;
    public bool active = true;

    readonly List<Transform> _pulses = new List<Transform>();
    readonly List<Material> _mats = new List<Material>();
    readonly List<Renderer> _lineRenderers = new List<Renderer>();
    float _length;
    float[] _cum;
    float _t;

    public void Build(Material lineMat, float lineWidth)
    {
        _cum = new float[points.Count];
        for (int i = 1; i < points.Count; i++)
        {
            _cum[i] = _cum[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            Vector3 a = points[i - 1], b = points[i];
            Vector3 mid = (a + b) * 0.5f;
            float len = Vector3.Distance(a, b);
            var seg = AndesGfx.Prim.Cube(transform, "seg", mid, new Vector3(lineWidth, 0.012f, len + lineWidth), lineMat);
            seg.transform.localRotation = Quaternion.LookRotation((b - a).normalized);
            _lineRenderers.Add(seg.GetComponent<Renderer>());
        }
        _length = _cum[points.Count - 1];
        for (int i = 0; i < pulseCount; i++)
        {
            var m = AndesGfx.Glow(color.A(intensity));
            var q = AndesGfx.Prim.Make(PrimitiveType.Quad, transform, "pulse", Vector3.zero, new Vector3(pulseSize, pulseSize, 1f), m);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _pulses.Add(q.transform);
            _mats.Add(m);
        }
    }

    public void SetLineMaterial(Material m)
    {
        foreach (var r in _lineRenderers) r.sharedMaterial = m;
    }

    public void SetState(Color c, float spd, float inten, bool on)
    {
        color = c; speed = spd; intensity = inten; active = on;
    }

    Vector3 Sample(float s)
    {
        if (_length <= 0.0001f) return points[0];
        s = Mathf.Repeat(s, _length);
        for (int i = 1; i < points.Count; i++)
        {
            if (s <= _cum[i])
            {
                float seg = Mathf.Max(0.0001f, _cum[i] - _cum[i - 1]);
                return Vector3.Lerp(points[i - 1], points[i], (s - _cum[i - 1]) / seg) + Vector3.up * 0.03f;
            }
        }
        return points[points.Count - 1];
    }

    void Update()
    {
        _t += Time.deltaTime * speed;
        for (int i = 0; i < _pulses.Count; i++)
        {
            _pulses[i].gameObject.SetActive(active);
            if (!active) continue;
            float s = _t + i * (_length / Mathf.Max(1, _pulses.Count));
            _pulses[i].localPosition = Sample(s);
            AndesGfx.SetGlowColor(_mats[i], color.A(intensity));
        }
    }
}
