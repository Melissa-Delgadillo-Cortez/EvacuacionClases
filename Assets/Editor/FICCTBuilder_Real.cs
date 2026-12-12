using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rediseño según las fotos reales de la facultad: entrada con dos pilares gris oscuro y camino de baldosa verde,
/// escalera de granito con pasamanos de madera, ascensores crema sobre pared gris, ventanilla de Caja,
/// Sala de Docentes, bancas, lámparas tipo domo, basureros y baranda de madera del balcón.
/// </summary>
public static partial class FICCTBuilder
{
    static Material graniteM, pilarM, greenTileM, brickM, doorM, railM, elevM, signBlueM, corkBigM;

    static void MakeRealMaterials()
    {
        graniteM = TexMat("Granito", T.granite, null, 1.2f, Color.white, 0.35f, true);
        pilarM = TexMat("Pilar_Gris", T.pilar, T.concreteN, 2f, Color.white, 0.05f);
        greenTileM = TexMat("Baldosa_Verde", T.greenTile, null, 1f, Color.white, 0.1f);
        brickM = TexMat("Ladrillo", T.brick, null, 1f, Color.white, 0.05f);
        doorM = TexMat("Puerta_Caoba", T.wood, T.woodN, 1f, new Color(1f, 0.55f, 0.45f), 0.35f, true);
        railM = TexMat("Pasamanos_Madera", T.wood, T.woodN, 0.6f, new Color(1f, 0.5f, 0.42f), 0.4f, true);
        elevM = Mat("Ascensor_Crema", new Color(0.88f, 0.80f, 0.52f), 0.35f);
        signBlueM = Mat("Cartel_Azul", new Color(0.12f, 0.35f, 0.65f), 0.3f);
        corkBigM = Mat("Tablero_Carton", new Color(0.72f, 0.56f, 0.34f), 0.05f);
    }

    /// <summary>Banca larga: asiento gris y patas de metal (como las del pórtico de entrada).</summary>
    static void Bench(Transform p, float x0, float x1, float z, float y)
    {
        const float d = 0.45f;
        Box(p, "BancaAsiento", x0, y + 0.42f, z - d / 2f, x1, y + 0.47f, z + d / 2f, concreteM);
        foreach (float x in new[] { x0 + 0.2f, x1 - 0.2f })
            Box(p, "BancaPata", x - 0.03f, y, z - d / 2f + 0.04f, x + 0.03f, y + 0.42f, z + d / 2f - 0.04f, metalM, false);
    }

    /// <summary>Baranda con pasamanos de madera, tres barras de acero y postes (balcón sobre la entrada).</summary>
    static void WoodRail(Transform p, Vector3 a, Vector3 b)
    {
        Vector3 up = Vector3.up;
        Bar(p, "PasamanosMadera", a + up * 1.05f, b + up * 1.05f, 0.1f, railM);
        foreach (float h in new[] { 0.3f, 0.55f, 0.8f }) Bar(p, "BarraAcero", a + up * h, b + up * h, 0.03f, metalM);
        int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1.5f));
        for (int i = 0; i <= n; i++)
        {
            Vector3 c = Vector3.Lerp(a, b, i / (float)n);
            Box(p, "PosteBaranda", c.x - 0.03f, c.y, c.z - 0.03f, c.x + 0.03f, c.y + 1.05f, c.z + 0.03f, metalM, false);
        }
        InvisibleWall(p, a + up, b + up, 1f);
    }

    /// <summary>Lámpara tipo domo colgada del techo (apagada con la emergencia, como los paneles).</summary>
    static void DomeLamp(Transform p, float x, float yCeil, float z)
    {
        Material shell = Mat("LamparaDomoCasco", new Color(0.35f, 0.35f, 0.37f), 0.35f);
        Box(p, "DomoSoporte", x - 0.02f, yCeil - 0.12f, z - 0.02f, x + 0.02f, yCeil, z + 0.02f, shell, false);
        Cyl(p, "Domo", new Vector3(x, yCeil - 0.34f, z), 0.2f, 0.22f, shell, false);
        GameObject bulb = Cyl(p, "DomoFoco", new Vector3(x, yCeil - 0.37f, z), 0.12f, 0.04f, panelOn, false);
        panels.Add(bulb.GetComponent<Renderer>());
    }

    /// <summary>Entrada principal: pilares gris oscuro, camino verde con borde de ladrillo, bancas y lámparas.</summary>
    static void BuildRealEntrance(Transform b)
    {
        Transform t = Group("Entrada_Real", b);
        Transform fur = Group("Mobiliario_Entrada", t); SetNotWalkable(fur);
        Material poster = Mat("AfichePilar", new Color(0.10f, 0.18f, 0.38f), 0.3f), posterB = Mat("AfichePilarB", new Color(0.95f, 0.5f, 0.15f), 0.3f);
        Material lampW = Mat("AplicablePilar", new Color(0.9f, 0.9f, 0.88f), 0.3f);
        foreach (int s in new[] { -1, 1 })
        {
            float xa = s * 2.8f, xb = s * 4.2f, x0 = Mathf.Min(xa, xb), x1 = Mathf.Max(xa, xb);
            Box(t, "Pilar_Entrada", x0, 0f, -1.4f, x1, 8f, 0f, pilarM);
            // apliques de pared en la cara que mira a la entrada
            Box(t, "AplicablePilar", Mathf.Min(xa, xa - s * 0.08f), 2.6f, -0.85f, Mathf.Max(xa, xa - s * 0.08f), 3.1f, -0.65f, lampW, false);
        }
        // afiche pegado en el pilar izquierdo (cara frontal)
        Box(t, "AfichePilar", -3.95f, 1.3f, -1.42f, -3.05f, 2.3f, -1.4f, poster, false);
        Box(t, "AfichePilarB", -3.7f, 1.55f, -1.43f, -3.3f, 1.95f, -1.42f, posterB, false);

        // camino verde con bordes de ladrillo hasta la vereda
        Box(t, "CaminoVerde", -2.6f, 0f, -6f, 2.6f, 0.02f, 0.3f, greenTileM, false);
        Box(t, "BordeLadrillo_O", -3.9f, 0f, -6f, -2.6f, 0.02f, 0.3f, brickM, false);
        Box(t, "BordeLadrillo_E", 2.6f, 0f, -6f, 3.9f, 0.02f, 0.3f, brickM, false);

        // bancas bajo el pórtico (a ambos lados de la entrada)
        // piso del pórtico bajo el balcón (baldosa gris) y bancas sobre él
        Box(t, "PisoPortico_O", -9f, -0.3f, -5f, -3.9f, 0.02f, -0.3f, floorM);
        Box(t, "PisoPortico_E", 3.9f, -0.3f, -5f, 9f, 0.02f, -0.3f, floorM);
        Bench(fur, -8.8f, -4.8f, -3.6f, 0.02f); Bench(fur, 4.8f, 8.8f, -3.6f, 0.02f);
        Bench(fur, 5.2f, 8.6f, -2.2f, 4f); Bench(fur, -8.6f, -5.2f, -2.2f, 4f);   // en el balcón

        // lámparas domo bajo el techo del pórtico y bajo el balcón
        foreach (float x in new[] { -6.5f, 0f, 6.5f }) { DomeLamp(t, x, 3.7f, 2.2f); DomeLamp(t, x, 3.75f, -2.6f); }
    }

    static void DocentesSign(Transform fl, float y)
    {
        // cartel azul sobre la puerta de la Sala de Docentes (cara que mira al lobby)
        const float xWall = -6f; float mid = 2.8f;
        Box(fl, "CartelDocentes", xWall + 0.1f, y + 2.25f, mid - 0.6f, xWall + 0.16f, y + 2.95f, mid + 0.6f, signBlueM, false);
        Label(fl, "SALA DE\nDOCENTES", new Vector3(xWall + 0.175f, y + 2.6f, mid), -90f, 0.05f, Color.white);
    }

    /// <summary>Caja (matrículas): ventanilla de vidrio con barrotes, mostrador de granito, TV y tablero.</summary>
    static void Cajas(Transform fl, Transform fur, float y)
    {
        const float xW = 6f, xFar = 11f, z0 = 11.6f, z1 = 16.2f;
        List<Gap> g = new List<Gap> { new Gap(11.9f, 14.1f, 1.0f, 2.3f, true), new Gap(15.3f, 16.1f, 0f, 2.1f, false) };
        WallZ(fl, "Cajas", xW, 0.2f, z0, z1, y, WH, wallM, g);
        MakeDoor(fl, "Cajas P0", xW, 15.3f, 16.1f, y, true, doorM, false);
        WallX(fl, "CajasS", z0, 0.2f, xW, xFar, y, WH, wallM, null);
        WallX(fl, "CajasN", z1, 0.2f, xW, xFar, y, WH, wallM, null);
        WallZ(fl, "CajasE", xFar - 0.1f, 0.2f, z0, z1, y, WH, wallM, null);
        // barrotes horizontales delante del vidrio
        foreach (float h in new[] { 1.25f, 1.55f, 1.85f, 2.15f }) Box(fl, "Barrote", 5.84f, y + h, 11.9f, 5.9f, y + h + 0.03f, 14.1f, metalM, false);
        foreach (float z in new[] { 12.65f, 13.4f }) Box(fl, "BarroteV", 5.84f, y + 1.0f, z, 5.9f, y + 2.3f, z + 0.03f, metalM, false);
        // mostrador de granito
        Box(fur, "MostradorCajas", 5.55f, y + 0.97f, 11.85f, 5.9f, y + 1.02f, 14.15f, graniteM);
        Box(fur, "MostradorBase", 5.8f, y, 11.9f, 5.9f, y + 0.97f, 14.1f, wallM, false);
        // cartel, tele y tablero marrón
        Box(fl, "CartelCaja", 5.8f, y + 2.36f, 12.2f, 5.9f, y + 2.62f, 13.8f, whiteM, false);
        Label(fl, "CAJA   CUP/PSA I-2027", new Vector3(5.78f, y + 2.49f, 13.0f), 90f, 0.035f, new Color(0.1f, 0.2f, 0.6f));
        Box(fur, "TV_Info", 5.8f, y + 2.7f, 12.2f, 5.9f, y + 3.45f, 13.8f, tvM, false);
        Label(fl, "FICCT INFORMA", new Vector3(5.78f, y + 3.07f, 13.0f), 90f, 0.04f, Color.white);
        Box(fl, "TableroCajas", 5.84f, y + 0.95f, 14.2f, 5.9f, y + 2.4f, 15.2f, corkBigM, false);
        // interior: escritorio, computadora, silla y luz
        Box(fur, "EscritorioCaja", 9.8f, y, 12.2f, 10.8f, y + 0.75f, 15.6f, woodM);
        Box(fur, "Monitor_Caja", 10.2f, y + 0.95f, 13.6f, 10.6f, y + 1.25f, 14.2f, blackM, false);
        Box(fur, "SillaCaja", 8.9f, y + 0.4f, 13.7f, 9.4f, y + 0.45f, 14.2f, chairM, false);
        PLight(fl, new Vector3(8.5f, y + 3.2f, 13.9f), 8f, 3.5f, new Color(1f, 0.97f, 0.9f), false); Panel(fl, 8.5f, y + WH, 13.9f);
        Label(fl, "CAJAS (MATRÍCULAS)", new Vector3(6.0f, y + 3.3f, 15.7f), 90f, 0.04f, new Color(0.1f, 0.2f, 0.6f));
    }

    /// <summary>Mesa de madera y basureros (azul y naranja) del lobby de planta baja.</summary>
    static void LobbyProps(Transform fur, float y)
    {
        Box(fur, "MesaLobby", 4.3f, y + 0.74f, 14.3f, 4.95f, y + 0.78f, 15.4f, woodM);
        foreach (float x in new[] { 4.34f, 4.88f }) foreach (float z in new[] { 14.34f, 15.34f }) Box(fur, "MesaLobbyPata", x - 0.025f, y, z - 0.025f, x + 0.025f, y + 0.74f, z + 0.025f, woodM, false);
        Material blue = Mat("BasureroAzul", new Color(0.10f, 0.35f, 0.80f), 0.4f), orange = Mat("BasureroNaranja", new Color(0.90f, 0.35f, 0.10f), 0.4f);
        Cyl(fur, "BasureroAzul", new Vector3(7.6f, y, 11.1f), 0.2f, 0.65f, blue, false);
        Cyl(fur, "BasureroNaranja", new Vector3(2.4f, y, 3.2f), 0.2f, 0.65f, orange, false);
    }
}
