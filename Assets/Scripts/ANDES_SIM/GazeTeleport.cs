using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GazeTeleport: punto luminoso en el suelo. Al mirarlo 1.1 s te teletransporta (con fundido a negro)
/// entre el Portal, el puesto de Carla, la zona de Analistas y el Switch de Red.
/// </summary>
public class GazeTeleport : MonoBehaviour
{
    public static readonly List<GazeTeleport> All = new List<GazeTeleport>();

    public int index;
    public string zoneName;
    public Vector3 lookAt;
    public string voiceId;

    GazeInteractable _gaze;
    Material _haloMat, _ringMat, _beamMat;
    Transform _ring;

    public static GazeTeleport Create(Transform parent, int index, string title, string zoneName, Vector3 pos, Vector3 lookAt, string voiceId)
    {
        var root = new GameObject("Teleport_" + (index + 1) + "_" + zoneName);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = pos;

        var tp = root.AddComponent<GazeTeleport>();
        tp.index = index;
        tp.zoneName = zoneName;
        tp.lookAt = lookAt;
        tp.voiceId = voiceId;

        Color c = AndesGfx.Emerald;
        tp._ringMat = AndesGfx.Glow(c.A(0.9f), AndesGfx.RingTex);
        tp._beamMat = AndesGfx.Glow(c.A(0.55f), AndesGfx.BeamTex);
        tp._haloMat = AndesGfx.Glow(c.A(0.5f), AndesGfx.Halo);

        var pivot = AndesGfx.Prim.Empty(root.transform, "ringPivot", new Vector3(0f, 0.035f, 0f));
        pivot.AddComponent<AndesSpin>().speed = 24f;
        var ring = AndesGfx.Prim.Make(PrimitiveType.Quad, pivot.transform, "ring", Vector3.zero, new Vector3(1.55f, 1.55f, 1f), tp._ringMat);
        ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        tp._ring = ring.transform;

        var halo = AndesGfx.Prim.Make(PrimitiveType.Quad, root.transform, "halo", new Vector3(0f, 0.04f, 0f), new Vector3(2.6f, 2.6f, 1f), tp._haloMat);
        halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        for (int i = 0; i < 2; i++)
        {
            var beam = AndesGfx.Prim.Make(PrimitiveType.Quad, root.transform, "beam" + i, new Vector3(0f, 1.0f, 0f), new Vector3(0.9f, 2.0f, 1f), tp._beamMat);
            beam.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
            // doble cara: segundo quad invertido
            var back = AndesGfx.Prim.Make(PrimitiveType.Quad, root.transform, "beamB" + i, new Vector3(0f, 1.0f, 0f), new Vector3(0.9f, 2.0f, 1f), tp._beamMat);
            back.transform.localRotation = Quaternion.Euler(0f, i * 90f + 180f, 0f);
        }

        // Etiqueta flotante
        var cv = UIKit.WorldCanvas("label", root.transform, new Vector2(420f, 110f));
        cv.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        cv.gameObject.AddComponent<AndesBillboard>();
        UIKit.Box(cv.transform, "bg", Vector2.zero, new Vector2(400f, 90f), new Color(0.02f, 0.07f, 0.11f, 0.85f));
        UIKit.Outline(cv.transform, "ol", Vector2.zero, new Vector2(400f, 90f), c);
        UIKit.Label(cv.transform, "t", title, 40, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(380f, 80f), FontStyle.Bold, false);

        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(1.5f, 2.4f, 1.5f);
        col.center = new Vector3(0f, 1.2f, 0f);

        var gi = root.AddComponent<GazeInteractable>();
        gi.label = "Teletransportarme: " + zoneName;
        gi.haloMaterial = tp._haloMat;
        gi.haloColor = c;
        gi.attract = true;
        gi.onActivate = tp.Go;
        tp._gaze = gi;

        root.AddComponent<AndesPulse>().amount = 0.04f;
        All.Add(tp);
        return tp;
    }

    void OnDestroy() { All.Remove(this); }

    public void Go()
    {
        if (AndesRig.I == null) return;
        if (GameManager.I != null) GameManager.I.OnTeleportRequested(this);
        else AndesRig.I.TeleportTo(transform.position, lookAt, null, true);
    }

    public static void TeleportToIndex(int i)
    {
        foreach (var t in All) if (t.index == i) { t.Go(); return; }
    }

    /// <summary>Oculta el pad donde estás parado y muestra los demás.</summary>
    public static void SetCurrent(int i)
    {
        foreach (var t in All) t.gameObject.SetActive(t.index != i);
    }

    public static void SetAllVisible(bool v)
    {
        foreach (var t in All) t.gameObject.SetActive(v);
    }

    public static GazeTeleport Get(int i)
    {
        foreach (var t in All) if (t.index == i) return t;
        return null;
    }
}
