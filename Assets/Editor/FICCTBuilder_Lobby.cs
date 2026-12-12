using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

public static partial class FICCTBuilder
{
    static void Office(Transform fl, Transform fur, int f, float y, string name, float xWall, float xFar, float z0, float z1, bool east, bool wallS, bool wallN)
    {
        float mid = (z0 + z1) / 2f, dA = mid - 0.6f, dB = mid + 0.6f;
        List<Gap> g = new List<Gap> { new Gap(z0 + 0.25f, dA - 0.15f, 0.9f, 2.6f, true), new Gap(dA, dB, 0f, 2.2f, false), new Gap(dB + 0.15f, z1 - 0.25f, 0.9f, 2.6f, true) };
        WallZ(fl, "Of_" + name, xWall, 0.2f, z0, z1, y, WH, wallM, g);
        MakeDoor(fl, name + " P" + f, xWall, dA, dB, y, east, doorGlassM, false);
        if (wallS) WallX(fl, "OfS", z0, 0.2f, Mathf.Min(xWall, xFar), Mathf.Max(xWall, xFar), y, WH, wallM, null);
        if (wallN) WallX(fl, "OfN", z1, 0.2f, Mathf.Min(xWall, xFar), Mathf.Max(xWall, xFar), y, WH, wallM, null);
        Label(fl, name.ToUpper(), new Vector3(xWall + (east ? -0.15f : 0.15f), y + 2.8f, mid), east ? 90f : -90f, 0.05f, new Color(0.1f, 0.2f, 0.6f));
        float cx = (xWall + xFar) / 2f;
        Panel(fl, cx, y + WH, mid);
        WP(f, "Of_" + name, xWall + (east ? 1.4f : -1.4f), y, mid);
        // mobiliario genérico: escritorio al fondo, silla y computadora
        float fx = east ? xFar - 0.8f : xFar + 0.8f; int sg = east ? 1 : -1;
        Box(fur, "Escritorio", Mathf.Min(fx - 0.4f * sg, fx + 0.4f * sg), y, mid - 1.0f, Mathf.Max(fx - 0.4f * sg, fx + 0.4f * sg), y + 0.75f, mid + 1.0f, woodM);
        Box(fur, "Monitor", fx - 0.2f, y + 0.95f, mid - 0.3f, fx + 0.2f, y + 1.25f, mid + 0.3f, blackM, false);
        Box(fur, "Silla", fx - 0.9f * sg - 0.25f, y + 0.4f, mid - 0.25f, fx - 0.9f * sg + 0.25f, y + 0.45f, mid + 0.25f, chairM, false);
    }

    static void Lobby(Transform fl, Transform fur, int f, float y)
    {
        string[] nm = OfficeNames(f);
        // En planta baja no hay oficinas cerradas: el hall es abierto y solo quedan los muebles (CIS, cajas, docentes).
        if (f > 0) Office(fl, fur, f, y, nm[0], 6f, 11f, 0f, 5.7f, true, false, true);
        if (f > 0) Office(fl, fur, f, y, nm[3], -6.5f, -11f, 15f, 20f, false, true, false);
        if (f > 0 && f < 4)
        {
            Office(fl, fur, f, y, nm[1], 6f, 11f, 11.6f, 16.2f, true, true, true);
            Office(fl, fur, f, y, nm[2], 4.5f, 11f, 16.2f, 20f, true, false, f == 0);
            WallX(fl, "CPD_S", 16.2f, 0.2f, 4.5f, 6f, y, WH, wallM, null);
        }
        else if (f == 4) Auditorio(fl, fur, y);

        if (f == 0)
        {
            // CIS: sillones, mesa, tele y computadora
            Box(fur, "Sillon", 6.4f, y, 1.0f, 7.2f, y + 0.5f, 3.5f, sofaM); Box(fur, "SillonRespaldo", 6.4f, y + 0.5f, 1.0f, 6.6f, y + 0.9f, 3.5f, sofaM, false);
            Box(fur, "SillonB", 8.6f, y, 4.4f, 10.2f, y + 0.5f, 5.2f, sofaM);
            Box(fur, "MesaCentro", 7.8f, y, 2.0f, 8.5f, y + 0.45f, 3.0f, woodM);
            Box(fur, "TV_CIS", 10.7f, y + 1.3f, 1.5f, 10.8f, y + 2.2f, 3.5f, tvM, false);
            Box(fur, "PC_CIS", 10.0f, y + 0.0f, 0.4f, 10.9f, y + 0.75f, 1.0f, woodM); Box(fur, "Monitor_CIS", 10.4f, y + 0.95f, 0.5f, 10.8f, y + 1.25f, 0.9f, blackM, false);
            // Cajas: ventanilla y tele informativa encima
            Box(fur, "MostradorCajas", 6.1f, y, 11.8f, 6.7f, y + 1.0f, 16.0f, woodM);
            Box(fur, "TV_Info", 5.75f, y + 2.4f, 12.4f, 5.9f, y + 3.3f, 15.4f, tvM, false);
            Label(fl, "FICCT INFORMA", new Vector3(5.7f, y + 3.5f, 13.9f), 90f, 0.05f, Color.white);
            // Sala de docentes
            Box(fur, "SillonDoc", -10.4f, y, 16.0f, -9.4f, y + 0.5f, 18.5f, sofaM); Box(fur, "MesaDoc", -8.6f, y, 16.8f, -7.6f, y + 0.5f, 18.0f, woodM);
            KeyRoom(fl, fur, y);
            Label(fl, "CAJAS (MATRÍCULAS)", new Vector3(6.0f, y + 2.1f, 13.9f), 90f, 0.05f, new Color(0.1f, 0.2f, 0.6f));
            WP(0, "CIS", 8f, y, 1.5f); WP(0, "Cajas", 8f, y, 13.5f); WP(0, "Docentes", -9f, y, 18f);
        }
        if (f == 2)
        {
            Box(fur, "AnunciosAcrilico", 5.75f, y + 1.0f, 3.9f, 5.9f, y + 2.2f, 5.4f, boardM, false);
            Label(fl, "ANUNCIOS", new Vector3(5.7f, y + 2.4f, 4.65f), 90f, 0.04f, Color.black);
            Box(fur, "AsientoAnuncios", 5.0f, y, 3.9f, 5.5f, y + 0.45f, 5.4f, chairM);
        }
        // bancas en el lobby (todas las plantas)
        Box(fur, "BancaLobby", -3.8f, y, 14.2f, -3.3f, y + 0.45f, 16.2f, chairM);
    }

    static void Auditorio(Transform fl, Transform fur, float y)
    {
        List<Gap> g = new List<Gap> { new Gap(11.9f, 14.2f, 0.9f, 2.6f, true), new Gap(14.4f, 16.0f, 0f, 2.2f, false), new Gap(16.2f, 19.7f, 0.9f, 2.6f, true) };
        WallZ(fl, "Aud_O", 2.5f, 0.2f, 11.6f, 20f, y, WH, wallM, g);
        MakeDoor(fl, "Auditorio", 2.5f, 14.4f, 16.0f, y, true, doorGlassM, false);
        WallX(fl, "Aud_S", 11.6f, 0.2f, 2.5f, 11f, y, WH, wallM, null);
        WallX(fl, "Aud_N", 20f, 0.2f, 2.5f, 11f, y, WH, wallM, null);
        Label(fl, "AUDITORIO", new Vector3(2.35f, y + 2.8f, 15.2f), 90f, 0.07f, new Color(0.1f, 0.2f, 0.6f));
        foreach (float x in new[] { 3.8f, 5.0f, 6.2f, 7.4f, 8.6f })
            foreach (float[] zr in new[] { new[] { 12.3f, 14.4f }, new[] { 16.0f, 19.3f } })
            {
                Box(fur, "AsientosAud", x - 0.25f, y, zr[0], x + 0.25f, y + 0.45f, zr[1], chairM);
                Box(fur, "RespaldoAud", x - 0.3f, y + 0.45f, zr[0], x - 0.24f, y + 0.95f, zr[1], chairM, false);
            }
        Box(fur, "PizarronAud", 10.8f, y + 1f, 12.5f, 10.85f, y + 2.5f, 19f, boardM, false);
        Box(fur, "Podio", 9.7f, y, 15.3f, 10.4f, y + 1f, 16.1f, woodM);
        PLight(fl, new Vector3(7f, y + 3.2f, 15f), 11f, 4.5f, new Color(1f, 0.97f, 0.9f), false); Panel(fl, 5f, y + WH, 15f); Panel(fl, 8.5f, y + WH, 15f);
        WP(4, "Auditorio", 4.0f, y, 15.2f);
    }

    // ---------------------------------------------------------------- escalera principal
    // Una sola escalera, recta y ancha (8 m). El primer escalón queda frente a los ascensores (z centrada en ellos)
    // y sube hacia el oeste. Cada piso se sube con un solo tramo de 20 escalones (contrahuella 0,20 m, huella 0,30 m).
    // En los pisos superiores queda una abertura (hueco) donde el tramo atraviesa la losa. El hueco empieza en x=-2,5 (escalón 5, 1,0 m)
    // para dejar >1,9 m libres bajo la losa (altura libre 3,7 m) y que la cabeza del jugador (1,8 m) no choque con el borde.
    const float StairX0 = -1f, StairZ0 = 4.7f, StairZ1 = 12.7f, HoleW = -7f, HoleE = -2.5f, SRise = 0.2f, STread = 0.3f, SSide = 0.25f;

    /// <summary>Colisión invisible (para que nadie se caiga por los costados de la escalera o del hueco).</summary>
    static void InvisibleWall(Transform p, Vector3 topA, Vector3 topB, float height)
    {
        Vector3 d = topB - topA;
        GameObject g = new GameObject("ColisionBaranda"); g.transform.SetParent(p, false);
        g.transform.position = (topA + topB) / 2f - Vector3.up * height / 2f;
        g.transform.rotation = Quaternion.FromToRotation(Vector3.right, d);
        g.AddComponent<BoxCollider>().size = new Vector3(d.magnitude, height, 0.06f);
    }

    /// <summary>Baranda horizontal: pasamanos, barra intermedia y postes cada ~1,2 m.</summary>
    static void RailRun(Transform p, Vector3 a, Vector3 b)
    {
        Vector3 up = Vector3.up * 1.0f;
        Bar(p, "Pasamanos", a + up, b + up, 0.06f, metalM);
        Bar(p, "BarraMedia", a + up * 0.5f, b + up * 0.5f, 0.035f, metalM);
        int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.2f));
        for (int i = 0; i <= n; i++)
        {
            Vector3 c = Vector3.Lerp(a, b, i / (float)n);
            Box(p, "Poste", c.x - 0.025f, c.y, c.z - 0.025f, c.x + 0.025f, c.y + 1.0f, c.z + 0.025f, metalM, false);
        }
        InvisibleWall(p, a + up, b + up, 1.0f);
    }

    static void BuildStairs(Transform b)
    {
        Transform t = Group("Escalera_Principal", b);
        for (int f = 0; f < 4; f++)
        {
            float yb = 4f * f; Transform tr = Group("Tramo_" + f, t);
            // en planta baja se rellena hasta el escalón 14 (el cuarto de llaves queda debajo); en los demás pisos, sobre la losa
            int solidTo = f == 0 ? 14 : 5;
            for (int i = 1; i <= 20; i++)
            {
                float xa = StairX0 - STread * (i - 1), xb = StairX0 - STread * i, yt = yb + SRise * i;
                if (i <= solidTo) Box(tr, "Escalon", xb, yb, StairZ0, xa, yt, StairZ1, stairM);
                else Box(tr, "Escalon", xb, yt - 0.3f, StairZ0, xa, yt, StairZ1, stairM);       // sobre el hueco: losa delgada
                Box(tr, "Zanca_S", xb, yb, StairZ0 - SSide, xa, yt, StairZ0, stairM);
                Box(tr, "Zanca_N", xb, yb, StairZ1, xa, yt, StairZ1 + SSide, stairM);
            }
            // pasamanos inclinados y postes a ambos lados
            foreach (float zs in new[] { StairZ0 - SSide / 2f, StairZ1 + SSide / 2f })
            {
                Vector3 a = new Vector3(StairX0 + 0.15f, yb + 0.95f, zs), c = new Vector3(StairX0 - 20 * STread + 0.15f, yb + 4f + 0.95f, zs);
                Bar(tr, "Pasamanos", a, c, 0.06f, metalM);
                InvisibleWall(tr, a, c, 0.95f);
                for (int i = 1; i <= 20; i += 3)
                {
                    float px = StairX0 - STread * i + 0.15f, py = yb + SRise * i;
                    Box(tr, "Poste", px - 0.02f, py, zs - 0.02f, px + 0.02f, py + 0.95f, zs + 0.02f, metalM, false);
                }
            }
            // en el último piso el hueco queda abierto: se baranda por los tres lados
            if (f == 3)
            {
                float yu = yb + 4f;
                RailRun(tr, new Vector3(HoleW, yu, StairZ0 - 0.05f), new Vector3(HoleE, yu, StairZ0 - 0.05f));
                RailRun(tr, new Vector3(HoleW, yu, StairZ1 + 0.05f), new Vector3(HoleE, yu, StairZ1 + 0.05f));
                RailRun(tr, new Vector3(HoleE + 0.05f, yu, StairZ0), new Vector3(HoleE + 0.05f, yu, StairZ1));
            }
        }
    }

    // ---------------------------------------------------------------- cuarto de llaves (planta baja, bajo las gradas)
    // Cuarto cerrado: paredes a los cuatro lados, puerta hacia la entrada y ventanilla con mostrador hacia el lobby.
    static void KeyRoom(Transform fl, Transform fur, float y)
    {
        const float xW = -11.0f, xE = -5.2f, zS = StairZ0, zN = StairZ1;
        WallX(fl, "Llaves_Sur", zS, 0.2f, xW, HoleW, y, WH, wallM, new List<Gap> { new Gap(-8.4f, -7.4f, 0f, 2.2f, false) });
        MakeDoorX(fl, "Llaves", zS, -8.4f, -7.4f, y, true, woodM, false);
        WallX(fl, "Llaves_Norte", zN, 0.2f, xW, HoleW, y, WH, wallM, new List<Gap> { new Gap(-10.1f, -8.5f, 1.0f, 2.3f, false) });
        Box(fl, "Llaves_Este", xE - 0.05f, y, zS, xE, y + 2.8f, zN, wallM);
        Box(fl, "CieloLlaves", xW, y + 2.7f, zS, xE, y + 2.76f, zN, ceilM, false);
        Panel(fl, -8.4f, y + 2.7f, 8.7f);
        PLight(fl, new Vector3(-8.4f, y + 2.45f, 8.7f), 8f, 4f, new Color(1f, 0.97f, 0.9f), false);
        // exterior: letrero y mostrador de la ventanilla
        Label(fl, "LLAVES DE AULAS", new Vector3(-9.3f, y + 2.7f, zN + 0.12f), 180f, 0.05f, new Color(0.1f, 0.2f, 0.6f));
        Label(fl, "LLAVES", new Vector3(-7.9f, y + 2.5f, zS - 0.12f), 0f, 0.045f, new Color(0.1f, 0.2f, 0.6f));
        Box(fur, "MostradorLlaves", -10.4f, y, zN + 0.1f, -8.2f, y + 1.0f, zN + 0.7f, woodM);
        // interior: tablero de llaves, escritorio, estante y silla
        Box(fur, "TableroLlaves", xW, y + 0.9f, 5.6f, xW + 0.07f, y + 2.0f, 9.6f, darkM, false);
        for (int r = 0; r < 4; r++) for (int i = 0; i < 14; i++)
                Box(fur, "Llave", xW + 0.07f, y + 1.1f + 0.22f * r, 5.8f + 0.26f * i, xW + 0.12f, y + 1.18f + 0.22f * r, 5.86f + 0.26f * i, yellowM, false);
        Box(fur, "EscritorioLlaves", -9.9f, y, 10.0f, -8.4f, y + 0.75f, 11.2f, woodM);
        Box(fur, "SillaLlaves", -8.0f, y + 0.4f, 10.2f, -7.5f, y + 0.45f, 10.7f, chairM, false);
        Box(fur, "EstanteLlaves", xW, y, 10.2f, xW + 0.4f, y + 2.0f, 12.5f, metalM);
        Box(fur, "CajaLlaves", -9.6f, y + 0.75f, 10.3f, -9.0f, y + 0.9f, 10.9f, darkM, false);
    }

    static void BuildExteriorStairs(Transform b)
    {
        Transform t = Group("Escalera_Emergencia_Exterior", b);
        for (int k = 1; k <= 4; k++)
        {
            float yk = 4f * k;
            Box(t, "Rellano", -15.2f, yk - 0.2f, 44f, -11.3f, yk, 50f, metalM);
            Box(t, "Rellano_Medio", -15.2f, yk - 2.2f, 53f, -11.3f, yk - 2f, 56f, metalM);
            for (int i = 0; i < 10; i++)
            {
                float t1 = yk - 0.2f * (i + 1);
                Box(t, "PeldanoE1", -15.2f, t1 - 0.2f, 50f + 0.3f * i, -13.4f, t1, 50.3f + 0.3f * i, metalM);
                float t2 = yk - 2f - 0.2f * (i + 1);
                Box(t, "PeldanoE2", -13.2f, t2 - 0.2f, 53f - 0.3f * (i + 1), -11.4f, t2, 53f - 0.3f * i, metalM);
            }
            // barandas
            Box(t, "Baranda_O", -15.3f, yk - 2f, 44f, -15.2f, yk + 1.1f, 56f, metalM);
            Box(t, "Baranda_S", -15.3f, yk - 2f, 55.9f, -11.3f, yk - 0.9f, 56f, metalM);
            Box(t, "Baranda_N", -15.3f, yk, 43.9f, -11.3f, yk + 1.1f, 44f, metalM);
            Box(t, "Baranda_E", -11.4f, yk - 2f, 54.3f, -11.3f, yk - 0.9f, 56f, metalM);
        }
        Label(b, "ESCALERA DE EMERGENCIA", new Vector3(-13.2f, 2.5f, 43.7f), 0f, 0.08f, Color.green);
    }

    static void BuildBalcony(Transform b)
    {
        Transform t = Group("Balcon", b);
        float y = 4f;
        Box(t, "Piso_Balcon", -9f, y - 0.25f, -5f, 9f, y, 0f, slabM);
        Box(t, "Baranda_F", -9f, y, -5.05f, 9f, y + 1.1f, -4.95f, metalM);
        Box(t, "Baranda_I", -9.05f, y, -5f, -8.95f, y + 1.1f, 0f, metalM);
        Box(t, "Baranda_D", 8.95f, y, -5f, 9.05f, y + 1.1f, 0f, metalM);
        Box(t, "MesaLarga", -3f, y, -4.6f, 3f, y + 0.9f, -4.0f, woodM);
        Box(t, "AsientoLargo_I", -8.5f, y, -4.2f, -8f, y + 0.45f, -0.8f, chairM);
        Box(t, "AsientoLargo_D", 8f, y, -4.2f, 8.5f, y + 0.45f, -0.8f, chairM);
        Label(t, "BALCON", new Vector3(0, y + 1.8f, -4.95f), 0f, 0.05f, Color.white);
    }

    // ---------------------------------------------------------------- señales de salida (Shader Graph)
    static void Sign(Transform p, Vector3 pos, float yaw, ExitSign.Exit exit, string text)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "Senal_" + exit; g.transform.SetParent(p, false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        g.transform.localScale = new Vector3(1.5f, 0.32f, 0.06f);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        Renderer r = g.GetComponent<Renderer>(); r.sharedMaterial = signMat;
        ExitSign es = g.AddComponent<ExitSign>(); es.exit = exit; es.rend = r;
        Vector3 fwd = g.transform.forward;
        TextMesh a = Label(p, text, pos + fwd * 0.04f, yaw + 180f, 0.045f, Color.white);
        TextMesh c = Label(p, text, pos - fwd * 0.04f, yaw, 0.045f, Color.white);
        es.labels = new[] { a, c };
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(post.GetComponent<Collider>());
        post.name = "Soporte"; post.transform.SetParent(p, false);
        float ph = Mathf.Max(0.1f, (pos.y - Mathf.Floor(pos.y / 4f) * 4f > 0f ? 3.7f - (pos.y - Mathf.Floor(pos.y / 4f) * 4f) - 0.16f : 0.1f));
        float baseY = pos.y + 0.16f;
        post.transform.position = new Vector3(pos.x, baseY + ph / 2f, pos.z); post.transform.localScale = new Vector3(0.04f, ph, 0.04f);
        post.GetComponent<Renderer>().sharedMaterial = metalM;
    }

    static void BuildSigns(Transform b)
    {
        Transform t = Group("Senalizacion", b);
        for (int f = 0; f < 5; f++)
        {
            float y = 4f * f;
            Sign(t, new Vector3(-2.5f, y + 3.0f, 3.5f), 0f, ExitSign.Exit.Main, "< SALIDA");
            Sign(t, new Vector3(0f, y + 3.0f, 21.5f), 0f, ExitSign.Exit.Emergency, "SALIDA EMERGENCIA");
            Sign(t, new Vector3(0f, y + 3.0f, 43f), 0f, ExitSign.Exit.Emergency, "SALIDA EMERGENCIA");
            if (f > 0) Sign(t, new Vector3(-10.75f, y + 2.7f, 47f), -90f, ExitSign.Exit.Emergency, "SALIDA EMERGENCIA");
        }
        Sign(t, new Vector3(0f, 3.1f, 2.5f), 180f, ExitSign.Exit.Main, "SALIDA");
    }
}
