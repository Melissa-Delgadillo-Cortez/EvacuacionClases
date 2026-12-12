using UnityEngine;

/// <summary>
/// Constructor de personas detalladas (cabeza con ojos, cejas, nariz, boca, orejas y pelo; cuello, torso con camisa,
/// cuello de camisa, botones, credencial, brazos con manos, piernas con zapatos y accesorios).
/// Todo se arma con primitivas de Unity; las extremidades quedan en "pivotes" para poder balancearlas al caminar.
/// </summary>
public static partial class FICCTBuilder
{
    /// <summary>Pivotes de las partes que se animan (los usa NpcAgent).</summary>
    class HumanRig { public Transform armL, armR, legL, legR, head; }

    static readonly string[] FemaleNames = { "Ana", "Carla", "Rosa", "Mariana", "Lucía", "Paola", "Valeria", "Daniela", "Camila", "Elena", "Sofía", "Noelia", "Gabriela", "Tania", "Mónica", "Alicia", "Beatriz", "Ximena", "Rocío" };
    static bool IsFemale(string name) { return System.Array.IndexOf(FemaleNames, name.Split(' ')[0]) >= 0; }

    /// <summary>Crea una primitiva sin colisión (las partes pequeñas no proyectan sombra).</summary>
    static GameObject Part(Transform p, PrimitiveType t, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
    {
        GameObject g = GameObject.CreatePrimitive(t); g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
        Renderer rd = g.GetComponent<Renderer>(); rd.sharedMaterial = m;
        if (scale.magnitude < 0.12f) rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static Transform Pivot(Transform p, string n, Vector3 pos)
    {
        GameObject g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos; return g.transform;
    }

    /// <summary>Altura (z) de la superficie de la cara en el punto (x,y) de la cabeza, para pegar ojos, nariz y boca.</summary>
    static float FaceZ(float x, float y)
    {
        float k = 1f - (x * x) / (0.095f * 0.095f) - (y * y) / (0.115f * 0.115f);
        return 0.005f + 0.105f * Mathf.Sqrt(Mathf.Max(0.01f, k));
    }

    static Material HMat(string n, Color c, float smooth = 0.15f) { return Mat("H_" + n, c, smooth); }
    static Material HCloth(string n, Texture2D alb, Texture2D nrm, Color c, float smooth = 0.1f) { return TexMat("H_" + n, alb, nrm, 0.5f, c, smooth); }

    static HumanRig BuildHuman(Transform body, System.Random r, string name, NpcAgent.Role role)
    {
        bool fem = IsFemale(name), mateo = role == NpcAgent.Role.Keyholder;
        HumanRig rig = new HumanRig();

        // ---- paleta (según la semilla de cada persona) ----
        Color[] skins = { new Color(0.93f, 0.76f, 0.63f), new Color(0.80f, 0.60f, 0.43f), new Color(0.62f, 0.43f, 0.30f), new Color(0.96f, 0.82f, 0.70f), new Color(0.72f, 0.52f, 0.37f) };
        Color[] hairC = { new Color(0.04f, 0.03f, 0.03f), new Color(0.14f, 0.08f, 0.04f), new Color(0.28f, 0.17f, 0.08f), new Color(0.45f, 0.32f, 0.16f), new Color(0.10f, 0.06f, 0.05f) };
        Color[] irisC = { new Color(0.22f, 0.12f, 0.06f), new Color(0.30f, 0.20f, 0.10f), new Color(0.12f, 0.08f, 0.05f), new Color(0.25f, 0.35f, 0.25f) };
        Color[] pantsC = { new Color(0.10f, 0.12f, 0.20f), new Color(0.20f, 0.20f, 0.22f), new Color(0.50f, 0.43f, 0.33f), new Color(0.07f, 0.07f, 0.08f) };
        Color[] shoeC = { new Color(0.06f, 0.05f, 0.05f), new Color(0.25f, 0.15f, 0.08f), new Color(0.88f, 0.88f, 0.86f), new Color(0.12f, 0.15f, 0.30f) };
        Color[] bagC = { new Color(0.10f, 0.10f, 0.12f), new Color(0.65f, 0.12f, 0.10f), new Color(0.12f, 0.25f, 0.55f), new Color(0.20f, 0.35f, 0.20f) };
        int ki = r.Next(skins.Length), hi = r.Next(hairC.Length), ii = r.Next(irisC.Length), pi = r.Next(pantsC.Length), shi = r.Next(shoeC.Length), si = r.Next(ShirtCols.Length), bi = r.Next(bagC.Length);
        Color skinC = skins[ki], hairCol = hairC[hi];
        bool longSleeve = r.NextDouble() < 0.35, jeans = !fem ? r.NextDouble() < 0.35 : r.NextDouble() < 0.3, skirt = fem && r.NextDouble() < 0.3;
        bool glasses = mateo || r.NextDouble() < 0.18, backpack = !mateo && r.NextDouble() < 0.45, ponytail = fem && r.NextDouble() < 0.4, longHair = fem && !ponytail && r.NextDouble() < 0.75;
        bool mustache = !fem && (mateo || r.NextDouble() < 0.15), bald = mateo;
        if (mateo) { hairCol = new Color(0.62f, 0.62f, 0.60f); skinC = skins[0]; si = 7; }

        // ---- materiales ----
        Material skin = HCloth("Piel" + ki, T.skin, T.skinN, skinC, 0.3f);
        Material skinD = HMat("PielSombra" + ki, skinC * 0.9f, 0.3f);
        Material lip = HMat("Labio" + ki + (fem ? "f" : "m"), Color.Lerp(skinC, fem ? new Color(0.72f, 0.22f, 0.26f) : new Color(0.60f, 0.30f, 0.28f), fem ? 0.6f : 0.45f), 0.35f);
        Material mouth = HMat("Boca", new Color(0.30f, 0.08f, 0.08f));
        Material eyeW = HMat("OjoBlanco", new Color(0.95f, 0.95f, 0.92f), 0.6f);
        Material iris = HMat("Iris" + ii, irisC[ii], 0.6f);
        Material hair = HMat("Pelo" + hi + (mateo ? "g" : ""), hairCol, 0.3f);
        Material shirt = HCloth("Camisa" + si, T.fabric, T.fabricN, ShirtCols[si]);
        Material shirtD = HCloth("CamisaCuello" + si, T.fabric, T.fabricN, ShirtCols[si] * 0.85f);
        Material pants = jeans ? HCloth("Jean", T.denim, T.denimN, Color.white) : HCloth("Pantalon" + pi, T.fabric, T.fabricN, pantsC[pi]);
        Material shoe = HMat("Zapato" + shi, shoeC[shi], 0.35f);
        Material sole = HMat("Suela", new Color(0.85f, 0.85f, 0.82f), 0.2f);
        Material white = HMat("TarjetaBlanca", new Color(0.95f, 0.95f, 0.95f), 0.3f);
        Material blue = HMat("Cinta", new Color(0.10f, 0.25f, 0.70f), 0.2f);
        Material metal = HMat("MetalAcc", new Color(0.7f, 0.7f, 0.72f), 0.25f);

        float sc = (fem ? 0.95f : 1.0f) * (0.95f + (float)r.NextDouble() * 0.1f);
        Transform m = Group("Modelo", body); m.localScale = Vector3.one * sc;

        // ---- piernas (pivote en la cadera) con zapatos ----
        for (int s = -1; s <= 1; s += 2)
        {
            Transform leg = Pivot(m, s < 0 ? "PiernaI" : "PiernaD", new Vector3(s * 0.095f, 0.93f, 0f));
            Part(leg, PrimitiveType.Capsule, new Vector3(0, -0.44f, 0), new Vector3(0.15f, 0.43f, 0.15f), skirt ? skin : pants);
            Part(leg, PrimitiveType.Sphere, new Vector3(0, -0.89f, 0.05f), new Vector3(0.115f, 0.085f, 0.27f), shoe);
            Part(leg, PrimitiveType.Cube, new Vector3(0, -0.925f, 0.05f), new Vector3(0.112f, 0.014f, 0.26f), sole);
            if (s < 0) rig.legL = leg; else rig.legR = leg;
        }
        // ---- cadera, cinturón y falda ----
        Part(m, PrimitiveType.Sphere, new Vector3(0, 0.96f, 0), new Vector3(0.345f, 0.2f, 0.22f), skirt ? shirtD : pants);
        if (skirt)
        {
            Part(m, PrimitiveType.Cylinder, new Vector3(0, 0.82f, 0), new Vector3(0.37f, 0.15f, 0.27f), pants);
            Part(m, PrimitiveType.Cylinder, new Vector3(0, 0.68f, 0), new Vector3(0.43f, 0.02f, 0.31f), pants);
        }
        else
        {
            Part(m, PrimitiveType.Cylinder, new Vector3(0, 1.0f, 0), new Vector3(0.34f, 0.017f, 0.22f), HMat("Cinturon", new Color(0.08f, 0.06f, 0.05f), 0.3f));
            Part(m, PrimitiveType.Cube, new Vector3(0, 1.0f, 0.11f), new Vector3(0.03f, 0.024f, 0.008f), metal);
        }

        // ---- torso ----
        Part(m, PrimitiveType.Capsule, new Vector3(0, 1.24f, 0), new Vector3(0.33f, 0.30f, 0.20f), shirt);
        Part(m, PrimitiveType.Sphere, new Vector3(-0.17f, 1.47f, 0), new Vector3(0.12f, 0.11f, 0.12f), shirt);
        Part(m, PrimitiveType.Sphere, new Vector3(0.17f, 1.47f, 0), new Vector3(0.12f, 0.11f, 0.12f), shirt);
        // cuello de la camisa, botones y bolsillo
        Part(m, PrimitiveType.Cube, new Vector3(-0.032f, 1.545f, 0.07f), new Vector3(0.07f, 0.012f, 0.045f), shirtD, new Vector3(25, 20, 0));
        Part(m, PrimitiveType.Cube, new Vector3(0.032f, 1.545f, 0.07f), new Vector3(0.07f, 0.012f, 0.045f), shirtD, new Vector3(25, -20, 0));
        if (!fem)
        {
            for (int i = 0; i < 4; i++) Part(m, PrimitiveType.Sphere, new Vector3(0, 1.45f - 0.075f * i, 0.098f), Vector3.one * 0.011f, white);
            Part(m, PrimitiveType.Cube, new Vector3(-0.075f, 1.36f, 0.098f), new Vector3(0.07f, 0.07f, 0.006f), shirtD);
        }
        // credencial universitaria colgada del cuello
        Part(m, PrimitiveType.Cube, new Vector3(-0.045f, 1.47f, 0.102f), new Vector3(0.009f, 0.12f, 0.004f), blue, new Vector3(0, 0, -17));
        Part(m, PrimitiveType.Cube, new Vector3(0.045f, 1.47f, 0.102f), new Vector3(0.009f, 0.12f, 0.004f), blue, new Vector3(0, 0, 17));
        Part(m, PrimitiveType.Cube, new Vector3(0, 1.335f, 0.105f), new Vector3(0.052f, 0.075f, 0.005f), white);
        Part(m, PrimitiveType.Cube, new Vector3(0, 1.36f, 0.1085f), new Vector3(0.04f, 0.025f, 0.002f), blue);
        if (mateo)
        {
            // chaleco de portero y llavero en el cinturón
            Material vest = HCloth("Chaleco", T.fabric, T.fabricN, new Color(0.10f, 0.18f, 0.12f));
            Part(m, PrimitiveType.Capsule, new Vector3(0, 1.22f, -0.004f), new Vector3(0.345f, 0.27f, 0.215f), vest);
            Part(m, PrimitiveType.Cube, new Vector3(-0.08f, 1.15f, 0.108f), new Vector3(0.075f, 0.06f, 0.006f), vest);
            Part(m, PrimitiveType.Cube, new Vector3(0.08f, 1.15f, 0.108f), new Vector3(0.075f, 0.06f, 0.006f), vest);
            Part(m, PrimitiveType.Cylinder, new Vector3(0.14f, 0.97f, 0.09f), new Vector3(0.05f, 0.004f, 0.05f), metal, new Vector3(90, 0, 0));
            for (int i = 0; i < 4; i++)
                Part(m, PrimitiveType.Cube, new Vector3(0.125f + 0.01f * i, 0.915f, 0.09f), new Vector3(0.012f, 0.065f, 0.003f), metal, new Vector3(0, 0, -12 + 8 * i));
        }
        if (backpack)
        {
            Material bag = HCloth("Mochila" + bi, T.fabric, T.fabricN, bagC[bi], 0.15f);
            Part(m, PrimitiveType.Cube, new Vector3(0, 1.27f, -0.155f), new Vector3(0.27f, 0.36f, 0.12f), bag);
            Part(m, PrimitiveType.Cube, new Vector3(0, 1.2f, -0.225f), new Vector3(0.2f, 0.15f, 0.04f), bag);
            Part(m, PrimitiveType.Cube, new Vector3(-0.09f, 1.36f, 0.0f), new Vector3(0.04f, 0.3f, 0.215f), bag);
            Part(m, PrimitiveType.Cube, new Vector3(0.09f, 1.36f, 0.0f), new Vector3(0.04f, 0.3f, 0.215f), bag);
        }

        // ---- brazos (pivote en el hombro): manga, antebrazo, mano con pulgar ----
        for (int s = -1; s <= 1; s += 2)
        {
            Transform arm = Pivot(m, s < 0 ? "BrazoI" : "BrazoD", new Vector3(s * 0.205f, 1.47f, 0f));
            Part(arm, PrimitiveType.Capsule, new Vector3(0, -0.15f, 0), new Vector3(0.095f, 0.15f, 0.095f), shirt);
            Part(arm, PrimitiveType.Capsule, new Vector3(0, -0.43f, 0), new Vector3(0.078f, 0.14f, 0.078f), longSleeve || mateo ? shirt : skin);
            if (longSleeve || mateo) Part(arm, PrimitiveType.Cylinder, new Vector3(0, -0.56f, 0), new Vector3(0.082f, 0.012f, 0.082f), shirtD);
            Part(arm, PrimitiveType.Sphere, new Vector3(0, -0.625f, 0), new Vector3(0.082f, 0.11f, 0.05f), skin);
            Part(arm, PrimitiveType.Sphere, new Vector3(-s * 0.03f, -0.6f, 0.012f), new Vector3(0.028f, 0.05f, 0.03f), skin);
            if (s < 0) rig.armL = arm; else rig.armR = arm;
        }
        // reloj en la muñeca izquierda
        Part(rig.armL, PrimitiveType.Cylinder, new Vector3(0, -0.565f, 0), new Vector3(0.09f, 0.01f, 0.09f), HMat("Reloj", new Color(0.12f, 0.12f, 0.14f), 0.4f));

        // ---- cuello y cabeza ----
        Part(m, PrimitiveType.Cylinder, new Vector3(0, 1.575f, 0), new Vector3(0.085f, 0.05f, 0.085f), skinD);
        Transform head = Pivot(m, "Cabeza", new Vector3(0, 1.69f, 0)); rig.head = head;
        Part(head, PrimitiveType.Sphere, new Vector3(0, 0, 0.005f), new Vector3(0.19f, 0.23f, 0.21f), skin);
        Part(head, PrimitiveType.Sphere, new Vector3(0, -0.055f, 0.012f), new Vector3(0.15f, 0.12f, 0.16f), skin);     // mandíbula y mentón
        for (int s = -1; s <= 1; s += 2)
        {
            float ex = s * 0.042f;
            // ojo: esclerótica, iris, pupila y párpado; ceja
            Part(head, PrimitiveType.Sphere, new Vector3(ex, 0.025f, FaceZ(ex, 0.025f) - 0.004f), new Vector3(0.036f, 0.022f, 0.018f), eyeW);
            Part(head, PrimitiveType.Sphere, new Vector3(ex, 0.025f, FaceZ(ex, 0.025f) + 0.004f), new Vector3(0.017f, 0.017f, 0.01f), iris);
            Part(head, PrimitiveType.Sphere, new Vector3(ex, 0.025f, FaceZ(ex, 0.025f) + 0.0075f), new Vector3(0.008f, 0.008f, 0.006f), blackM);
            Part(head, PrimitiveType.Sphere, new Vector3(ex, 0.037f, FaceZ(ex, 0.037f) - 0.002f), new Vector3(0.040f, 0.013f, 0.02f), skinD);
            if (fem) Part(head, PrimitiveType.Cube, new Vector3(ex, 0.0385f, FaceZ(ex, 0.0385f) + 0.003f), new Vector3(0.038f, 0.003f, 0.006f), blackM);
            Part(head, PrimitiveType.Cube, new Vector3(s * 0.045f, 0.062f, FaceZ(s * 0.045f, 0.062f) - 0.001f), new Vector3(0.052f, fem ? 0.007f : 0.011f, 0.012f), mateo ? hair : hair, new Vector3(0, 0, -s * 8));
            // oreja
            Part(head, PrimitiveType.Sphere, new Vector3(s * 0.095f, -0.005f, -0.005f), new Vector3(0.02f, 0.05f, 0.035f), skinD);
        }
        // nariz: puente, punta, alas y fosas
        Part(head, PrimitiveType.Capsule, new Vector3(0, 0.0f, FaceZ(0, 0.0f) + 0.004f), new Vector3(0.02f, 0.028f, 0.02f), skin, new Vector3(-12, 0, 0));
        Part(head, PrimitiveType.Sphere, new Vector3(0, -0.022f, FaceZ(0, -0.022f) + 0.009f), new Vector3(0.03f, 0.03f, 0.03f), skinD);
        Part(head, PrimitiveType.Sphere, new Vector3(-0.015f, -0.026f, FaceZ(0.015f, -0.026f) + 0.002f), new Vector3(0.016f, 0.018f, 0.018f), skinD);
        Part(head, PrimitiveType.Sphere, new Vector3(0.015f, -0.026f, FaceZ(0.015f, -0.026f) + 0.002f), new Vector3(0.016f, 0.018f, 0.018f), skinD);
        Part(head, PrimitiveType.Sphere, new Vector3(-0.008f, -0.031f, FaceZ(0.008f, -0.031f) + 0.011f), Vector3.one * 0.007f, HMat("Fosa", new Color(0.25f, 0.1f, 0.08f)));
        Part(head, PrimitiveType.Sphere, new Vector3(0.008f, -0.031f, FaceZ(0.008f, -0.031f) + 0.011f), Vector3.one * 0.007f, HMat("Fosa", new Color(0.25f, 0.1f, 0.08f)));
        // boca: labio superior, inferior y línea
        Part(head, PrimitiveType.Cube, new Vector3(0, -0.066f, FaceZ(0, -0.066f) + 0.001f), new Vector3(0.05f, 0.008f, 0.011f), lip);
        Part(head, PrimitiveType.Cube, new Vector3(0, -0.077f, FaceZ(0, -0.077f) + 0.002f), new Vector3(0.044f, 0.01f, 0.012f), lip);
        Part(head, PrimitiveType.Cube, new Vector3(0, -0.0715f, FaceZ(0, -0.0715f) + 0.004f), new Vector3(0.046f, 0.002f, 0.006f), mouth);
        if (mustache) Part(head, PrimitiveType.Cube, new Vector3(0, -0.054f, FaceZ(0, -0.054f) + 0.005f), new Vector3(0.056f, 0.013f, 0.012f), hair);

        // ---- pelo ----
        if (!bald)
        {
            Part(head, PrimitiveType.Sphere, new Vector3(0, 0.055f, -0.025f), new Vector3(0.204f, 0.19f, 0.224f), hair);
            Part(head, PrimitiveType.Sphere, new Vector3(0, -0.01f, -0.04f), new Vector3(0.17f, 0.15f, 0.15f), hair);
            if (!fem) Part(head, PrimitiveType.Sphere, new Vector3(0.02f, 0.115f, 0.03f), new Vector3(0.1f, 0.04f, 0.1f), hair, new Vector3(0, 0, -15));     // copete
        }
        else
        {
            // calvicie con pelo canoso solo en los costados y la nuca
            Part(head, PrimitiveType.Sphere, new Vector3(0, -0.015f, -0.045f), new Vector3(0.18f, 0.1f, 0.14f), hair);
        }
        for (int s = -1; s <= 1; s += 2) Part(head, PrimitiveType.Sphere, new Vector3(s * 0.088f, 0.03f, -0.02f), new Vector3(0.025f, 0.07f, 0.07f), hair);
        if (longHair)
        {
            Part(head, PrimitiveType.Capsule, new Vector3(0, -0.11f, -0.075f), new Vector3(0.2f, 0.14f, 0.09f), hair);
            for (int s = -1; s <= 1; s += 2) Part(head, PrimitiveType.Capsule, new Vector3(s * 0.09f, -0.08f, -0.03f), new Vector3(0.04f, 0.1f, 0.06f), hair);
        }
        if (ponytail)
        {
            Part(head, PrimitiveType.Sphere, new Vector3(0, 0.02f, -0.12f), Vector3.one * 0.06f, hair);
            Part(head, PrimitiveType.Capsule, new Vector3(0, -0.09f, -0.14f), new Vector3(0.045f, 0.11f, 0.045f), hair, new Vector3(-8, 0, 0));
        }
        // ---- lentes ----
        if (glasses)
        {
            Material fr = HMat("MarcoLentes", new Color(0.05f, 0.05f, 0.06f), 0.4f), lens = Trans("H_Lente", new Color(0.7f, 0.85f, 1f, 0.22f));
            for (int s = -1; s <= 1; s += 2)
            {
                float lx = s * 0.042f, lz = 0.107f;
                Part(head, PrimitiveType.Cube, new Vector3(lx, 0.025f + 0.019f, lz), new Vector3(0.056f, 0.004f, 0.004f), fr);
                Part(head, PrimitiveType.Cube, new Vector3(lx, 0.025f - 0.019f, lz), new Vector3(0.056f, 0.004f, 0.004f), fr);
                Part(head, PrimitiveType.Cube, new Vector3(lx - 0.028f, 0.025f, lz), new Vector3(0.004f, 0.04f, 0.004f), fr);
                Part(head, PrimitiveType.Cube, new Vector3(lx + 0.028f, 0.025f, lz), new Vector3(0.004f, 0.04f, 0.004f), fr);
                Part(head, PrimitiveType.Cube, new Vector3(lx, 0.025f, lz - 0.001f), new Vector3(0.052f, 0.036f, 0.001f), lens);
                Part(head, PrimitiveType.Cube, new Vector3(s * 0.0925f, 0.025f, 0.055f), new Vector3(0.004f, 0.004f, 0.1f), fr);
            }
            Part(head, PrimitiveType.Cube, new Vector3(0, 0.03f, lzBridge()), new Vector3(0.02f, 0.004f, 0.004f), fr);
        }
        return rig;
    }

    static float lzBridge() { return 0.108f; }
}
