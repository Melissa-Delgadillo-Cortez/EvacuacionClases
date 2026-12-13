using UnityEngine;

// efectos de particulas y sonidos hechos por codigo
public static class Fx
{
    static Material M(string n) { return Resources.Load<Material>("FICCT/" + n); }

    static ParticleSystem Base(Transform parent, string name, Vector3 euler)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = Quaternion.Euler(euler);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    static Gradient Grad(Color a, Color b, float aa, float bb)
    {
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(aa, 0.15f), new GradientAlphaKey(bb, 1f) });
        return g;
    }

    public static ParticleSystem Fire(Transform parent)
    {
        ParticleSystem ps = Base(parent, "Llamas", new Vector3(-90, 0, 0));
        var main = ps.main;
        main.loop = true; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
        main.startColor = Color.white;
        main.gravityModifier = -0.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 200;
        var em = ps.emission; em.rateOverTime = 34f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.35f;
        var col = ps.colorOverLifetime; col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 0.85f, 0.35f), new Color(0.8f, 0.1f, 0.0f), 0.85f, 0f));
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1, 0.1f)));
        var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("Mat_Fuego");
        ps.Play();
        return ps;
    }

    public static ParticleSystem Smoke(Transform parent)
    {
        ParticleSystem ps = Base(parent, "Humo", new Vector3(-90, 0, 0));
        var main = ps.main;
        main.loop = true; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startColor = Color.white;
        main.gravityModifier = -0.04f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;
        var em = ps.emission; em.rateOverTime = 7f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f; sh.radius = 0.4f;
        var col = ps.colorOverLifetime; col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(0.25f, 0.25f, 0.27f), new Color(0.12f, 0.12f, 0.13f), 0.45f, 0f));
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(1, 2.2f)));
        var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("Mat_HumoPart");
        ps.Play();
        return ps;
    }

    // chorro del extintor, se prende y apaga con emission
    public static ParticleSystem Spray(Transform parent)
    {
        ParticleSystem ps = Base(parent, "ChorroExtintor", Vector3.zero);
        var main = ps.main;
        main.loop = true; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(9f, 12f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;
        var em = ps.emission; em.rateOverTime = 150f; em.enabled = false;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 5f; sh.radius = 0.02f;
        var col = ps.colorOverLifetime; col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(0.95f, 0.97f, 1f), new Color(0.9f, 0.92f, 0.95f), 0.7f, 0f));
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(1, 3.2f)));
        var r = ps.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("Mat_HumoPart");
        ps.Play();
        return ps;
    }

    // la sirena es una onda que sube y baja de tono, sin archivos de audio
    public static AudioClip Siren()
    {
        int sr = 22050; int n = sr * 2;
        float[] d = new float[n]; float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float f = 650f + 300f * Mathf.Abs(Mathf.Sin(Mathf.PI * t * 0.5f * 2f));
            ph += 2f * Mathf.PI * f / sr;
            d[i] = Mathf.Sign(Mathf.Sin(ph)) * 0.25f + Mathf.Sin(ph) * 0.2f;
        }
        AudioClip c = AudioClip.Create("Sirena", n, 1, sr, false); c.SetData(d, 0); return c;
    }

    public static AudioClip Hiss()
    {
        int sr = 22050; int n = sr;
        float[] d = new float[n]; var rnd = new System.Random(7);
        for (int i = 0; i < n; i++) d[i] = ((float)rnd.NextDouble() * 2f - 1f) * 0.35f;
        AudioClip c = AudioClip.Create("Chorro", n, 1, sr, false); c.SetData(d, 0); return c;
    }

    public static AudioClip Beep(float freq, float secs)
    {
        int sr = 22050; int n = Mathf.RoundToInt(sr * secs);
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Sin(2f * Mathf.PI * freq * i / sr) * 0.3f * (1f - (float)i / n);
        AudioClip c = AudioClip.Create("Beep", n, 1, sr, false); c.SetData(d, 0); return c;
    }

    static AudioClip slam, step, crash;

    public static AudioClip Slam()
    {
        if (slam != null) return slam;
        int sr = 22050; int n = (int)(sr * 0.35f); float[] d = new float[n]; var rnd = new System.Random(3);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr; float env = Mathf.Exp(-t * 14f);
            d[i] = (Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.7f + ((float)rnd.NextDouble() * 2f - 1f) * 0.35f * Mathf.Exp(-t * 40f)) * env;
        }
        slam = AudioClip.Create("Portazo", n, 1, sr, false); slam.SetData(d, 0); return slam;
    }

    // si estan los wav reales en Resources se usan esos, si no se arma el paso con ruido filtrado
    static AudioClip[] steps = new AudioClip[8]; static int lastStep = -1;
    public static AudioClip Step()
    {
        int v; do v = Random.Range(0, 6); while (v == lastStep); lastStep = v;
        if (steps[v] != null) return steps[v];
        // pisadas reales (CC0), suenan mejor que las sinteticas
        if (v < 6) { AudioClip real = Resources.Load<AudioClip>("FICCT/Paso" + v); if (real != null) { steps[v] = real; return real; } }
        int sr = 22050; int n = (int)(sr * 0.28f); float[] d = new float[n]; var rnd = new System.Random(300 + v * 31);
        float heelLP = 0.10f + 0.08f * (float)rnd.NextDouble();
        float click = 0.5f + 0.5f * (float)rnd.NextDouble();
        float tipAt = 0.07f + 0.04f * (float)rnd.NextDouble();
        float tipAmp = 0.35f + 0.3f * (float)rnd.NextDouble();
        float lpA = 0f, lpB = 0f, lpC = 0f, prev = 0f, scuff = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float nz = (float)rnd.NextDouble() * 2f - 1f;
            lpA += (nz - lpA) * heelLP;
            lpB += (lpA - lpB) * heelLP;
            float hi = nz - prev; prev = nz;  // agudos para el chasquido
            lpC += (hi - lpC) * 0.45f;
            float heel = lpB * 7f * Mathf.Exp(-t * 38f) + lpC * click * 1.6f * Mathf.Exp(-t * 170f);
            float tt = t - tipAt;
            float tip = tt > 0f ? (lpB * 5f * Mathf.Exp(-tt * 55f) + lpC * click * 0.8f * Mathf.Exp(-tt * 200f)) * tipAmp : 0f;
            scuff += (nz - scuff) * 0.25f;
            float roce = scuff * 0.12f * Mathf.Exp(-t * 18f) * Mathf.Clamp01(t * 60f);
            d[i] = Mathf.Clamp(heel + tip + roce, -1f, 1f) * Mathf.Min(1f, (n - i) / (sr * 0.03f));
        }
        steps[v] = AudioClip.Create("Paso" + v, n, 1, sr, false); steps[v].SetData(d, 0); return steps[v];
    }

    public static AudioClip Crash()
    {
        if (crash != null) return crash;
        int sr = 22050; int n = (int)(sr * 0.6f); float[] d = new float[n]; var rnd = new System.Random(9);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float env = Mathf.Exp(-t * 9f) + 0.5f * Mathf.Exp(-Mathf.Abs(t - 0.18f) * 40f);
            d[i] = (((float)rnd.NextDouble() * 2f - 1f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 70f * t) * 0.6f) * env * 0.8f;
        }
        crash = AudioClip.Create("Caida", n, 1, sr, false); crash.SetData(d, 0); return crash;
    }

    static AudioClip murmur, crackle;

    // murmullo de gente: varias voces con formantes de vocales, bucle de 10 s
    public static AudioClip Murmur()
    {
        if (murmur != null) return murmur;
        int sr = 16000; int n = sr * 10; float[] d = new float[n]; var rnd = new System.Random(21);
        // formantes F1, F2, F3 en Hz
        float[][] vow = { new[] { 730f, 1090f, 2440f }, new[] { 530f, 1840f, 2480f }, new[] { 270f, 2290f, 3010f }, new[] { 570f, 840f, 2410f }, new[] { 300f, 870f, 2240f } };
        for (int v = 0; v < 7; v++)
        {
            float pitch = (v % 2 == 0 ? 105f : 195f) + (float)rnd.NextDouble() * 35f;
            float ph = 0f, y1a = 0, y2a = 0, y1b = 0, y2b = 0, y1c = 0, y2c = 0;
            int pos = (int)(rnd.NextDouble() * sr);
            while (pos < n)
            {
                int phraseLen = (int)(sr * (0.8f + rnd.NextDouble() * 2.2));
                int syl = 0; int end = Mathf.Min(n, pos + phraseLen);
                while (pos < end)
                {
                    int sylLen = (int)(sr * (0.11f + rnd.NextDouble() * 0.14));
                    float[] fm = vow[rnd.Next(vow.Length)];
                    float pm = pitch * (0.92f + (float)rnd.NextDouble() * 0.2f);
                    for (int k = 0; k < sylLen && pos + k < n; k++)
                    {
                        float tt = (float)k / sylLen; float env = Mathf.Sin(Mathf.PI * tt); env *= env;
                        ph += pm * (1f + 0.03f * Mathf.Sin(k * 0.002f)) / sr; if (ph > 1f) ph -= 1f;
                        float glot = (ph < 0.4f ? Mathf.Sin(ph / 0.4f * Mathf.PI) : 0f) - 0.2f;  // pulso glotico
                        float x = glot * 0.5f + ((float)rnd.NextDouble() * 2f - 1f) * 0.06f;
                        float o = 0f;
                        float[] fs = fm; float[] bw = { 90f, 110f, 160f }; float[] gn = { 1f, 0.6f, 0.3f };
                        float w, r, a1, a2, y;
                        w = 2f * Mathf.PI * fs[0] / sr; r = Mathf.Exp(-Mathf.PI * bw[0] / sr); a1 = 2f * r * Mathf.Cos(w); a2 = -r * r; y = x + a1 * y1a + a2 * y2a; y2a = y1a; y1a = y; o += y * (1f - r) * gn[0];
                        w = 2f * Mathf.PI * fs[1] / sr; r = Mathf.Exp(-Mathf.PI * bw[1] / sr); a1 = 2f * r * Mathf.Cos(w); a2 = -r * r; y = x + a1 * y1b + a2 * y2b; y2b = y1b; y1b = y; o += y * (1f - r) * gn[1];
                        w = 2f * Mathf.PI * fs[2] / sr; r = Mathf.Exp(-Mathf.PI * bw[2] / sr); a1 = 2f * r * Mathf.Cos(w); a2 = -r * r; y = x + a1 * y1c + a2 * y2c; y2c = y1c; y1c = y; o += y * (1f - r) * gn[2];
                        d[pos + k] += o * env * 1.4f;
                    }
                    pos += sylLen; syl++;
                }
                pos += (int)(sr * (0.6f + rnd.NextDouble() * 2.5));
            }
        }
        // ruido de sala suave y normalizar
        float lp = 0f, peak = 0.0001f;
        for (int i = 0; i < n; i++) { lp += ((float)rnd.NextDouble() * 2f - 1f - lp) * 0.03f; d[i] += lp * 0.12f; peak = Mathf.Max(peak, Mathf.Abs(d[i])); }
        for (int i = 0; i < n; i++) d[i] = d[i] / peak * 0.8f;
        // mezclo el final con el principio para que el bucle no corte
        int f = sr / 2; float[] o2 = new float[n - f];
        for (int i = 0; i < n - f; i++) o2[i] = d[i];
        for (int i = 0; i < f; i++) { float k = (float)i / f; o2[i] = d[i] * k + d[n - f + i] * (1f - k); }
        murmur = AudioClip.Create("Murmullo", n - f, 1, sr, false); murmur.SetData(o2, 0); return murmur;
    }

    public static AudioClip Crackle()
    {
        if (crackle != null) return crackle;
        int sr = 22050; int n = sr * 3; float[] d = new float[n]; var rnd = new System.Random(13);
        float lp = 0f, pop = 0f;
        for (int i = 0; i < n; i++)
        {
            lp += ((float)rnd.NextDouble() * 2f - 1f - lp) * 0.08f;
            if (rnd.NextDouble() < 0.0012) pop = 0.9f * (float)rnd.NextDouble() + 0.1f;
            pop *= 0.985f;
            d[i] = lp * 0.9f + ((float)rnd.NextDouble() * 2f - 1f) * pop * 0.6f;
        }
        // igual, junto las puntas para que no se corte al repetir
        int f = sr / 20; for (int i = 0; i < f; i++) { float k = (float)i / f; d[i] = d[i] * k + d[n - f + i] * (1f - k); }
        crackle = AudioClip.Create("Fuego", n - f, 1, sr, false); float[] o = new float[n - f]; System.Array.Copy(d, o, n - f); crackle.SetData(o, 0); return crackle;
    }

    public static void PlayAt(AudioClip c, Vector3 pos, float vol) { AudioSource.PlayClipAtPoint(c, pos, vol); }

    public static void PlayBeep(Vector3 pos, float freq = 880f)
    {
        AudioSource.PlayClipAtPoint(Beep(freq, 0.12f), pos, 0.8f);
    }
}
