using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class FICCTVerify
{
    static bool Path(Vector3 a, Vector3 b, string n)
    {
        NavMeshHit h1, h2;
        if (!NavMesh.SamplePosition(a, out h1, 2f, NavMesh.AllAreas)) { Debug.Log("VERIFY sin navmesh en origen " + n + " " + a); return false; }
        if (!NavMesh.SamplePosition(b, out h2, 2f, NavMesh.AllAreas)) { Debug.Log("VERIFY sin navmesh en destino " + n); return false; }
        NavMeshPath p = new NavMeshPath(); NavMesh.CalculatePath(h1.position, h2.position, NavMesh.AllAreas, p);
        float len = 0; for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i - 1], p.corners[i]);
        Debug.Log("VERIFY " + n + " -> " + p.status + " largo " + len.ToString("0"));
        return p.status == NavMeshPathStatus.PathComplete;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT.unity");
        Vector3 patio = new Vector3(0, 0, -26);
        int bad = 0, tot = 0;
        foreach (NpcAgent n in Object.FindObjectsByType<NpcAgent>(FindObjectsSortMode.None)) { tot++; if (!Path(n.transform.position, patio, n.name)) bad++; }
        Debug.Log("VERIFY personas sin ruta: " + bad + " de " + tot);
        Path(new Vector3(6.4f, 8.05f, 8.7f), patio, "jugador");
        Path(new Vector3(6.4f, 8.05f, 7.0f), new Vector3(-8.0f, 0f, 14.2f), "jugador -> cuarto de llaves");
        Path(new Vector3(-8.0f, 0f, 14.2f), patio, "Don Mateo -> patio");
        Path(new Vector3(0, 16, 28), new Vector3(0, 12, 12), "P4 -> P3 lobby");
        Path(new Vector3(0, 16, 28), new Vector3(-13.2f, 0, 48), "P4 -> escalera emergencia pie");
        Path(new Vector3(0, 16, 28), new Vector3(0, 0, 4), "P4 -> hall principal");
        Path(new Vector3(0, 4, 40), new Vector3(0, 0.0f, 12), "P1 -> PB");

        GameManager.FixTexts();
        string dir = "Shots"; Directory.CreateDirectory(dir);
        Camera cam = Object.FindFirstObjectByType<Camera>();
        PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
        Object.DestroyImmediate(pc.GetComponent<CharacterController>());
        (Vector3 pos, Vector3 look, string name)[] shots = {
            (new Vector3(0, 14, -60), new Vector3(0, 8, 20), "ext_frente"),
            (new Vector3(-40, 12, 30), new Vector3(-11, 8, 40), "ext_lado"),
            (new Vector3(6.4f, 9.6f, 8.7f), new Vector3(-4, 9.2f, 8.7f), "spawn_p2"),
            (new Vector3(0, 9.6f, 21), new Vector3(0, 9.3f, 44), "pasillo_p2"),
            (new Vector3(3, 5.6f, 33), new Vector3(9, 4.8f, 30), "aula_p1"),
            (new Vector3(3, 17.6f, 33), new Vector3(9, 16.8f, 33), "lab_p4"),
            (new Vector3(-2.0f, 1.7f, 4.0f), new Vector3(-8f, 1.6f, 8f), "pb_escalera_frente"),
            (new Vector3(4.0f, 1.7f, 7.0f), new Vector3(-6f, 2.0f, 8.0f), "pb_escalera_desde_ascensores"),
            (new Vector3(-9.0f, 3.6f, 8.0f), new Vector3(4f, 2.0f, 8.0f), "pb_desde_descanso"),
            (new Vector3(0f, 1.7f, 18f), new Vector3(-8f, 1.6f, 12f), "llaves"),
            (new Vector3(-2.0f, 9.0f, 3.0f), new Vector3(-7f, 8.5f, 8.0f), "p2_escalera_llegada"),
            (new Vector3(3.0f, 9.7f, 14f), new Vector3(-8f, 9.5f, 8f), "p2_lobby_oeste"),
            (new Vector3(0, 5.6f, -3), new Vector3(0, 5f, 8), "balcon"),
            (new Vector3(0, 1.6f, -8), new Vector3(0, 2.2f, 6), "real_entrada"),
            (new Vector3(0, 1.6f, -14), new Vector3(0, 3.5f, 0), "real_entrada_lejos"),
            (new Vector3(-1.5f, 1.6f, 3), new Vector3(-6, 1.3f, 8.7f), "real_escalera"),
            (new Vector3(3.5f, 1.6f, 9), new Vector3(9, 1.2f, 8.7f), "real_ascensores"),
            (new Vector3(2.5f, 1.6f, 10), new Vector3(8, 1.5f, 14), "real_caja"),
            (new Vector3(-2.5f, 1.6f, 15), new Vector3(-7, 1.4f, 17.5f), "real_docentes"),
            (new Vector3(-2.0f, 9.0f, 8.7f), new Vector3(-6, 8.5f, 8.7f), "real_escalera_p2"),
        };
        RenderTexture rt = new RenderTexture(1280, 720, 24);
        foreach (var s in shots)
        {
            cam.transform.position = s.pos; cam.transform.LookAt(s.look);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            Texture2D t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply();
            File.WriteAllBytes(dir + "/" + s.name + ".png", t.EncodeToPNG());
            RenderTexture.active = null;
        }
        Debug.Log("VERIFY capturas listas");
    }
}

public static class FICCTDiag
{
    static void P(Vector3 a, Vector3 b, string n)
    {
        NavMeshHit h1, h2; bool o1 = NavMesh.SamplePosition(a, out h1, 1.5f, NavMesh.AllAreas), o2 = NavMesh.SamplePosition(b, out h2, 1.5f, NavMesh.AllAreas);
        if (!o1 || !o2) { Debug.Log("DIAG " + n + " sin muestra " + o1 + o2); return; }
        NavMeshPath p = new NavMeshPath(); NavMesh.CalculatePath(h1.position, h2.position, NavMesh.AllAreas, p);
        Vector3 last = p.corners.Length > 0 ? p.corners[p.corners.Length - 1] : Vector3.zero;
        Debug.Log("DIAG " + n + " " + p.status + " ultimo " + last);
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT.unity");
        P(new Vector3(0, 0, 12), new Vector3(0, 0, 3), "lobby->entrada interior");
        P(new Vector3(0, 0, 3), new Vector3(0, 0, -3), "entrada->vereda");
        P(new Vector3(0, 0, -3), new Vector3(0, 0, -26), "vereda->patio");
        P(new Vector3(0, 0, 12), new Vector3(0, 0, 40), "lobby->hall");
        P(new Vector3(6.4f, 8.05f, 8.7f), new Vector3(-9, 4.05f, 8.7f), "P2 -> arriba de tramo P1");
        P(new Vector3(6.4f, 8.05f, 8.7f), new Vector3(6.4f, 4.05f, 8.7f), "P2->P1 lobby");
        P(new Vector3(6.4f, 4.05f, 8.7f), new Vector3(6.4f, 0.05f, 8.7f), "P1->PB lobby");
    }
}

public static class FICCTBisect
{
    public static void Build()
    {
        string scene = "Assets/Scenes/Escenario.unity";
        foreach (string a in System.Environment.GetCommandLineArgs()) if (a.StartsWith("Assets/") && a.EndsWith(".unity")) scene = a;
        var o = new BuildPlayerOptions();
        o.scenes = new[] { scene }; o.locationPathName = "BuildTest/test.exe"; o.target = BuildTarget.StandaloneWindows64;
        var r = BuildPipeline.BuildPlayer(o);
        Debug.Log("BISECT " + scene + " " + r.summary.result);
    }
}
