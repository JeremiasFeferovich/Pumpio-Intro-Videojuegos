using UnityEngine;

public static class ProceduralAudio
{
    public static AudioClip BuildCheerfulMusicLoop(float durationSeconds, int sampleRate)
    {
        int sampleCount = Mathf.CeilToInt(durationSeconds * sampleRate);
        float[] samples = new float[sampleCount * 2];
        float bpm = 120f;
        float beatLen = 60f / bpm;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;

            float envBass = Mathf.Pow(1f - Mathf.Repeat(t / (beatLen * 0.25f), 1f), 2.2f);
            float bass = 0.26f * envBass * Mathf.Sin(2f * Mathf.PI * 65.41f * t);

            float chord =
                0.1f * Mathf.Sin(2f * Mathf.PI * 261.63f * t) +
                0.08f * Mathf.Sin(2f * Mathf.PI * 329.63f * t) +
                0.07f * Mathf.Sin(2f * Mathf.PI * 392f * t);

            float melPhase = Mathf.Repeat(t * 3.2f, 1f);
            float[] notes = { 523.25f, 587.33f, 659.25f, 783.99f, 659.25f, 587.33f };
            int step = Mathf.Min((int)(melPhase * notes.Length), notes.Length - 1);
            float melEnv = Mathf.SmoothStep(1f, 0f, Mathf.Repeat(melPhase * notes.Length, 1f));
            float mel = 0.11f * melEnv * Mathf.Sin(2f * Mathf.PI * notes[step] * t);

            float s = Mathf.Clamp((bass + chord + mel) * 0.85f, -0.95f, 0.95f);
            samples[i * 2] = s;
            samples[i * 2 + 1] = s * 0.92f;
        }

        AudioClip clip = AudioClip.Create("MusicFallback", sampleCount, 2, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>Impacto tipo “crack” agudo (más parecido a bala que el pop anterior).</summary>
    public static AudioClip BuildBulletImpactCrack(float durationSeconds, int sampleRate)
    {
        int sampleCount = Mathf.CeilToInt(durationSeconds * sampleRate);
        float[] samples = new float[sampleCount * 2];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 95f);
            float n = (Mathf.Sin(i * 2.31f) * Mathf.Sin(i * 0.87f)) * 0.5f;
            float crack = Mathf.Sin(2f * Mathf.PI * 3400f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 5100f * t) * 0.35f;
            float s = Mathf.Clamp((n * 0.25f + crack) * env, -0.95f, 0.95f);
            samples[i * 2] = s;
            samples[i * 2 + 1] = s * 0.88f;
        }

        AudioClip clip = AudioClip.Create("BulletImpactCrack", sampleCount, 2, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>Disparo corto tipo “snap” de arma liviana (tower fire).</summary>
    public static AudioClip BuildTowerShootSnap(float durationSeconds, int sampleRate)
    {
        int sampleCount = Mathf.CeilToInt(durationSeconds * sampleRate);
        float[] samples = new float[sampleCount * 2];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 140f);
            float snap = Mathf.Sin(2f * Mathf.PI * 6200f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 8900f * t) * 0.25f;
            float click = (Mathf.PerlinNoise(i * 0.08f, 0.3f) - 0.5f) * 2f * 0.15f;
            float s = Mathf.Clamp((snap + click) * env, -0.92f, 0.92f);
            samples[i * 2] = s;
            samples[i * 2 + 1] = s * 0.82f;
        }

        AudioClip clip = AudioClip.Create("TowerShootSnap", sampleCount, 2, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>Tono bajo que cae — sensación de “perdiste algo” (huevo).</summary>
    public static AudioClip BuildEggLossSting(float durationSeconds, int sampleRate)
    {
        int sampleCount = Mathf.CeilToInt(durationSeconds * sampleRate);
        float[] samples = new float[sampleCount * 2];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.SmoothStep(0.35f, 0f, t / durationSeconds);
            float f0 = Mathf.Lerp(380f, 165f, t / durationSeconds);
            float wobble = Mathf.Sin(2f * Mathf.PI * 5.5f * t) * 6f;
            float body = Mathf.Sin(2f * Mathf.PI * (f0 + wobble) * t) * 0.42f;
            float air = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.08f * env;
            float s = Mathf.Clamp((body + air) * env, -0.85f, 0.85f);
            samples[i * 2] = s;
            samples[i * 2 + 1] = s * 0.94f;
        }

        AudioClip clip = AudioClip.Create("EggLossSting", sampleCount, 2, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>Golpe seco tipo martillo / colocar torre.</summary>
    public static AudioClip BuildHammerPlaceTap(float durationSeconds, int sampleRate)
    {
        int sampleCount = Mathf.CeilToInt(durationSeconds * sampleRate);
        float[] samples = new float[sampleCount * 2];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 55f);
            float wood = Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.28f * env;
            float metal = Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.34f * Mathf.Exp(-t * 120f);
            float thud = Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.52f * Mathf.Exp(-t * 28f);
            float s = Mathf.Clamp((wood + metal + thud) * env, -0.98f, 0.98f);
            samples[i * 2] = s;
            samples[i * 2 + 1] = s * 0.9f;
        }

        AudioClip clip = AudioClip.Create("HammerPlaceTap", sampleCount, 2, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>SFX tipo “se escapó”: whoosh + pasos leves (no huevo roto).</summary>
    public static AudioClip BuildEnemyEscapedWhoosh(float durationSeconds, int sampleRate)
    {
        int sampleCount = Mathf.CeilToInt(durationSeconds * sampleRate);
        float[] samples = new float[sampleCount * 2];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 7.5f) * (1f - Mathf.Exp(-t * 120f));
            float fSweep = Mathf.Lerp(900f, 180f, Mathf.Clamp01(t / durationSeconds));
            float whoosh = Mathf.Sin(2f * Mathf.PI * fSweep * t) * 0.42f;
            float patter = Mathf.Sin(2f * Mathf.PI * (14f + t * 40f) * t) * 0.18f * env;
            float s = Mathf.Clamp((whoosh + patter) * env, -0.95f, 0.95f);
            samples[i * 2] = s;
            samples[i * 2 + 1] = s * 0.78f;
        }

        AudioClip clip = AudioClip.Create("EnemyEscapedWhoosh", sampleCount, 2, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>Rugido/grito corto al aparecer el boss.</summary>
    public static AudioClip BuildBossSpawnRoar(float durationSeconds, int sampleRate)
    {
        int sampleCount = Mathf.CeilToInt(durationSeconds * sampleRate);
        float[] samples = new float[sampleCount * 2];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 4.5f) * (1f - Mathf.Exp(-t * 80f));
            float fSweep = Mathf.Lerp(220f, 85f, Mathf.Clamp01(t / durationSeconds));
            float roar = Mathf.Sin(2f * Mathf.PI * fSweep * t) * 0.55f;
            float grit = (Mathf.Sin(i * 1.73f) * 0.5f) * 0.22f * env;
            float s = Mathf.Clamp((roar + grit) * env, -0.98f, 0.98f);
            samples[i * 2] = s;
            samples[i * 2 + 1] = s * 0.82f;
        }

        AudioClip clip = AudioClip.Create("BossSpawnRoar", sampleCount, 2, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
