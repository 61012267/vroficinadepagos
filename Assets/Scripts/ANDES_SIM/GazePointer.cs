using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Retícula de mirada (Gaze) para Google Cardboard: lanza un rayo desde el centro de la cámara,
/// carga durante 1.1 s sobre cualquier <see cref="GazeInteractable"/> y lo activa automáticamente.
/// En el Editor/PC también permite mirar con el mouse (botón derecho) y activar con clic izquierdo.
/// </summary>
public class GazePointer : MonoBehaviour
{
    public static GazePointer I;

    public float maxDistance = 60f;
    public bool pointerEnabled = true;

    Camera _cam;
    GazeInteractable _current;
    Transform _reticle;
    Image _ring, _fill, _dot;
    Transform _labelRoot;
    Text _labelText;
    Image _labelBg;
    float _dist = 3f;
    bool _mouseLook;
    float _yaw, _pitch;

    void Awake()
    {
        I = this;
        _cam = GetComponent<Camera>();
        BuildReticle();
        _mouseLook = !IsXRRunning();
    }

    public static bool IsXRRunning()
    {
        if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer) return true;
#pragma warning disable CS0618
        return UnityEngine.XR.XRSettings.isDeviceActive;
#pragma warning restore CS0618
    }

    void BuildReticle()
    {
        var root = new GameObject("GazeReticle");
        root.transform.SetParent(null);
        _reticle = root.transform;

        // Canvas del anillo: 100 unidades = 4.6 cm a 1 m (≈ 2.6° de ángulo visual)
        var c = UIKit.WorldCanvas("ReticleCanvas", _reticle, new Vector2(100f, 100f), 0.46f);
        _ring = UIKit.Box(c.transform, "ring", Vector2.zero, new Vector2(100f, 100f), new Color(1f, 1f, 1f, 0.42f), AndesGfx.RingSprite);
        _ring.type = Image.Type.Simple;
        _fill = UIKit.Box(c.transform, "fill", Vector2.zero, new Vector2(100f, 100f), AndesGfx.Emerald, AndesGfx.RingSprite);
        _fill.type = Image.Type.Filled;
        _fill.fillMethod = Image.FillMethod.Radial360;
        _fill.fillOrigin = (int)Image.Origin360.Top;
        _fill.fillClockwise = true;
        _fill.fillAmount = 0f;
        _dot = UIKit.Box(c.transform, "dot", Vector2.zero, new Vector2(15f, 15f), Color.white, AndesGfx.Circle);
        _dot.type = Image.Type.Simple;

        // Etiqueta bajo la retícula (nombre del objeto mirado)
        var lc = UIKit.WorldCanvas("ReticleLabel", _reticle, new Vector2(640f, 70f), 0.9f);
        lc.transform.localPosition = new Vector3(0f, -0.085f, 0f);
        _labelRoot = lc.transform;
        _labelBg = UIKit.Box(lc.transform, "bg", Vector2.zero, new Vector2(620f, 58f), new Color(0.02f, 0.06f, 0.1f, 0.88f));
        _labelText = UIKit.Label(lc.transform, "text", "", 30, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(600f, 56f), FontStyle.Bold, false);
        _labelRoot.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (_reticle != null) Destroy(_reticle.gameObject);
    }

    void Update()
    {
        if (_cam == null) return;
        HandleMouseLook();

        GazeInteractable target = null;
        float hitDist = -1f;
        if (pointerEnabled)
        {
            RaycastHit hit;
            if (Physics.Raycast(_cam.transform.position, _cam.transform.forward, out hit, maxDistance, ~0, QueryTriggerInteraction.Collide))
            {
                hitDist = hit.distance;
                var gi = hit.collider.GetComponentInParent<GazeInteractable>();
                if (gi != null && gi.isActiveAndEnabled) target = gi;
            }
        }

        if (target != _current)
        {
            if (_current != null) _current.GazeExit();
            _current = target;
            if (_current != null) _current.GazeEnter();
        }

        float progress = 0f;
        if (_current != null)
        {
            bool activated = _current.GazeTick(Time.unscaledDeltaTime);
            progress = _current.Progress;
#if ENABLE_INPUT_SYSTEM
            if (!activated && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) _current.Activate();
#endif
        }

        // Posición/escala de la retícula: ángulo visual constante, apoyada sobre lo que se mira
        float wantDist = hitDist > 0f ? Mathf.Clamp(hitDist - 0.03f, 0.6f, 14f) : 3f;
        _dist = Mathf.Lerp(_dist, wantDist, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        _reticle.position = _cam.transform.position + _cam.transform.forward * _dist;
        _reticle.rotation = _cam.transform.rotation;
        _reticle.localScale = Vector3.one * _dist;

        bool hovering = _current != null && _current.interactable;
        _fill.fillAmount = hovering ? progress : 0f;
        _fill.color = Color.Lerp(AndesGfx.Emerald, AndesGfx.Sky, progress);
        _dot.rectTransform.sizeDelta = Vector2.Lerp(_dot.rectTransform.sizeDelta, hovering ? new Vector2(26f, 26f) : new Vector2(15f, 15f), 0.25f);
        _dot.color = hovering ? AndesGfx.Sky : Color.white;
        _ring.color = hovering ? new Color(1f, 1f, 1f, 0.75f) : new Color(1f, 1f, 1f, 0.42f);

        bool showLabel = hovering && !string.IsNullOrEmpty(_current.label);
        if (_labelRoot.gameObject.activeSelf != showLabel) _labelRoot.gameObject.SetActive(showLabel);
        if (showLabel && _labelText.text != _current.label)
        {
            _labelText.text = _current.label;
            float w = Mathf.Clamp(_current.label.Length * 17f + 50f, 160f, 620f);
            _labelBg.rectTransform.sizeDelta = new Vector2(w, 58f);
        }
    }

    void HandleMouseLook()
    {
        if (!_mouseLook) return;
#if ENABLE_INPUT_SYSTEM
        var rig = AndesRig.I;
        if (rig == null) return;
        float dyaw = 0f, dpitch = 0f;
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 d = Mouse.current.delta.ReadValue();
            dyaw += d.x * 0.12f;
            dpitch -= d.y * 0.12f;
        }
        if (Keyboard.current != null)
        {
            float k = 70f * Time.unscaledDeltaTime;
            if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed) dyaw -= k;
            if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed) dyaw += k;
            if (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed) dpitch -= k;
            if (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed) dpitch += k;
            if (Keyboard.current.digit1Key.wasPressedThisFrame) GazeTeleport.TeleportToIndex(0);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) GazeTeleport.TeleportToIndex(1);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) GazeTeleport.TeleportToIndex(2);
            if (Keyboard.current.digit4Key.wasPressedThisFrame) GazeTeleport.TeleportToIndex(3);
        }
        _yaw += dyaw;
        _pitch = Mathf.Clamp(_pitch + dpitch, -80f, 80f);
        _cam.transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
#endif
    }

    /// <summary>Alinea el yaw del modo ratón después de un teletransporte (el rig ya rotó).</summary>
    public void ResetMouseYaw() { _yaw = 0f; }
}
