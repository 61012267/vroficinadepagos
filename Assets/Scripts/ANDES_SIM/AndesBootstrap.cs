using Google.XR.Cardboard;
using UnityEngine;

/// <summary>Equivalente a CardboardStartup del sample de Google: escaneo de visor, botones de engranaje/cerrar y recentrado.</summary>
public class AndesCardboard : MonoBehaviour
{
    bool _xr;

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.brightness = 1.0f;
        _xr = Application.platform == RuntimePlatform.Android;
        if (_xr && !Api.HasDeviceParams()) Api.ScanDeviceParams();
    }

    void Update()
    {
        if (!_xr) return;
        if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
        if (Api.IsCloseButtonPressed) Application.Quit();
        if (Api.IsTriggerHeldPressed) Api.Recenter();
        if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
        Api.UpdateScreenParams();
    }
}

/// <summary>
/// Arranque del Escenario 1: crea el rig, la retícula, audio, UI, GameManager y la Oficina de Pagos.
/// Se coloca una sola vez en la escena (la crea el menú ANDES-SIM › Construir Escenario 1).
/// </summary>
public class AndesBootstrap : MonoBehaviour
{
    public ScenarioData data;

    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.antiAliasing = 4;

        // ---- rig + cámara
        var cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
        if (cam == null)
        {
            var p = new GameObject("Player");
            p.transform.position = new Vector3(0f, 1.6f, -5.5f);
            var cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            cg.transform.SetParent(p.transform, false);
            cam = cg.AddComponent<Camera>();
            cg.AddComponent<AudioListener>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = AndesGfx.C(5, 12, 20);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        cam.allowMSAA = true;
        cam.allowHDR = false;

        var rigGo = cam.transform.parent != null ? cam.transform.parent.gameObject : cam.gameObject;
        var rig = rigGo.GetComponent<AndesRig>();
        if (rig == null) rig = rigGo.AddComponent<AndesRig>();
        rig.cam = cam;
        if (cam.GetComponent<GazePointer>() == null) cam.gameObject.AddComponent<GazePointer>();

        // ---- sistemas
        gameObject.AddComponent<AndesCardboard>();
        var audio = new GameObject("AudioManager").AddComponent<AudioManager>();
        var ui = new GameObject("UIManager").AddComponent<UIManager>();
        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();
        gm.data = data != null ? data : ScenarioData.CreateDefault();
        new GameObject("StoryDirector").AddComponent<StoryDirector>();
        new GameObject("OfficeWorld").AddComponent<OfficeWorld>();
    }

    void Start()
    {
        // selector de modo por defecto: Ataque (el jugador elige en el Portal)
        GameManager.I.mode = SimMode.Ataque;
        GameManager.I.BeginPortal();
    }
}
