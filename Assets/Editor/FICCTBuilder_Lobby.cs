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
        MakeDoor(fl, name + " P" + f, xWall, dA, dB, y, east, doorM, false);
        if (wallS) WallX(fl, "OfS", z0, 0.2f, Mathf.Min(xWall, xFar), Mathf.Max(xWall, xFar), y, WH, wallM, null);
        if (wallN) WallX(fl, "OfN", z1, 0.2f, Mathf.Min(xWall, xFar), Mathf.Max(xWall, xFar), y, WH, wallM, null);
        if (f > 0) Label(fl, name.ToUpper(), new Vector3(xWall + (east ? -0.15f : 0.15f), y + 2.8f, mid), east ? 90f : -90f, 0.05f, new Color(0.1f, 0.2f, 0.6f));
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
        // Pisos altos: las oficinas van junto a los ascensores (lado este); al oeste solo una, al fondo
        if (f > 0) Office(fl, fur, f, y, nm[0], 6f, 11f, 0f, 5.7f, true, false, true);
        if (f > 0) Office(fl, fur, f, y, nm[3], -6.5f, -11f, 15f, 20f, false, true, false);
        if (f > 0 && f < 4)
        {
            Office(fl, fur, f, y, nm[1], 6f, 11f, 11.6f, 16.2f, true, true, true);
            Office(fl, fur, f, y, nm[2], 4.5f, 11f, 16.2f, 20f, true, false, false);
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
            // Caja (este, frente a la escalera): ventanilla de vidrio con barrotes, mostrador de granito y tele encima
            Cajas(fl, fur, y);
            // Sala de Docentes: a la DERECHA al bajar la escalera (lado frontal-oeste), cuarto cerrado con puerta caoba y cartel azul
            Office(fl, fur, 0, y, nm[3], -6f, -11f, 0.2f, 5.4f, false, true, true);
            DocentesSign(fl, y);
            Box(fur, "SillonDoc", -10.4f, y, 0.3f, -8.4f, y + 0.5f, 1.0f, sofaM);
            KeyRoom(fl, fur, y);
            LobbyProps(fur, y);
            WP(0, "CIS", 8f, y, 1.5f); WP(0, "Cajas", 8f, y, 13.5f); WP(0, "Docentes", -9f, y, 3.2f);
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

    // ---------------------------------------------------------------- escalera principal (en U, dos tramos uno al lado del otro)
    // Cada tramo mide 3,4 m de ancho (SZ0-SZ1 el A, SZ2-SZ3 el B), con 0,8 m de vacío entre ambos.
    // La losa se abre MÁS que los peldaños (margen de 0,3 m) para que la cabeza no roce el canto al caminar cerca de un borde.
    // Cada piso (4 m) se sube con dos tramos de 10 contrahuellas (0,20 m) unidos por un descanso a media altura (2 m):
    //  - Tramo A: nace en el lobby (x=SXE) y sube hacia el oeste, del lado frontal (z entre SZ0 y SZ1).
    //  - Descanso: al fondo (oeste), ocupa todo el ancho.
    //  - Tramo B: vuelve hacia el este por el lado de atrás (z entre SZ2 y SZ3) y llega al piso siguiente en x=SXE.
    // Al bajar, la Sala de Docentes queda a la derecha (lado frontal). La losa de cada piso se abre sobre el descanso y el tramo B.
    const float SXE = -5.5f, SXL1 = -8.2f, SXL0 = -10.6f, SXH = -7.0f, SZ0 = 6.1f, SZ1 = 9.5f, SZ2 = 10.3f, SZ3 = 13.7f, SRise = 0.2f, STread = 0.3f, SSide = 0.25f;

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
        Bar(p, "Pasamanos", a + up, b + up, 0.06f, railM);
        Bar(p, "BarraMedia", a + up * 0.5f, b + up * 0.5f, 0.035f, metalM);
        int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.2f));
        for (int i = 0; i <= n; i++)
        {
            Vector3 c = Vector3.Lerp(a, b, i / (float)n);
            Box(p, "Poste", c.x - 0.025f, c.y, c.z - 0.025f, c.x + 0.025f, c.y + 1.0f, c.z + 0.025f, metalM, false);
        }
        InvisibleWall(p, a + up, b + up, 1.0f);
    }

    /// <summary>Pasamanos de madera (inclinado o recto) con postes metálicos delgados.</summary>
    static void StairRail(Transform p, Vector3 a, Vector3 b)
    {
        Bar(p, "Pasamanos", a, b, 0.09f, railM);
        int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 0.9f));
        for (int i = 0; i <= n; i++)
        {
            Vector3 c = Vector3.Lerp(a, b, i / (float)n);
            Box(p, "Poste", c.x - 0.02f, c.y - 0.9f, c.z - 0.02f, c.x + 0.02f, c.y, c.z + 0.02f, metalM, false);
        }
        InvisibleWall(p, a, b, 0.95f);
    }

    static void BuildStairs(Transform b)
    {
        Transform t = Group("Escalera_Principal", b);
        Material[] solidTop = { wallM, graniteM, graniteM, wallM, wallM, wallM };   // +x,-x,+y,-y,+z,-z
        Material[] thinFaces = { graniteM, graniteM, graniteM, wallM, graniteM, graniteM };
        for (int f = 0; f < 4; f++)
        {
            float yb = 4f * f; Transform tr = Group("Tramo_" + f, t); bool ground = f == 0;
            float zA = SZ0 - SSide / 2f, zB = SZ3 + SSide / 2f, zAi = SZ1 + SSide / 2f, zBi = SZ2 - SSide / 2f;
            // tramo A: sube hacia el oeste
            for (int i = 1; i <= 9; i++)
            {
                float xa = SXE - STread * (i - 1), xb = SXE - STread * i, yt = yb + SRise * i;
                bool thin = !ground && i >= 6;   // bajo el hueco de la losa de arriba: peldaño delgado
                if (thin) MeshBox(tr, "EscalonA", xb, yt - 0.3f, SZ0, xa, yt, SZ1, thinFaces);
                else Box(tr, "EscalonA", xb, yb, SZ0, xa, yt, SZ1, graniteM);
                Box(tr, "ZancaA_Ext", xb, thin ? yt - 0.45f : yb, SZ0 - SSide, xa, yt, SZ0, wallM);
                Box(tr, "ZancaA_Int", xb, thin ? yt - 0.45f : yb, SZ1, xa, yt, SZ1 + SSide, wallM);
            }
            // descanso
            float ly = yb + 2f;
            if (ground) MeshBox(tr, "Descanso", SXL0, yb, SZ0, SXL1, ly, SZ3, solidTop);
            else MeshBox(tr, "Descanso", SXL0, ly - 0.3f, SZ0, SXL1, ly, SZ3, thinFaces);
            Box(tr, "Zanca_Descanso_O", SXL0 - SSide, yb, SZ0 - SSide, SXL0, ly, SZ3 + SSide, wallM);
            Box(tr, "Zanca_Descanso_S", SXL0, yb, SZ0 - SSide, SXL1, ly, SZ0, wallM);
            Box(tr, "Zanca_Descanso_N", SXL0, yb, SZ3, SXL1, ly, SZ3 + SSide, wallM);
            // tramo B: vuelve hacia el este por el lado de atrás
            for (int j = 1; j <= 9; j++)
            {
                float xa = SXL1 + STread * (j - 1), xb = SXL1 + STread * j, yt = ly + SRise * j;
                if (ground) MeshBox(tr, "EscalonB", xa, yb, SZ2 - SSide, xb, yt, SZ3, solidTop);
                else
                {
                    MeshBox(tr, "EscalonB", xa, yt - 0.3f, SZ2, xb, yt, SZ3, thinFaces);
                    Box(tr, "ZancaB_Int", xa, yt - 0.45f, SZ2 - SSide, xb, yt, SZ2, wallM);
                }
                Box(tr, "ZancaB_Ext", xa, ground ? yb : yt - 0.45f, SZ3, xb, yt, SZ3 + SSide, wallM);
            }
            // pasamanos de madera: A por fuera, descanso, B por fuera, y uno interior por tramo (zigzag como en la facultad)
            StairRail(tr, new Vector3(SXE, yb + 0.9f, zA), new Vector3(SXE - 3f, yb + 2.9f, zA));
            StairRail(tr, new Vector3(SXE - 3f, yb + 2.9f, zA), new Vector3(SXL0 - SSide / 2f, yb + 2.9f, zA));
            StairRail(tr, new Vector3(SXL0 - SSide / 2f, yb + 2.9f, zA), new Vector3(SXL0 - SSide / 2f, yb + 2.9f, zB));
            StairRail(tr, new Vector3(SXL0 - SSide / 2f, yb + 2.9f, zB), new Vector3(SXE - 3f, yb + 2.9f, zB));
            StairRail(tr, new Vector3(SXE - 3f, yb + 2.9f, zB), new Vector3(SXE, yb + 4.9f, zB));
            StairRail(tr, new Vector3(SXE, yb + 0.9f, zAi), new Vector3(SXE - 3f, yb + 2.9f, zAi));
            StairRail(tr, new Vector3(SXE - 3f, yb + 2.9f, zBi), new Vector3(SXE, yb + 4.9f, zBi));
            // franja de granito en el borde de llegada del piso siguiente y puerta marrón bajo la escalera (planta baja)
            Box(tr, "BordeGranito", SXE, yb + 4f, SZ2, SXE + 0.3f, yb + 4.012f, SZ3, graniteM, false);
            if (ground) Box(tr, "PuertaBajoEscalera", SXE - 0.02f, 0f, 11.3f, SXE + 0.03f, 2.0f, 12.7f, doorM, false);
        }
        // piso 4: el hueco queda abierto (llega el último tramo): baranda por los lados, justo fuera del borde
        Transform tr4 = Group("Baranda_Hueco_P4", t); float yu = 16f; const float e = 0.05f;
        float hx0 = SXL0 - 0.3f - e, hz0 = SZ0 - 0.3f - e, hz1 = SZ1 + SSide - e, hz2 = SZ3 + 0.3f + e;
        RailRun(tr4, new Vector3(SXE, yu, hz2), new Vector3(hx0, yu, hz2));
        RailRun(tr4, new Vector3(hx0, yu, hz2), new Vector3(hx0, yu, hz0));
        RailRun(tr4, new Vector3(hx0, yu, hz0), new Vector3(SXH + e, yu, hz0));
        RailRun(tr4, new Vector3(SXH + e, yu, hz0), new Vector3(SXH + e, yu, hz1));
        RailRun(tr4, new Vector3(SXH + e, yu, hz1), new Vector3(SXE, yu, hz1));
    }

    // ---------------------------------------------------------------- cuarto de llaves (planta baja, lado oeste)
    // Cuarto cerrado: ventanilla con mostrador y puerta hacia el lobby (cara este).
    static void KeyRoom(Transform fl, Transform fur, float y)
    {
        const float xW = -11.0f, xE = -5.2f, zS = 14.6f, zN = 18.2f;
        WallZ(fl, "Llaves_Este", xE, 0.2f, zS, zN, y, WH, wallM, new List<Gap> { new Gap(15.1f, 16.7f, 1.0f, 2.3f, false), new Gap(17.0f, 17.9f, 0f, 2.2f, false) });
        MakeDoor(fl, "Llaves", xE, 17.0f, 17.9f, y, false, woodM, false);
        WallZ(fl, "Llaves_Oeste", xW, 0.2f, zS, zN, y, WH, wallM, null);
        WallX(fl, "Llaves_Sur", zS, 0.2f, xW, xE, y, WH, wallM, null);
        WallX(fl, "Llaves_Norte", zN, 0.2f, xW, xE, y, WH, wallM, null);
        Panel(fl, -8.4f, y + WH, 16.4f);
        PLight(fl, new Vector3(-8.4f, y + 3.2f, 16.4f), 8f, 4f, new Color(1f, 0.97f, 0.9f), false);
        Label(fl, "LLAVES DE AULAS", new Vector3(xE + 0.17f, y + 2.7f, 16.4f), -90f, 0.05f, new Color(0.1f, 0.2f, 0.6f));
        Box(fur, "MostradorLlaves", xE + 0.1f, y, 15.0f, xE + 0.7f, y + 1.0f, 16.8f, woodM);
        Box(fur, "TableroLlaves", xW + 0.1f, y + 0.9f, 14.8f, xW + 0.17f, y + 2.0f, 17.9f, darkM, false);
        for (int r = 0; r < 4; r++) for (int i = 0; i < 14; i++)
                Box(fur, "Llave", xW + 0.17f, y + 1.1f + 0.22f * r, 14.9f + 0.21f * i, xW + 0.22f, y + 1.18f + 0.22f * r, 14.96f + 0.21f * i, yellowM, false);
        Box(fur, "EscritorioLlaves", -9.6f, y, 15.2f, -8.4f, y + 0.75f, 17.2f, woodM);
        Box(fur, "SillaLlaves", -7.8f, y + 0.4f, 16.0f, -7.3f, y + 0.45f, 16.5f, chairM, false);
        Box(fur, "CajaLlaves", -9.3f, y + 0.75f, 15.8f, -8.7f, y + 0.9f, 16.4f, darkM, false);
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
        WoodRail(t, new Vector3(-9f, y, -5f), new Vector3(9f, y, -5f));
        WoodRail(t, new Vector3(-9f, y, -5f), new Vector3(-9f, y, 0f));
        WoodRail(t, new Vector3(9f, y, -5f), new Vector3(9f, y, 0f));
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
