using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// OfficeWorld: construye por código la Oficina de Pagos del BANCO ANDINO con sus 4 zonas conectadas:
/// 1 Portal Cuántico · 2 Puesto de Carla Mendoza (SWIFT-TERM-01) · 3 Zona de Analistas (16 buzones) · 4 Switch de Red SWIFT.
/// También contiene los 5 objetos-evidencia, los 3 controles de defensa 3D y todos los efectos de ataque/defensa.
/// </summary>
public class OfficeWorld : MonoBehaviour
{
    public static OfficeWorld I;

    // ---- posiciones de zona (suelo)
    public static readonly Vector3 PortalPad = new Vector3(0f, 0f, -5.5f);
    public static readonly Vector3 CarlaPad = new Vector3(-6.6f, 0f, 1.2f);
    public static readonly Vector3 AnalystPad = new Vector3(0f, 0f, 2.9f);
    public static readonly Vector3 SwitchPad = new Vector3(6.3f, 0f, 2.5f);

    class Station
    {
        public Transform root;
        public Image screenBg;
        public Text title, line;
        public Image icon;
        public GameObject capsule, infectedFx, envelopeFx;
        public Vector3 screenWorld;
        public int index;
    }

    class DefenseOrb
    {
        public string id;
        public GazeInteractable gaze;
        public Transform root;
        public Material coreMat, haloMat;
        public Text status;
        public Image icon;
        public bool done;
        public Color color;
    }

    readonly List<Station> _analysts = new List<Station>();
    Station _carla;
    readonly Dictionary<string, DefenseOrb> _orbs = new Dictionary<string, DefenseOrb>();
    readonly Dictionary<string, GazeInteractable> _evGaze = new Dictionary<string, GazeInteractable>();

    // Carla / mail
    Text _mailBadge, _mailStatus;
    GazeInteractable _rowFrom, _rowBody, _rowAttach, _btnExec;
    Transform _carlaRoot;
    Image _mailBadgeBg;
    Image _carlaBlock;                 // capa de estado sobre la pantalla (ejecutando / comprometido / cuarentena)
    Text _carlaBlockTitle, _carlaBlockLine;
    Transform _postitRoot;
    Image _postitBg;
    Text _postitText;
    GameObject _mfaShield;

    // Switch
    Transform _rackRoot;
    GameObject _backdoor, _firewallDome;
    Material _backdoorMat, _domeMat;
    readonly List<Material> _ledMats = new List<Material>();
    Text _switchStatus;
    GazeInteractable _switchGaze;
    readonly List<FlowPath> _normalFlows = new List<FlowPath>();
    readonly List<FlowPath> _infectFlows = new List<FlowPath>();
    FlowPath _swiftFlow;

    // Portal
    Transform _portal;
    readonly List<Material> _portalMats = new List<Material>();
    Light _portalLight;

    // SOC
    Text _socTitle, _socLine;
    Image _socBg;
    GameObject _socBeacon;
    Light _alarmLight;
    bool _alarm;

    readonly List<Light> _roomLights = new List<Light>();
    readonly List<GazeInteractable> _allEvidenceGaze = new List<GazeInteractable>();
    GamePhase _lastPhase = (GamePhase)(-1);
    SimMode _lastMode = (SimMode)(-1);

    Material _mWall, _mFloor, _mDesk, _mMetal, _mDark, _mChair, _mTrim;

    void Awake()
    {
        I = this;
        BuildMaterials();
        BuildRoom();
        BuildPortal();
        BuildCarlaZone();
        BuildAnalystZone();
        BuildSwitchZone();
        BuildCables();
        BuildTeleports();
        BuildZoneSigns();
        BuildSoc();
    }

    // ==================================================================== materiales
    void BuildMaterials()
    {
        _mWall = AndesGfx.Lit(AndesGfx.C(26, 46, 70), 0.25f);
        _mFloor = AndesGfx.LitTex(AndesGfx.FloorTex, Color.white, new Vector2(16f, 15f), 0.55f, 0.1f);
        _mDesk = AndesGfx.Lit(AndesGfx.C(70, 92, 120), 0.55f, 0.05f);
        _mMetal = AndesGfx.Lit(AndesGfx.C(110, 126, 148), 0.65f, 0.8f);
        _mDark = AndesGfx.Lit(AndesGfx.C(14, 20, 30), 0.6f, 0.3f);
        _mChair = AndesGfx.Lit(AndesGfx.C(30, 52, 84), 0.35f);
        _mTrim = AndesGfx.Unlit(AndesGfx.C(56, 242, 138));
    }

    // ==================================================================== sala
    void BuildRoom()
    {
        var root = new GameObject("Room").transform;
        root.SetParent(transform, false);
        const float x0 = -12f, x1 = 12f, z0 = -9f, z1 = 14f, H = 4.2f;
        float w = x1 - x0, d = z1 - z0;

        // suelo (cuadrícula nítida con mipmaps y anisotrópico)
        var fl = AndesGfx.Prim.FloorQuad(root, "Floor", new Vector3(0f, 0f, (z0 + z1) * 0.5f), new Vector2(w, d), _mFloor);
        AndesGfx.SetTiling(_mFloor, new Vector2(w / 1.5f, d / 1.5f));

        // paredes y techo
        AndesGfx.Prim.Cube(root, "WallN", new Vector3(0f, H * 0.5f, z1 + 0.1f), new Vector3(w + 0.4f, H, 0.2f), _mWall);
        AndesGfx.Prim.Cube(root, "WallS", new Vector3(0f, H * 0.5f, z0 - 0.1f), new Vector3(w + 0.4f, H, 0.2f), _mWall);
        AndesGfx.Prim.Cube(root, "WallW", new Vector3(x0 - 0.1f, H * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.2f, H, d), _mWall);
        AndesGfx.Prim.Cube(root, "WallE", new Vector3(x1 + 0.1f, H * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.2f, H, d), _mWall);
        AndesGfx.Prim.Cube(root, "Ceiling", new Vector3(0f, H + 0.1f, (z0 + z1) * 0.5f), new Vector3(w + 0.4f, 0.2f, d), AndesGfx.Lit(AndesGfx.C(16, 28, 44), 0.2f));

        // zócalo luminoso y franjas
        var trim = AndesGfx.Unlit(AndesGfx.C(30, 170, 120));
        AndesGfx.Prim.Cube(root, "TrimN", new Vector3(0f, 0.08f, z1 - 0.03f), new Vector3(w, 0.06f, 0.05f), trim);
        AndesGfx.Prim.Cube(root, "TrimS", new Vector3(0f, 0.08f, z0 + 0.03f), new Vector3(w, 0.06f, 0.05f), trim);
        AndesGfx.Prim.Cube(root, "TrimW", new Vector3(x0 + 0.03f, 0.08f, (z0 + z1) * 0.5f), new Vector3(0.05f, 0.06f, d), trim);
        AndesGfx.Prim.Cube(root, "TrimE", new Vector3(x1 - 0.03f, 0.08f, (z0 + z1) * 0.5f), new Vector3(0.05f, 0.06f, d), trim);
        var trim2 = AndesGfx.Unlit(AndesGfx.C(60, 130, 210));
        AndesGfx.Prim.Cube(root, "BandW", new Vector3(x0 + 0.03f, 3.35f, (z0 + z1) * 0.5f), new Vector3(0.04f, 0.05f, d), trim2);
        AndesGfx.Prim.Cube(root, "BandE", new Vector3(x1 - 0.03f, 3.35f, (z0 + z1) * 0.5f), new Vector3(0.04f, 0.05f, d), trim2);

        // ventanal con ciudad nocturna (pared norte)
        var sky = AndesGfx.Unlit(Color.white, AndesGfx.SkylineTex);
        AndesGfx.Prim.Quad(root, "Window", new Vector3(0f, 2.15f, z1 - 0.02f), new Vector2(15f, 3.75f), Vector3.back, sky);
        var frame = AndesGfx.Lit(AndesGfx.C(20, 30, 46), 0.4f, 0.5f);
        for (int i = -3; i <= 3; i++) AndesGfx.Prim.Cube(root, "Mullion", new Vector3(i * 2.5f, 2.15f, z1 - 0.04f), new Vector3(0.07f, 3.8f, 0.06f), frame);
        AndesGfx.Prim.Cube(root, "SillTop", new Vector3(0f, 4.05f, z1 - 0.04f), new Vector3(15.1f, 0.07f, 0.06f), frame);
        AndesGfx.Prim.Cube(root, "SillBot", new Vector3(0f, 0.27f, z1 - 0.04f), new Vector3(15.1f, 0.07f, 0.06f), frame);

        // paneles de luz del techo
        var lightPanel = AndesGfx.Unlit(AndesGfx.C(205, 232, 255));
        for (int ix = 0; ix < 4; ix++)
            for (int iz = 0; iz < 4; iz++)
                AndesGfx.Prim.Cube(root, "CeilPanel", new Vector3(-7.5f + ix * 5f, H - 0.02f, -6.5f + iz * 5.6f), new Vector3(2.2f, 0.04f, 0.55f), lightPanel);

        // luces (pocas, aptas para móvil)
        var sun = new GameObject("DirLight").AddComponent<Light>();
        sun.transform.SetParent(root, false);
        sun.type = LightType.Directional;
        sun.color = AndesGfx.C(200, 220, 255);
        sun.intensity = 0.55f;
        sun.shadows = LightShadows.None;
        sun.transform.rotation = Quaternion.Euler(52f, -25f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = AndesGfx.C(86, 108, 140);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = AndesGfx.C(8, 18, 30);
        RenderSettings.fogStartDistance = 16f;
        RenderSettings.fogEndDistance = 38f;

        AddPoint(root, "L_Carla", new Vector3(-7.4f, 3.2f, 1.2f), AndesGfx.C(255, 240, 215), 2.2f, 7.5f);
        AddPoint(root, "L_Analysts", new Vector3(0f, 3.4f, 7.5f), AndesGfx.C(190, 215, 255), 2.4f, 11f);
        AddPoint(root, "L_Switch", new Vector3(7.8f, 3.2f, 2.5f), AndesGfx.C(170, 205, 255), 2.2f, 7.5f);
        _portalLight = AddPoint(root, "L_Portal", new Vector3(0f, 2.8f, -6f), AndesGfx.C(120, 255, 190), 2.4f, 8f);
        _alarmLight = AddPoint(root, "L_Alarm", new Vector3(-9.5f, 3.2f, 3.4f), AndesGfx.C(255, 40, 30), 0f, 12f);
    }

    Light AddPoint(Transform parent, string n, Vector3 pos, Color c, float intensity, float range)
    {
        var l = new GameObject(n).AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = pos;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        _roomLights.Add(l);
        return l;
    }

    // ==================================================================== ZONA 1: PORTAL
    void BuildPortal()
    {
        var root = new GameObject("Zone1_Portal").transform;
        root.SetParent(transform, false);
        root.position = new Vector3(0f, 0f, -7.9f);
        _portal = root;

        var ringMat = AndesGfx.Glow(AndesGfx.Emerald.A(0.95f), AndesGfx.RingTex);
        var ring2Mat = AndesGfx.Glow(AndesGfx.Sky.A(0.9f), AndesGfx.RingTex);
        var discMat = AndesGfx.Glow(AndesGfx.Emerald.A(0.45f), AndesGfx.Halo);
        var hexMat = AndesGfx.Glow(AndesGfx.Sky.A(0.55f), AndesGfx.HexTex);
        _portalMats.Add(ringMat); _portalMats.Add(ring2Mat); _portalMats.Add(discMat); _portalMats.Add(hexMat);

        var gate = AndesGfx.Prim.Empty(root, "Gate", new Vector3(0f, 1.95f, 0f));
        var disc = AndesGfx.Prim.Make(PrimitiveType.Quad, gate.transform, "disc", Vector3.zero, new Vector3(4.6f, 4.6f, 1f), discMat);
        var hex = AndesGfx.Prim.Make(PrimitiveType.Quad, gate.transform, "hex", new Vector3(0f, 0f, 0.02f), new Vector3(3.5f, 3.5f, 1f), hexMat);
        hex.AddComponent<AndesSpin>().axis = Vector3.forward;
        hex.GetComponent<AndesSpin>().speed = -18f;
        var r1 = AndesGfx.Prim.Make(PrimitiveType.Quad, gate.transform, "ring1", new Vector3(0f, 0f, -0.03f), new Vector3(4.2f, 4.2f, 1f), ringMat);
        r1.AddComponent<AndesSpin>().axis = Vector3.forward;
        r1.GetComponent<AndesSpin>().speed = 28f;
        var r2 = AndesGfx.Prim.Make(PrimitiveType.Quad, gate.transform, "ring2", new Vector3(0f, 0f, -0.05f), new Vector3(3.3f, 3.3f, 1f), ring2Mat);
        r2.AddComponent<AndesSpin>().axis = Vector3.forward;
        r2.GetComponent<AndesSpin>().speed = -42f;

        // arco físico
        var arch = AndesGfx.Lit(AndesGfx.C(40, 60, 90), 0.5f, 0.8f);
        AndesGfx.Prim.Cube(root, "ArchL", new Vector3(-2.4f, 1.6f, 0.2f), new Vector3(0.25f, 3.2f, 0.4f), arch);
        AndesGfx.Prim.Cube(root, "ArchR", new Vector3(2.4f, 1.6f, 0.2f), new Vector3(0.25f, 3.2f, 0.4f), arch);
        AndesGfx.Prim.Cube(root, "ArchT", new Vector3(0f, 3.3f, 0.2f), new Vector3(5.05f, 0.25f, 0.4f), arch);
        AndesGfx.Prim.Cube(root, "ArchGlow", new Vector3(0f, 3.15f, 0.0f), new Vector3(4.6f, 0.05f, 0.05f), _mTrim);

        var cv = UIKit.WorldCanvas("PortalSign", root, new Vector2(900f, 130f), 3.6f);
        cv.transform.localPosition = new Vector3(0f, 3.85f, 0.0f);
        cv.transform.localRotation = Quaternion.identity;
        // el cartel se lee desde el lado del jugador (z negativo → mira hacia +z) pero el portal está a su espalda
        cv.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        UIKit.Label(cv.transform, "t", "PORTAL CUÁNTICO · 2026 → 2015", 54, AndesGfx.Emerald, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(880f, 110f), FontStyle.Bold, false);

        // base circular en el suelo, donde aparece el jugador
        var pad = AndesGfx.Prim.Make(PrimitiveType.Quad, transform, "ArrivalRing", new Vector3(PortalPad.x, 0.03f, PortalPad.z), new Vector3(3.2f, 3.2f, 1f), AndesGfx.Glow(AndesGfx.Emerald.A(0.7f), AndesGfx.RingTex));
        pad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        pad.AddComponent<AndesSpin>().axis = Vector3.forward;

        // panel de bienvenida y selector de modo
        if (UIManager.I != null)
        {
            var panel = UIManager.I.BuildPortalPanel(transform, new Vector3(0f, 1.75f, -2.6f));
            panel.transform.localRotation = Quaternion.identity;
        }

        // ANDES-BOT hologramas flotando junto al panel
        BuildBotHolo(new Vector3(-2.9f, 1.55f, -2.9f));
    }

    void BuildBotHolo(Vector3 pos)
    {
        var root = AndesGfx.Prim.Empty(transform, "AndesBotHolo", pos);
        root.AddComponent<AndesBob>().amplitude = 0.07f;
        var body = AndesGfx.Prim.Sphere(root.transform, "head", Vector3.zero, 0.62f, AndesGfx.Lit(AndesGfx.C(30, 70, 110), 0.7f, 0.5f));
        var eyeMat = AndesGfx.Unlit(AndesGfx.Sky);
        AndesGfx.Prim.Sphere(root.transform, "eyeL", new Vector3(-0.14f, 0.05f, -0.27f), 0.11f, eyeMat);
        AndesGfx.Prim.Sphere(root.transform, "eyeR", new Vector3(0.14f, 0.05f, -0.27f), 0.11f, eyeMat);
        AndesGfx.Prim.Cube(root.transform, "mouth", new Vector3(0f, -0.14f, -0.29f), new Vector3(0.20f, 0.03f, 0.02f), AndesGfx.Unlit(AndesGfx.Emerald));
        AndesGfx.Prim.Cyl(root.transform, "antenna", new Vector3(0f, 0.38f, 0f), 0.025f, 0.2f, AndesGfx.Lit(AndesGfx.C(140, 170, 200), 0.6f, 0.7f));
        AndesGfx.Prim.Sphere(root.transform, "tip", new Vector3(0f, 0.5f, 0f), 0.08f, AndesGfx.Unlit(AndesGfx.Emerald));
        AndesGfx.Prim.HaloBillboard(root.transform, "halo", Vector3.zero, 1.5f, AndesGfx.Sky.A(0.55f));
        var look = root.AddComponent<AndesBillboard>();
        look.yawOnly = true;
        // el billboard orienta +z hacia la cámara… invertimos el modelo para que los ojos (z-) miren al jugador
        var cv = UIKit.WorldCanvas("tag", root.transform, new Vector2(300f, 56f), 2.4f);
        cv.transform.localPosition = new Vector3(0f, -0.62f, 0f);
        UIKit.Box(cv.transform, "bg", Vector2.zero, new Vector2(290f, 50f), new Color(0.02f, 0.07f, 0.11f, 0.85f));
        UIKit.Label(cv.transform, "t", "ANDES-BOT", 30, AndesGfx.Sky, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(280f, 46f), FontStyle.Bold, false);
    }

    public void PlayPortalArrival()
    {
        StartCoroutine(CoPortalBurst());
    }

    IEnumerator CoPortalBurst()
    {
        float t = 0f;
        var burst = AndesGfx.Prim.Make(PrimitiveType.Quad, transform, "ArrivalBurst", new Vector3(PortalPad.x, 0.05f, PortalPad.z), Vector3.one, AndesGfx.Glow(AndesGfx.Emerald.A(0.9f), AndesGfx.RingTex));
        burst.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var m = burst.GetComponent<Renderer>().sharedMaterial;
        while (t < 1.6f)
        {
            t += Time.deltaTime;
            float k = t / 1.6f;
            burst.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 9f, k);
            AndesGfx.SetGlowColor(m, AndesGfx.Emerald.A(1f - k));
            if (_portalLight != null) _portalLight.intensity = Mathf.Lerp(7f, 2.4f, k);
            yield return null;
        }
        Destroy(burst);
    }

    // ==================================================================== ZONA 2: CARLA
    Station BuildStation(Transform parent, string name, Vector3 pos, Vector3 face, bool big, int index)
    {
        var st = new Station { index = index };
        var root = AndesGfx.Prim.Empty(parent, name, pos);
        root.transform.rotation = Quaternion.LookRotation(-face);
        st.root = root.transform;
        var r = root.transform;

        float dw = big ? 1.9f : 1.6f, dd = big ? 0.95f : 0.8f;
        AndesGfx.Prim.Cube(r, "top", new Vector3(0f, 0.75f, 0f), new Vector3(dw, 0.06f, dd), _mDesk);
        AndesGfx.Prim.Cube(r, "sideL", new Vector3(-dw * 0.5f + 0.04f, 0.36f, 0f), new Vector3(0.05f, 0.72f, dd - 0.1f), _mMetal);
        AndesGfx.Prim.Cube(r, "sideR", new Vector3(dw * 0.5f - 0.04f, 0.36f, 0f), new Vector3(0.05f, 0.72f, dd - 0.1f), _mMetal);
        AndesGfx.Prim.Cube(r, "modesty", new Vector3(0f, 0.46f, dd * 0.5f - 0.08f), new Vector3(dw - 0.2f, 0.45f, 0.03f), _mDark);

        float mw = big ? 1.78f : 0.66f, mh = big ? 1.04f : 0.40f;
        float cy = big ? 1.46f : 1.14f;
        float zz = dd * 0.5f - 0.2f;
        AndesGfx.Prim.Cyl(r, "stand", new Vector3(0f, 0.9f + (cy - 1.14f) * 0.4f, zz + 0.02f), 0.07f, 0.3f + (big ? 0.2f : 0f), _mMetal);
        AndesGfx.Prim.Cube(r, "baseplate", new Vector3(0f, 0.785f, zz), new Vector3(0.34f, 0.02f, 0.22f), _mMetal);
        AndesGfx.Prim.Cube(r, "bezel", new Vector3(0f, cy, zz + 0.03f), new Vector3(mw, mh, 0.05f), _mDark);
        AndesGfx.Prim.Cube(r, "kb", new Vector3(0f, 0.785f, -dd * 0.5f + 0.28f), new Vector3(0.46f, 0.02f, 0.16f), _mDark);
        AndesGfx.Prim.Cube(r, "mouse", new Vector3(0.36f, 0.78f, -dd * 0.5f + 0.28f), new Vector3(0.06f, 0.025f, 0.10f), _mDark);

        // silla
        float cz = -dd * 0.5f - 0.25f;
        AndesGfx.Prim.Cube(r, "seat", new Vector3(0f, 0.46f, cz), new Vector3(0.5f, 0.06f, 0.5f), _mChair);
        AndesGfx.Prim.Cube(r, "back", new Vector3(0f, 0.78f, cz - 0.25f), new Vector3(0.5f, 0.52f, 0.06f), _mChair);
        AndesGfx.Prim.Cyl(r, "post", new Vector3(0f, 0.23f, cz), 0.06f, 0.46f, _mMetal);
        AndesGfx.Prim.Cyl(r, "wheels", new Vector3(0f, 0.03f, cz), 0.5f, 0.05f, _mMetal);

        // pantalla (canvas world space, texto nítido)
        float sw = mw - 0.08f, sh = mh - 0.08f;
        Vector2 units = big ? new Vector2(1000f, 580f) : new Vector2(420f, 255f);
        float mm = sw * 1000f / units.x;
        var cv = UIKit.WorldCanvas("screen", r, units, mm);
        cv.transform.localPosition = new Vector3(0f, cy, zz + 0.03f - 0.027f);
        st.screenWorld = cv.transform.position;
        return st;
    }

    void BuildCarlaZone()
    {
        var root = new GameObject("Zone2_PuestoCarla").transform;
        root.SetParent(transform, false);

        _carla = BuildStation(root, "Carla_SWIFT-TERM-01", new Vector3(-8.4f, 0f, 1.2f), Vector3.right, true, -1);
        _carlaRoot = _carla.root;
        var screen = _carla.root.Find("screen");
        var t = screen;

        // --- Cliente de correo ANDES-MAIL v2.4
        UIKit.Box(t, "bg", Vector2.zero, new Vector2(1000f, 580f), AndesGfx.C(8, 22, 36));
        UIKit.Box(t, "head", new Vector2(0f, 262f), new Vector2(1000f, 56f), AndesGfx.C(16, 44, 70), AndesGfx.Square);
        UIKit.Icon(t, "mailIcon", AndesGfx.Icon.Mail, new Vector2(-466f, 262f), 36f, AndesGfx.Sky);
        UIKit.Label(t, "title", "ANDES-MAIL v2.4  ·  cmendoza@bancoandino.pe", 29, Color.white, TextAnchor.MiddleLeft, new Vector2(-70f, 262f), new Vector2(780f, 50f), FontStyle.Bold, false);
        _mailBadgeBg = UIKit.Box(t, "badgeBg", new Vector2(372f, 262f), new Vector2(236f, 40f), AndesGfx.Rose.A(0.25f));
        _mailBadge = UIKit.Label(t, "badge", "SIN SANDBOX · 2016", 20, AndesGfx.Rose, TextAnchor.MiddleCenter, new Vector2(372f, 262f), new Vector2(230f, 36f), FontStyle.Bold, false);

        _rowFrom = UIKit.Button(t, "rowFrom", "DE:  Rasel Ahlam  <rasel.ahlam.hr@mail-jobs-external.org>", new Vector2(0f, 178f), new Vector2(920f, 84f), AndesGfx.Amber, null,
            () => Evidence("ev_remitente"), 29, "Señal 1 · Remitente externo");
        UIKit.Label(t, "subject", "Asunto: Postulación Analista Senior – Currículum Vitae adjunto   ·   CC: 16 buzones internos", 24, AndesGfx.Slate, TextAnchor.MiddleLeft, new Vector2(0f, 112f), new Vector2(920f, 34f), FontStyle.Normal, false);
        _rowBody = UIKit.Button(t, "rowBody", "Estimado equipo BANCO ANDINO: descargue mi hoja de vida hoy mismo y presione «Habilitar contenido / Macros» para ver mis referencias bancarias.",
            new Vector2(0f, 22f), new Vector2(920f, 128f), AndesGfx.Amber, null, () => Evidence("ev_ingenieria"), 30, "Señal 2 · Ingeniería social");
        _rowAttach = UIKit.Button(t, "rowAttach", "ADJUNTO:  Curriculum_RaselAhlam.pdf.exe  (284 KB)\nEnlace: https://bit.ly/cv-rasel-download", new Vector2(0f, -100f), new Vector2(920f, 104f), AndesGfx.Amber,
            AndesGfx.Icon.Warning, () => Evidence("ev_doble_ext"), 29, "Señal 3 · Doble extensión .pdf.exe");

        _btnExec = UIKit.Button(t, "btnExec", "EJECUTAR Curriculum_RaselAhlam.pdf.exe  (ATAQUE 2016)", new Vector2(0f, -226f), new Vector2(920f, 92f), AndesGfx.Rose,
            AndesGfx.Icon.Play, () => { if (GameManager.I != null) GameManager.I.ExecuteAttack(); }, 29, "Ejecutar el archivo .pdf.exe (Modo Ataque)");
        _mailStatus = UIKit.Label(t, "status", "", 24, AndesGfx.Emerald, TextAnchor.MiddleCenter, new Vector2(0f, -273f), new Vector2(940f, 30f), FontStyle.Bold, false);

        // capa de estado (ejecutando / comprometido / cuarentena)
        _carlaBlock = UIKit.Box(t, "block", Vector2.zero, new Vector2(1000f, 580f), AndesGfx.C(42, 4, 4), AndesGfx.Square);
        _carlaBlockTitle = UIKit.Label(_carlaBlock.transform, "bt", "", 54, AndesGfx.Rose, TextAnchor.MiddleCenter, new Vector2(0f, 60f), new Vector2(940f, 80f), FontStyle.Bold, true);
        _carlaBlockLine = UIKit.Label(_carlaBlock.transform, "bl", "", 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -70f), new Vector2(900f, 190f), FontStyle.Normal, true);
        _carlaBlock.gameObject.SetActive(false);

        // brillo del monitor
        AndesGfx.Prim.HaloBillboard(_carla.root, "glow", new Vector3(0f, 1.46f, -0.2f), 3.4f, AndesGfx.Sky.A(0.10f));

        // --- Post-It pegado en la pantalla (EVIDENCIA 4)
        var pcv = UIKit.WorldCanvas("postit", _carla.root, new Vector2(300f, 300f), 1.0f);
        pcv.transform.localPosition = new Vector3(0.90f, 1.62f, 0.255f);
        pcv.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);
        _postitRoot = pcv.transform;
        _postitBg = UIKit.Box(pcv.transform, "bg", Vector2.zero, new Vector2(300f, 300f), AndesGfx.C(253, 224, 71), AndesGfx.Square);
        UIKit.Box(pcv.transform, "tape", new Vector2(0f, 142f), new Vector2(120f, 30f), new Color(1f, 1f, 1f, 0.45f), AndesGfx.Square);
        _postitText = UIKit.Label(pcv.transform, "txt", "CLAVE SWIFT:\nusr: cmendoza\npass: Andino2015*\n¡a la vista!", 38, AndesGfx.C(25, 30, 45), TextAnchor.MiddleCenter, new Vector2(0f, -8f), new Vector2(276f, 250f), FontStyle.Bold, true);
        _postitText.resizeTextForBestFit = true; _postitText.resizeTextMinSize = 24; _postitText.resizeTextMaxSize = 38;
        var pcol = pcv.gameObject.AddComponent<BoxCollider>();
        pcol.size = new Vector3(300f, 300f, 16f);
        pcol.center = new Vector3(0f, 0f, -4f);
        var pg = pcv.gameObject.AddComponent<GazeInteractable>();
        pg.label = "Evidencia 4 · Post-It con credenciales";
        pg.onActivate = () => Evidence("ev_postit");
        pg.hoverScale = true;
        pg.hoverScaleAmount = 1.12f;
        _evGaze["ev_postit"] = pg;
        _allEvidenceGaze.Add(pg);
        var phalo = AndesGfx.Prim.HaloBillboard(pcv.transform, "halo", new Vector3(0f, 0f, 14f), 640f, AndesGfx.Amber);
        phalo.transform.localScale = new Vector3(520f, 520f, 1f);
        pg.haloMaterial = phalo.GetComponent<Renderer>().sharedMaterial;
        pg.haloTransform = phalo.transform;
        pg.haloColor = AndesGfx.Amber;
        pg.attract = true;

        // escudo MFA (anillos giratorios sobre el Post-It)
        var mfa = AndesGfx.Prim.Empty(_carla.root, "MFA_Shield", new Vector3(0.90f, 1.62f, 0.2f));
        var mfaMat = AndesGfx.Glow(AndesGfx.Emerald.A(0.95f), AndesGfx.RingTex);
        var mq = AndesGfx.Prim.Make(PrimitiveType.Quad, mfa.transform, "ring", Vector3.zero, new Vector3(0.62f, 0.62f, 1f), mfaMat);
        mq.AddComponent<AndesSpin>().axis = Vector3.forward;
        mq.GetComponent<AndesSpin>().speed = 50f;
        AndesGfx.Prim.HaloBillboard(mfa.transform, "h", Vector3.zero, 0.9f, AndesGfx.Emerald.A(0.5f));
        _mfaShield = mfa;
        mfa.SetActive(false);

        // pantalla "mini" con hover para la Zona 2
        AndesGfx.Prim.Cube(_carla.root, "tag", new Vector3(0f, 0.8f, 0.2f), new Vector3(0.02f, 0.02f, 0.02f), _mDark);

        // --- controles 3D de defensa en el puesto de Carla
        MakeOrb(_carla.root, "def_sandbox", new Vector3(-1.25f, 1.45f, -0.45f), AndesGfx.Icon.Shield, AndesGfx.Emerald, "Cuarentena Sandbox", "Activar: Cápsulas de Cuarentena Sandbox");
        MakeOrb(_carla.root, "def_mfa", new Vector3(1.25f, 1.2f, -0.45f), AndesGfx.Icon.Key, AndesGfx.Sky, "Gestor de Claves + MFA", "Activar: Escudo Gestor de Claves + MFA");

        // Carla (avatar simple) sentada
        var carlaBody = AndesGfx.Lit(AndesGfx.C(214, 140, 120), 0.4f);
        var hair = AndesGfx.Lit(AndesGfx.C(30, 20, 20), 0.3f);
        var blouse = AndesGfx.Lit(AndesGfx.C(30, 120, 170), 0.3f);
        float cz = -0.95f / 2f - 0.25f;
        AndesGfx.Prim.Cube(_carla.root, "torso", new Vector3(0f, 0.98f, cz + 0.05f), new Vector3(0.40f, 0.52f, 0.22f), blouse);
        AndesGfx.Prim.Sphere(_carla.root, "head", new Vector3(0f, 1.42f, cz + 0.08f), 0.24f, carlaBody);
        AndesGfx.Prim.Sphere(_carla.root, "hair", new Vector3(0f, 1.46f, cz - 0.01f), 0.27f, hair);
        AndesGfx.Prim.Cube(_carla.root, "armL", new Vector3(-0.27f, 0.95f, cz + 0.28f), new Vector3(0.10f, 0.1f, 0.5f), blouse);
        AndesGfx.Prim.Cube(_carla.root, "armR", new Vector3(0.27f, 0.95f, cz + 0.28f), new Vector3(0.10f, 0.1f, 0.5f), blouse);
        AndesGfx.Prim.Cube(_carla.root, "legs", new Vector3(0f, 0.55f, cz + 0.28f), new Vector3(0.36f, 0.12f, 0.5f), AndesGfx.Lit(AndesGfx.C(24, 30, 52), 0.3f));
    }

    // ==================================================================== ZONA 3: ANALISTAS
    void BuildAnalystZone()
    {
        var root = new GameObject("Zone3_Analistas").transform;
        root.SetParent(transform, false);

        float[] zs = { 5.4f, 7.3f, 9.2f, 11.1f };
        float[] xs = { -4.2f, -1.4f, 1.4f, 4.2f };
        int n = 0;
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 4; c++)
            {
                n++;
                var st = BuildStation(root, "Analista_" + n.ToString("00"), new Vector3(xs[c], 0f, zs[r]), Vector3.back, false, n);
                BuildAnalystScreen(st, n);
                _analysts.Add(st);
            }
    }

    void BuildAnalystScreen(Station st, int n)
    {
        var t = st.root.Find("screen");
        st.screenBg = UIKit.Box(t, "bg", Vector2.zero, new Vector2(420f, 255f), AndesGfx.C(8, 24, 40), AndesGfx.Square);
        UIKit.Box(t, "bar", new Vector2(0f, 108f), new Vector2(420f, 38f), AndesGfx.C(16, 46, 74), AndesGfx.Square);
        st.title = UIKit.Label(t, "title", "BUZÓN " + n.ToString("00"), 28, Color.white, TextAnchor.MiddleLeft, new Vector2(-30f, 108f), new Vector2(330f, 36f), FontStyle.Bold, false);
        st.icon = UIKit.Icon(t, "icon", AndesGfx.Icon.Mail, new Vector2(-186f, 108f), 28f, AndesGfx.Sky);
        st.line = UIKit.Label(t, "line", "analista" + n.ToString("00") + "@bancoandino.pe\nSin mensajes nuevos", 26, AndesGfx.C(180, 200, 220), TextAnchor.UpperLeft, new Vector2(0f, 10f), new Vector2(390f, 150f), FontStyle.Normal, true);

        // colisionador de mirada
        var col = t.gameObject.AddComponent<BoxCollider>();
        col.size = new Vector3(420f, 255f, 24f);
        col.center = new Vector3(0f, 0f, -6f);
        var gi = t.gameObject.AddComponent<GazeInteractable>();
        gi.label = "Buzón " + n.ToString("00") + " · analista" + n.ToString("00") + "@bancoandino.pe";
        string mail = "analista" + n.ToString("00") + "@bancoandino.pe";
        gi.onActivate = () => { if (UIManager.I != null) UIManager.I.SetSubtitle("Buzón " + n.ToString("00") + " (" + mail + "): recibió copia del correo de Rasel Ahlam, sin filtro Sandbox."); };
        gi.hoverScale = false;

        // cápsula de cuarentena (aparece en Modo Defensa)
        var cap = AndesGfx.Prim.Empty(st.root, "SandboxCapsule", new Vector3(0f, 1.14f, 0.22f));
        AndesGfx.Prim.Cube(cap.transform, "field", Vector3.zero, new Vector3(0.80f, 0.56f, 0.30f), AndesGfx.Glow(AndesGfx.Emerald.A(0.35f), AndesGfx.HexTex));
        AndesGfx.Prim.WireBox(cap.transform, "wire", Vector3.zero, new Vector3(0.80f, 0.56f, 0.30f), 0.014f, AndesGfx.Unlit(AndesGfx.Emerald));
        cap.SetActive(false);
        st.capsule = cap;

        // efecto de infección
        var inf = AndesGfx.Prim.Empty(st.root, "InfectedFx", new Vector3(0f, 1.14f, -0.05f));
        AndesGfx.Prim.HaloBillboard(inf.transform, "halo", Vector3.zero, 1.4f, AndesGfx.Rose.A(0.8f)).AddComponent<AndesPulse>();
        var icv = UIKit.WorldCanvas("lbl", inf.transform, new Vector2(300f, 56f), 2.0f);
        icv.transform.localPosition = new Vector3(0f, 0.5f, -0.08f);
        UIKit.Box(icv.transform, "bg", Vector2.zero, new Vector2(290f, 50f), AndesGfx.Rose.A(0.9f));
        UIKit.Label(icv.transform, "t", "PC INFECTADA", 30, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(280f, 46f), FontStyle.Bold, false);
        inf.SetActive(false);
        st.infectedFx = inf;

        // sobre holográfico (llega el correo)
        var env = AndesGfx.Prim.Empty(st.root, "EnvelopeMark", new Vector3(0.28f, 1.42f, -0.07f));
        AndesGfx.Prim.Cube(env.transform, "env", Vector3.zero, new Vector3(0.12f, 0.08f, 0.008f), AndesGfx.Unlit(AndesGfx.Amber));
        env.AddComponent<AndesBob>().amplitude = 0.02f;
        env.SetActive(false);
        st.envelopeFx = env;
    }

    // ==================================================================== ZONA 4: SWITCH
    void BuildSwitchZone()
    {
        var root = new GameObject("Zone4_SwitchSWIFT").transform;
        root.SetParent(transform, false);

        var rack = AndesGfx.Prim.Empty(root, "Rack", new Vector3(9.3f, 0f, 2.5f));
        rack.transform.rotation = Quaternion.LookRotation(Vector3.right);   // frente hacia -x (mira al jugador)
        // LookRotation(right): +z local apunta a +x → el frente (-z local) apunta a -x
        _rackRoot = rack.transform;
        var r = rack.transform;

        AndesGfx.Prim.Cube(r, "body", new Vector3(0f, 1.2f, 0.1f), new Vector3(1.3f, 2.4f, 0.8f), AndesGfx.Lit(AndesGfx.C(24, 34, 50), 0.5f, 0.6f));
        AndesGfx.Prim.Cube(r, "frameL", new Vector3(-0.66f, 1.2f, -0.31f), new Vector3(0.06f, 2.4f, 0.06f), _mMetal);
        AndesGfx.Prim.Cube(r, "frameR", new Vector3(0.66f, 1.2f, -0.31f), new Vector3(0.06f, 2.4f, 0.06f), _mMetal);
        AndesGfx.Prim.Cube(r, "top", new Vector3(0f, 2.43f, 0.1f), new Vector3(1.4f, 0.06f, 0.9f), _mMetal);

        // bandejas de servidores (decoración con LEDs)
        for (int i = 0; i < 6; i++)
        {
            float y = 0.35f + i * 0.2f;
            if (i == 4 || i == 5) continue;
            AndesGfx.Prim.Cube(r, "unit" + i, new Vector3(0f, y, -0.31f), new Vector3(1.14f, 0.16f, 0.04f), AndesGfx.Lit(AndesGfx.C(38, 52, 74), 0.5f, 0.5f));
            for (int k = 0; k < 6; k++)
            {
                var led = AndesGfx.Prim.Cube(r, "led", new Vector3(-0.45f + k * 0.14f, y, -0.335f), new Vector3(0.03f, 0.03f, 0.01f), AndesGfx.Unlit(((i + k) % 3 == 0) ? AndesGfx.Amber : AndesGfx.Emerald));
            }
        }

        // panel del SWITCH (EVIDENCIA 5)
        var cv = UIKit.WorldCanvas("switchPanel", r, new Vector2(640f, 300f), 1.6f);
        cv.transform.localPosition = new Vector3(0f, 1.55f, -0.336f);
        var t = cv.transform;
        UIKit.Box(t, "bg", Vector2.zero, new Vector2(640f, 300f), AndesGfx.C(6, 20, 34), AndesGfx.Square);
        UIKit.Outline(t, "ol", Vector2.zero, new Vector2(640f, 300f), AndesGfx.Sky);
        UIKit.Icon(t, "ic", AndesGfx.Icon.Network, new Vector2(-270f, 98f), 54f, AndesGfx.Sky);
        UIKit.Label(t, "title", "SWITCH SWIFT-CORE-01", 36, Color.white, TextAnchor.MiddleLeft, new Vector2(30f, 98f), new Vector2(520f, 50f), FontStyle.Bold, false);
        _switchStatus = UIKit.Label(t, "status", "VLAN ÚNICA · SIN SEGMENTAR\nPCs de oficina  ⇄  red SWIFT", 33, AndesGfx.Amber, TextAnchor.MiddleCenter, new Vector2(0f, 14f), new Vector2(600f, 110f), FontStyle.Bold, true);
        for (int i = 0; i < 12; i++)
        {
            var led = UIKit.Box(t, "port" + i, new Vector2(-275f + i * 50f, -92f), new Vector2(34f, 34f), AndesGfx.Emerald, AndesGfx.Square);
        }
        UIKit.Label(t, "ports", "Puertos 1–12 activos", 24, AndesGfx.Slate, TextAnchor.MiddleCenter, new Vector2(0f, -128f), new Vector2(600f, 30f), FontStyle.Normal, false);

        var col = cv.gameObject.AddComponent<BoxCollider>();
        col.size = new Vector3(640f, 300f, 24f);
        col.center = new Vector3(0f, 0f, -6f);
        var gi = cv.gameObject.AddComponent<GazeInteractable>();
        gi.label = "Evidencia 5 · Switch de red sin segmentar";
        gi.onActivate = () => Evidence("ev_switch");
        _switchGaze = gi;
        _evGaze["ev_switch"] = gi;
        _allEvidenceGaze.Add(gi);
        var halo = AndesGfx.Prim.HaloBillboard(cv.transform, "halo", new Vector3(0f, 0f, 14f), 1f, AndesGfx.Amber);
        halo.transform.localScale = new Vector3(900f, 500f, 1f);
        gi.haloMaterial = halo.GetComponent<Renderer>().sharedMaterial;
        gi.haloTransform = halo.transform;
        gi.haloColor = AndesGfx.Amber;
        gi.attract = true;

        // Backdoor (puerta trasera roja)
        var bd = AndesGfx.Prim.Empty(r, "Backdoor", new Vector3(0f, 1.55f, -0.40f));
        _backdoorMat = AndesGfx.Glow(AndesGfx.Rose.A(1f), AndesGfx.RingTex);
        var bq = AndesGfx.Prim.Make(PrimitiveType.Quad, bd.transform, "ring", Vector3.zero, new Vector3(1.9f, 1.9f, 1f), _backdoorMat);
        bq.AddComponent<AndesSpin>().axis = Vector3.forward;
        bq.GetComponent<AndesSpin>().speed = 70f;
        AndesGfx.Prim.HaloBillboard(bd.transform, "h", Vector3.zero, 3.2f, AndesGfx.Rose.A(0.55f));
        var bcv = UIKit.WorldCanvas("lbl", bd.transform, new Vector2(520f, 70f), 2.0f);
        bcv.transform.localPosition = new Vector3(0f, 1.2f, -0.05f);
        UIKit.Box(bcv.transform, "bg", Vector2.zero, new Vector2(510f, 62f), AndesGfx.Rose.A(0.92f));
        UIKit.Label(bcv.transform, "t", "BACKDOOR ABIERTO → SWIFT", 34, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(500f, 56f), FontStyle.Bold, false);
        _backdoor = bd;
        bd.SetActive(false);

        // Firewall de aislamiento (domo azul/verde)
        var fw = AndesGfx.Prim.Empty(r, "FirewallDome", new Vector3(0f, 1.25f, 0.1f));
        _domeMat = AndesGfx.Glow(AndesGfx.C(80, 220, 200).A(0.8f), AndesGfx.HexTex);
        AndesGfx.Prim.Sphere(fw.transform, "dome", Vector3.zero, 3.4f, _domeMat);
        AndesGfx.Prim.HaloBillboard(fw.transform, "h", Vector3.zero, 4.4f, AndesGfx.C(80, 220, 200).A(0.35f));
        fw.AddComponent<AndesPulse>().amount = 0.015f;
        _firewallDome = fw;
        fw.SetActive(false);

        // control 3D del Firewall
        MakeOrb(r, "def_firewall", new Vector3(-1.4f, 1.2f, -0.9f), AndesGfx.Icon.Network, AndesGfx.C(80, 220, 200), "Firewall de Aislamiento", "Activar: Firewall de Aislamiento");

        // Red crítica SWIFT (muro luminoso al fondo, a la derecha)
        var swiftWall = UIKit.WorldCanvas("SwiftNetwork", transform, new Vector2(1200f, 280f), 3.2f);
        swiftWall.transform.position = new Vector3(11.85f, 3.1f, 6.2f);
        swiftWall.transform.rotation = Quaternion.LookRotation(Vector3.left);
        UIKit.Box(swiftWall.transform, "bg", Vector2.zero, new Vector2(1180f, 260f), AndesGfx.C(4, 18, 32));
        UIKit.Outline(swiftWall.transform, "ol", Vector2.zero, new Vector2(1180f, 260f), AndesGfx.Sky);
        UIKit.Label(swiftWall.transform, "t", "RED CRÍTICA SWIFT · TRANSFERENCIAS", 60, AndesGfx.Sky, TextAnchor.MiddleCenter, new Vector2(0f, 40f), new Vector2(1140f, 90f), FontStyle.Bold, false);
        UIKit.Label(swiftWall.transform, "s", "Mensajes SWIFT · Banco Corresponsal Internacional · Lotes de pago", 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -60f), new Vector2(1140f, 60f), FontStyle.Normal, false);
    }

    // ==================================================================== cables
    void BuildCables()
    {
        var root = new GameObject("Cables").transform;
        root.SetParent(transform, false);
        var baseMat = AndesGfx.Unlit(AndesGfx.C(30, 90, 130));
        float[] zs = { 5.4f, 7.3f, 9.2f, 11.1f };
        Vector3 rackFront = new Vector3(8.45f, 0f, 2.5f);

        for (int r = 0; r < 4; r++)
        {
            var go = new GameObject("RowCable" + r);
            go.transform.SetParent(root, false);
            var fp = go.AddComponent<FlowPath>();
            float lineZ = zs[r] + 0.68f;
            fp.points = new List<Vector3> { new Vector3(-4.8f, 0.02f, lineZ), new Vector3(5.0f, 0.02f, lineZ), new Vector3(5.0f, 0.02f, 1.4f), new Vector3(8.45f, 0.02f, 1.4f), new Vector3(8.45f, 0.02f, 2.2f) };
            fp.color = AndesGfx.C(90, 184, 255);
            fp.speed = 0.9f; fp.intensity = 0.55f; fp.pulseCount = 5; fp.pulseSize = 0.30f;
            fp.Build(baseMat, 0.05f);
            _normalFlows.Add(fp);
        }
        // cable de Carla
        {
            var go = new GameObject("CarlaCable");
            go.transform.SetParent(root, false);
            var fp = go.AddComponent<FlowPath>();
            fp.points = new List<Vector3> { new Vector3(-7.8f, 0.02f, 1.2f), new Vector3(-7.8f, 0.02f, -0.9f), new Vector3(5.0f, 0.02f, -0.9f), new Vector3(5.0f, 0.02f, 1.4f) };
            fp.color = AndesGfx.C(90, 184, 255);
            fp.speed = 0.9f; fp.intensity = 0.55f; fp.pulseCount = 6; fp.pulseSize = 0.30f;
            fp.Build(baseMat, 0.05f);
            _normalFlows.Add(fp);
        }
        // switch → red SWIFT (muro este)
        {
            var go = new GameObject("SwiftCable");
            go.transform.SetParent(root, false);
            var fp = go.AddComponent<FlowPath>();
            fp.points = new List<Vector3> { new Vector3(9.3f, 0.02f, 3.4f), new Vector3(9.3f, 0.02f, 6.2f), new Vector3(11.7f, 0.02f, 6.2f) };
            fp.color = AndesGfx.C(90, 184, 255);
            fp.speed = 0.9f; fp.intensity = 0.7f; fp.pulseCount = 4; fp.pulseSize = 0.34f;
            fp.Build(baseMat, 0.07f);
            _swiftFlow = fp;
        }

        // pulsos rojos de infección: Carla + 2 analistas (#6 y #11) → Switch
        var redMat = AndesGfx.Unlit(AndesGfx.C(120, 20, 18));
        int[] inf = { -1, 5, 10 };
        foreach (var idx in inf)
        {
            var go = new GameObject("InfectFlow" + idx);
            go.transform.SetParent(root, false);
            var fp = go.AddComponent<FlowPath>();
            if (idx < 0)
                fp.points = new List<Vector3> { new Vector3(-7.8f, 0.04f, 1.2f), new Vector3(-7.8f, 0.04f, -0.9f), new Vector3(5.0f, 0.04f, -0.9f), new Vector3(5.0f, 0.04f, 1.4f), new Vector3(8.45f, 0.04f, 1.4f), new Vector3(8.45f, 0.04f, 2.2f), new Vector3(9.3f, 0.04f, 2.5f) };
            else
            {
                int rr = idx / 4, cc = idx % 4;
                float[] xs = { -4.2f, -1.4f, 1.4f, 4.2f };
                float lineZ = zs[rr] + 0.68f;
                fp.points = new List<Vector3> { new Vector3(xs[cc], 0.04f, zs[rr] - 0.1f), new Vector3(xs[cc], 0.04f, lineZ), new Vector3(5.0f, 0.04f, lineZ), new Vector3(5.0f, 0.04f, 1.4f), new Vector3(8.45f, 0.04f, 1.4f), new Vector3(8.45f, 0.04f, 2.2f), new Vector3(9.3f, 0.04f, 2.5f) };
            }
            fp.color = AndesGfx.Rose;
            fp.speed = 1.8f; fp.intensity = 1f; fp.pulseCount = 7; fp.pulseSize = 0.5f;
            fp.Build(redMat, 0.07f);
            fp.active = false;
            fp.gameObject.SetActive(false);
            _infectFlows.Add(fp);
        }
    }

    // ==================================================================== teletransporte y letreros
    void BuildTeleports()
    {
        var root = new GameObject("Teleports").transform;
        root.SetParent(transform, false);
        GazeTeleport.Create(root, 0, "1 · Portal de Entrada", "Portal Cuántico", PortalPad, new Vector3(0f, 1.7f, 3f), "tp_portal");
        GazeTeleport.Create(root, 1, "2 · Puesto de Carla", "Puesto de Carla Mendoza", CarlaPad, new Vector3(-8.3f, 1.5f, 1.2f), "tp_carla");
        GazeTeleport.Create(root, 2, "3 · Zona de Analistas", "Zona de Analistas", AnalystPad, new Vector3(0f, 1.4f, 9f), "tp_analistas");
        GazeTeleport.Create(root, 3, "4 · Switch de Red SWIFT", "Switch de Red SWIFT", SwitchPad, new Vector3(9.2f, 1.6f, 2.5f), "tp_switch");
    }

    void BuildZoneSigns()
    {
        var root = new GameObject("ZoneSigns").transform;
        root.SetParent(transform, false);
        ZoneSign(root, new Vector3(0f, 3.55f, -6.3f), "ZONA 1 · PORTAL CUÁNTICO DE ENTRADA", AndesGfx.Emerald);
        ZoneSign(root, new Vector3(-8.4f, 3.35f, 1.2f), "ZONA 2 · PUESTO DE CARLA MENDOZA · SWIFT-TERM-01", AndesGfx.Amber);
        ZoneSign(root, new Vector3(0f, 3.55f, 7.6f), "ZONA 3 · ANALISTAS · 16 BUZONES", AndesGfx.Sky);
        ZoneSign(root, new Vector3(9.0f, 3.35f, 2.5f), "ZONA 4 · SWITCH DE RED SWIFT", AndesGfx.C(80, 220, 200));

        // cartel BANCO ANDINO (pared oeste)
        var cv = UIKit.WorldCanvas("BancoSign", transform, new Vector2(1100f, 240f), 5.0f);
        cv.transform.position = new Vector3(-11.88f, 3.2f, -3.2f);
        cv.transform.rotation = Quaternion.LookRotation(Vector3.left);
        UIKit.Box(cv.transform, "bg", Vector2.zero, new Vector2(1080f, 220f), AndesGfx.C(4, 18, 32));
        UIKit.Outline(cv.transform, "ol", Vector2.zero, new Vector2(1080f, 220f), AndesGfx.Emerald);
        UIKit.Label(cv.transform, "t", "BANCO ANDINO", 92, AndesGfx.Emerald, TextAnchor.MiddleCenter, new Vector2(0f, 38f), new Vector2(1040f, 110f), FontStyle.Bold, false);
        UIKit.Label(cv.transform, "s", "OFICINA DE PAGOS INTERNACIONALES · 29 ENE 2015", 38, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -52f), new Vector2(1040f, 56f), FontStyle.Normal, false);
    }

    void ZoneSign(Transform parent, Vector3 pos, string text, Color c)
    {
        var cv = UIKit.WorldCanvas("sign", parent, new Vector2(900f, 90f), 3.0f);
        cv.transform.position = pos;
        var bb = cv.gameObject.AddComponent<AndesBillboard>();
        bb.yawOnly = true;
        UIKit.Box(cv.transform, "bg", Vector2.zero, new Vector2(880f, 76f), new Color(0.02f, 0.06f, 0.10f, 0.78f));
        UIKit.Outline(cv.transform, "ol", Vector2.zero, new Vector2(880f, 76f), c);
        UIKit.Label(cv.transform, "t", text, 34, c, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(860f, 68f), FontStyle.Bold, false);
    }

    // ==================================================================== SOC
    void BuildSoc()
    {
        var cv = UIKit.WorldCanvas("SOC_Panel", transform, new Vector2(700f, 330f), 4.0f);
        cv.transform.position = new Vector3(-11.88f, 2.1f, 4.4f);
        cv.transform.rotation = Quaternion.LookRotation(Vector3.left);
        _socBg = UIKit.Box(cv.transform, "bg", Vector2.zero, new Vector2(690f, 320f), AndesGfx.C(6, 24, 38));
        UIKit.Outline(cv.transform, "ol", Vector2.zero, new Vector2(690f, 320f), AndesGfx.Sky);
        _socTitle = UIKit.Label(cv.transform, "t", "SOC · CENTRO DE OPERACIONES", 38, AndesGfx.Sky, TextAnchor.MiddleCenter, new Vector2(0f, 110f), new Vector2(660f, 60f), FontStyle.Bold, false);
        _socLine = UIKit.Label(cv.transform, "l", "Estado: normal\nAlertas tempranas recibidas: 0", 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -30f), new Vector2(650f, 200f), FontStyle.Normal, true);

        _socBeacon = AndesGfx.Prim.Empty(transform, "Beacon", new Vector3(-11.4f, 3.7f, 4.4f));
        AndesGfx.Prim.Sphere(_socBeacon.transform, "bulb", Vector3.zero, 0.3f, AndesGfx.Unlit(AndesGfx.Rose));
        AndesGfx.Prim.HaloBillboard(_socBeacon.transform, "h", Vector3.zero, 2.4f, AndesGfx.Rose.A(0.9f));
        _socBeacon.SetActive(false);
    }

    // ==================================================================== controles de defensa 3D
    void MakeOrb(Transform parent, string id, Vector3 localPos, AndesGfx.Icon icon, Color c, string title, string hover)
    {
        var o = new DefenseOrb { id = id, color = c };
        var root = AndesGfx.Prim.Empty(parent, "Defense_" + id, localPos);
        o.root = root.transform;
        root.AddComponent<AndesBob>().amplitude = 0.04f;

        o.coreMat = AndesGfx.Unlit(c.A(1f), null, false);
        AndesGfx.Prim.Sphere(root.transform, "core", Vector3.zero, 0.34f, o.coreMat);
        var ringMat = AndesGfx.Glow(c.A(0.9f), AndesGfx.RingTex);
        var ring = AndesGfx.Prim.Make(PrimitiveType.Quad, root.transform, "ring", Vector3.zero, new Vector3(0.9f, 0.9f, 1f), ringMat);
        ring.AddComponent<AndesBillboard>();
        o.haloMat = AndesGfx.Glow(c.A(0.6f), AndesGfx.Halo);
        var halo = AndesGfx.Prim.Make(PrimitiveType.Quad, root.transform, "halo", Vector3.zero, new Vector3(1.6f, 1.6f, 1f), o.haloMat);
        halo.AddComponent<AndesBillboard>();

        var cv = UIKit.WorldCanvas("lbl", root.transform, new Vector2(420f, 150f), 1.8f);
        cv.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        cv.gameObject.AddComponent<AndesBillboard>();
        UIKit.Box(cv.transform, "bg", Vector2.zero, new Vector2(410f, 140f), new Color(0.02f, 0.07f, 0.11f, 0.9f));
        UIKit.Outline(cv.transform, "ol", Vector2.zero, new Vector2(410f, 140f), c);
        o.icon = UIKit.Icon(cv.transform, "ic", icon, new Vector2(-165f, 22f), 56f, c);
        UIKit.Label(cv.transform, "t", title, 32, Color.white, TextAnchor.MiddleLeft, new Vector2(25f, 22f), new Vector2(300f, 80f), FontStyle.Bold, true);
        o.status = UIKit.Label(cv.transform, "st", "Mira 1.1 s para activar", 26, c, TextAnchor.MiddleCenter, new Vector2(0f, -38f), new Vector2(390f, 40f), FontStyle.Bold, false);

        var col = root.AddComponent<SphereCollider>();
        col.radius = 0.55f;
        var gi = root.AddComponent<GazeInteractable>();
        gi.label = hover;
        gi.haloMaterial = o.haloMat;
        gi.haloColor = c;
        gi.haloTransform = halo.transform;
        gi.attract = true;
        string capturedId = id;
        gi.onActivate = () => { if (GameManager.I != null) GameManager.I.ApplyDefense(capturedId); };
        o.gaze = gi;
        _orbs[id] = o;
        root.SetActive(false);
    }

    // ==================================================================== lógica
    void Evidence(string id)
    {
        if (GameManager.I != null) GameManager.I.RegisterEvidence(id);
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;
        if (gm.phase != _lastPhase || gm.mode != _lastMode)
        {
            _lastPhase = gm.phase; _lastMode = gm.mode;
            bool inter = gm.phase == GamePhase.Interactive;
            foreach (var g in _allEvidenceGaze) if (g != null) g.SetInteractable(inter);
            if (_rowFrom != null) { _rowFrom.SetInteractable(inter); _rowBody.SetInteractable(inter); _rowAttach.SetInteractable(inter); }
            RefreshExecButton();
            foreach (var o in _orbs.Values) o.gaze.SetInteractable(inter && !o.done);
        }
        if (_alarm)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
            _alarmLight.intensity = Mathf.Lerp(0.5f, 9f, k);
            if (_socBeacon != null) _socBeacon.transform.localScale = Vector3.one * (1f + k * 0.15f);
        }
    }

    void RefreshExecButton()
    {
        var gm = GameManager.I;
        if (gm == null || _btnExec == null) return;
        bool atk = gm.mode == SimMode.Ataque;
        bool inter = gm.phase == GamePhase.Interactive;
        bool can = inter && atk && !gm.attackExecuted;
        _btnExec.SetInteractable(can);
        _btnExec.gameObject.SetActive(true);
        if (atk)
        {
            UIKit.SetButtonLabel(_btnExec, gm.attackExecuted ? "ARCHIVO EJECUTADO · SISTEMA COMPROMETIDO" : "EJECUTAR Curriculum_RaselAhlam.pdf.exe  (ATAQUE 2016)");
            UIKit.SetButtonAccent(_btnExec, AndesGfx.Rose);
            _mailStatus.text = gm.attackExecuted ? "" : "Sin Sandbox ni MFA: ejecutar el adjunto infecta 3 PCs";
            _mailStatus.color = AndesGfx.Rose;
        }
        else
        {
            bool sb = gm.defenses.Contains("def_sandbox");
            UIKit.SetButtonLabel(_btnExec, sb ? "ADJUNTO EN CUARENTENA SANDBOX" : "EJECUCIÓN BLOQUEADA · Defensa 2026");
            UIKit.SetButtonAccent(_btnExec, AndesGfx.Emerald);
            _mailStatus.text = sb ? "El .pdf.exe se detonó en un entorno aislado" : "Activa los 3 controles 3D de defensa";
            _mailStatus.color = AndesGfx.Emerald;
        }
        _mailBadge.text = atk ? "SIN SANDBOX · 2016" : "SANDBOX ACTIVO · 2026";
        _mailBadge.color = atk ? AndesGfx.Rose : AndesGfx.Emerald;
        _mailBadgeBg.color = (atk ? AndesGfx.Rose : AndesGfx.Emerald).A(0.25f);
    }

    public void ResetState()
    {
        StopAllCoroutines();
        ResetVisuals();
    }

    void ResetVisuals()
    {
        _alarm = false;
        if (_alarmLight != null) _alarmLight.intensity = 0f;
        if (_socBeacon != null) _socBeacon.SetActive(false);
        AudioManager.I?.SetAlarm(false);
        foreach (var s in _analysts)
        {
            s.capsule.SetActive(false);
            s.infectedFx.SetActive(false);
            s.envelopeFx.SetActive(false);
            s.screenBg.color = AndesGfx.C(8, 24, 40);
            s.line.text = "analista" + s.index.ToString("00") + "@bancoandino.pe\nSin mensajes nuevos";
            s.line.color = AndesGfx.C(180, 200, 220);
            s.icon.color = AndesGfx.Sky;
        }
        if (_carlaBlock != null) _carlaBlock.gameObject.SetActive(false);
        _backdoor.SetActive(false);
        _firewallDome.SetActive(false);
        _mfaShield.SetActive(false);
        _postitBg.color = AndesGfx.C(253, 224, 71);
        _postitText.text = "CLAVE SWIFT:\nusr: cmendoza\npass: Andino2015*\n¡a la vista!";
        _postitText.color = AndesGfx.C(25, 30, 45);
        _switchStatus.text = "VLAN ÚNICA · SIN SEGMENTAR\nPCs de oficina  ⇄  red SWIFT";
        _switchStatus.color = AndesGfx.Amber;
        SetFlows(AndesGfx.C(90, 184, 255), true);
        foreach (var f in _infectFlows) { f.active = false; f.gameObject.SetActive(false); }
        if (_socBg != null) _socBg.color = AndesGfx.C(6, 24, 38);
        _socTitle.text = "SOC · CENTRO DE OPERACIONES";
        _socTitle.color = AndesGfx.Sky;
        _socLine.text = "Estado: normal\nAlertas tempranas recibidas: 0";
        _socLine.color = Color.white;
        foreach (var kv in _evGaze)
        {
            var g = kv.Value;
            g.attract = true;
            g.haloColor = AndesGfx.Amber;
        }
        foreach (var o in _orbs.Values)
        {
            o.done = false;
            o.status.text = "Mira 1.1 s para activar";
            AndesGfx.SetColor(o.coreMat, o.color); o.status.color = o.color;
        }
        ResetEvidenceRows();
        _lastPhase = (GamePhase)(-1);
    }

    void ResetEvidenceRows()
    {
        foreach (var g in new[] { _rowFrom, _rowBody, _rowAttach })
            if (g != null) UIKit.SetButtonAccent(g, AndesGfx.Amber);
    }

    void SetFlows(Color c, bool on)
    {
        foreach (var f in _normalFlows) f.SetState(c, 0.9f, 0.55f, on);
        if (_swiftFlow != null) _swiftFlow.SetState(c, 0.9f, 0.7f, on);
    }

    public void ApplyModeVisuals(SimMode mode)
    {
        bool def = mode == SimMode.Defensa;
        foreach (var o in _orbs.Values) o.root.gameObject.SetActive(def);
        RefreshExecButton();
        _lastPhase = (GamePhase)(-1);
    }

    public void MarkEvidence(string id)
    {
        GazeInteractable g;
        if (_evGaze.TryGetValue(id, out g)) { g.attract = false; g.haloColor = AndesGfx.Emerald; }
        if (id == "ev_remitente") UIKit.SetButtonAccent(_rowFrom, AndesGfx.Emerald);
        else if (id == "ev_ingenieria") UIKit.SetButtonAccent(_rowBody, AndesGfx.Emerald);
        else if (id == "ev_doble_ext") UIKit.SetButtonAccent(_rowAttach, AndesGfx.Emerald);
    }

    // ---------------------------------------------------------------- defensas
    public void ApplyDefenseVisual(string id)
    {
        DefenseOrb o;
        if (_orbs.TryGetValue(id, out o))
        {
            o.done = true;
            o.gaze.SetInteractable(false);
            o.status.text = "ACTIVO";
            o.status.color = AndesGfx.Emerald;
            AndesGfx.SetColor(o.coreMat, AndesGfx.Emerald);
        }
        if (id == "def_sandbox") StartCoroutine(CoSandbox());
        else if (id == "def_mfa") StartCoroutine(CoMfa());
        else if (id == "def_firewall") StartCoroutine(CoFirewall());
        RefreshExecButton();
    }

    IEnumerator CoSandbox()
    {
        for (int i = 0; i < _analysts.Count; i++)
        {
            _analysts[i].capsule.SetActive(true);
            _analysts[i].line.text = "analista" + _analysts[i].index.ToString("00") + "@bancoandino.pe\nCorreo en CUARENTENA";
            _analysts[i].line.color = AndesGfx.Emerald;
            _analysts[i].icon.color = AndesGfx.Emerald;
            if (i % 4 == 0) { AudioManager.I?.PlaySfx(Sfx.Tick, 0.5f); yield return new WaitForSeconds(0.08f); }
        }
        // detonación aislada sobre el monitor de Carla
        _carlaBlock.gameObject.SetActive(true);
        _carlaBlock.color = AndesGfx.C(3, 28, 18);
        _carlaBlockTitle.text = "CUARENTENA SANDBOX";
        _carlaBlockTitle.color = AndesGfx.Emerald;
        _carlaBlockLine.text = "Curriculum_RaselAhlam.pdf.exe\naislado y detonado en entorno seguro";
        StartCoroutine(CoBurst(_carla.screenWorld, AndesGfx.Emerald, 4f));
        AudioManager.I?.PlaySfx(Sfx.Boom, 0.7f);
        yield return new WaitForSeconds(3.4f);
        _carlaBlock.gameObject.SetActive(false);
    }

    IEnumerator CoMfa()
    {
        _mfaShield.SetActive(true);
        _postitBg.color = AndesGfx.Emerald;
        _postitText.text = "CIFRADO MFA\nGestor de Claves\n+ Doble Factor\n100% protegido";
        _postitText.color = AndesGfx.C(4, 40, 24);
        StartCoroutine(CoBurst(_postitRoot.position, AndesGfx.Sky, 1.8f));
        yield return null;
    }

    IEnumerator CoFirewall()
    {
        _firewallDome.SetActive(true);
        var dome = _firewallDome.transform.Find("dome");
        dome.localScale = Vector3.one * 0.3f;
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            dome.localScale = Vector3.one * Mathf.Lerp(0.3f, 3.4f, Mathf.SmoothStep(0f, 1f, t / 0.8f));
            yield return null;
        }
        _switchStatus.text = "VLAN SEGMENTADA · FIREWALL ACTIVO\nPCs de oficina  ✕  red SWIFT";
        _switchStatus.color = AndesGfx.Emerald;
        SetFlows(AndesGfx.Emerald, true);
        foreach (var f in _infectFlows) { f.active = false; f.gameObject.SetActive(false); }
        _backdoor.SetActive(false);
        StartCoroutine(CoBurst(_rackRoot.position + Vector3.up * 1.4f, AndesGfx.C(80, 220, 200), 4.5f));
        AudioManager.I?.PlaySfx(Sfx.Boom, 0.5f);
    }

    IEnumerator CoBurst(Vector3 pos, Color c, float maxSize)
    {
        var mat = AndesGfx.Glow(c.A(0.9f), AndesGfx.RingTex);
        var q = AndesGfx.Prim.Make(PrimitiveType.Quad, transform, "Burst", pos, Vector3.one * 0.2f, mat);
        q.AddComponent<AndesBillboard>();
        float t = 0f;
        while (t < 1.1f)
        {
            t += Time.deltaTime;
            float k = t / 1.1f;
            q.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, maxSize, 1f - (1f - k) * (1f - k));
            AndesGfx.SetGlowColor(mat, c.A(1f - k));
            yield return null;
        }
        Destroy(q);
    }

    // ---------------------------------------------------------------- ataque
    public void PlayAttackSequence(bool cinema)
    {
        StartCoroutine(CoAttack(cinema));
    }

    IEnumerator CoAttack(bool cinema)
    {
        // 1) Ejecución en la pantalla de Carla
        _carlaBlock.gameObject.SetActive(true);
        _carlaBlock.color = AndesGfx.C(30, 26, 70);
        _carlaBlockTitle.text = "EJECUTANDO...";
        _carlaBlockTitle.color = AndesGfx.Amber;
        _carlaBlockLine.text = "Curriculum_RaselAhlam.pdf.exe\nMacros habilitadas sin filtro Sandbox\n[INYECTANDO PAYLOAD LAZARUS...]";
        AudioManager.I?.PlaySfx(Sfx.Infect);
        yield return new WaitForSeconds(1.5f);

        // 2) Comprometida + alerta roja en el SOC
        _carlaBlock.color = AndesGfx.C(48, 4, 4);
        _carlaBlockTitle.text = "SISTEMA COMPROMETIDO";
        _carlaBlockTitle.color = AndesGfx.Rose;
        _carlaBlockLine.text = "Backdoor activo hacia el Switch de Red\nCredenciales SWIFT expuestas\n[BRECHA 2016 · US$ 951 M EN RIESGO]";
        _alarm = true;
        _socBeacon.SetActive(true);
        _socBg.color = AndesGfx.C(60, 6, 6);
        _socTitle.text = "ALERTA ROJA · SOC";
        _socTitle.color = AndesGfx.Rose;
        _socLine.text = "3 PCs comprometidas\nBackdoor hacia SWIFT\nUS$ 951 millones en riesgo";
        _socLine.color = AndesGfx.C(255, 190, 180);
        AudioManager.I?.SetAlarm(true);
        AudioManager.I?.PlaySfx(Sfx.Alert);
        StartCoroutine(CoBurst(_carla.screenWorld, AndesGfx.Rose, 4f));
        yield return new WaitForSeconds(0.8f);

        // 3) Se propaga a 3 PCs
        int[] inf = { 5, 10 };
        foreach (var i in inf)
        {
            var s = _analysts[i];
            s.infectedFx.SetActive(true);
            s.screenBg.color = AndesGfx.C(60, 6, 6);
            s.line.text = "SISTEMA COMPROMETIDO\nBackdoor activo";
            s.line.color = AndesGfx.Rose;
            s.icon.color = AndesGfx.Rose;
            AudioManager.I?.PlaySfx(Sfx.Infect, 0.6f);
            StartCoroutine(CoBurst(s.screenWorld, AndesGfx.Rose, 2.4f));
            yield return new WaitForSeconds(0.55f);
        }

        // 4) Pulsos rojos viajan por los cables al Switch
        foreach (var f in _infectFlows) { f.gameObject.SetActive(true); f.active = true; }
        SetFlows(AndesGfx.C(255, 120, 100), true);
        yield return new WaitForSeconds(cinema ? 2.5f : 1.8f);

        // 5) Backdoor abierto sobre el Switch
        _backdoor.SetActive(true);
        _switchStatus.text = "BACKDOOR ABIERTO\nacceso directo a la red SWIFT";
        _switchStatus.color = AndesGfx.Rose;
        _swiftFlow.SetState(AndesGfx.Rose, 1.8f, 1f, true);
        AudioManager.I?.PlaySfx(Sfx.Backdoor);
        StartCoroutine(CoBurst(_rackRoot.position + Vector3.up * 1.5f, AndesGfx.Rose, 5f));
    }

    // ---------------------------------------------------------------- eventos de la recreación
    public void PlayEvent(string evt)
    {
        switch (evt)
        {
            case "PORTAL_INTRO": PlayPortalArrival(); break;
            case "ENVELOPES_FLY": StartCoroutine(CoEnvelopes()); break;
            case "FATAL_CLICK": PlayAttackSequence(true); break;
            case "CABLE_INFECT":
                break;   // los pulsos rojos ya viajan desde FATAL_CLICK; aquí solo se enfatiza el Post-It
            case "BACKDOOR_OPEN": break;
            case "EMP_REWIND": StartCoroutine(CoEmp()); break;
        }
    }

    IEnumerator CoEnvelopes()
    {
        var envs = new List<Transform>();
        var mat = AndesGfx.Unlit(AndesGfx.Amber);
        for (int i = 0; i < _analysts.Count + 1; i++)
        {
            var g = AndesGfx.Prim.Empty(transform, "FlyEnv", new Vector3(0f, 2.3f, -5.5f));
            AndesGfx.Prim.Cube(g.transform, "body", Vector3.zero, new Vector3(0.34f, 0.22f, 0.02f), mat);
            AndesGfx.Prim.Cube(g.transform, "flap", new Vector3(0f, 0.03f, -0.012f), new Vector3(0.30f, 0.01f, 0.01f), AndesGfx.Unlit(AndesGfx.C(120, 70, 10)));
            AndesGfx.Prim.HaloBillboard(g.transform, "h", Vector3.zero, 0.9f, AndesGfx.Amber.A(0.6f));
            envs.Add(g.transform);
        }
        AudioManager.I?.PlaySfx(Sfx.Whoosh);
        float dur = 3.2f;
        float t = 0f;
        var starts = new Vector3[envs.Count];
        var ends = new Vector3[envs.Count];
        for (int i = 0; i < envs.Count; i++)
        {
            starts[i] = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(2.0f, 3.2f), -5.5f + Random.Range(-0.5f, 1.2f));
            ends[i] = i < _analysts.Count ? _analysts[i].screenWorld + new Vector3(0f, 0.12f, -0.15f) : _carla.screenWorld + new Vector3(0f, 0.2f, -0.2f);
        }
        while (t < dur)
        {
            t += Time.deltaTime;
            for (int i = 0; i < envs.Count; i++)
            {
                float delay = (i / (float)envs.Count) * 1.4f;
                float k = Mathf.Clamp01((t - delay) / (dur - 1.4f));
                float ease = k * k * (3f - 2f * k);
                Vector3 p = Vector3.Lerp(starts[i], ends[i], ease);
                p.y += Mathf.Sin(ease * Mathf.PI) * 0.9f;
                envs[i].position = p;
                envs[i].rotation = Quaternion.Euler(0f, Mathf.Lerp(0f, 360f, ease), 0f);
            }
            yield return null;
        }
        for (int i = 0; i < envs.Count; i++) Destroy(envs[i].gameObject);
        foreach (var s in _analysts)
        {
            s.envelopeFx.SetActive(true);
            s.line.text = "analista" + s.index.ToString("00") + "@bancoandino.pe\n1 mensaje nuevo: Rasel Ahlam";
            s.line.color = AndesGfx.Amber;
        }
        AudioManager.I?.PlaySfx(Sfx.Envelope);
    }

    IEnumerator CoEmp()
    {
        AudioManager.I?.PlaySfx(Sfx.Emp);
        var head = AndesRig.I != null ? AndesRig.I.HeadPosition : Vector3.up * 1.6f;
        var mat = AndesGfx.Glow(AndesGfx.Sky.A(1f), AndesGfx.RingTex);
        var q = AndesGfx.Prim.Make(PrimitiveType.Quad, transform, "EMP", new Vector3(head.x, 1.0f, head.z), Vector3.one, mat);
        q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        float t = 0f;
        bool reset = false;
        while (t < 1.9f)
        {
            t += Time.deltaTime;
            float k = t / 1.9f;
            q.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 46f, k);
            AndesGfx.SetGlowColor(mat, AndesGfx.Sky.A(1f - k * 0.9f));
            if (!reset && k > 0.35f)
            {
                reset = true;
                ResetVisuals();
                ApplyModeVisuals(SimMode.Ataque);
            }
            yield return null;
        }
        Destroy(q);
    }
}
