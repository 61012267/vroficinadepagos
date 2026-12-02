using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIManager: HUD flotante en World Space (siempre cómodo en VR), tarjeta inspectora de evidencias,
/// panel del Portal (selector de modo), pantalla final y créditos. Todo se activa con la mirada (1.1 s).
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager I;

    const float HudDist = 2.0f, HudPitch = 24f, HudMm = 2.0f;

    Camera _cam;
    Transform _hud;
    Text _modeText, _evText, _defText, _subText, _bannerText, _hintText, _botName;
    Image _modeBadge, _modeIcon, _evFill, _defFill;
    Image _eyeL, _eyeR, _mouth, _botBody;
    GazeInteractable _btnToggle, _btnSkip, _btnFinish;
    Transform _hudBtnRoot;
    Quaternion _hudRot;
    bool _hudInit;

    // Portal
    GazeInteractable _pAttack, _pDefense;
    Image _pAttackSel, _pDefenseSel;

    // Tarjeta de evidencia
    Transform _card;
    Text _cardTag, _cardTitle, _cardDesc, _cardForensic, _cardHint, _cardStatus;
    Image _cardAccent;

    // Final / créditos
    Transform _final, _credits;
    Text _fTitle, _fSummary, _fEv, _fDef, _fMoney;
    Image _fMoneyBox;

    string _botEmotion = "happy";
    float _blink;

    void Awake() { I = this; }

    void Start()
    {
        _cam = Camera.main;
        BuildHud();
    }

    // ================================================================== HUD
    void BuildHud()
    {
        var go = new GameObject("HUD_WorldSpace");
        _hud = go.transform;
        var cv = UIKit.WorldCanvas("HudCanvas", _hud, new Vector2(860f, 380f), HudMm);
        var t = cv.transform;

        // fondo general suave
        UIKit.Box(t, "bgSoft", new Vector2(0f, 20f), new Vector2(860f, 300f), new Color(0.01f, 0.03f, 0.06f, 0.30f));

        // fila superior: modo + contadores
        _modeBadge = UIKit.Box(t, "modeBadge", new Vector2(-270f, 165f), new Vector2(310f, 56f), new Color(0.02f, 0.06f, 0.1f, 0.94f));
        _modeIcon = UIKit.Icon(t, "modeIcon", AndesGfx.Icon.Warning, new Vector2(-398f, 165f), 36f, AndesGfx.Rose);
        _modeText = UIKit.Label(t, "modeText", "MODO ATAQUE 2016", 27, Color.white, TextAnchor.MiddleLeft, new Vector2(-250f, 165f), new Vector2(250f, 50f), FontStyle.Bold, false);

        var evBox = UIKit.Box(t, "evBox", new Vector2(-20f, 165f), new Vector2(215f, 56f), new Color(0.02f, 0.06f, 0.1f, 0.94f));
        UIKit.Icon(t, "evIcon", AndesGfx.Icon.Eye, new Vector2(-108f, 165f), 32f, AndesGfx.Sky);
        _evText = UIKit.Label(t, "evText", "Evidencias 0/5", 25, Color.white, TextAnchor.MiddleLeft, new Vector2(-1f, 165f), new Vector2(170f, 50f), FontStyle.Bold, false);

        var dfBox = UIKit.Box(t, "dfBox", new Vector2(215f, 165f), new Vector2(215f, 56f), new Color(0.02f, 0.06f, 0.1f, 0.94f));
        UIKit.Icon(t, "dfIcon", AndesGfx.Icon.Shield, new Vector2(127f, 165f), 32f, AndesGfx.Emerald);
        _defText = UIKit.Label(t, "dfText", "Defensas 0/3", 25, Color.white, TextAnchor.MiddleLeft, new Vector2(234f, 165f), new Vector2(170f, 50f), FontStyle.Bold, false);

        _bannerText = UIKit.Label(t, "banner", "", 22, AndesGfx.Slate, TextAnchor.MiddleRight, new Vector2(375f, 165f), new Vector2(110f, 50f), FontStyle.Bold, false);
        _bannerText.gameObject.SetActive(false);

        // subtítulos de ANDES-BOT
        UIKit.Box(t, "subBg", new Vector2(0f, 30f), new Vector2(860f, 190f), new Color(0.02f, 0.06f, 0.1f, 0.94f));
        UIKit.Outline(t, "subOl", new Vector2(0f, 30f), new Vector2(860f, 190f), AndesGfx.Sky.A(0.8f));
        BuildBotFace(t, new Vector2(-370f, 30f));
        _botName = UIKit.Label(t, "botName", "ANDES-BOT", 20, AndesGfx.Sky, TextAnchor.UpperLeft, new Vector2(60f, 106f), new Vector2(680f, 26f), FontStyle.Bold, false);
        _subText = UIKit.Label(t, "subText", "", 29, Color.white, TextAnchor.MiddleLeft, new Vector2(50f, 22f), new Vector2(690f, 150f), FontStyle.Normal, true);
        _subText.resizeTextForBestFit = true;
        _subText.resizeTextMinSize = 21;
        _subText.resizeTextMaxSize = 30;

        // fila de botones mirables
        var hb = new GameObject("buttons", typeof(RectTransform));
        hb.transform.SetParent(t, false);
        _hudBtnRoot = hb.transform;
        _btnToggle = UIKit.Button(_hudBtnRoot, "btnToggle", "Cambiar a DEFENSA 2026", new Vector2(-205f, -130f), new Vector2(410f, 76f), AndesGfx.Emerald,
            AndesGfx.Icon.Swap, () => { if (GameManager.I != null) GameManager.I.ToggleMode(); }, 27, "Cambiar de modo (Ataque 2016 / Defensa 2026)");
        _btnSkip = UIKit.Button(_hudBtnRoot, "btnSkip", "Saltar a la simulación", new Vector2(-205f, -130f), new Vector2(410f, 76f), AndesGfx.Sky,
            AndesGfx.Icon.Next, () => { if (GameManager.I != null) GameManager.I.BeginInteractive(1, true); }, 27, "Saltar la recreación e interactuar");
        _btnFinish = UIKit.Button(_hudBtnRoot, "btnFinish", "Finalizar Escenario", new Vector2(225f, -130f), new Vector2(390f, 76f), AndesGfx.Amber,
            AndesGfx.Icon.Flag, () => { if (GameManager.I != null) GameManager.I.EndScenario(); }, 27, "Finalizar Escenario y ver resultado");
        _hintText = UIKit.Label(t, "hint", "Mira un botón fijamente 1.1 s para activarlo", 24, AndesGfx.Slate, TextAnchor.MiddleCenter,
            new Vector2(-205f, -130f), new Vector2(410f, 70f), FontStyle.Italic, true);

        RefreshHud();
        RefreshModeButtons();
        SetPhase(GamePhase.Portal);
        PlaceHudInstant();
    }

    void BuildBotFace(Transform parent, Vector2 pos)
    {
        _botBody = UIKit.Box(parent, "botBody", pos, new Vector2(104f, 92f), new Color(0.10f, 0.20f, 0.30f, 1f));
        UIKit.Outline(parent, "botOl", pos, new Vector2(104f, 92f), AndesGfx.Sky);
        UIKit.Box(parent, "antenna", pos + new Vector2(0f, 56f), new Vector2(8f, 22f), AndesGfx.Sky, AndesGfx.Square);
        UIKit.Box(parent, "antennaTip", pos + new Vector2(0f, 70f), new Vector2(16f, 16f), AndesGfx.Emerald, AndesGfx.Circle);
        _eyeL = UIKit.Box(parent, "eyeL", pos + new Vector2(-24f, 10f), new Vector2(24f, 24f), AndesGfx.Sky, AndesGfx.Circle);
        _eyeR = UIKit.Box(parent, "eyeR", pos + new Vector2(24f, 10f), new Vector2(24f, 24f), AndesGfx.Sky, AndesGfx.Circle);
        _mouth = UIKit.Box(parent, "mouth", pos + new Vector2(0f, -24f), new Vector2(40f, 8f), AndesGfx.Emerald);
    }

    public void SetEmotion(string e) { _botEmotion = e; }

    void AnimateBot()
    {
        if (_eyeL == null) return;
        Color c = AndesGfx.Sky;
        switch (_botEmotion)
        {
            case "worried": c = AndesGfx.Amber; break;
            case "alert": c = AndesGfx.Rose; break;
            case "curious": c = AndesGfx.C(180, 140, 255); break;
            case "hope": c = AndesGfx.Emerald; break;
        }
        _eyeL.color = Color.Lerp(_eyeL.color, c, 0.2f);
        _eyeR.color = _eyeL.color;
        _mouth.color = _eyeL.color;
        _blink -= Time.deltaTime;
        float eyeH = 24f;
        if (_blink < 0f) { eyeH = 4f; if (_blink < -0.12f) _blink = 2.5f + Random.value * 2f; }
        _eyeL.rectTransform.sizeDelta = new Vector2(24f, eyeH);
        _eyeR.rectTransform.sizeDelta = new Vector2(24f, eyeH);
        float v = AudioManager.I != null ? AudioManager.I.VoiceLevel : 0f;
        float talk = (AudioManager.I != null && AudioManager.I.IsSpeaking) ? Mathf.Max(0.25f, v) : 0f;
        _mouth.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(40f, 30f, talk), Mathf.Lerp(8f, 26f, Mathf.Clamp01(talk * 1.4f)));
    }

    void PlaceHudInstant()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;
        _hudRot = HudTargetRotation();
        ApplyHudPose(_hudRot);
        _hudInit = true;
    }

    Quaternion HudTargetRotation()
    {
        Vector3 f = _cam.transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.01f) f = _cam.transform.up; f.y = 0f;
        float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        return Quaternion.Euler(HudPitch, yaw, 0f);   // dirección de la posición del HUD (hacia abajo HudPitch)
    }

    void ApplyHudPose(Quaternion dirRot)
    {
        Vector3 dir = dirRot * Vector3.forward;
        Vector3 pos = _cam.transform.position + dir * HudDist;
        _hud.position = pos;
        _hud.rotation = Quaternion.LookRotation(pos - _cam.transform.position, Vector3.up);
    }

    void LateUpdate()
    {
        if (_cam == null) { _cam = Camera.main; if (_cam == null) return; }
        if (_hud == null) return;
        if (!_hudInit) PlaceHudInstant();
        Quaternion target = HudTargetRotation();
        float ang = Quaternion.Angle(_hudRot, target);
        float k = ang > 30f ? 5f : (ang > 12f ? 2.2f : 0.9f);
        _hudRot = Quaternion.Slerp(_hudRot, target, 1f - Mathf.Exp(-k * Time.unscaledDeltaTime));
        ApplyHudPose(_hudRot);
        AnimateBot();
        FaceHead(_card);
    }

    static void FaceHead(Transform t)
    {
    }

    // ------------------------------------------------------------------ API HUD
    public void SetSubtitle(string text)
    {
        if (_subText != null) _subText.text = text;
    }

    public void SetShot(int i, int total, string title)
    {
        if (_botName == null) return;
        _botName.text = i > 0 ? "ANDES-BOT  ·  TOMA " + i + " DE " + total + "  ·  " + title : "ANDES-BOT";
        SetBanner(i > 0 ? "TOMA " + i + "/" + total : "");
    }

    public void SetBanner(string text)
    {
        if (_bannerText == null) return;
        _bannerText.text = text;
        _bannerText.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    public void RefreshHud()
    {
        var gm = GameManager.I;
        if (gm == null || _evText == null) return;
        _evText.text = "Evidencias " + gm.EvidenceCount + "/" + gm.data.evidenceTotal;
        _defText.text = "Defensas " + gm.DefenseCount + "/" + gm.data.defenseTotal;
        RefreshModeButtons();
    }

    public void RefreshModeButtons()
    {
        var gm = GameManager.I;
        if (gm == null || _modeText == null) return;
        bool atk = gm.mode == SimMode.Ataque;
        _modeText.text = atk ? "MODO ATAQUE 2016" : "MODO DEFENSA 2026";
        _modeText.color = atk ? AndesGfx.C(255, 160, 150) : AndesGfx.C(150, 255, 200);
        _modeIcon.sprite = AndesGfx.GetIcon(atk ? AndesGfx.Icon.Warning : AndesGfx.Icon.Shield);
        _modeIcon.color = atk ? AndesGfx.Rose : AndesGfx.Emerald;
        UIKit.SetButtonLabel(_btnToggle, atk ? "Cambiar a DEFENSA 2026" : "Cambiar a ATAQUE 2016");
        UIKit.SetButtonAccent(_btnToggle, atk ? AndesGfx.Emerald : AndesGfx.Rose);
        if (_pAttackSel != null)
        {
            _pAttackSel.gameObject.SetActive(atk);
            _pDefenseSel.gameObject.SetActive(!atk);
        }
    }

    public void SetPhase(GamePhase p)
    {
        if (_btnToggle == null) return;
        bool portal = p == GamePhase.Portal, cinema = p == GamePhase.Cinema, inter = p == GamePhase.Interactive, ended = p == GamePhase.Ended;
        _btnToggle.gameObject.SetActive(inter);
        _btnSkip.gameObject.SetActive(cinema);
        _hintText.gameObject.SetActive(portal || ended);
        _hintText.text = portal ? "Mira un botón fijamente 1.1 s para activarlo" : "Elige una opción con la mirada";
        _btnFinish.gameObject.SetActive(!ended);
        _btnFinish.SetInteractable(inter);
        SetBanner(cinema ? "ACTO 1" : (inter ? "ACTO 2" : ""));
        if (_pAttack != null) _pAttack.transform.parent.parent.gameObject.SetActive(portal);
        RefreshModeButtons();
    }

    // ================================================================== PORTAL
    public Canvas BuildPortalPanel(Transform parent, Vector3 localPos)
    {
        var cv = UIKit.WorldCanvas("PortalPanel", parent, new Vector2(900f, 500f), 2.4f);
        cv.transform.localPosition = localPos;
        var t = cv.transform;
        UIKit.Box(t, "bg", Vector2.zero, new Vector2(900f, 500f), new Color(0.02f, 0.06f, 0.10f, 0.93f));
        UIKit.Outline(t, "ol", Vector2.zero, new Vector2(900f, 500f), AndesGfx.Emerald);
        UIKit.Label(t, "k", "ANDES-SIM VR  ·  ESCENARIO 01  ·  CASO BANCO ANDINO", 26, AndesGfx.Emerald, TextAnchor.MiddleCenter, new Vector2(0f, 212f), new Vector2(860f, 36f), FontStyle.Bold, false);
        UIKit.Label(t, "title", "Oficina de Pagos · Banco Andino", 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 150f), new Vector2(860f, 66f), FontStyle.Bold, false);
        UIKit.Label(t, "date", "Jueves 29 de enero de 2015  ·  Narra ANDES-BOT", 30, AndesGfx.Sky, TextAnchor.MiddleCenter, new Vector2(0f, 98f), new Vector2(860f, 40f), FontStyle.Normal, false);
        UIKit.Label(t, "pick", "Elige tu modo de simulación:", 28, AndesGfx.Slate, TextAnchor.MiddleCenter, new Vector2(0f, 46f), new Vector2(860f, 36f), FontStyle.Normal, false);

        var row = new GameObject("modeRow", typeof(RectTransform));
        row.transform.SetParent(t, false);
        _pAttackSel = UIKit.Box(row.transform, "selA", new Vector2(-220f, -22f), new Vector2(424f, 108f), AndesGfx.Rose.A(0.5f));
        _pDefenseSel = UIKit.Box(row.transform, "selD", new Vector2(220f, -22f), new Vector2(424f, 108f), AndesGfx.Emerald.A(0.5f));
        _pAttack = UIKit.Button(row.transform, "btnAttack", "MODO ATAQUE 2016", new Vector2(-220f, -22f), new Vector2(400f, 84f), AndesGfx.Rose,
            AndesGfx.Icon.Warning, () => { if (GameManager.I != null) GameManager.I.SetMode(SimMode.Ataque); }, 28, "Elegir MODO ATAQUE 2016");
        _pDefense = UIKit.Button(row.transform, "btnDefense", "MODO DEFENSA 2026", new Vector2(220f, -22f), new Vector2(400f, 84f), AndesGfx.Emerald,
            AndesGfx.Icon.Shield, () => { if (GameManager.I != null) GameManager.I.SetMode(SimMode.Defensa); }, 28, "Elegir MODO DEFENSA 2026");

        UIKit.Button(t, "btnCinema", "Ver recreación (6 tomas)", new Vector2(-220f, -150f), new Vector2(400f, 84f), AndesGfx.Sky,
            AndesGfx.Icon.Play, () => { if (GameManager.I != null) GameManager.I.StartCinema(); }, 28, "Ver la recreación cinematográfica");
        UIKit.Button(t, "btnInteract", "Ir a la simulación", new Vector2(220f, -150f), new Vector2(400f, 84f), AndesGfx.Emerald,
            AndesGfx.Icon.Next, () => { if (GameManager.I != null) GameManager.I.BeginInteractive(1, true); }, 28, "Ir directo a la simulación");
        UIKit.Label(t, "foot", "Tip: también puedes teletransportarte mirando los puntos verdes del suelo", 22, AndesGfx.Slate, TextAnchor.MiddleCenter, new Vector2(0f, -226f), new Vector2(860f, 30f), FontStyle.Italic, false);
        return cv;
    }

    // ================================================================== TARJETA DE EVIDENCIA
    void EnsureCard()
    {
        if (_card != null) return;
        var cv = UIKit.WorldCanvas("EvidenceCard", null, new Vector2(840f, 500f), 2.0f);
        _card = cv.transform;
        var t = cv.transform;
        UIKit.Box(t, "bg", Vector2.zero, new Vector2(840f, 500f), new Color(0.02f, 0.05f, 0.09f, 0.97f));
        _cardAccent = UIKit.Outline(t, "ol", Vector2.zero, new Vector2(840f, 500f), AndesGfx.Amber);
        UIKit.Box(t, "headBar", new Vector2(0f, 218f), new Vector2(808f, 52f), new Color(0.07f, 0.12f, 0.19f, 1f));
        _cardTag = UIKit.Label(t, "tag", "", 24, AndesGfx.Amber, TextAnchor.MiddleLeft, new Vector2(-170f, 218f), new Vector2(440f, 46f), FontStyle.Bold, false);
        _cardStatus = UIKit.Label(t, "status", "", 22, AndesGfx.Emerald, TextAnchor.MiddleRight, new Vector2(225f, 218f), new Vector2(330f, 46f), FontStyle.Bold, false);
        _cardTitle = UIKit.Label(t, "title", "", 40, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 162f), new Vector2(790f, 52f), FontStyle.Bold, false);
        _cardDesc = UIKit.Label(t, "desc", "", 28, AndesGfx.C(214, 226, 240), TextAnchor.UpperLeft, new Vector2(0f, 74f), new Vector2(790f, 118f), FontStyle.Normal, true);
        _cardDesc.resizeTextForBestFit = true; _cardDesc.resizeTextMinSize = 22; _cardDesc.resizeTextMaxSize = 28;
        UIKit.Box(t, "forBg", new Vector2(0f, -22f), new Vector2(790f, 100f), new Color(0.04f, 0.08f, 0.12f, 1f));
        _cardForensic = UIKit.Label(t, "forensic", "", 23, AndesGfx.C(253, 224, 140), TextAnchor.MiddleLeft, new Vector2(0f, -22f), new Vector2(760f, 96f), FontStyle.Normal, true);
        _cardForensic.resizeTextForBestFit = true; _cardForensic.resizeTextMinSize = 17; _cardForensic.resizeTextMaxSize = 23;
        _cardHint = UIKit.Label(t, "hint", "", 25, AndesGfx.C(150, 255, 200), TextAnchor.MiddleLeft, new Vector2(-150f, -108f), new Vector2(500f, 66f), FontStyle.Italic, true);
        _cardHint.resizeTextForBestFit = true; _cardHint.resizeTextMinSize = 18; _cardHint.resizeTextMaxSize = 25;
        UIKit.Button(t, "btnClose", "Cerrar", new Vector2(285f, -108f), new Vector2(210f, 66f), AndesGfx.Emerald, AndesGfx.Icon.Check, HideAndNotify, 28, "Cerrar tarjeta");
        // la tarjeta usa un único botón; margen inferior para respirar
        UIKit.Label(t, "foot", "Mira «Cerrar» 1.1 s para continuar", 20, AndesGfx.Slate, TextAnchor.MiddleCenter, new Vector2(0f, -190f), new Vector2(800f, 30f), FontStyle.Italic, false);
        _card.gameObject.SetActive(false);
    }

    void HideAndNotify()
    {
        HideEvidenceCard();
        if (GameManager.I != null) GameManager.I.OnEvidenceCardClosed();
    }

    public void ShowEvidenceCard(EvidenceInfo e, bool isNew, SimMode mode)
    {
        EnsureCard();
        if (_cam == null) _cam = Camera.main;
        _cardTag.text = e.tag;
        _cardTitle.text = e.title;
        _cardDesc.text = e.description;
        _cardForensic.text = e.forensic;
        _cardHint.text = mode == SimMode.Defensa ? e.defenseHint : "Modo Ataque 2016: ninguna defensa lo detiene. Cambia a Modo Defensa para ver el control.";
        _cardStatus.text = isNew ? "EVIDENCIA REGISTRADA" : "YA REGISTRADA";
        _cardAccent.color = mode == SimMode.Ataque ? AndesGfx.Amber : AndesGfx.Emerald;
        Vector3 f = _cam.transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
        f.Normalize();
        Vector3 pos = _cam.transform.position + f * 1.9f + Vector3.up * 0.18f;
        _card.position = pos;
        _card.rotation = Quaternion.LookRotation(new Vector3(f.x, 0f, f.z), Vector3.up);
        _card.gameObject.SetActive(true);
    }

    public void HideEvidenceCard()
    {
        if (_card != null) _card.gameObject.SetActive(false);
    }

    // ================================================================== PANTALLA FINAL
    void BuildFinal()
    {
        var cv = UIKit.WorldCanvas("FinalScreen", null, new Vector2(1000f, 640f), 2.0f);
        _final = cv.transform;
        var t = cv.transform;
        UIKit.Box(t, "bg", Vector2.zero, new Vector2(1000f, 640f), new Color(0.02f, 0.05f, 0.09f, 0.97f));
        UIKit.Outline(t, "ol", Vector2.zero, new Vector2(1000f, 640f), AndesGfx.Emerald);
        UIKit.Label(t, "kick", "ANDES-SIM VR  ·  GameManager.EndScenario()", 22, AndesGfx.Slate, TextAnchor.MiddleLeft, new Vector2(-250f, 292f), new Vector2(480f, 30f), FontStyle.Bold, false);
        _fTitle = UIKit.Label(t, "title", "", 42, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 244f), new Vector2(960f, 54f), FontStyle.Bold, false);
        _fSummary = UIKit.Label(t, "sum", "", 26, AndesGfx.C(214, 226, 240), TextAnchor.UpperCenter, new Vector2(0f, 176f), new Vector2(930f, 76f), FontStyle.Normal, true);
        _fSummary.resizeTextForBestFit = true; _fSummary.resizeTextMinSize = 20; _fSummary.resizeTextMaxSize = 26;

        // tarjetas de métricas
        MetricCard(t, new Vector2(-330f, 82f), "EVIDENCIAS", out _fEv, AndesGfx.Sky);
        MetricCard(t, new Vector2(0f, 82f), "CONTROLES 3D", out _fDef, AndesGfx.Emerald);
        _fMoneyBox = MetricCard(t, new Vector2(330f, 82f), "IMPACTO SWIFT", out _fMoney, AndesGfx.Rose);

        // comparativa 2016 vs 2026
        UIKit.Box(t, "cA", new Vector2(-250f, -62f), new Vector2(480f, 170f), AndesGfx.Rose.A(0.14f));
        UIKit.Outline(t, "cAo", new Vector2(-250f, -62f), new Vector2(480f, 170f), AndesGfx.Rose);
        UIKit.Label(t, "cAt", "MODO ATAQUE (2016)", 24, AndesGfx.Rose, TextAnchor.MiddleLeft, new Vector2(-250f, -8f), new Vector2(440f, 30f), FontStyle.Bold, false);
        UIKit.Label(t, "cAb", "· Correo a 16 buzones sin Sandbox\n· 3 PCs infectadas · Backdoor al Switch\n· US$ 951 millones en riesgo", 23, Color.white, TextAnchor.UpperLeft, new Vector2(-250f, -75f), new Vector2(440f, 100f), FontStyle.Normal, true);

        UIKit.Box(t, "cD", new Vector2(250f, -62f), new Vector2(480f, 170f), AndesGfx.Emerald.A(0.14f));
        UIKit.Outline(t, "cDo", new Vector2(250f, -62f), new Vector2(480f, 170f), AndesGfx.Emerald);
        UIKit.Label(t, "cDt", "MODO DEFENSA (2026)", 24, AndesGfx.Emerald, TextAnchor.MiddleLeft, new Vector2(250f, -8f), new Vector2(440f, 30f), FontStyle.Bold, false);
        UIKit.Label(t, "cDb", "· Cuarentena Sandbox · Claves + MFA\n· Firewall de Aislamiento en el Switch\n· 0 PCs infectadas · US$ 0 perdidos", 23, Color.white, TextAnchor.UpperLeft, new Vector2(250f, -75f), new Vector2(440f, 100f), FontStyle.Normal, true);

        // botones mirables
        UIKit.Button(t, "btnOpp", "Probar Modo Opuesto", new Vector2(-330f, -240f), new Vector2(320f, 84f), AndesGfx.Sky, AndesGfx.Icon.Swap,
            () => { if (GameManager.I != null) GameManager.I.TryOppositeMode(); }, 25, "Probar el modo opuesto");
        UIKit.Button(t, "btnRestart", "Repetir Escenario", new Vector2(0f, -240f), new Vector2(320f, 84f), AndesGfx.Emerald, AndesGfx.Icon.Replay,
            () => { if (GameManager.I != null) GameManager.I.RestartScenario(); }, 25, "Repetir el escenario");
        UIKit.Button(t, "btnCredits", "Créditos", new Vector2(330f, -240f), new Vector2(320f, 84f), AndesGfx.Amber, AndesGfx.Icon.Credits,
            () => { if (GameManager.I != null) GameManager.I.ShowCredits(); }, 25, "Ver créditos de los recursos");
        _final.gameObject.SetActive(false);
    }

    Image MetricCard(Transform t, Vector2 pos, string label, out Text value, Color accent)
    {
        var bg = UIKit.Box(t, "m_" + label, pos, new Vector2(300f, 118f), new Color(0.05f, 0.09f, 0.14f, 1f));
        UIKit.Outline(t, "mo_" + label, pos, new Vector2(300f, 118f), accent.A(0.7f));
        UIKit.Label(t, "ml_" + label, label, 21, AndesGfx.Slate, TextAnchor.MiddleCenter, pos + new Vector2(0f, 40f), new Vector2(280f, 26f), FontStyle.Bold, false);
        value = UIKit.Label(t, "mv_" + label, "", 38, accent, TextAnchor.MiddleCenter, pos + new Vector2(0f, -8f), new Vector2(285f, 70f), FontStyle.Bold, true);
        value.resizeTextForBestFit = true; value.resizeTextMinSize = 22; value.resizeTextMaxSize = 38;
        return bg;
    }

    public void ShowFinal(FinalSummary s)
    {
        if (_final == null) BuildFinal();
        if (_cam == null) _cam = Camera.main;
        _fTitle.text = s.title;
        _fSummary.text = s.summary;
        _fEv.text = s.evidences + "/" + s.evidenceTotal;
        _fDef.text = s.defenses + "/" + s.defenseTotal;
        if (s.mode == SimMode.Ataque)
        {
            _fMoney.text = "US$ 951 M en riesgo\n" + s.infectedPcs + " PCs infectadas";
            _fMoney.color = AndesGfx.Rose;
        }
        else
        {
            bool all = s.defenses >= s.defenseTotal;
            _fMoney.text = all ? "US$ 0 perdidos\n0 PCs infectadas" : "Riesgo parcial\nActiva los 3 controles";
            _fMoney.color = all ? AndesGfx.Emerald : AndesGfx.Amber;
        }
        Vector3 f = _cam.transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
        f.Normalize();
        _final.position = _cam.transform.position + f * 2.35f + Vector3.up * 0.12f;
        _final.rotation = Quaternion.LookRotation(f, Vector3.up);
        _final.gameObject.SetActive(true);
        ShowCredits(false);
    }

    public void HideFinal()
    {
        if (_final != null) _final.gameObject.SetActive(false);
        ShowCredits(false);
    }

    // ================================================================== CRÉDITOS
    public void ShowCredits(bool show)
    {
        if (!show) { if (_credits != null) _credits.gameObject.SetActive(false); return; }
        if (_credits == null)
        {
            var cv = UIKit.WorldCanvas("Credits", null, new Vector2(940f, 600f), 2.0f);
            _credits = cv.transform;
            var t = cv.transform;
            UIKit.Box(t, "bg", Vector2.zero, new Vector2(940f, 600f), new Color(0.02f, 0.05f, 0.09f, 0.98f));
            UIKit.Outline(t, "ol", Vector2.zero, new Vector2(940f, 600f), AndesGfx.Amber);
            UIKit.Label(t, "title", "Créditos y recursos", 44, AndesGfx.Amber, TextAnchor.MiddleCenter, new Vector2(0f, 255f), new Vector2(880f, 60f), FontStyle.Bold, false);
            var txt = string.Join("\n\n", GameManager.I.data.credits.ToArray());
            var body = UIKit.Label(t, "body", txt, 25, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 20f), new Vector2(860f, 440f), FontStyle.Normal, true);
            body.resizeTextForBestFit = true; body.resizeTextMinSize = 18; body.resizeTextMaxSize = 25;
            UIKit.Button(t, "btnBack", "Volver al resumen", new Vector2(0f, -250f), new Vector2(380f, 80f), AndesGfx.Emerald, AndesGfx.Icon.Check, () => ShowCredits(false), 28, "Volver al resumen");
        }
        Vector3 f = _cam.transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
        f.Normalize();
        _credits.position = _cam.transform.position + f * 2.2f + Vector3.up * 0.1f;
        _credits.rotation = Quaternion.LookRotation(f, Vector3.up);
        _credits.gameObject.SetActive(true);
    }
}
