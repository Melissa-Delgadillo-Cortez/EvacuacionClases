using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class FICCTBuilder
{
    [MenuItem("FICCT/1. Construir escenario completo")]
    public static void BuildScene()
    {
        mats.Clear(); normalLights.Clear(); emergLights.Clear(); panels.Clear(); doors.Clear();
        MakeMaterials();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Transform b = Group("Edificio_FICCT");
        BuildSlabs(b);
        for (int f = 0; f <= 4; f++) BuildFloor(b, f);
        BuildStairs(b); BuildExteriorStairs(b); BuildBalcony(b); BuildSigns(b);
        BuildEnvironment();
        Transform pts = Group("Rutas_Personas");
        for (int f = 0; f < 5; f++) foreach (Transform t in floorPts[f]) t.SetParent(pts, true);

        // Navegación (antes de agregar derrumbe y personas)
        GameObject ns = new GameObject("NavMesh");
        NavMeshSurface surf = ns.AddComponent<NavMeshSurface>();
        surf.collectObjects = CollectObjects.All; surf.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surf.BuildNavMesh();
        string nmPath = "Assets/Scenes/FICCT_NavMesh.asset";
        AssetDatabase.DeleteAsset(nmPath);
        AssetDatabase.CreateAsset(surf.navMeshData, nmPath);

        PlayerController pc = BuildPlayer();
        BuildManagers();
        BuildNpcs();

        LightingSettings ls = new LightingSettings(); ls.bakedGI = false; ls.realtimeGI = false; ls.autoGenerate = false;
        AssetDatabase.DeleteAsset("Assets/Scenes/FICCT_Lighting.lighting");
        AssetDatabase.CreateAsset(ls, "Assets/Scenes/FICCT_Lighting.lighting");
        Lightmapping.lightingSettings = ls;

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        PublishToEscenario();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "Simulacro FICCT"; PlayerSettings.companyName = "FICCT";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.runInBackground = true; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
        AssetDatabase.SaveAssets();
        Debug.Log("FICCT: escenario construido. Luces normales: " + normalLights.Count + ", emergencia: " + emergLights.Count);
    }

    /// <summary>
    /// Escenario.unity es la escena que Unity abre por defecto: aquí queda el edificio completo también.
    /// La escena original (puerta y pisos de prueba) se conserva una sola vez como Escenario_Prototipo.unity.
    /// </summary>
    static void PublishToEscenario()
    {
        const string esc = "Assets/Scenes/Escenario.unity", backup = "Assets/Scenes/Escenario_Prototipo.unity";
        if (File.Exists(esc) && !File.Exists(backup)) { File.Copy(esc, backup); AssetDatabase.ImportAsset(backup); }
        File.Copy(ScenePath, esc, true);
        AssetDatabase.ImportAsset(esc, ImportAssetOptions.ForceUpdate);
    }

    [MenuItem("FICCT/2. Compilar ejecutable (Build/)")]
    public static void BuildExe()
    {
        Directory.CreateDirectory("Build");
        BuildPlayerOptions o = new BuildPlayerOptions();
        o.scenes = new[] { ScenePath }; o.locationPathName = "Build/SimulacroFICCT.exe";
        o.target = BuildTarget.StandaloneWindows64; o.options = BuildOptions.None;
        var r = BuildPipeline.BuildPlayer(o);
        Debug.Log("FICCT build: " + r.summary.result + " " + r.summary.totalSize);
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    public static void BatchBuildScene() { BuildScene(); }

    // ---------------------------------------------------------------- exterior
    static void BuildEnvironment()
    {
        Transform t = Group("Exterior");
        Box(t, "Suelo", -80f, -2f, -70f, 80f, -0.02f, 110f, grassM);
        Box(t, "Patio", -26f, -0.3f, -46f, 26f, 0f, -6f, paveM);
        Box(t, "Vereda", -6f, -0.3f, -6f, 6f, 0f, -0.3f, paveM);
        Box(t, "CaminoOeste", -30f, -0.3f, -6f, -12f, 0f, 64f, paveM);
        Box(t, "CaminoPatio", -30f, -0.3f, -46f, -12f, 0f, -6f, paveM);
        // zona de encuentro
        Box(t, "MarcaEncuentro", -11f, 0f, -34f, 11f, 0.03f, -18f, greenM, false);
        Box(t, "CartelPoste1", -5.1f, 0f, -17.1f, -4.9f, 3.4f, -16.9f, metalM); Box(t, "CartelPoste2", 4.9f, 0f, -17.1f, 5.1f, 3.4f, -16.9f, metalM);
        Box(t, "CartelEncuentro", -5.5f, 2.2f, -17.1f, 5.5f, 3.6f, -16.95f, greenM, false);
        Label(t, "PUNTO DE ENCUENTRO", new Vector3(0, 2.9f, -17.2f), 180f, 0.11f, Color.white);
        GameObject ap = new GameObject("PuntoDeEncuentro"); ap.transform.position = new Vector3(0, 1.5f, -26f);
        BoxCollider bc = ap.AddComponent<BoxCollider>(); bc.size = new Vector3(22f, 3f, 16f); bc.isTrigger = true; ap.AddComponent<AssemblyPoint>();
        foreach (float x in new[] { -16f, 0f, 16f }) Box(t, "BancoPatio", x - 1f, 0f, -42f, x + 1f, 0.45f, -41.5f, woodM);
        Label(t, "FICCT", new Vector3(0, 18.3f, -0.5f), 0f, 0.6f, new Color(0.1f, 0.2f, 0.6f));
        Label(t, "FACULTAD DE CIENCIAS Y TECNOLOGIA", new Vector3(0, 16.9f, -0.5f), 0f, 0.14f, new Color(0.1f, 0.2f, 0.6f));
        // árboles
        System.Random r = new System.Random(5);
        for (int i = 0; i < 26; i++)
        {
            float x = (float)(r.NextDouble() * 110 - 55), z = (float)(r.NextDouble() * 150 - 45);
            if (Mathf.Abs(x) < 34 && z > -48 && z < 66) continue;
            Cyl(t, "Tronco", new Vector3(x, 0, z), 0.25f, 3f, woodM);
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Sphere); c.name = "Copa"; c.transform.SetParent(t, false);
            c.transform.position = new Vector3(x, 4.2f, z); c.transform.localScale = Vector3.one * 3.6f; c.GetComponent<Renderer>().sharedMaterial = Mat("Hojas", new Color(0.15f, 0.4f, 0.15f), 0.05f);
            Object.DestroyImmediate(c.GetComponent<Collider>()); c.isStatic = true;
        }
        // perímetro: reja visible + paredes invisibles (no se sale del escenario)
        float X = 60f, Z0 = -52f, Z1 = 95f;
        Box(t, "Reja_N", -X, 0.8f, Z1 - 0.05f, X, 0.9f, Z1, metalM, false); Box(t, "Reja_N2", -X, 1.8f, Z1 - 0.05f, X, 1.9f, Z1, metalM, false);
        Box(t, "Reja_S", -X, 0.8f, Z0, X, 0.9f, Z0 + 0.05f, metalM, false); Box(t, "Reja_S2", -X, 1.8f, Z0, X, 1.9f, Z0 + 0.05f, metalM, false);
        Box(t, "Reja_O", -X, 0.8f, Z0, -X + 0.05f, 0.9f, Z1, metalM, false); Box(t, "Reja_O2", -X, 1.8f, Z0, -X + 0.05f, 1.9f, Z1, metalM, false);
        Box(t, "Reja_E", X - 0.05f, 0.8f, Z0, X, 0.9f, Z1, metalM, false); Box(t, "Reja_E2", X - 0.05f, 1.8f, Z0, X, 1.9f, Z1, metalM, false);
        for (float x = -X; x <= X; x += 6f) { Box(t, "Poste", x - 0.05f, 0f, Z0, x + 0.05f, 2f, Z0 + 0.1f, metalM, false); Box(t, "Poste", x - 0.05f, 0f, Z1 - 0.1f, x + 0.05f, 2f, Z1, metalM, false); }
        for (float z = Z0; z <= Z1; z += 6f) { Box(t, "Poste", -X, 0f, z - 0.05f, -X + 0.1f, 2f, z + 0.05f, metalM, false); Box(t, "Poste", X - 0.1f, 0f, z - 0.05f, X, 2f, z + 0.05f, metalM, false); }
        Transform inv = Group("LimitesInvisibles", t);
        foreach (float[] w in new[] { new[] { -X - 1f, -2f, Z0 - 1f, X + 1f, 12f, Z0 }, new[] { -X - 1f, -2f, Z1, X + 1f, 12f, Z1 + 1f }, new[] { -X - 1f, -2f, Z0, -X, 12f, Z1 }, new[] { X, -2f, Z0, X + 1f, 12f, Z1 } })
        { GameObject g = Box(inv, "Limite", w[0], w[1], w[2], w[3], w[4], w[5], grassM); Object.DestroyImmediate(g.GetComponent<MeshRenderer>()); }

        // luz del sol y cielo
        GameObject sun = new GameObject("Sol"); sun.transform.rotation = Quaternion.Euler(52f, 35f, 0f);
        Light l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.1f; l.color = new Color(1f, 0.96f, 0.88f); l.shadows = LightShadows.Hard;
        RenderSettings.sun = l;
        Material sky = new Material(Shader.Find("Skybox/Procedural"));
        AssetDatabase.DeleteAsset("Assets/Materiales/Gen/Cielo.mat"); AssetDatabase.CreateAsset(sky, "Assets/Materiales/Gen/Cielo.mat");
        RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
    }

    // ---------------------------------------------------------------- jugador y gestores
    static PlayerController BuildPlayer()
    {
        // Piso 2, frente a los ascensores, mirando hacia el oeste (hacia el primer escalón de la escalera)
        GameObject p = new GameObject("Jugador"); p.transform.position = new Vector3(6.4f, 8.05f, 8.7f); p.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
        CharacterController cc = p.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f; cc.slopeLimit = 50f;
        PlayerController pc = p.AddComponent<PlayerController>();
        GameObject cam = new GameObject("Camara"); cam.tag = "MainCamera"; cam.transform.SetParent(p.transform, false); cam.transform.localPosition = new Vector3(0, 1.62f, 0.05f);
        Camera c = cam.AddComponent<Camera>(); c.fieldOfView = 72f; c.nearClipPlane = 0.05f; c.farClipPlane = 400f; c.clearFlags = CameraClearFlags.Skybox;
        c.GetUniversalAdditionalCameraData().renderPostProcessing = true;   // necesario para el Volume de emergencia
        cam.AddComponent<AudioListener>(); pc.cam = c;
        GameObject em = new GameObject("ExtintorMano"); em.transform.SetParent(cam.transform, false); em.transform.localPosition = new Vector3(0.3f, -0.42f, 0.55f);
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder); body.name = "Cuerpo"; body.transform.SetParent(em.transform, false);
        body.transform.localPosition = new Vector3(0, 0.2f, 0); body.transform.localScale = new Vector3(0.13f, 0.2f, 0.13f); body.GetComponent<Renderer>().sharedMaterial = redM;
        Object.DestroyImmediate(body.GetComponent<Collider>());
        GameObject neck = GameObject.CreatePrimitive(PrimitiveType.Cube); neck.name = "Cabezal"; neck.transform.SetParent(em.transform, false);
        neck.transform.localPosition = new Vector3(0, 0.45f, 0.03f); neck.transform.localScale = new Vector3(0.05f, 0.06f, 0.12f); neck.GetComponent<Renderer>().sharedMaterial = blackM;
        Object.DestroyImmediate(neck.GetComponent<Collider>());
        pc.extModel = em;
        return pc;
    }

    static void BuildManagers()
    {
        GameObject m = new GameObject("Gestor");
        m.AddComponent<GameManager>(); m.AddComponent<Hud>(); FireManager fm = m.AddComponent<FireManager>(); m.AddComponent<SmokeSystem>();
        EmergencyLighting el = m.AddComponent<EmergencyLighting>();
        el.normalLights = normalLights.ToArray(); el.emergencyLights = emergLights.ToArray(); el.panels = panels.ToArray(); el.panelOn = panelOn; el.panelOff = panelOff;
        el.sun = RenderSettings.sun; el.emergencyVolume = MakeEmergencyVolume();

        // derrumbe en la salida principal (inactivo hasta el bloqueo)
        GameObject d = new GameObject("Derrumbe_SalidaPrincipal");
        System.Random r = new System.Random(11);
        for (int i = 0; i < 14; i++)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = "Escombro"; c.transform.SetParent(d.transform, false);
            c.transform.position = new Vector3(-2.8f + 0.45f * i, 0.4f + (float)r.NextDouble() * 0.9f, 0.6f + (float)r.NextDouble() * 1.8f);
            c.transform.rotation = Quaternion.Euler((float)r.NextDouble() * 40, (float)r.NextDouble() * 90, (float)r.NextDouble() * 40);
            c.transform.localScale = new Vector3(1.0f, 1.2f + (float)r.NextDouble(), 1.0f); c.GetComponent<Renderer>().sharedMaterial = concreteM;
        }
        Box(d.transform, "BloqueoSolido", -3f, 0f, 0.2f, 3f, 2.6f, 2.6f, concreteM, true, false).GetComponent<Renderer>().enabled = false;
        NavMeshObstacle ob = d.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.center = new Vector3(0, 1.3f, 1.4f); ob.size = new Vector3(6.4f, 2.6f, 2.6f); ob.carving = true;
        BlockedRoute br = m.AddComponent<BlockedRoute>(); br.debris = d; d.SetActive(false);

        // puntos de ignición
        Transform ign = Group("Ignicion");
        Door a23 = doors["Aula 23"];
        AddIgn(ign, fm, 0f, "el Aula 23 (Piso 2)", new Vector3(5f, 8f, 31.6f), a23, false, true);
        AddIgn(ign, fm, 14f, "el Aula 23 (Piso 2)", new Vector3(9f, 8f, 34f), a23, false, true);
        AddIgn(ign, fm, 35f, "el pasillo del Piso 2", new Vector3(0f, 8f, 32f), a23, true, false);
        AddIgn(ign, fm, 50f, "el Aula 13 (Piso 1)", new Vector3(6f, 4f, 31.6f), null, false, false);
        AddIgn(ign, fm, 68f, "el pasillo del Piso 2", new Vector3(0f, 8f, 24f), null, false, false);
        AddIgn(ign, fm, 85f, "el Aula 33 (Piso 3)", new Vector3(6f, 12f, 31.6f), null, false, false);
        AddIgn(ign, fm, 100f, "el lobby del Piso 2", new Vector3(3f, 8f, 15f), null, false, false);
        AddIgn(ign, fm, 120f, "el pasillo del Piso 1", new Vector3(0f, 4f, 26f), null, false, false);
        AddIgn(ign, fm, 140f, "el lobby de Planta Baja", new Vector3(3f, 0f, 12f), null, false, false);
        AddIgn(ign, fm, 155f, "el pasillo del Piso 3", new Vector3(0f, 12f, 34f), null, false, false);
    }

    /// <summary>Volume global de posproceso que entra poco a poco en la emergencia: viñeta roja y tono cálido apagado.</summary>
    static Volume MakeEmergencyVolume()
    {
        const string path = "Assets/Settings/VolumenEmergencia.asset";
        AssetDatabase.DeleteAsset(path);
        VolumeProfile prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, path);
        Vignette vg = prof.Add<Vignette>(true);
        vg.intensity.Override(0.42f); vg.smoothness.Override(0.55f); vg.color.Override(new Color(0.35f, 0f, 0f));
        ColorAdjustments ca = prof.Add<ColorAdjustments>(true);
        ca.colorFilter.Override(new Color(1f, 0.8f, 0.75f)); ca.saturation.Override(-18f); ca.postExposure.Override(-0.15f);
        AssetDatabase.AddObjectToAsset(vg, prof); AssetDatabase.AddObjectToAsset(ca, prof);
        EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        GameObject go = new GameObject("Volumen_Emergencia");
        Volume v = go.AddComponent<Volume>(); v.isGlobal = true; v.priority = 10f; v.weight = 0f; v.sharedProfile = prof;
        return v;
    }

    static void AddIgn(Transform p, FireManager fm, float delay, string label, Vector3 pos, Door d, bool needsOpen, bool inRoom)
    {
        GameObject g = new GameObject("Ignicion_" + label); g.transform.SetParent(p, false); g.transform.position = pos;
        IgnitionPoint ip = g.AddComponent<IgnitionPoint>(); ip.delay = delay; ip.label = label; ip.door = d; ip.needsOpenDoor = needsOpen; ip.inRoom = inRoom;
        fm.points.Add(ip);
    }

    // ---------------------------------------------------------------- personas
    static readonly string[] Names = { "Ana", "Luis", "Carla", "Pedro", "Rosa", "Diego", "Mariana", "Jorge", "Lucía", "Andrés", "Paola", "Sergio", "Valeria", "Marcos", "Daniela", "Rafael", "Camila", "Iván", "Elena", "Hugo", "Sofía", "Pablo", "Noelia", "Óscar", "Gabriela", "Raúl", "Tania", "Julio", "Mónica", "Bruno", "Alicia" };

    static NpcAgent MakeNpc(Transform parent, string name, Vector3 pos, NpcAgent.Role role, Transform[] pts, int seed)
    {
        System.Random r = new System.Random(seed);
        NavMeshHit h; if (NavMesh.SamplePosition(pos, out h, 2.5f, NavMesh.AllAreas)) pos = h.position; else Debug.LogWarning("NPC fuera de NavMesh: " + name + " " + pos);
        GameObject g = new GameObject("Persona_" + name); g.transform.SetParent(parent, false); g.transform.position = pos;
        Rigidbody rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true;
        CapsuleCollider cap = g.AddComponent<CapsuleCollider>(); cap.isTrigger = true; cap.radius = 0.35f; cap.height = 1.8f; cap.center = new Vector3(0, 0.9f, 0);
        NavMeshAgent ag = g.AddComponent<NavMeshAgent>(); ag.radius = 0.3f; ag.height = 1.8f; ag.stoppingDistance = 0.3f;
        ag.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; ag.enabled = false;
        Color[] shirts = { new Color(0.8f, 0.2f, 0.2f), new Color(0.2f, 0.4f, 0.8f), new Color(0.2f, 0.6f, 0.3f), new Color(0.9f, 0.7f, 0.1f), new Color(0.5f, 0.2f, 0.6f), new Color(0.9f, 0.5f, 0.1f), new Color(0.15f, 0.15f, 0.2f), new Color(0.85f, 0.85f, 0.85f) };
        Color[] skins = { new Color(0.85f, 0.65f, 0.5f), new Color(0.7f, 0.5f, 0.35f), new Color(0.55f, 0.38f, 0.28f), new Color(0.93f, 0.78f, 0.65f) };
        Color[] hair = { new Color(0.05f, 0.04f, 0.04f), new Color(0.2f, 0.12f, 0.06f), new Color(0.4f, 0.3f, 0.15f) };
        int si = r.Next(shirts.Length), ki = r.Next(skins.Length), hi = r.Next(hair.Length);
        Transform body = Group("Cuerpo", g.transform);
        Prim(body, PrimitiveType.Capsule, new Vector3(0, 0.45f, 0), new Vector3(0.3f, 0.45f, 0.3f), Mat("Pantalon", new Color(0.12f, 0.14f, 0.25f), 0.1f));
        Prim(body, PrimitiveType.Capsule, new Vector3(0, 1.1f, 0), new Vector3(0.5f, 0.38f, 0.5f), Mat("Ropa" + si, shirts[si], 0.1f));
        Prim(body, PrimitiveType.Sphere, new Vector3(0, 1.62f, 0), new Vector3(0.27f, 0.3f, 0.27f), Mat("Piel" + ki, skins[ki], 0.2f));
        Prim(body, PrimitiveType.Sphere, new Vector3(0, 1.72f, -0.02f), new Vector3(0.29f, 0.2f, 0.29f), Mat("Pelo" + hi, hair[hi], 0.2f));
        GameObject mk = new GameObject("Marca"); mk.transform.SetParent(g.transform, false); mk.transform.localPosition = new Vector3(0, 2.25f, 0);
        TextMesh tm = mk.AddComponent<TextMesh>(); tm.font = font; tm.fontSize = 64; tm.characterSize = 0.07f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.color = role == NpcAgent.Role.Trapped ? new Color(1f, 0.3f, 0.1f) : new Color(1f, 0.9f, 0.2f); tm.text = "!";
        mk.GetComponent<MeshRenderer>().sharedMaterial = font.material; mk.AddComponent<FaceCamera>(); mk.SetActive(role == NpcAgent.Role.Trapped);
        NpcAgent n = g.AddComponent<NpcAgent>(); n.role = role; n.points = pts; n.displayName = name; n.bodyRoot = body; n.marker = tm;
        return n;
    }

    static void Prim(Transform p, PrimitiveType t, Vector3 pos, Vector3 scale, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(t); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m; Object.DestroyImmediate(g.GetComponent<Collider>());
    }

    static bool Reachable(Vector3 a, Vector3 b)
    {
        NavMeshHit h1, h2;
        if (!NavMesh.SamplePosition(a, out h1, 1.5f, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out h2, 1.5f, NavMesh.AllAreas)) return false;
        NavMeshPath p = new NavMeshPath(); NavMesh.CalculatePath(h1.position, h2.position, NavMesh.AllAreas, p);
        return p.status == NavMeshPathStatus.PathComplete;
    }

    static void BuildNpcs()
    {
        Transform root = Group("Personas");
        // se descartan los puntos de ruta que no estén conectados al resto del piso
        for (int f = 0; f < 5; f++)
        {
            Vector3 refP = new Vector3(0, 4f * f, 11f);
            List<Transform> ok = new List<Transform>();
            foreach (Transform t in floorPts[f]) { if (Reachable(refP, t.position)) ok.Add(t); else { Debug.Log("FICCT: punto descartado " + t.name + " piso " + f); Object.DestroyImmediate(t.gameObject); } }
            floorPts[f] = ok;
        }
        List<Transform> all = new List<Transform>(); for (int f = 0; f < 5; f++) all.AddRange(floorPts[f]);
        int[] perFloor = { 4, 5, 5, 5, 4 }; int k = 0;
        for (int f = 0; f < 5; f++)
        {
            Transform[] pts = floorPts[f].ToArray();
            for (int i = 0; i < perFloor[f]; i++, k++)
            {
                Transform start = pts[(i * 3 + f) % pts.Length];
                bool roam = (k % 4 == 3);
                MakeNpc(root, Names[k % Names.Length], start.position, NpcAgent.Role.Wanderer, roam ? all.ToArray() : pts, 100 + k);
            }
        }
        MakeNpc(root, "Don Mateo (llaves)", new Vector3(-9.2f, 0f, 11.5f), NpcAgent.Role.Keyholder, floorPts[0].ToArray(), 300);
        MakeNpc(root, "Fernando", new Vector3(2f, 4f, 10f), NpcAgent.Role.Disoriented, floorPts[1].ToArray(), 301);
        MakeNpc(root, "Beatriz", new Vector3(0f, 16f, 28f), NpcAgent.Role.Disoriented, floorPts[4].ToArray(), 302);
        MakeNpc(root, "Ximena (herida)", new Vector3(9.5f, 8f, 37f), NpcAgent.Role.Trapped, null, 303);
        MakeNpc(root, "Tomás (atrapado)", new Vector3(5f, 12f, 47f), NpcAgent.Role.Trapped, null, 304);
        MakeNpc(root, "Rocío (herida)", new Vector3(-9.5f, 4f, 21f), NpcAgent.Role.Trapped, null, 305);
    }
}
