using UnityEngine;

/// <summary>
/// CPU (torre de computadora) que el jugador puede tomar y lanzar: caja con colisión y física (CpuPickup) más
/// detalles visuales (panel frontal, unidad de DVD, botón de encendido, luz verde y rejillas de ventilación).
/// El frente de la torre mira hacia +z.
/// </summary>
public static partial class FICCTBuilder
{
    static GameObject MakeCpu(Transform parent, string name, float x0, float y0, float z0, float x1, float y1, float z1)
    {
        Material body = Mat("CPU_Carcasa", new Color(0.11f, 0.11f, 0.13f), 0.35f);
        Material front = Mat("CPU_Frontal", new Color(0.22f, 0.22f, 0.25f), 0.3f);
        Material led = Mat("CPU_Led", new Color(0.1f, 1f, 0.25f), 0.2f, true);
        Material bay = Mat("CPU_Unidad", new Color(0.55f, 0.56f, 0.58f), 0.3f);
        // la caja principal es el objeto que se toma: colisión, no estático (se mueve) y física apagada hasta que se lance
        GameObject g = Box(parent, name, x0, y0, z0, x1, y1, z1, body, true, false);
        Rigidbody rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = 4f;
        g.AddComponent<CpuPickup>();
        Knockable kn = g.AddComponent<Knockable>(); kn.threshold = 2f; kn.mass = 4f; kn.tip = 4f;   // si otro objeto lo golpea fuerte, cae
        float cx = (x0 + x1) / 2f, w = x1 - x0, h = y1 - y0;
        Transform t = g.transform;
        Box(t, "Frontal", x0 + 0.01f, y0 + 0.02f, z1, x1 - 0.01f, y1 - 0.02f, z1 + 0.008f, front, false, false);
        Box(t, "UnidadDVD", x0 + 0.02f, y1 - 0.11f, z1 + 0.008f, x1 - 0.02f, y1 - 0.06f, z1 + 0.014f, bay, false, false);
        Box(t, "RanuraDVD", x0 + 0.035f, y1 - 0.092f, z1 + 0.014f, x1 - 0.035f, y1 - 0.088f, z1 + 0.017f, blackM, false, false);
        Box(t, "BotonEncendido", cx - 0.018f, y1 - 0.2f, z1 + 0.008f, cx + 0.018f, y1 - 0.164f, z1 + 0.016f, metalM, false, false);
        Box(t, "LuzEncendido", cx + 0.03f, y1 - 0.186f, z1 + 0.008f, cx + 0.042f, y1 - 0.178f, z1 + 0.012f, led, false, false);
        for (int i = 0; i < 5; i++)
            Box(t, "Rejilla", x0 + 0.02f, y0 + 0.04f + i * 0.018f, z1 + 0.008f, x1 - 0.02f, y0 + 0.048f + i * 0.018f, z1 + 0.011f, blackM, false, false);
        return g;
    }
}
