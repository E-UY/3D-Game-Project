using UnityEngine;

// All game sounds are synthesized in code at startup (no audio files needed),
// matching how the rest of the prototype builds itself.
//
//   Shotgun blast  - click + crack + deep boom + bass punch, saturated
//   Target hit     - short high blip
//   Laser hum      - looping 3D buzz attached to each laser gate
//   Win            - cyberpunk synth sting when you reach extraction
//
// Want real sound files instead? Drag .wav files into Assets, add public
// AudioClip fields here, and use them in place of the generated clips.
public class GameAudio : MonoBehaviour
{
    public static GameAudio Instance { get; private set; }

    [Range(0f, 1f)] public float masterVolume = 0.8f;

    private const int SampleRate = 44100;

    private AudioSource sfx;
    private AudioSource uiSource;
    private AudioClip shotClip;
    private AudioClip hitClip;
    private AudioClip humClip;
    private AudioClip winClip;

    private void Awake()
    {
        Instance = this;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f; // 2D: the player's own sounds

        // The win sound plays while the game is frozen behind the win screen,
        // so it has to ignore the global audio pause.
        uiSource = gameObject.AddComponent<AudioSource>();
        uiSource.playOnAwake = false;
        uiSource.spatialBlend = 0f;
        uiSource.ignoreListenerPause = true;

        shotClip = MakeShot();
        hitClip = MakeHit();
        humClip = MakeHum();
        winClip = MakeWin();
    }

    // ---------- Playback ----------

    public void PlayShot()
    {
        sfx.pitch = Random.Range(0.94f, 1.06f);
        sfx.PlayOneShot(shotClip, 0.9f * masterVolume);
    }

    public void PlayHit()
    {
        sfx.PlayOneShot(hitClip, 0.6f * masterVolume);
    }

    public void PlayWin()
    {
        uiSource.PlayOneShot(winClip, 0.8f * masterVolume);
    }

    // Adds a looping, positional hum to a laser gate. Louder as you get close.
    public void AttachLaserHum(GameObject gate, float pitch)
    {
        AudioSource hum = gate.AddComponent<AudioSource>();
        hum.clip = humClip;
        hum.loop = true;
        hum.pitch = pitch;
        hum.volume = 0.35f * masterVolume;
        hum.spatialBlend = 1f;
        hum.rolloffMode = AudioRolloffMode.Linear;
        hum.minDistance = 1.5f;
        hum.maxDistance = 14f;
        hum.dopplerLevel = 0f;
        hum.Play();
    }

    // Freezes every sound except the win jingle. Called by menus and photo mode.
    public static void SetPaused(bool paused)
    {
        AudioListener.pause = paused;
    }

    // ---------- Synthesis ----------

    // Shotgun blast, built in layers:
    //   click (3 ms snap) + crack (mid noise) + boom (very dark noise)
    //   + punch (bass sine dropping 150 -> 45 Hz) + a small electric zap,
    //   then saturation for weight and a short room echo.
    private static AudioClip MakeShot()
    {
        float length = 0.7f;
        float[] data = new float[Mathf.CeilToInt(length * SampleRate)];

        float bright = 0f;
        float dark1 = 0f;
        float dark2 = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / SampleRate;
            float noise = Random.Range(-1f, 1f);

            float click = noise * Mathf.Max(0f, 1f - t / 0.003f);

            bright += (noise - bright) * 0.25f;
            float crack = bright * Mathf.Exp(-t * 30f);

            // Two low-pass stages in a row = a deep, dark rumble.
            dark1 += (noise - dark1) * 0.04f;
            dark2 += (dark1 - dark2) * 0.04f;
            float boom = dark2 * Mathf.Exp(-t * 7f) * 6f;

            float freq = 45f + (150f - 45f) * Mathf.Exp(-t * 25f);
            float punch = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 8f);

            float zap = 0f;

            if (t < 0.06f)
            {
                float zapFreq = Mathf.Lerp(1400f, 180f, t / 0.06f);
                zap = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * zapFreq * t)) * (1f - t / 0.06f) * 0.15f;
            }

            float mix = click * 0.9f + crack * 0.7f + boom * 0.9f + punch * 1.1f + zap;

            // Saturation: pushes it louder and thicker without harsh clipping.
            data[i] = (float)System.Math.Tanh(mix * 2.2f);
        }

        // Short room echo: three quick reflections.
        AddEcho(data, 0.023f, 0.35f);
        AddEcho(data, 0.041f, 0.25f);
        AddEcho(data, 0.067f, 0.18f);

        return Finish("ShotgunBlast", data);
    }

    // Adds one delayed, quieter copy of the sound on top of itself.
    private static void AddEcho(float[] data, float delaySeconds, float gain)
    {
        int delay = Mathf.RoundToInt(delaySeconds * SampleRate);
        float[] source = (float[])data.Clone();

        for (int i = delay; i < data.Length; i++)
            data[i] += source[i - delay] * gain;
    }

    private static AudioClip MakeHit()
    {
        float length = 0.09f;
        float[] data = new float[Mathf.CeilToInt(length * SampleRate)];

        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 45f);
            float tone = Mathf.Sin(2f * Mathf.PI * 1400f * t);
            data[i] = (tone * 0.7f + Random.Range(-1f, 1f) * 0.3f) * env;
        }

        return Finish("TargetHit", data);
    }

    // Exactly 1 second with whole-number frequencies, so the loop is seamless.
    private static AudioClip MakeHum()
    {
        float[] data = new float[SampleRate];

        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / SampleRate;
            float wobble = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 6f * t);

            float s =
                Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.5f +
                Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.3f +
                Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.15f +
                Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.05f;

            data[i] = s * wobble;
        }

        return Finish("LaserHum", data);
    }

    // Cyberpunk win sting:
    //   laser zap -> fast A-minor pulse-wave arpeggio -> detuned saw chord
    //   with an opening low-pass filter + sub-bass hit, then echo and a
    //   light bit-crush for a lo-fi digital edge.
    private static AudioClip MakeWin()
    {
        float step = 0.075f;
        float[] arp = { 220f, 329.63f, 440f, 523.25f, 659.25f, 880f };
        float[] chord = { 220f, 329.63f, 523.25f, 659.25f };
        float chordStart = step * arp.Length;
        float length = chordStart + 1.5f;

        float[] data = new float[Mathf.CeilToInt(length * SampleRate)];
        float lowpass = 0f;

        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / SampleRate;
            float s = 0f;

            // Zap: a quick falling sine sweep right at the start.
            if (t < 0.12f)
            {
                float f = Mathf.Lerp(2000f, 200f, t / 0.12f);
                s += Mathf.Sin(2f * Mathf.PI * f * t) * 0.25f * (1f - t / 0.12f);
            }

            // Arpeggio: short plucks of a 25% pulse wave.
            for (int k = 0; k < arp.Length; k++)
            {
                float local = t - k * step;

                if (local < 0f)
                    continue;

                float env = Mathf.Min(1f, local * 400f) * Mathf.Exp(-local * 10f);
                s += Pulse(arp[k] * local, 0.25f) * env * 0.35f;
            }

            if (t >= chordStart)
            {
                float local = t - chordStart;

                // Two slightly detuned saws per note = thick synth pad.
                float c = 0f;

                for (int k = 0; k < chord.Length; k++)
                {
                    c += Saw(chord[k] * 0.996f * local);
                    c += Saw(chord[k] * 1.004f * local);
                }

                // Filter opens over ~0.35 s, then slowly closes again.
                float cutoff = 0.04f + 0.5f * Mathf.Min(1f, local / 0.35f) * Mathf.Exp(-local * 1.2f);
                lowpass += (c - lowpass) * cutoff;

                float env = Mathf.Min(1f, local * 100f) * Mathf.Exp(-local * 1.6f);
                s += lowpass * env * 0.18f;

                // Sub-bass hit under the chord.
                s += Mathf.Sin(2f * Mathf.PI * 55f * local) * Mathf.Exp(-local * 6f) * 0.6f;
            }

            data[i] = s;
        }

        // Echo: 0.15 s delay with 40% feedback.
        int delay = Mathf.RoundToInt(0.15f * SampleRate);

        for (int i = delay; i < data.Length; i++)
            data[i] += data[i - delay] * 0.4f;

        // Bit-crush: blend in a 6-bit copy for a gritty digital edge.
        float peak = 0.0001f;

        for (int i = 0; i < data.Length; i++)
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));

        const float levels = 32f;

        for (int i = 0; i < data.Length; i++)
        {
            float crushed = Mathf.Round(data[i] / peak * levels) / levels * peak;
            data[i] = data[i] * 0.7f + crushed * 0.3f;
        }

        return Finish("WinJingle", data);
    }

    // 0..1 phase helpers for simple synth waveforms.
    private static float Pulse(float cycles, float duty)
    {
        return (cycles - Mathf.Floor(cycles)) < duty ? 1f : -1f;
    }

    private static float Saw(float cycles)
    {
        return 2f * (cycles - Mathf.Floor(cycles)) - 1f;
    }

    // Normalizes to avoid clipping and packs the samples into an AudioClip.
    private static AudioClip Finish(string name, float[] data)
    {
        float peak = 0.0001f;

        for (int i = 0; i < data.Length; i++)
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));

        float gain = 0.9f / peak;

        for (int i = 0; i < data.Length; i++)
            data[i] *= gain;

        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            AudioListener.pause = false;
        }
    }
}
