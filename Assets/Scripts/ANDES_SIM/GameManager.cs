using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Resumen comparativo que muestra la pantalla final.</summary>
public class FinalSummary
{
    public SimMode mode;
    public int evidences, evidenceTotal, defenses, defenseTotal, infectedPcs;
    public bool complete;           // true si el resultado del modo es el "ideal" de ese modo
    public string impactValue;      // texto corto para la tarjeta Impacto SWIFT
    public string title;
    public string summary;
    public string voiceId;
}

/// <summary>
/// GameManager: contrato común de todos los escenarios de ANDES-SIM.
/// Controla el modo (ataque/defensa), las evidencias encontradas, las defensas aplicadas y la pantalla final.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    public ScenarioData data;                       // textos, fechas y cifras del escenario
    public SimMode mode = SimMode.Ataque;
    public GamePhase phase = GamePhase.Portal;

    public readonly HashSet<string> evidences = new HashSet<string>();
    public readonly HashSet<string> defenses = new HashSet<string>();
    public bool attackExecuted;

    public event Action StateChanged;

    bool _allEvidenceSaid, _allDefenseSaid;
    Coroutine _intro;

    public int EvidenceCount { get { return evidences.Count; } }
    public int DefenseCount { get { return defenses.Count; } }
    public int InfectedPcs { get { return attackExecuted ? data.infectedPcs : 0; } }

    void Awake()
    {
        I = this;
        if (data == null) data = ScenarioData.CreateDefault();
    }

    // ------------------------------------------------------------------ narración
    /// <summary>ANDES-BOT dice una línea del guion (subtítulo + voz). Devuelve la duración en segundos.</summary>
    public float Say(string id)
    {
        string text = data.Text(id);
        if (UIManager.I != null) UIManager.I.SetSubtitle(text);
        return AudioManager.I != null ? AudioManager.I.Speak(id, text) : 4f;
    }

    IEnumerator SayThen(string id, float gap, Action then)
    {
        float d = Say(id);
        yield return new WaitForSeconds(d + gap);
        if (then != null) then();
    }

    // ------------------------------------------------------------------ flujo
    /// <summary>Inicio: aparece en el Portal Cuántico y ANDES-BOT da la bienvenida.</summary>
    public void BeginPortal()
    {
        phase = GamePhase.Portal;
        attackExecuted = false;
        defenses.Clear();
        evidences.Clear();
        _allEvidenceSaid = _allDefenseSaid = false;
        if (OfficeWorld.I != null) { OfficeWorld.I.ResetState(); OfficeWorld.I.ApplyModeVisuals(mode); OfficeWorld.I.PlayPortalArrival(); }
        if (UIManager.I != null) { UIManager.I.SetPhase(phase); UIManager.I.HideFinal(); UIManager.I.HideEvidenceCard(); }
        GazeTeleport.SetCurrent(0);
        if (AndesRig.I != null)
        {
            AndesRig.I.currentPad = 0;
            AndesRig.I.TeleportTo(new Vector3(0f, 0f, -5.5f), new Vector3(0f, 1.7f, 3f), null, false);
        }
        if (AudioManager.I != null) AudioManager.I.PlaySfx(Sfx.Portal);
        if (_intro != null) StopCoroutine(_intro);
        _intro = StartCoroutine(PortalIntro());
        Raise();
    }

    IEnumerator PortalIntro()
    {
        yield return new WaitForSeconds(1.2f);
        yield return SayThen("welcome", 0.5f, null);
        yield return SayThen("welcome2", 0.5f, null);
        yield return SayThen("gaze_help", 0f, null);
    }

    public void StartCinema()
    {
        if (phase == GamePhase.Cinema) return;
        if (_intro != null) { StopCoroutine(_intro); _intro = null; }
        phase = GamePhase.Cinema;
        attackExecuted = false;
        defenses.Clear();
        if (UIManager.I != null) { UIManager.I.SetPhase(phase); UIManager.I.HideEvidenceCard(); }
        GazeTeleport.SetAllVisible(false);
        if (OfficeWorld.I != null) { OfficeWorld.I.ResetState(); OfficeWorld.I.ApplyModeVisuals(SimMode.Ataque); }
        if (StoryDirector.I != null) StoryDirector.I.Play();
        Raise();
    }

    /// <summary>Acto 2: simulación interactiva en el modo elegido. pad: 0 portal, 1 Carla, 2 analistas, 3 switch.</summary>
    public void BeginInteractive(int pad = 1, bool announceMode = true)
    {
        if (_intro != null) { StopCoroutine(_intro); _intro = null; }
        if (StoryDirector.I != null) StoryDirector.I.Stop();
        phase = GamePhase.Interactive;
        if (OfficeWorld.I != null) { OfficeWorld.I.ResetState(); OfficeWorld.I.ApplyModeVisuals(mode); }
        if (UIManager.I != null) { UIManager.I.SetPhase(phase); UIManager.I.HideFinal(); UIManager.I.HideEvidenceCard(); }
        MoveToPad(pad, announceMode ? (mode == SimMode.Ataque ? "mode_attack" : "mode_defense") : null);
        Raise();
    }

    void MoveToPad(int pad, string sayId)
    {
        var tp = GazeTeleport.Get(pad);
        Vector3 pos = tp != null ? tp.transform.position : new Vector3(-6.6f, 0f, 1.2f);
        Vector3 look = tp != null ? tp.lookAt : new Vector3(-8.3f, 1.5f, 1.2f);
        GazeTeleport.SetCurrent(pad);
        if (AndesRig.I != null)
        {
            AndesRig.I.currentPad = pad;
            AndesRig.I.TeleportTo(pos, look, () => { if (sayId != null) Say(sayId); }, true);
        }
    }

    public void OnTeleportRequested(GazeTeleport tp)
    {
        if (phase == GamePhase.Cinema || phase == GamePhase.Ended) return;
        if (UIManager.I != null) UIManager.I.HideEvidenceCard();
        if (phase == GamePhase.Portal && tp.index != 0)
        {
            BeginInteractive(tp.index, false);
            return;
        }
        GazeTeleport.SetCurrent(tp.index);
        AndesRig.I.currentPad = tp.index;
        AndesRig.I.TeleportTo(tp.transform.position, tp.lookAt, () =>
        {
            Say(tp.voiceId);
            if (tp.index == 1 && evidences.Count == 0) StartCoroutine(Later(6.5f, () => { if (phase == GamePhase.Interactive && evidences.Count == 0) Say("mail_hint"); }));
        }, true);
    }

    IEnumerator Later(float s, Action a) { yield return new WaitForSeconds(s); if (a != null) a(); }

    // ------------------------------------------------------------------ modo
    public void SetMode(SimMode m, bool announce = true)
    {
        bool same = mode == m;
        mode = m;
        if (!same || phase == GamePhase.Interactive)
        {
            attackExecuted = false;
            defenses.Clear();
            _allDefenseSaid = false;
            if (OfficeWorld.I != null) { OfficeWorld.I.ResetState(); OfficeWorld.I.ApplyModeVisuals(mode); }
        }
        if (UIManager.I != null) { UIManager.I.RefreshModeButtons(); UIManager.I.HideEvidenceCard(); }
        if (announce && phase != GamePhase.Cinema)
        {
            if (_intro != null) { StopCoroutine(_intro); _intro = null; }
            Say(mode == SimMode.Ataque ? "mode_attack" : "mode_defense");
            if (AudioManager.I != null) AudioManager.I.PlaySfx(mode == SimMode.Ataque ? Sfx.Alert : Sfx.Defense, 0.6f);
        }
        Raise();
    }

    public void ToggleMode() { SetMode(mode == SimMode.Ataque ? SimMode.Defensa : SimMode.Ataque); }

    // ------------------------------------------------------------------ evidencias y defensas
    /// <summary>Se llama al mirar un objeto-evidencia 1.1 s: abre su tarjeta inspectora y suma al contador.</summary>
    public void RegisterEvidence(string id)
    {
        var info = data.GetEvidence(id);
        if (info == null || phase != GamePhase.Interactive) return;
        bool isNew = evidences.Add(id);
        if (AudioManager.I != null) AudioManager.I.PlaySfx(Sfx.Evidence);
        if (OfficeWorld.I != null) OfficeWorld.I.MarkEvidence(id);
        if (UIManager.I != null) UIManager.I.ShowEvidenceCard(info, isNew, mode);
        Say(info.voiceId);
        Raise();
    }

    /// <summary>Lo llama el botón Cerrar de la tarjeta: ANDES-BOT felicita al reunir las 5 evidencias.</summary>
    public void OnEvidenceCardClosed()
    {
        if (!_allEvidenceSaid && evidences.Count >= data.evidenceTotal)
        {
            _allEvidenceSaid = true;
            if (AudioManager.I != null) AudioManager.I.PlaySfx(Sfx.Success);
            Say("all_evidence");
        }
    }

    /// <summary>Activa un control 3D de defensa (solo en Modo Defensa).</summary>
    public void ApplyDefense(string id)
    {
        if (mode != SimMode.Defensa || phase != GamePhase.Interactive) return;
        var info = data.GetDefense(id);
        if (info == null || !defenses.Add(id)) return;
        if (AudioManager.I != null) AudioManager.I.PlaySfx(Sfx.Defense);
        if (OfficeWorld.I != null) OfficeWorld.I.ApplyDefenseVisual(id);
        float d = Say(info.voiceId);
        if (defenses.Count >= data.defenseTotal && !_allDefenseSaid)
        {
            _allDefenseSaid = true;
            StartCoroutine(Later(d + 0.8f, () => { if (phase == GamePhase.Interactive) { AudioManager.I.PlaySfx(Sfx.Success); Say("all_defense"); } }));
        }
        Raise();
    }

    /// <summary>Modo Ataque: ejecuta Curriculum_RaselAhlam.pdf.exe en la pantalla de Carla.</summary>
    public void ExecuteAttack()
    {
        if (mode != SimMode.Ataque || attackExecuted || phase != GamePhase.Interactive) return;
        attackExecuted = true;
        if (OfficeWorld.I != null) OfficeWorld.I.PlayAttackSequence(false);
        Say("attack_exec");
        Raise();
    }

    // ------------------------------------------------------------------ final
    public FinalSummary BuildSummary()
    {
        var s = new FinalSummary
        {
            mode = mode,
            evidences = evidences.Count,
            evidenceTotal = data.evidenceTotal,
            defenses = defenses.Count,
            defenseTotal = data.defenseTotal,
            infectedPcs = InfectedPcs
        };
        if (mode == SimMode.Ataque)
        {
            s.complete = true;
            s.impactValue = data.riskShort + " en riesgo";
            s.title = "Resultado · Modo Ataque (2016)";
            s.summary = attackExecuted
                ? "Ejecutaste el adjunto: " + data.infectedPcs + " PCs infectadas, Backdoor abierto hacia SWIFT y " + data.riskText + " en riesgo."
                : "Sin Sandbox, MFA ni segmentación, un solo clic habría infectado " + data.infectedPcs + " PCs y puesto en riesgo " + data.riskText + ".";
            s.voiceId = "final_attack";
        }
        else
        {
            bool all = defenses.Count >= data.defenseTotal;
            s.complete = all;
            s.impactValue = all ? "US$ 0 perdidos" : "Riesgo parcial";
            s.title = "Resultado · Modo Defensa (2026)";
            s.summary = all
                ? "Cuarentena Sandbox, Escudo de Claves + MFA y Firewall de Aislamiento: 0 PCs infectadas y US$ 0 perdidos."
                : "Activaste " + defenses.Count + " de " + data.defenseTotal + " controles. Activa los 3 para cerrar todas las puertas del ataque.";
            s.voiceId = all ? "final_defense" : "final_partial";
        }
        return s;
    }

    /// <summary>Muestra el resumen comparativo exacto de la partida.</summary>
    public void EndScenario()
    {
        if (phase == GamePhase.Ended) return;
        phase = GamePhase.Ended;
        if (StoryDirector.I != null) StoryDirector.I.Stop();
        var s = BuildSummary();
        GazeTeleport.SetAllVisible(false);
        if (UIManager.I != null) { UIManager.I.HideEvidenceCard(); UIManager.I.SetPhase(phase); UIManager.I.ShowFinal(s); }
        if (AudioManager.I != null) AudioManager.I.PlaySfx(s.complete ? Sfx.Success : Sfx.Select);
        Say(s.voiceId);
        Raise();
    }

    public void TryOppositeMode()
    {
        mode = mode == SimMode.Ataque ? SimMode.Defensa : SimMode.Ataque;
        attackExecuted = false;
        defenses.Clear();
        _allDefenseSaid = false;
        BeginInteractive(1, true);
    }

    public void RestartScenario()
    {
        if (AudioManager.I != null) AudioManager.I.StopVoice();
        BeginPortal();
    }

    public void ShowCredits()
    {
        if (UIManager.I != null) UIManager.I.ShowCredits(true);
        Say("credits");
    }

    void Raise()
    {
        if (UIManager.I != null) UIManager.I.RefreshHud();
        if (StateChanged != null) StateChanged();
    }
}
