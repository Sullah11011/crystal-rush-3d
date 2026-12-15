using UnityEngine;

/// <summary>Small procedural sound effects (no audio files needed).</summary>
public class CRSfx : MonoBehaviour
{
    public static CRSfx I;
    AudioSource src;
    AudioClip pickup, gold, jump, hurt, bounce, win, lose, start;

    void Awake()
    {
        I = this;
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        pickup = Tone("pickup", new[] { 880f, 1320f }, 0.07f, 0.35f, 0);
        gold = Tone("gold", new[] { 660f, 880f, 1320f, 1760f }, 0.06f, 0.35f, 0);
        jump = Sweep("jump", 300f, 620f, 0.14f, 0.3f);
        bounce = Sweep("bounce", 200f, 900f, 0.25f, 0.35f);
        hurt = Sweep("hurt", 420f, 110f, 0.30f, 0.4f, true);
        win = Tone("win", new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.13f, 0.35f, 0);
        lose = Tone("lose", new[] { 392f, 330f, 262f, 196f }, 0.18f, 0.35f, 0);
        start = Tone("start", new[] { 440f, 660f }, 0.09f, 0.3f, 0);
    }

    public void Pickup() => Play(pickup);
    public void Gold() => Play(gold);
    public void Jump() => Play(jump, 0.6f);
    public void Bounce() => Play(bounce);
    public void Hurt() => Play(hurt);
    public void Win() => Play(win);
    public void Lose() => Play(lose);
    public void Start_() => Play(start);

    void Play(AudioClip c, float vol = 1f)
    {
        if (c == null || src == null) return;
        src.pitch = Random.Range(0.96f, 1.04f);
        src.PlayOneShot(c, vol);
    }

    const int Rate = 44100;

    static AudioClip Tone(string name, float[] notes, float noteLen, float vol, int unused)
    {
        int per = (int)(Rate * noteLen);
        var data = new float[per * notes.Length];
        for (int n = 0; n < notes.Length; n++)
            for (int i = 0; i < per; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(1f - i / (float)per) * Mathf.Clamp01(i / 200f);
                float s = Mathf.Sin(2 * Mathf.PI * notes[n] * t) * 0.7f + Mathf.Sin(4 * Mathf.PI * notes[n] * t) * 0.3f;
                data[n * per + i] = s * env * vol;
            }
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Sweep(string name, float f0, float f1, float len, float vol, bool noise = false)
    {
        int count = (int)(Rate * len);
        var data = new float[count];
        float phase = 0f;
        var rng = new System.Random(7);
        for (int i = 0; i < count; i++)
        {
            float k = i / (float)count;
            float f = Mathf.Lerp(f0, f1, k);
            phase += 2 * Mathf.PI * f / Rate;
            float s = Mathf.Sign(Mathf.Sin(phase)) * 0.5f + Mathf.Sin(phase) * 0.5f;
            if (noise) s = s * 0.7f + ((float)rng.NextDouble() * 2 - 1) * 0.3f;
            float env = (1f - k) * Mathf.Clamp01(i / 200f);
            data[i] = s * env * vol;
        }
        var clip = AudioClip.Create(name, count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
