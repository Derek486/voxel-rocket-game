using System;
using UnityEngine;

// Fuentes de la sesión: una cama continua, dos notas solapables y una pista de voz.
internal sealed class ChapterSound : IDisposable
{
    internal static float EffectGain { get; private set; } = 1;
    internal float Music { get; private set; }
    internal float Voice { get; private set; }
    readonly AudioSource bed, first, second, speech, launch;
    readonly AudioClip bell, hum, pressure;
    readonly int[] theme = { 0, 7, 12, 9, 7, 4, 2, 7 };
    readonly int[] reprise = { 12, 7, 9, 4, 2, 7, 0, 0 };
    float nextNote, mix;
    int note;

    internal ChapterSound(GameObject host)
    {
        EffectGain = PlayerPrefs.GetFloat("overborne.sfx", .8f);
        Music = PlayerPrefs.GetFloat("overborne.music", .55f);
        Voice = PlayerPrefs.GetFloat("overborne.voice", 1);
        bell = Synthesize(false);
        hum = Synthesize(true);
        pressure = ReleaseSound();
        first = Source();
        second = Source();
        speech = Source();
        launch = Source();
        bed = Source();
        bed.loop = true;
        bed.clip = hum;
        bed.volume = 0;
        bed.Play();

        AudioSource Source()
        {
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }
    }

    static AudioClip ReleaseSound()
    {
        const int rate = 22050;
        var samples = new float[rate];
        var random = new System.Random(141);
        float air = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            air = Mathf.Lerp(air, (float)random.NextDouble() * 2 - 1, .25f);
            float latch = Mathf.Sin(2 * Mathf.PI * 81 * t) * Mathf.Exp(-22 * t);
            samples[i] = Mathf.Min(1, t * 110) * (.45f * latch + air * .7f * (1 - t) * (1 - t));
        }
        var clip = AudioClip.Create("Despresurización", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    internal void Launch(AudioClip engine)
    {
        launch.clip = engine;
        launch.volume = EffectGain * .3f;
        launch.Play();
    }

    internal void StopLaunch() => launch.Stop();

    static AudioClip Synthesize(bool ambient)
    {
        const int rate = 16000;
        var samples = new float[rate * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float phase = t * 2 * Mathf.PI;
            samples[i] = ambient
                ? .16f * Mathf.Sin(55 * phase) + .09f * Mathf.Sin(82.5f * phase) + .06f * Mathf.Sin(111 * phase)
                : Mathf.Min(1, t * 45) * Mathf.Exp(-2.7f * t) *
                  (.42f * Mathf.Sin(220 * phase) + .17f * Mathf.Sin(441 * phase) + .08f * Mathf.Sin(660 * phase));
        }
        var clip = AudioClip.Create(ambient ? "Aire de estación" : "Señal de los hermanos", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    internal void Line(ChapterBeat beat, int index)
    {
        speech.Stop();
        if (beat?.id == "huida.separacion" && index == 10)
        {
            launch.volume = EffectGain * .62f;
            launch.PlayOneShot(pressure);
        }
        if (beat?.voices == null || index >= beat.voices.Length || !beat.voices[index]) return;
        speech.PlayOneShot(beat.voices[index], Voice);
    }

    internal void Tick(string location, bool silence, bool quiet)
    {
        float step = Time.unscaledDeltaTime;
        bool end = location is "regreso" or "huida";
        float tempo = end ? 1.42f : location is "ciudadela" or "nox" ? .62f : .95f;
        mix = Mathf.MoveTowards(mix, silence ? 0 : quiet ? .32f : 1, step * 1.8f);
        first.volume = second.volume = mix * Music * .27f;
        bed.volume = mix * EffectGain * .13f;
        float pitch = location switch { "tierra" or "regreso" => 1.5f, "ciudadela" or "ader" => .72f, "vesper" => 1.25f, _ => 1 };
        bed.pitch = Mathf.MoveTowards(bed.pitch, pitch, step * .5f);
        if (Time.unscaledTime < nextNote || silence) return;
        var source = note % 2 == 0 ? first : second;
        source.pitch = Mathf.Pow(2, (end ? reprise : theme)[note] / 12f);
        source.clip = bell;
        source.Play();
        note = (note + 1) % theme.Length;
        nextNote = Time.unscaledTime + tempo * (note == 0 ? 9 : note == 4 ? 2 : 1);
    }

    internal void Set(int channel, float value)
    {
        value = Mathf.Clamp01(value);
        switch (channel)
        {
            case 1: PlayerPrefs.SetFloat("overborne.music", Music = value); break;
            case 2: PlayerPrefs.SetFloat("overborne.sfx", EffectGain = value); break;
            case 3: PlayerPrefs.SetFloat("overborne.voice", Voice = value); break;
        }
        PlayerPrefs.Save();
    }

    public void Dispose()
    {
        EffectGain = 1;
        UnityEngine.Object.Destroy(bell);
        UnityEngine.Object.Destroy(hum);
        UnityEngine.Object.Destroy(pressure);
    }
}
