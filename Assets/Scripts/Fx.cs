using UnityEngine;

/// <summary>Efectos de partículas y sonidos generados por código (llamas, humo, polvo del extintor, sirena).</summary>
public static class Fx
{
    // Carga un material de la carpeta Resources/FICCT.
    static Material M(string n) { return Resources.Load<Material>("FICCT/" + n); }

    // Crea un sistema de partículas vacío colgado de un objeto, listo para configurarlo.
    static ParticleSystem Base(Transform parent, string name, Vector3 euler)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = Quaternion.Euler(euler);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    // Arma un degradado de color y transparencia (aparece, se mantiene y se desvanece).
    static Gradient Grad(Color a, Color b, float aa, float bb)
    {
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(aa, 0.15f), new GradientAlphaKey(bb, 1f) });
        return g;
    }

    // Llamas: partículas amarillas que se vuelven rojas y suben, en forma de cono.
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

    // Humo oscuro que sube lento desde el fuego.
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

    /// <summary>Chorro del extintor. Se enciende/apaga con Emission.</summary>
    // Chorro blanco del extintor.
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

    // Genera la sirena con una onda que sube y baja de tono (no usa archivos de audio).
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

    // Genera el siseo del extintor con ruido aleatorio.
    public static AudioClip Hiss()
    {
        int sr = 22050; int n = sr;
        float[] d = new float[n]; var rnd = new System.Random(7);
        for (int i = 0; i < n; i++) d[i] = ((float)rnd.NextDouble() * 2f - 1f) * 0.35f;
        AudioClip c = AudioClip.Create("Chorro", n, 1, sr, false); c.SetData(d, 0); return c;
    }

    // Genera un pitido de la frecuencia y duración pedidas.
    public static AudioClip Beep(float freq, float secs)
    {
        int sr = 22050; int n = Mathf.RoundToInt(sr * secs);
        float[] d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Sin(2f * Mathf.PI * freq * i / sr) * 0.3f * (1f - (float)i / n);
        AudioClip c = AudioClip.Create("Beep", n, 1, sr, false); c.SetData(d, 0); return c;
    }

    // Reproduce un pitido en una posición (se usa al cumplir misiones o recoger el extintor).
    public static void PlayBeep(Vector3 pos, float freq = 880f)
    {
        AudioSource.PlayClipAtPoint(Beep(freq, 0.12f), pos, 0.8f);
    }
}
