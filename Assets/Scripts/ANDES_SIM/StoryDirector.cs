using System.Collections;
using UnityEngine;

/// <summary>
/// StoryDirector: Acto 1 · recreación cinematográfica en 6 tomas, narrada por ANDES-BOT.
/// Cada toma te teletransporta (con fundido) al lugar de la acción, dispara el efecto visual y la voz,
/// y al terminar la sexta pasa automáticamente al Acto 2 (simulación interactiva).
/// </summary>
public class StoryDirector : MonoBehaviour
{
    public static StoryDirector I;
    Coroutine _run;
    public bool Playing { get { return _run != null; } }

    void Awake() { I = this; }

    public void Play()
    {
        Stop();
        _run = StartCoroutine(Run());
    }

    public void Stop()
    {
        if (_run != null) { StopCoroutine(_run); _run = null; }
        if (UIManager.I != null) UIManager.I.SetShot(0, 0, null);
    }

    IEnumerator Run()
    {
        var gm = GameManager.I;
        var shots = gm.data.shots;
        yield return new WaitForSeconds(0.4f);

        for (int i = 0; i < shots.Count; i++)
        {
            var s = shots[i];
            bool arrived = false;
            if (UIManager.I != null)
            {
                UIManager.I.SetShot(i + 1, shots.Count, s.title);
                UIManager.I.SetEmotion(s.emotion);
            }
            if (AndesRig.I != null)
            {
                AndesRig.I.TeleportTo(s.rigPosition, s.lookAt, () => arrived = true, true);
                while (!arrived) yield return null;
            }
            if (OfficeWorld.I != null) OfficeWorld.I.PlayEvent(s.evt);
            float d = gm.Say(s.voiceId);

            if (s.lookAt2 != Vector3.zero)
            {
                yield return new WaitForSeconds(d * 0.45f);
                if (AndesRig.I != null) AndesRig.I.AimAt(s.lookAt2, 2.2f);
                yield return new WaitForSeconds(d * 0.55f + 0.9f);
            }
            else
            {
                yield return new WaitForSeconds(d + 0.9f);
            }
        }

        _run = null;
        if (UIManager.I != null) UIManager.I.SetShot(0, 0, null);
        gm.BeginInteractive(1, true);
    }
}
