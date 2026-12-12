using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

public static partial class FICCTBuilder
{
    static string[] OfficeNames(int f)
    {
        switch (f)
        {
            case 0: return new[] { "Centro Interno de Sistemas", "Cajas (matrículas)", "Archivo", "Sala de Docentes" };
            case 1: return new[] { "Oficina Administrativa", "Oficina Administrativa", "CPD", "Oficina Administrativa" };
            case 2: return new[] { "Dirección Ing. Sistemas", "Dirección Informática", "Dirección Ing. Redes", "Oficina Administrativa" };
            case 3: return new[] { "Decanato", "Vicedecanato", "Secretaría", "Sala de Reuniones" };
            default: return new[] { "Lab. de Soporte", "", "", "Sala de Servidores" };
        }
    }

    static void WP(int f, string n, float x, float y, float z)
    {
        GameObject g = new GameObject("WP_" + n); g.transform.position = new Vector3(x, y + 0.05f, z);
        floorPts[f].Add(g.transform);
    }

    static void BuildSlabs(Transform b)
    {
        for (int f = 0; f <= 5; f++)
        {
            float y = 4f * f; Transform t = Group("Losa_" + f, b);
            if (f == 0) { SlabBox(t, "Losa", -11.3f, y - 0.3f, -0.3f, 11.3f, y, 54.3f, floorM); continue; }
            if (f == 5) { SlabBox(t, "Losa", -11.3f, y - 0.3f, -0.3f, 11.3f, y, 54.3f, concreteM); continue; }
            // abertura de la escalera en U, más grande que los peldaños (margen 0,3 m): sobre el descanso y el tramo A alto (hasta SXH)
            // y sobre el tramo B y el vacío entre tramos (hasta SXE)
            float hx0 = SXL0 - 0.3f, hz0 = SZ0 - 0.3f, hz1 = SZ1 + SSide, hz2 = SZ3 + 0.3f;
            SlabBox(t, "Losa_a", -11.3f, y - 0.3f, -0.3f, 11.3f, y, hz0, floorM);
            SlabBox(t, "Losa_b1_O", -11.3f, y - 0.3f, hz0, hx0, y, hz1, floorM);
            SlabBox(t, "Losa_b1_E", SXH, y - 0.3f, hz0, 11.3f, y, hz1, floorM);
            SlabBox(t, "Losa_b2_O", -11.3f, y - 0.3f, hz1, hx0, y, hz2, floorM);
            SlabBox(t, "Losa_b2_E", SXE, y - 0.3f, hz1, 11.3f, y, hz2, floorM);
            SlabBox(t, "Losa_c", -11.3f, y - 0.3f, hz2, 11.3f, y, 54.3f, floorM);
        }
        // parapeto de la azotea
        Transform r = Group("Azotea", b);
        Box(r, "P1", -11.3f, 20f, -0.3f, 11.3f, 21f, 0f, extM); Box(r, "P2", -11.3f, 20f, 54f, 11.3f, 21f, 54.3f, extM);
        Box(r, "P3", -11.3f, 20f, 0f, -11f, 21f, 54f, extM); Box(r, "P4", 11f, 20f, 0f, 11.3f, 21f, 54f, extM);
    }

    /// <summary>Planta baja abierta a la calle: solo columnas en el perímetro (sin muros) para que se vea el techo apoyado.</summary>
    static void OpenGroundFloor(Transform fl, float y)
    {
        foreach (int s in new[] { -1, 1 })
            foreach (float z in new[] { 1f, 20f, 28f, 36f, 44f, 53f })
                Cyl(fl, "ColumnaPerimetro", new Vector3(s * 10.9f, y, z), 0.28f, WH, concreteM);
        foreach (float x in new[] { -10.9f, 10.9f }) Cyl(fl, "ColumnaFrente", new Vector3(x, y, 0.3f), 0.28f, WH, concreteM);
        // bancas largas del lobby, mirando a la calle
        Transform bf = Group("Bancas", fl); SetNotWalkable(bf);
        Bench(bf, 4.6f, 9.0f, 18.25f, y);
    }

    static void BuildFloor(Transform b, int f)
    {
        float y = 4f * f;
        Transform fl = Group("Piso_" + f, b); Transform fur = Group("Mobiliario_" + f, fl); SetNotWalkable(fur);
        floorPts[f] = new List<Transform>();
        // La planta baja es un hall abierto a la calle: sin paredes exteriores, sin paredes de pasillo y sin baños.
        if (f == 0) OpenGroundFloor(fl, y);
        else { ExteriorWalls(fl, f, y); CorridorWalls(fl, f, y); }
        if (f >= 1) Rooms(fl, fur, f, y); else Hall(fl, fur, y);
        Lobby(fl, fur, f, y);
        Rest(fl, fur, f, y);
        Details(fl, fur, f, y);
        if (f > 0) Baths(fl, fur, f, y);
        Elevators(fl, f, y);
        // pasillo / lobby: luces y puntos de ruta
        for (int i = 0; i < 3; i++) { float z = 24f + 8f * i; if (i == 1) PLight(fl, new Vector3(0, y + 3.2f, z), 16f, 5f, new Color(1f, 0.97f, 0.9f), false); Panel(fl, 0, y + WH, z, true); WP(f, "Pasillo" + i, 0f, y, z); }
        PLight(fl, new Vector3(0, y + 3.2f, 10f), 16f, 5f, new Color(1f, 0.97f, 0.9f), false); Panel(fl, 0, y + WH, 6f); Panel(fl, 0, y + WH, 14f);
        WP(f, "Lobby1", 0f, y, 11f); WP(f, "Lobby2", 2f, y, 4f); WP(f, "Lobby3", -2f, y, 16f);
        // emergencia
        foreach (float z in new[] { 17f, 47f })
        {
            PLight(fl, new Vector3(0, y + 3.3f, z), 9f, 3f, new Color(1f, 0.3f, 0.2f), true);
            Box(fl, "LamparaEmerg", -0.15f, y + 3.5f, z - 0.1f, 0.15f, y + 3.65f, z + 0.1f, lampM, false);
        }
        // pulsador de alarma (pared del pasillo; en planta baja va en un pilar)
        if (f == 0) Box(fl, "PilarPulsador", -2.4f, y, 20.8f, -2.0f, y + WH, 21.8f, concreteM);
        GameObject plate = Box(fl, "Pulsador", -2.0f, y + 1.2f, 21.2f, -1.9f, y + 1.45f, 21.45f, redM, true, false);
        plate.AddComponent<AlarmButton>();
        Label(fl, "ALARMA", new Vector3(-1.88f, y + 1.65f, 21.32f), -90f, 0.04f, Color.red);
        // extintor
        Transform ex = Group("Extintor_P" + f, fl);
        Cyl(ex, "Cuerpo", new Vector3(3.3f, y, 19.5f), 0.12f, 0.5f, redM);
        Cyl(ex, "Cuello", new Vector3(3.3f, y + 0.5f, 19.5f), 0.04f, 0.15f, blackM, false);
        BoxCollider bc = ex.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(3.3f, y + 0.35f, 19.5f); bc.size = new Vector3(0.4f, 0.8f, 0.4f);
        ex.gameObject.AddComponent<ExtinguisherPickup>();
        Label(fl, "EXTINTOR", new Vector3(3.3f, y + 1.1f, 19.8f), 180f, 0.04f, Color.red);
    }

    static void ExteriorWalls(Transform fl, int f, float y)
    {
        List<Gap> w = new List<Gap>(), e = new List<Gap>();
        float sill = f == 4 ? 0.9f : 1.1f, top = f == 4 ? 3.0f : 2.7f;
        if (f >= 1)
            foreach (float zc in new[] { 24f, 32f, 40f })
            {
                w.Add(new Gap(zc - 3.4f, zc + 3.4f, sill, top, true)); e.Add(new Gap(zc - 3.4f, zc + 3.4f, sill, top, true));
            }
        else { w.Add(new Gap(21f, 43f, 1.1f, 3.0f, false)); e.Add(new Gap(21f, 43f, 1.1f, 3.0f, false)); }
        if (f == 0) w.Add(new Gap(5.5f, 8f, 1.3f, 2.6f, true)); else w.Add(new Gap(3f, 8f, 1.0f, 3.4f, true));
        w.Add(new Gap(10f, 14f, 1.1f, 2.7f, true)); w.Add(new Gap(16f, 19f, 1.1f, 2.7f, true));
        w.Add(new Gap(46.2f, 47.8f, 0f, 2.3f, false));
        e.Add(new Gap(1.5f, 4.5f, 1.1f, 2.7f, true)); e.Add(new Gap(12f, 15.5f, 1.1f, 2.7f, true)); e.Add(new Gap(17f, 19.5f, 1.1f, 2.7f, true));
        // interior pintado de blanco, exterior crema (innerSign = lado del edificio)
        WallZ(fl, "Muro_O", -11.15f, 0.3f, -0.3f, 54.3f, y, WH, wallM, w, extM, 1);
        WallZ(fl, "Muro_E", 11.15f, 0.3f, -0.3f, 54.3f, y, WH, wallM, e, extM, -1);
        List<Gap> fg = new List<Gap>();
        if (f == 0) { fg.Add(new Gap(-3f, 3f, 0f, WH, false)); }
        else if (f == 1) { fg.Add(new Gap(-3f, -0.8f, 0f, 2.6f, true)); fg.Add(new Gap(-0.8f, 0.8f, 0f, 2.6f, false)); fg.Add(new Gap(0.8f, 3f, 0f, 2.6f, true)); }
        else fg.Add(new Gap(-3f, 3f, 1.0f, 3.0f, true));
        fg.Add(new Gap(-9.5f, -4.5f, 1.0f, 3.0f, true)); fg.Add(new Gap(4.5f, 9.5f, 1.0f, 3.0f, true));
        WallX(fl, "Muro_Frente", -0.15f, 0.3f, -11.3f, 11.3f, y, WH, wallM, fg, extM, 1);
        List<Gap> rg = new List<Gap> { new Gap(-1.5f, 1.5f, 1.0f, 2.8f, true) };
        WallX(fl, "Muro_Fondo", 54.15f, 0.3f, -11.3f, 11.3f, y, WH, wallM, rg, extM, -1);
    }

    static void CorridorWalls(Transform fl, int f, float y)
    {
        float zs = f == 0 ? 50f : 20f;
        foreach (int s in new[] { -1, 1 })
        {
            List<Gap> g = new List<Gap>();
            if (f >= 1) foreach (float zc in new[] { 24f, 32f, 40f }) g.Add(new Gap(zc - 0.8f, zc + 0.8f, 0f, 2.2f, false));
            g.Add(new Gap(51.4f, 53.0f, 0f, 2.2f, false));
            if (f >= 1 && f < 4) g.Add(new Gap(44f, 50f, 0f, WH, false));
            if (f == 4 && s < 0) g.Add(new Gap(45.5f, 48.5f, 0f, 2.4f, false));
            WallZ(fl, "Pasillo", s * 2.1f, 0.2f, zs, 54f, y, WH, wallM, g);
        }
        // paredes que separan el descanso de los baños
        WallX(fl, "Div_50", 50f, 0.2f, -11f, -2.2f, y, WH, wallM, null);
        WallX(fl, "Div_50", 50f, 0.2f, 2.2f, 11f, y, WH, wallM, null);
        if (f >= 1)
        {
            foreach (float z in RoomZ) { WallX(fl, "Div_" + z, z, 0.2f, -11f, -2.2f, y, WH, wallM, null); WallX(fl, "Div_" + z, z, 0.2f, 2.2f, 11f, y, WH, wallM, null); }
            foreach (float z in new[] { 28f, 36f }) { }
        }
        if (f == 4)
        {
            WallX(fl, "Hall_N", 45.5f, 0.2f, -11f, -2.2f, y, WH, wallM, null);
            WallX(fl, "Hall_S", 48.5f, 0.2f, -11f, -2.2f, y, WH, wallM, null);
        }
    }

    static void Rooms(Transform fl, Transform fur, int f, float y)
    {
        for (int n = 1; n <= 6; n++)
        {
            int s = (n % 2 == 1) ? 1 : -1; int idx = (n - 1) / 2; float z0 = RoomZ[idx], zc = z0 + 4f;
            string name = (f == 4 ? "Laboratorio " : "Aula ") + f + n;
            MakeDoor(fl, name, s * 2.1f, zc - 0.8f, zc + 0.8f, y, s > 0, woodM, f == 2 && n == 3);
            Label(fl, name.ToUpper(), new Vector3(s * 1.93f, y + 2.55f, zc), s > 0 ? 90f : -90f, 0.06f, new Color(0.1f, 0.2f, 0.6f));
            Panel(fl, s * 5f, y + WH, zc - 2f); Panel(fl, s * 8.5f, y + WH, zc + 2f);
            WP(f, name, s * 9.5f, y, z0 + 1.0f);
            if (f == 4) Lab(fur, y, s, z0); else Classroom(fur, y, s, z0);
        }
    }

    static void Classroom(Transform fur, float y, int s, float z0)
    {
        Box(fur, "Pizarra", Mathf.Min(s * 4.4f, s * 8.8f), y + 1f, z0 + 0.1f, Mathf.Max(s * 4.4f, s * 8.8f), y + 2.2f, z0 + 0.14f, boardM, false);
        Box(fur, "Proyector", s * 6.6f - 0.25f, y + 3.2f, z0 + 3.4f, s * 6.6f + 0.25f, y + 3.4f, z0 + 3.75f, darkM, false);
        Transform tbD = MakeTable(fur, "EscritorioDocente", 30f, 6f);
        Box(tbD, "Escritorio", Mathf.Min(s * 5.2f, s * 6.8f), y, z0 + 0.7f, Mathf.Max(s * 5.2f, s * 6.8f), y + 0.75f, z0 + 1.3f, woodM, true, false);
        // computadora del docente: monitor y CPU (que el jugador puede tomar y lanzar) sobre su escritorio
        MakeCpu(fur, "Torre", s * 6.4f - 0.085f, y + 0.75f, z0 + 0.8f, s * 6.4f + 0.085f, y + 1.15f, z0 + 1.2f);
        MakeMonitor(fur, s * 5.7f, z0 + 0.9f, y + 0.75f, 0.07f);
        Fan(fur, s * 6.6f, y + WH, z0 + 2.2f); Fan(fur, s * 6.6f, y + WH, z0 + 5.8f);
        foreach (float rz in new[] { z0 + 2.4f, z0 + 4.3f, z0 + 6.2f })
            for (int i = 0; i < 6; i++)
            {
                float x = s * (3.6f + 1.2f * i);
                Transform tb = MakeTable(fur, "Mesa", 18f, 5f);
                Box(tb, "BordeMesa", x - 0.46f, y + 0.70f, rz - 0.31f, x + 0.46f, y + 0.735f, rz + 0.26f, edgeM, false, false);
                Box(tb, "MesaTapa", x - 0.45f, y + 0.735f, rz - 0.3f, x + 0.45f, y + 0.775f, rz + 0.25f, deskM, true, false);
                Box(tb, "MesaPata", x - 0.4f, y, rz - 0.02f, x + 0.4f, y + 0.72f, rz + 0.04f, metalM, false, false);
                Box(fur, "Asiento", x - 0.2f, y + 0.42f, rz + 0.35f, x + 0.2f, y + 0.46f, rz + 0.75f, chairM, false);
                Box(fur, "Respaldo", x - 0.2f, y + 0.46f, rz + 0.72f, x + 0.2f, y + 0.9f, rz + 0.76f, chairM, false);
            }
    }

    static void Lab(Transform fur, float y, int s, float z0)
    {
        Box(fur, "Pizarra", Mathf.Min(s * 4.4f, s * 8.8f), y + 1f, z0 + 0.1f, Mathf.Max(s * 4.4f, s * 8.8f), y + 2.2f, z0 + 0.14f, boardM, false);
        Box(fur, "Cortina", Mathf.Min(s * 10.55f, s * 10.85f), y + 0.3f, z0 + 0.8f, Mathf.Max(s * 10.55f, s * 10.85f), y + 3.5f, z0 + 7.2f, curtainM, false);
        Fan(fur, s * 6.6f, y + WH, z0 + 2.0f); Fan(fur, s * 6.6f, y + WH, z0 + 6.0f);
        foreach (float rz in new[] { z0 + 2.4f, z0 + 4.3f, z0 + 6.2f })
        {
            Transform tl = MakeTable(fur, "MesaLarga", 40f, 6f);
            Box(tl, "BordeMesaLarga", Mathf.Min(s * 3.15f, s * 10.25f), y + 0.65f, rz - 0.36f, Mathf.Max(s * 3.15f, s * 10.25f), y + 0.7f, rz + 0.36f, edgeM, false, false);
            Box(tl, "MesaLarga", Mathf.Min(s * 3.2f, s * 10.2f), y + 0.7f, rz - 0.35f, Mathf.Max(s * 3.2f, s * 10.2f), y + 0.77f, rz + 0.35f, deskM, true, false);
            Box(tl, "MesaPata", Mathf.Min(s * 3.3f, s * 10.1f), y, rz - 0.03f, Mathf.Max(s * 3.3f, s * 10.1f), y + 0.7f, rz + 0.03f, metalM, false, false);
            for (int i = 0; i < 6; i++)
            {
                float x = s * (3.8f + 1.1f * i);
                MakeMonitor(fur, x, rz - 0.05f, y + 0.77f, 0.18f);
                MakeCpu(fur, "Torre", x + 0.28f, y + 0.77f, rz - 0.25f, x + 0.45f, y + 1.17f, rz + 0.15f);
                Box(fur, "Asiento", x - 0.22f, y + 0.42f, rz + 0.6f, x + 0.22f, y + 0.46f, rz + 1.05f, chairM, false);
                Box(fur, "Respaldo", x - 0.22f, y + 0.46f, rz + 1.0f, x + 0.22f, y + 0.9f, rz + 1.05f, chairM, false);
            }
        }
    }

    static void Hall(Transform fl, Transform fur, float y)
    {
        foreach (int s in new[] { -1, 1 })
            foreach (float z in new[] { 26f, 34f, 42f })
            {
                Cyl(fl, "Columna", new Vector3(s * 6.5f, y, z), 0.25f, WH, concreteM);
                Box(fur, "BancoHall", s * 9.0f - 0.25f, y, z - 1.2f, s * 9.0f + 0.25f, y + 0.45f, z + 1.2f, woodM);
                Box(fur, "BancoHallCentro", s * 4.2f - 0.25f, y, z - 1.2f, s * 4.2f + 0.25f, y + 0.45f, z + 1.2f, woodM);
            }
        PLight(fl, new Vector3(0f, y + 3.2f, 30f), 16f, 5f, new Color(1f, 0.97f, 0.9f), false); PLight(fl, new Vector3(0f, y + 3.2f, 40f), 16f, 5f, new Color(1f, 0.97f, 0.9f), false);
        WP(0, "Hall1", -6f, y, 30f); WP(0, "Hall2", 6f, y, 30f); WP(0, "Hall3", -6f, y, 40f); WP(0, "Hall4", 6f, y, 40f);
    }

    static void Rest(Transform fl, Transform fur, int f, float y)
    {
        if (f == 4) { WP(f, "Hall", -6f, y, 47f); return; }
        foreach (int s in new[] { -1, 1 })
        {
            Box(fur, "AsientoLateral", Mathf.Min(s * 10.9f, s * 10.4f), y, 45f, Mathf.Max(s * 10.9f, s * 10.4f), y + 0.45f, 49.2f, chairM);
            Box(fur, "AsientoCentral", Mathf.Min(s * 2.9f, s * 2.45f), y, 45f, Mathf.Max(s * 2.9f, s * 2.45f), y + 0.45f, 49f, chairM);
        }
        if (f != 0) Box(fur, "PizarraAcrilica", 10.8f, y + 1f, 45.5f, 10.85f, y + 2.2f, 48.5f, boardM, false);
        PLight(fl, new Vector3(0, y + 3.2f, 47f), 14f, 5f, new Color(1f, 0.97f, 0.9f), false); Panel(fl, 0, y + WH, 47f); Panel(fl, 6, y + WH, 47f); Panel(fl, -6, y + WH, 47f);
        WP(f, "Descanso", 0f, y, 47f); WP(f, "DescansoO", -6f, y, 47f); WP(f, "DescansoE", 6f, y, 47f);
    }

    static void Baths(Transform fl, Transform fur, int f, float y)
    {
        foreach (int s in new[] { -1, 1 })
        {
            string n = (s < 0 ? "Baño Varones P" : "Baño Mujeres P") + f;
            MakeDoor(fl, n, s * 2.1f, 51.4f, 53.0f, y, s > 0, woodM, false);
            Label(fl, s < 0 ? "VARONES" : "MUJERES", new Vector3(s * 1.93f, y + 2.5f, 52.2f), s > 0 ? 90f : -90f, 0.06f, new Color(0.1f, 0.2f, 0.6f));
            foreach (float x in new[] { 4.6f, 6.6f, 8.6f }) Box(fur, "Cubiculo", s * x - 0.03f, y, 52.5f, s * x + 0.03f, y + 2f, 54f, wallM);
            Box(fur, "Lavamanos", Mathf.Min(s * 9.2f, s * 10.8f), y, 50.3f, Mathf.Max(s * 9.2f, s * 10.8f), y + 0.85f, 50.9f, deskM);
            Panel(fl, s * 6.5f, y + WH, 52f);
        }
    }

    static void Elevators(Transform fl, int f, float y)
    {
        // pared gris oscuro con dos puertas color crema, cartel entre ellas y botón de llamada (como en la facultad)
        Box(fl, "Ascensor_Cuerpo", 8.9f, y, 6.2f, 11f, y + WH, 11.2f, pilarM);
        foreach (float z0 in new[] { 6.4f, 8.8f })
        {
            Box(fl, "Ascensor_Puerta", 8.75f, y, z0, 8.9f, y + 2.2f, z0 + 2f, elevM);
            Box(fl, "Ascensor_Marco", 8.73f, y + 2.2f, z0 - 0.08f, 8.9f, y + 2.3f, z0 + 2.08f, blackM, false);
            Box(fl, "Ascensor_Marco", 8.73f, y, z0 - 0.08f, 8.9f, y + 2.2f, z0, blackM, false);
            Box(fl, "Ascensor_Marco", 8.73f, y, z0 + 2f, 8.9f, y + 2.2f, z0 + 2.08f, blackM, false);
            Box(fl, "Ascensor_Junta", 8.72f, y, z0 + 0.99f, 8.75f, y + 2.2f, z0 + 1.01f, blackM, false);
            Box(fl, "Ascensor_Boton", 8.7f, y + 1.1f, z0 + 2.12f, 8.75f, y + 1.25f, z0 + 2.22f, yellowM, false);
        }
        Box(fl, "Ascensor_Afiche", 8.84f, y + 1.3f, 8.47f, 8.9f, y + 2.0f, 8.77f, Mat("AficheAscensor", new Color(0.1f, 0.09f, 0.12f), 0.3f), false);
        Box(fl, "Ascensor_AficheLogo", 8.82f, y + 1.55f, 8.55f, 8.84f, y + 1.8f, 8.69f, Mat("AficheLogo", new Color(0.9f, 0.45f, 0.15f), 0.3f), false);
        Label(fl, "ASCENSORES", new Vector3(8.7f, y + 2.6f, 8.7f), 90f, 0.07f, Color.white);
    }
}
