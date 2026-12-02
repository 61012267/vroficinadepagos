using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GazeInteractable: cualquier objeto o botón flotante que se activa mirándolo 1.1 segundos
/// con la retícula de Cardboard (sin botones externos). Lo gestiona <see cref="GazePointer"/>.
/// </summary>
public class GazeInteractable : MonoBehaviour
{
    public const float DwellSeconds = 1.1f;

    [Header("Gaze")]
    public string label = "";
    public bool interactable = true;
    public float dwell = DwellSeconds;
    public Action onActivate;
    public Action onGazeEnter;
    public Action onGazeExit;

    [Header("Feedback visual")]
    public Image fillImage;                  // relleno de progreso (botones)
    public bool hoverScale = false;
    public float hoverScaleAmount = 1.05f;
    public Material haloMaterial;            // halo aditivo opcional
    public Color haloColor = new Color(0.35f, 0.72f, 1f, 1f);
    public bool attract = false;             // pulsa suavemente para guiar la mirada
    public Transform haloTransform;

    public float Progress { get; private set; }
    public bool IsGazed { get; private set; }

    public static GazeInteractable Current { get; private set; }
    public static event Action<GazeInteractable> HoverChanged;

    Vector3 _baseScale;
    bool _locked;
    CanvasGroup _group;
    Collider[] _colliders;

    void Awake()
    {
        _baseScale = transform.localScale;
        _group = GetComponent<CanvasGroup>();
        _colliders = GetComponentsInChildren<Collider>(true);
    }

    void OnDisable()
    {
        if (Current == this) { Current = null; if (HoverChanged != null) HoverChanged(null); }
        IsGazed = false;
        Progress = 0f;
        _locked = false;
        if (fillImage != null) fillImage.fillAmount = 0f;
    }

    public void SetInteractable(bool value)
    {
        interactable = value;
        if (_group != null) _group.alpha = value ? 1f : 0.35f;
        if (_colliders != null) foreach (var c in _colliders) if (c != null) c.enabled = value;
        if (!value) { Progress = 0f; IsGazed = false; _locked = false; }
    }

    // ---- llamados por GazePointer
    internal void GazeEnter()
    {
        IsGazed = true;
        Progress = 0f;
        _locked = false;
        Current = this;
        if (AudioManager.I != null && interactable) AudioManager.I.PlaySfx(Sfx.Tick, 0.6f);
        if (onGazeEnter != null) onGazeEnter();
        if (HoverChanged != null) HoverChanged(this);
    }

    internal void GazeExit()
    {
        IsGazed = false;
        Progress = 0f;
        _locked = false;
        if (Current == this) Current = null;
        if (onGazeExit != null) onGazeExit();
        if (HoverChanged != null) HoverChanged(null);
    }

    /// <summary>Avanza la carga. Devuelve true cuando se completa y activa.</summary>
    internal bool GazeTick(float dt)
    {
        if (!interactable || _locked) return false;
        Progress += dt / Mathf.Max(0.05f, dwell);
        if (Progress >= 1f)
        {
            Progress = 1f;
            Activate();
            return true;
        }
        return false;
    }

    public void Activate()
    {
        if (!interactable) return;
        _locked = true;                 // exige apartar la mirada antes de re-activar
        if (AudioManager.I != null) AudioManager.I.PlaySfx(Sfx.Select);
        if (onActivate != null) onActivate();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (fillImage != null) fillImage.fillAmount = IsGazed && interactable ? Progress : 0f;

        if (hoverScale)
        {
            float target = IsGazed && interactable ? hoverScaleAmount : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * target, Mathf.Clamp01(dt * 14f));
        }

        if (haloMaterial != null)
        {
            float a = 0f;
            if (interactable)
            {
                if (IsGazed) a = 0.95f;
                else if (attract) a = 0.35f + 0.30f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3.2f));
            }
            AndesGfx.SetGlowColor(haloMaterial, haloColor.A(a));
            if (haloTransform != null) haloTransform.gameObject.SetActive(a > 0.01f);
        }
    }
}
