using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Rig del jugador: AndesRig (posición/yaw) → EyeHeight (1.6 m) → Cámara Cardboard.
/// Se encarga del teletransporte con fundido a negro y de orientar la mirada hacia un punto de interés.
/// </summary>
public class AndesRig : MonoBehaviour
{
    public static AndesRig I;

    public Camera cam;
    public Transform eyeHeight;
    public int currentPad = 0;
    public bool Busy { get; private set; }

    Renderer _fade;
    Material _fadeMat;
    Coroutine _aim;

    float _baseY = 1.6f;   // altura de ojos: el Player de Cardboard está a 1.6 m

    void Awake()
    {
        I = this;
        _baseY = transform.position.y;
        if (cam == null) cam = GetComponentInChildren<Camera>();
        BuildFade();
    }

    void BuildFade()
    {
        if (cam == null) return;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "FadeQuad";
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(cam.transform, false);
        q.transform.localPosition = new Vector3(0f, 0f, 0.16f);
        q.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
        q.transform.localRotation = Quaternion.identity;   // el lado visible del quad mira hacia la cámara
        _fadeMat = AndesGfx.Alpha(new Color(0.01f, 0.03f, 0.05f, 0f));
        _fadeMat.renderQueue = 3900;
        _fade = q.GetComponent<Renderer>();
        _fade.sharedMaterial = _fadeMat;
        _fade.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _fade.enabled = false;
    }

    void SetFade(float a)
    {
        if (_fade == null) return;
        _fade.enabled = a > 0.003f;
        AndesGfx.SetColor(_fadeMat, new Color(0.01f, 0.03f, 0.05f, a));
    }

    IEnumerator FadeTo(float target, float seconds)
    {
        float start = _fade != null && _fade.enabled ? _fadeMat.GetColor(_fadeMat.HasProperty("_Color") ? "_Color" : "_BaseColor").a : 0f;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            SetFade(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        SetFade(target);
    }

    public void TeleportTo(Vector3 pos, Vector3 lookAt, Action onArrive, bool fade = true)
    {
        StartCoroutine(CoTeleport(pos, lookAt, onArrive, fade));
    }

    IEnumerator CoTeleport(Vector3 pos, Vector3 lookAt, Action onArrive, bool fade)
    {
        Busy = true;
        if (AudioManager.I != null) AudioManager.I.PlaySfx(Sfx.Teleport);
        if (fade) yield return FadeTo(1f, 0.22f);
        transform.position = new Vector3(pos.x, _baseY, pos.z);
        yield return null;
        AlignYaw(lookAt);
        yield return null;
        if (fade) yield return FadeTo(0f, 0.32f);
        Busy = false;
        if (onArrive != null) onArrive();
    }

    /// <summary>Gira el rig para que la vista actual apunte (en yaw) hacia un punto.</summary>
    public void AlignYaw(Vector3 lookAt)
    {
        Vector3 to = lookAt - cam.transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.0001f) return;
        Vector3 f = cam.transform.forward;
        f.y = 0f;
        if (f.sqrMagnitude < 0.0001f) f = cam.transform.up;
        f.y = 0f;
        float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        float cur = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        transform.Rotate(0f, Mathf.DeltaAngle(cur, want), 0f, Space.World);
    }

    /// <summary>Re-orienta suavemente la vista (sin saltos) hacia un punto durante unos segundos.</summary>
    public void AimAt(Vector3 lookAt, float seconds)
    {
        if (_aim != null) StopCoroutine(_aim);
        _aim = StartCoroutine(CoAim(lookAt, seconds));
    }

    IEnumerator CoAim(Vector3 lookAt, float seconds)
    {
        Vector3 to = lookAt - cam.transform.position; to.y = 0f;
        Vector3 f = cam.transform.forward; f.y = 0f;
        if (to.sqrMagnitude < 0.0001f || f.sqrMagnitude < 0.0001f) yield break;
        float total = Mathf.DeltaAngle(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        float done = 0f, t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / seconds) * total;
            transform.Rotate(0f, k - done, 0f, Space.World);
            done = k;
            yield return null;
        }
        _aim = null;
    }

    public Vector3 HeadPosition { get { return cam != null ? cam.transform.position : transform.position + Vector3.up * 1.6f; } }
    public Vector3 HeadForward { get { return cam != null ? cam.transform.forward : Vector3.forward; } }
}
