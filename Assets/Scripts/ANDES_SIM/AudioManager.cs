using System;
using System.Collections.Generic;
using UnityEngine;

public enum Sfx { Tick, Select, Teleport, Evidence, Defense, Alert, Infect, Portal, Whoosh, Error, Emp, Backdoor, Success, Envelope, Boom }

/// <summary>
/// AudioManager: efectos de sonido sintetizados por código (sin archivos de terceros), ambiente de oficina,
/// alarma del SOC y la voz de ANDES-BOT (clips WAV en Resources/ANDES_Voice generados con la voz Helena).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager I;

    public bool voiceEnabled = true;
    public float VoiceLevel { get; private set; }

    AudioSource _sfx, _voice, _amb, _alarm;
    readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
    readonly float[] _buf = new float[256];
    float _voiceEnd;

    void Awake()
    {
        I = this;
        _sfx = NewSource("sfx", false, 0.85f);
        _voice = NewSource("voice", false, 1f);
        _amb = NewSource("ambient", true, 0.10f);
        _alarm = NewSource("alarm", true, 0.35f);
        Generate();
        _amb.clip = MakeHum();
        _amb.Play();
    }

    AudioSource NewSource(string n, bool loop, float vol)
    {
        var go = new GameObject("Audio_" + n);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.volume = vol;
        s.spatialBlend = 0f;
        return s;
    }

    // ------------------------------------------------------------------ API
    public void PlaySfx(Sfx s, float volume = 1f)
    {
        AudioClip c;
        if (_sfx != null && _clips.TryGetValue(s, out c)) _sfx.PlayOneShot(c, volume);
    }

    public void SetAlarm(bool on)
    {
        if (on)
        {
            if (!_alarm.isPlaying) { _alarm.clip = _clips[Sfx.Alert]; _alarm.Play(); }
        }
        else _alarm.Stop();
    }

    /// <summary>Reproduce la voz de ANDES-BOT. Devuelve la duración (s) para sincronizar subtítulos.</summary>
    public float Speak(string id, string fallbackText)
    {
        _voice.Stop();
        float est = Mathf.Max(3.2f, (fallbackText != null ? fallbackText.Length : 40) * 0.062f);
        var clip = Resources.Load<AudioClip>("ANDES_Voice/" + id);
        if (clip != null && voiceEnabled)
        {
            _voice.clip = clip;
            _voice.Play();
            _voiceEnd = Time.time + clip.length;
            return clip.length;
        }
        _voiceEnd = Time.time + (clip != null ? clip.length : est);
        return clip != null ? clip.length : est;
    }

    public void StopVoice() { _voice.Stop(); _voiceEnd = 0f; }
    public bool IsSpeaking { get { return Time.time < _voiceEnd - 0.05f; } }

    void Update()
    {
        float lvl = 0f;
        if (_voice.isPlaying)
        {
            _voice.GetOutputData(_buf, 0);
            float sum = 0f;
            for (int i = 0; i < _buf.Length; i++) sum += Mathf.Abs(_buf[i]);
            lvl = Mathf.Clamp01(sum / _buf.Length * 9f);
        }
        VoiceLevel = Mathf.Lerp(VoiceLevel, lvl, 0.35f);
    }

    // ------------------------------------------------------------------ síntesis
    static AudioClip Synth(string name, float dur, Func<float, float> f, int rate = 22050)
    {
        int n = Mathf.Max(8, (int)(dur * rate));
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            d[i] = Mathf.Clamp(f(t), -1f, 1f);
        }
        var c = AudioClip.Create(name, n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    static float Noise() { return UnityEngine.Random.value * 2f - 1f; }
    static float Sin(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t); }
    static float Tri(float f, float t) { return Mathf.Asin(Mathf.Sin(2f * Mathf.PI * f * t)) * (2f / Mathf.PI); }

    void Generate()
    {
        _clips[Sfx.Tick] = Synth("tick", 0.06f, t => Sin(1500f, t) * Mathf.Exp(-t * 90f) * 0.30f);

        _clips[Sfx.Select] = Synth("select", 0.55f, t =>
            (Sin(660f, t) * Mathf.Exp(-t * 7f) + (t > 0.08f ? Sin(990f, t - 0.08f) * Mathf.Exp(-(t - 0.08f) * 7f) : 0f) +
             (t > 0.16f ? Sin(1320f, t - 0.16f) * Mathf.Exp(-(t - 0.16f) * 8f) * 0.6f : 0f)) * 0.30f);

        _clips[Sfx.Teleport] = Synth("teleport", 0.62f, t =>
        {
            float ph = 250f * t + 1500f * t * t * t / (3f * 0.38f);
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.62f));
            return (Mathf.Sin(2f * Mathf.PI * ph) * 0.30f + Noise() * 0.07f) * env;
        });

        _clips[Sfx.Evidence] = Synth("evidence", 1.0f, t =>
        {
            float s = 0f;
            float[] fr = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < fr.Length; i++)
            {
                float tt = t - i * 0.09f;
                if (tt > 0f) s += (Tri(fr[i], tt) * 0.7f + Sin(fr[i] * 2f, tt) * 0.15f) * Mathf.Exp(-tt * 5f);
            }
            return s * 0.28f;
        });

        _clips[Sfx.Defense] = Synth("defense", 0.9f, t =>
        {
            float f = t < 0.12f ? 440f : (t < 0.24f ? 659.25f : 880f);
            float shimmer = Sin(1760f, t) * 0.25f * Mathf.Exp(-(t - 0.24f) * 5f) * (t > 0.24f ? 1f : 0f);
            return (Tri(f, t) * Mathf.Exp(-t * 3.2f) + shimmer) * 0.34f;
        });

        _clips[Sfx.Alert] = Synth("alert", 1.4f, t =>
        {
            float f = (Mathf.Sin(2f * Mathf.PI * 1.43f * t) > 0f) ? 880f : 620f;
            float s = Sin(f, t) + 0.35f * Sin(f * 2f, t) + 0.2f * Sin(f * 3f, t);
            return s * 0.16f;
        });

        _clips[Sfx.Infect] = Synth("infect", 0.95f, t =>
        {
            float gate = Mathf.Sin(2f * Mathf.PI * 17f * t) > 0f ? 1f : 0.25f;
            return (Noise() * 0.35f * gate + Sin(78f, t) * 0.4f) * Mathf.Exp(-t * 2.2f);
        });

        _clips[Sfx.Portal] = Synth("portal", 1.3f, t =>
        {
            float ph = 140f * t + 560f * t * t / (2f * 1.3f);
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.3f));
            return (Mathf.Sin(2f * Mathf.PI * ph + Mathf.Sin(t * 30f) * 0.6f) * 0.32f + Sin(70f, t) * 0.18f) * env;
        });

        float lp = 0f;
        _clips[Sfx.Whoosh] = Synth("whoosh", 0.55f, t =>
        {
            lp += (Noise() - lp) * 0.12f;
            return lp * 1.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.55f));
        });

        _clips[Sfx.Error] = Synth("error", 0.28f, t => (Sin(180f, t) + Sin(190f, t) * 0.6f) * Mathf.Exp(-t * 6f) * 0.3f);

        float lp2 = 0f;
        _clips[Sfx.Emp] = Synth("emp", 1.4f, t =>
        {
            float f = 1400f * Mathf.Exp(-t * 3.4f) + 60f;
            float ph = -1400f / 3.4f * Mathf.Exp(-t * 3.4f) + 60f * t;
            lp2 += (Noise() - lp2) * 0.2f;
            return (Mathf.Sin(2f * Mathf.PI * ph) * 0.3f + lp2 * 0.25f) * Mathf.Exp(-t * 1.2f);
        });

        _clips[Sfx.Backdoor] = Synth("backdoor", 1.9f, t =>
            (Sin(55f, t) * 0.45f * Mathf.Exp(-t * 1.1f) + Sin(1100f * Mathf.Exp(-t * 0.7f) + 200f, t) * 0.18f * Mathf.Exp(-t * 1.8f)) * Mathf.Clamp01(t * 12f));

        _clips[Sfx.Success] = Synth("success", 1.1f, t =>
        {
            float s = 0f;
            float[] fr = { 523.25f, 659.25f, 783.99f };
            for (int i = 0; i < fr.Length; i++)
            {
                float tt = t - i * 0.11f;
                if (tt > 0f) s += Tri(fr[i], tt) * Mathf.Exp(-tt * 2.8f);
            }
            return s * 0.26f;
        });

        _clips[Sfx.Envelope] = Synth("envelope", 0.14f, t => Sin(880f + 700f * t / 0.14f, t) * Mathf.Exp(-t * 22f) * 0.25f);

        float lp3 = 0f;
        _clips[Sfx.Boom] = Synth("boom", 0.9f, t =>
        {
            lp3 += (Noise() - lp3) * 0.1f;
            return (Sin(62f * Mathf.Exp(-t * 1.2f) + 30f, t) * 0.7f + lp3 * 0.35f) * Mathf.Exp(-t * 4.5f);
        });
    }

    static AudioClip MakeHum()
    {
        const float dur = 4f;
        return Synth("hum", dur, t =>
            (Sin(50f, t) * 0.5f + Sin(100f, t) * 0.25f + Sin(150f, t) * 0.10f + Sin(25f, t) * 0.2f + Noise() * 0.035f) * 0.6f);
    }
}
