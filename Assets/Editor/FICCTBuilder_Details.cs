using UnityEngine;

/// <summary>
/// Detalles finos del edificio: zócalos, franjas de color, marcos de puerta, alféizares, apliques de pared, reloj,
/// cartelera con avisos, plantas, dispensador de agua, cornisas de fachada y equipos de la azotea.
/// </summary>
public static partial class FICCTBuilder
{
    // Tramos de pared de pasillo entre puertas (z) donde caben zócalos y decoración.
    static readonly float[][] CorrSegs = { new[] { 20f, 23.2f }, new[] { 24.8f, 31.2f }, new[] { 32.8f, 39.2f }, new[] { 40.8f, 44f } };

    static void Details(Transform fl, Transform fur, int f, float y)
    {
        Material zoc = Mat("Zocalo", new Color(0.30f, 0.30f, 0.33f), 0.3f);
        Material stripe = Mat("FranjaAzul", new Color(0.08f, 0.22f, 0.58f), 0.25f);
        Material sconce = Mat("Aplique", new Color(1f, 0.93f, 0.75f), 0.2f, true);
        Material cork = Mat("Corcho", new Color(0.62f, 0.45f, 0.28f), 0.05f);
        Material frame = Mat("MarcoCartelera", new Color(0.35f, 0.24f, 0.14f), 0.3f);
        Material water = Mat("Bidon", new Color(0.55f, 0.78f, 0.95f), 0.45f);

        // fachada: cornisas a la altura de cada losa, que dan volumen a la fachada
        if (f >= 1)
        {
            Material cor = Mat("Cornisa", new Color(0.80f, 0.78f, 0.70f), 0.1f);
            Box(fl, "CornisaO", -11.44f, y - 0.45f, -0.44f, -11.3f, y + 0.06f, 54.44f, cor, false);
            Box(fl, "CornisaE", 11.3f, y - 0.45f, -0.44f, 11.44f, y + 0.06f, 54.44f, cor, false);
            Box(fl, "CornisaF", -11.44f, y - 0.45f, -0.44f, 11.44f, y + 0.06f, -0.3f, cor, false);
            Box(fl, "CornisaT", -11.44f, y - 0.45f, 54.3f, 11.44f, y + 0.06f, 54.44f, cor, false);
        }
        if (f < 1) return;

        // alféizares (repisas de ventana) en las ventanas grandes
        float sill = f == 4 ? 0.9f : 1.1f;
        foreach (float zc in new[] { 24f, 32f, 40f })
        {
            Box(fl, "AlfeizarO", -11.0f, y + sill - 0.04f, zc - 3.5f, -10.80f, y + sill, zc + 3.5f, whiteM, false);
            Box(fl, "AlfeizarE", 10.80f, y + sill - 0.04f, zc - 3.5f, 11.0f, y + sill, zc + 3.5f, whiteM, false);
        }

        foreach (int s in new[] { -1, 1 })
        {
            float xw = s * 2.0f, xo = s * 1.975f;   // cara de la pared del pasillo y 2,5 cm hacia el pasillo
            // zócalo y franja azul a lo largo del pasillo
            foreach (float[] sg in CorrSegs)
            {
                Box(fl, "Zocalo", Mathf.Min(xw, xo), y, sg[0], Mathf.Max(xw, xo), y + 0.11f, sg[1], zoc, false);
                Box(fl, "FranjaAzul", Mathf.Min(xw, s * 1.99f), y + 0.95f, sg[0], Mathf.Max(xw, s * 1.99f), y + 1.05f, sg[1], stripe, false);
            }
            // marcos de madera alrededor de cada puerta
            foreach (float zc in new[] { 24f, 32f, 40f })
            {
                float xa = s * 1.985f, xb = s * 2.215f, x0 = Mathf.Min(xa, xb), x1 = Mathf.Max(xa, xb);
                Box(fl, "MarcoPuerta", x0, y, zc - 0.87f, x1, y + 2.27f, zc - 0.8f, woodM, false);
                Box(fl, "MarcoPuerta", x0, y, zc + 0.8f, x1, y + 2.27f, zc + 0.87f, woodM, false);
                Box(fl, "MarcoPuerta", x0, y + 2.2f, zc - 0.87f, x1, y + 2.27f, zc + 0.87f, woodM, false);
            }
            // apliques de pared (luz cálida) entre puertas
            foreach (float z in new[] { 29.5f, 37.5f })
            {
                Box(fl, "AplaquePlaca", Mathf.Min(xw, s * 1.96f), y + 2.28f, z - 0.05f, Mathf.Max(xw, s * 1.96f), y + 2.34f, z + 0.05f, metalM, false);
                Box(fl, "Aplique", Mathf.Min(s * 1.96f, s * 1.88f), y + 2.34f, z - 0.07f, Mathf.Max(s * 1.96f, s * 1.88f), y + 2.62f, z + 0.07f, sconce, false);
            }
        }

        // cartelera de corcho con avisos (pared este) y otra en la pared oeste
        System.Random r = new System.Random(f * 31 + 7);
        foreach (int s in new[] { 1, -1 })
        {
            float zb = s > 0 ? 26.6f : 25.8f;
            float xf = s * 1.99f, xp = s * 1.96f;
            Box(fl, "MarcoCartelera", Mathf.Min(xf, s * 1.955f), y + 1.18f, zb - 1.22f, Mathf.Max(xf, s * 1.955f), y + 2.02f, zb + 1.22f, frame, false);
            Box(fl, "Cartelera", Mathf.Min(xf, s * 1.96f), y + 1.22f, zb - 1.18f, Mathf.Max(xf, s * 1.96f), y + 1.98f, zb + 1.18f, cork, false);
            for (int i = 0; i < 7; i++)
            {
                float pz = zb - 1.0f + (i % 4) * 0.55f + (float)r.NextDouble() * 0.1f, py = y + 1.28f + (i / 4) * 0.38f + (float)r.NextDouble() * 0.05f;
                Color pc = i % 3 == 0 ? new Color(0.97f, 0.97f, 0.9f) : i % 3 == 1 ? new Color(0.98f, 0.92f, 0.55f) : new Color(0.75f, 0.9f, 0.98f);
                Material pm = Mat("Aviso" + (i % 3), pc, 0.25f);
                Box(fl, "Aviso", Mathf.Min(xp, s * 1.95f), py, pz, Mathf.Max(xp, s * 1.95f), py + 0.3f, pz + 0.38f, pm, false);
                Box(fl, "Chinche", Mathf.Min(xp, s * 1.945f), py + 0.26f, pz + 0.18f, Mathf.Max(xp, s * 1.945f), py + 0.285f, pz + 0.2f, redM, false);
            }
        }

        // reloj de pared (oeste) y dispensador de agua (este) entre puertas
        Box(fl, "RelojMarco", -2.0f, y + 2.42f, 35.82f, -1.975f, y + 2.78f, 36.18f, blackM, false);
        Box(fl, "RelojCara", -1.975f, y + 2.45f, 35.85f, -1.96f, y + 2.75f, 36.15f, whiteM, false);
        Box(fl, "RelojHora", -1.96f, y + 2.6f, 35.995f, -1.95f, y + 2.7f, 36.005f, blackM, false);
        Box(fl, "RelojMinuto", -1.96f, y + 2.6f, 35.997f, -1.95f, y + 2.605f, 36.12f, blackM, false);
        Box(fur, "DispensadorCuerpo", 1.55f, y, 34.7f, 1.95f, y + 0.95f, 35.3f, whiteM);
        Cyl(fur, "Bidon", new Vector3(1.75f, y + 0.95f, 35.0f), 0.14f, 0.45f, water, false);
        Box(fur, "DispensadorGrifo", 1.5f, y + 0.72f, 34.95f, 1.56f, y + 0.78f, 35.05f, blackM, false);

        // plantas en el pasillo
        Plant(fur, -1.55f, y, 21.8f, 1.0f, f * 5);
        Plant(fur, 1.55f, y, 42.2f, 1.1f, f * 5 + 1);

        // azotea: tanque de agua y equipos de aire acondicionado
        if (f == 4) RoofEquipment(fl, y + 4f);
    }

    /// <summary>Planta en maceta: tiesto de barro, tierra, tallos y hojas alargadas.</summary>
    static void Plant(Transform p, float x, float y, float z, float scale, int seed)
    {
        System.Random r = new System.Random(seed + 11);
        Material pot = Mat("Maceta", new Color(0.62f, 0.32f, 0.2f), 0.2f), soil = Mat("Tierra", new Color(0.12f, 0.08f, 0.05f), 0.05f);
        Material leaf = TexMat("Hojas", T.leaves, null, 1f, Color.white, 0.05f), stem = Mat("Tallo", new Color(0.18f, 0.32f, 0.1f), 0.2f);
        Cyl(p, "Maceta", new Vector3(x, y, z), 0.2f * scale, 0.36f * scale, pot);
        Cyl(p, "Borde", new Vector3(x, y + 0.36f * scale, z), 0.225f * scale, 0.05f * scale, pot, false);
        Cyl(p, "Tierra", new Vector3(x, y + 0.405f * scale, z), 0.19f * scale, 0.01f, soil, false);
        Transform pl = Group("Planta", p); pl.position = new Vector3(x, y + 0.4f * scale, z);
        for (int i = 0; i < 9; i++)
        {
            float ang = i * 40f + (float)r.NextDouble() * 20f, tilt = 25f + (float)r.NextDouble() * 35f, len = (0.45f + (float)r.NextDouble() * 0.35f) * scale;
            Transform stalk = Pivot(pl, "Tallo", Vector3.zero); stalk.localEulerAngles = new Vector3(tilt, ang, 0);
            Part(stalk, PrimitiveType.Capsule, new Vector3(0, len * 0.5f, 0), new Vector3(0.012f, len * 0.5f, 0.012f), stem);
            Part(stalk, PrimitiveType.Sphere, new Vector3(0, len, 0), new Vector3(0.16f * scale, 0.025f * scale, 0.26f * scale), leaf, new Vector3(-tilt * 0.5f, 0, 0));
        }
    }

    static void RoofEquipment(Transform fl, float y)
    {
        Material tank = Mat("TanqueAgua", new Color(0.12f, 0.30f, 0.62f), 0.3f), band = Mat("TanqueBanda", new Color(0.08f, 0.2f, 0.45f), 0.3f);
        Material unit = Mat("AireAcond", new Color(0.82f, 0.83f, 0.85f), 0.3f), grille = Mat("AireRejilla", new Color(0.18f, 0.18f, 0.2f), 0.3f);
        Cyl(fl, "TanqueAgua", new Vector3(6.5f, y, 40f), 1.1f, 1.7f, tank);
        Cyl(fl, "TanqueBandaA", new Vector3(6.5f, y + 0.5f, 40f), 1.12f, 0.08f, band, false);
        Cyl(fl, "TanqueBandaB", new Vector3(6.5f, y + 1.2f, 40f), 1.12f, 0.08f, band, false);
        Cyl(fl, "TanqueTapa", new Vector3(6.5f, y + 1.7f, 40f), 0.9f, 0.12f, band, false);
        Box(fl, "TanqueBase", 5.2f, y, 38.7f, 7.8f, y + 0.12f, 41.3f, concreteM);
        for (int i = 0; i < 4; i++)
        {
            float z = 8f + i * 3.2f;
            Box(fl, "AireAcond", -9.6f, y, z, -8.4f, y + 0.95f, z + 1.6f, unit);
            Cyl(fl, "Ventilador", new Vector3(-9.0f, y + 0.95f, z + 0.8f), 0.5f, 0.03f, grille, false);
            Box(fl, "AireRejilla", -8.4f, y + 0.15f, z + 0.15f, -8.37f, y + 0.8f, z + 1.45f, grille, false);
        }
        // antena y pararrayos
        Cyl(fl, "Mastil", new Vector3(-9f, y, 50f), 0.04f, 4f, metalM, false);
        Cyl(fl, "Pararrayos", new Vector3(-9f, y + 4f, 50f), 0.015f, 0.6f, metalM, false);
    }
}
