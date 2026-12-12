using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Los dos gatos de la facultad, armados con primitivas (igual que las personas):
///  - "Ingeniero Kevin": gato atigrado (pelaje café-naranja con rayas oscuras).
///  - "Blanca": gata blanca con la mitad de arriba de las orejas negra.
/// Viven en la planta baja (CatAgent.cs) y, cuando suena la alarma, corren al patio, donde está la gente.
/// </summary>
public static partial class FICCTBuilder
{
    static void BuildCats(Transform root)
    {
        Transform cats = Group("Gatos", root);
        // puntos de paseo en el patio (el punto de encuentro está allí)
        Transform pr = Group("Rutas_Gatos", cats);
        System.Collections.Generic.List<Transform> patio = new System.Collections.Generic.List<Transform>();
        foreach (Vector2 p in new[] { new Vector2(-10, -12), new Vector2(10, -12), new Vector2(0, -20), new Vector2(-15, -30), new Vector2(15, -30), new Vector2(0, -38), new Vector2(-5, -25), new Vector2(8, -25) })
        {
            GameObject g = new GameObject("PuntoGato"); g.transform.SetParent(pr, false); g.transform.position = new Vector3(p.x, 0f, p.y);
            patio.Add(g.transform);
        }
        // antes de la alarma pasean solo por la planta baja; los puntos del patio se usan después, cuando huyen donde está la gente
        Transform[] walk = floorPts[0].ToArray();
        MakeCat(cats, "Ingeniero Kevin", new Vector3(3f, 0f, 9f), true, walk, patio.ToArray(), 1);
        MakeCat(cats, "Blanca", new Vector3(-6f, 0f, 30f), false, walk, patio.ToArray(), 2);
    }

    static CatAgent MakeCat(Transform parent, string name, Vector3 pos, bool tabby, Transform[] pts, Transform[] patio, int id)
    {
        NavMeshHit h; if (NavMesh.SamplePosition(pos, out h, 3f, NavMesh.AllAreas)) pos = h.position; else Debug.LogWarning("Gato fuera de NavMesh: " + name + " " + pos);
        GameObject g = new GameObject("Gato_" + name); g.transform.SetParent(parent, false); g.transform.position = pos;
        CapsuleCollider cap = g.AddComponent<CapsuleCollider>(); cap.isTrigger = true; cap.radius = 0.3f; cap.height = 0.7f; cap.center = new Vector3(0, 0.3f, 0);
        NavMeshAgent ag = g.AddComponent<NavMeshAgent>(); ag.radius = 0.18f; ag.height = 0.5f; ag.stoppingDistance = 0.2f; ag.angularSpeed = 480f; ag.acceleration = 8f;
        ag.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance; ag.enabled = false;
        CatAgent cat = g.AddComponent<CatAgent>(); cat.displayName = name; cat.id = id; cat.points = pts; cat.patioPoints = patio;

        // ---- materiales ----
        string tag = tabby ? "T" : "B";
        Material fur = HCloth("GatoPelo" + tag, T.fabric, T.fabricN, tabby ? new Color(0.60f, 0.38f, 0.16f) : new Color(0.95f, 0.95f, 0.93f), 0.1f);
        Material dark = tabby ? HCloth("GatoRayas", T.fabric, T.fabricN, new Color(0.17f, 0.09f, 0.04f), 0.1f) : HCloth("GatoNegro", T.fabric, T.fabricN, new Color(0.05f, 0.05f, 0.06f), 0.1f);
        Material light = tabby ? HCloth("GatoClaro", T.fabric, T.fabricN, new Color(0.88f, 0.76f, 0.58f), 0.1f) : fur;
        Material pink = HMat("GatoNariz", new Color(0.9f, 0.55f, 0.55f), 0.3f);
        Material eye = HMat("GatoOjo" + tag, tabby ? new Color(0.55f, 0.75f, 0.2f) : new Color(0.35f, 0.65f, 0.85f), 0.6f);
        Material whisk = HMat("GatoBigote", new Color(0.95f, 0.95f, 0.95f), 0.3f);
        Transform m = Group("Modelo", g.transform);

        // ---- cuerpo: tronco, pecho, cadera y panza ----
        Part(m, PrimitiveType.Capsule, new Vector3(0, 0.25f, 0), new Vector3(0.2f, 0.24f, 0.2f), fur, new Vector3(90, 0, 0));
        Part(m, PrimitiveType.Sphere, new Vector3(0, 0.255f, 0.17f), Vector3.one * 0.215f, fur);
        Part(m, PrimitiveType.Sphere, new Vector3(0, 0.25f, -0.15f), new Vector3(0.22f, 0.23f, 0.22f), fur);
        Part(m, PrimitiveType.Sphere, new Vector3(0, 0.17f, 0.02f), new Vector3(0.15f, 0.07f, 0.3f), light);
        if (tabby)
            foreach (float z in new[] { -0.22f, -0.14f, -0.06f, 0.02f, 0.10f, 0.18f })
            {
                Part(m, PrimitiveType.Sphere, new Vector3(-0.093f, 0.27f, z), new Vector3(0.014f, 0.11f, 0.04f), dark);
                Part(m, PrimitiveType.Sphere, new Vector3(0.093f, 0.27f, z), new Vector3(0.014f, 0.11f, 0.04f), dark);
                Part(m, PrimitiveType.Sphere, new Vector3(0, 0.347f, z), new Vector3(0.07f, 0.014f, 0.04f), dark);
            }

        // ---- patas (pivote en el hombro/cadera) con almohadillas claras ----
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2; float sx = (i % 2 == 0) ? -1f : 1f;
            Transform leg = Pivot(m, "Pata", new Vector3(sx * (front ? 0.075f : 0.08f), 0.2f, front ? 0.17f : -0.15f));
            Part(leg, PrimitiveType.Capsule, new Vector3(0, -0.09f, 0), new Vector3(0.055f, 0.09f, 0.055f), fur);
            Part(leg, PrimitiveType.Sphere, new Vector3(0, -0.19f, 0.012f), new Vector3(0.07f, 0.045f, 0.095f), light);
            if (i == 0) cat.legFL = leg; else if (i == 1) cat.legFR = leg; else if (i == 2) cat.legBL = leg; else cat.legBR = leg;
        }

        // ---- cola en dos tramos (se balancea) ----
        Transform tail = Pivot(m, "Cola", new Vector3(0, 0.3f, -0.27f)); cat.tail = tail;
        Part(tail, PrimitiveType.Capsule, new Vector3(0, 0.13f, 0), new Vector3(0.045f, 0.13f, 0.045f), fur);
        Transform tail2 = Pivot(tail, "ColaPunta", new Vector3(0, 0.26f, 0)); cat.tail2 = tail2;
        Part(tail2, PrimitiveType.Capsule, new Vector3(0, 0.1f, 0), new Vector3(0.04f, 0.1f, 0.04f), fur);
        Part(tail2, PrimitiveType.Sphere, new Vector3(0, 0.2f, 0), Vector3.one * 0.042f, tabby ? dark : fur);
        if (tabby) { Part(tail, PrimitiveType.Sphere, new Vector3(0, 0.08f, 0), new Vector3(0.05f, 0.015f, 0.05f), dark); Part(tail, PrimitiveType.Sphere, new Vector3(0, 0.17f, 0), new Vector3(0.05f, 0.015f, 0.05f), dark); }

        // ---- cabeza: cráneo, mejillas, hocico, nariz, ojos con pupila vertical, orejas y bigotes ----
        Transform head = Pivot(m, "Cabeza", new Vector3(0, 0.37f, 0.27f)); cat.head = head;
        Part(head, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.17f, 0.15f, 0.15f), fur);
        Part(head, PrimitiveType.Sphere, new Vector3(-0.04f, -0.03f, 0.03f), Vector3.one * 0.09f, light);
        Part(head, PrimitiveType.Sphere, new Vector3(0.04f, -0.03f, 0.03f), Vector3.one * 0.09f, light);
        Part(head, PrimitiveType.Sphere, new Vector3(0, -0.035f, 0.065f), new Vector3(0.075f, 0.055f, 0.06f), light);
        Part(head, PrimitiveType.Sphere, new Vector3(0, -0.02f, 0.092f), new Vector3(0.022f, 0.016f, 0.016f), pink);
        for (int s = -1; s <= 1; s += 2)
        {
            Part(head, PrimitiveType.Sphere, new Vector3(s * 0.04f, 0.015f, 0.068f), new Vector3(0.034f, 0.04f, 0.02f), eye);
            Part(head, PrimitiveType.Sphere, new Vector3(s * 0.04f, 0.015f, 0.0785f), new Vector3(0.007f, 0.032f, 0.008f), blackM);
            // oreja: rombo del pelaje; en el gato blanco la mitad de arriba es negra; por dentro rosada
            Part(head, PrimitiveType.Cube, new Vector3(s * 0.055f, 0.085f, -0.005f), new Vector3(0.05f, 0.05f, 0.022f), fur, new Vector3(0, 0, 45));
            if (!tabby) Part(head, PrimitiveType.Cube, new Vector3(s * 0.055f, 0.106f, -0.0045f), new Vector3(0.034f, 0.034f, 0.024f), dark, new Vector3(0, 0, 45));
            Part(head, PrimitiveType.Cube, new Vector3(s * 0.055f, 0.08f, 0.006f), new Vector3(0.026f, 0.026f, 0.01f), pink, new Vector3(0, 0, 45));
            for (int i = 0; i < 3; i++)
                Part(head, PrimitiveType.Cube, new Vector3(s * 0.065f, -0.035f + (i - 1) * 0.012f, 0.075f), new Vector3(0.09f, 0.002f, 0.002f), whisk, new Vector3(0, 0, s * (i - 1) * 8f));
        }
        if (tabby)   // la "M" de la frente del atigrado
        {
            Part(head, PrimitiveType.Sphere, new Vector3(-0.022f, 0.062f, 0.045f), new Vector3(0.01f, 0.028f, 0.006f), dark, new Vector3(0, 0, -10));
            Part(head, PrimitiveType.Sphere, new Vector3(0, 0.066f, 0.047f), new Vector3(0.01f, 0.03f, 0.006f), dark);
            Part(head, PrimitiveType.Sphere, new Vector3(0.022f, 0.062f, 0.045f), new Vector3(0.01f, 0.028f, 0.006f), dark, new Vector3(0, 0, 10));
        }

        // ---- nombre flotante ----
        GameObject mk = new GameObject("Nombre"); mk.transform.SetParent(g.transform, false); mk.transform.localPosition = new Vector3(0, 0.78f, 0);
        TextMesh tm = mk.AddComponent<TextMesh>(); tm.font = font; tm.fontSize = 64; tm.characterSize = 0.045f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.color = new Color(1f, 0.95f, 0.6f); tm.text = name;
        mk.GetComponent<MeshRenderer>().sharedMaterial = font.material; mk.AddComponent<FaceCamera>();
        return cat;
    }
}
