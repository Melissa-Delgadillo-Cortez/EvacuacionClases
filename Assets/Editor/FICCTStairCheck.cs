using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FICCTStairCheck
{
    // Recorre la escalera con una cápsula del tamaño del jugador y avisa dónde choca (cabeza o cuerpo).
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FICCT.unity");
        Physics.SyncTransforms();
        const float r = 0.3f, h = 1.8f;
        float SXE = -5.5f, SXL1 = -8.2f, SXL0 = -10.6f, SZ0 = 6.1f, SZ1 = 9.5f, SZ2 = 10.3f, SZ3 = 13.7f;
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 4; i++) if (args[i] == "-stair") { SXE = float.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture); SZ0 = float.Parse(args[i + 2], System.Globalization.CultureInfo.InvariantCulture); SZ1 = float.Parse(args[i + 3], System.Globalization.CultureInfo.InvariantCulture); SZ2 = float.Parse(args[i + 4], System.Globalization.CultureInfo.InvariantCulture); SZ3 = float.Parse(args[i + 5], System.Globalization.CultureInfo.InvariantCulture); SXL1 = SXE - 2.7f; SXL0 = SXL1 - 1.8f; }
        int hits = 0;
        for (int f = 0; f < 4; f++)
        {
            float yb = 4f * f, zA = (SZ0 + SZ1) / 2f, zB = (SZ2 + SZ3) / 2f;
            // puntos del camino: tramo A, descanso, tramo B, llegada
            for (int i = 0; i <= 10; i++) hits += Test(new Vector3(SXE - 0.3f * (i - 0.5f), yb + 0.2f * i + 0.02f, zA), r, h, "P" + f + " A" + i);
            for (float x = SXL1 - 0.2f; x >= SXL0 + 0.4f; x -= 0.3f) { hits += Test(new Vector3(x, yb + 2.02f, zA), r, h, "P" + f + " desc"); }
            for (float z = zA; z <= zB; z += 0.3f) hits += Test(new Vector3(SXL0 + 0.6f, yb + 2.02f, z), r, h, "P" + f + " desc-giro z" + z.ToString("0.0"));
            for (int j = 0; j <= 10; j++) hits += Test(new Vector3(SXL1 + 0.3f * (j - 0.5f), yb + 2f + 0.2f * j + 0.02f, zB), r, h, "P" + f + " B" + j);
        }
        // barrido por todo el ancho de cada tramo y las zonas de llegada (pisos 1..4) y de salida
        for (int f = 0; f < 4; f++)
        {
            float yb = 4f * f;
            foreach (float zf in new[] { 0.15f, 0.5f, 0.85f })
            {
                float zA = Mathf.Lerp(SZ0, SZ1, zf), zB = Mathf.Lerp(SZ2, SZ3, zf);
                for (int i = 0; i <= 10; i++) hits += Test(new Vector3(SXE - 0.3f * (i - 0.5f), yb + 0.2f * i + 0.02f, zA), r, h, "ancho P" + f + " A" + i + " z" + zA.ToString("0.00"));
                for (int j = 0; j <= 10; j++) hits += Test(new Vector3(SXL1 + 0.3f * (j - 0.5f), yb + 2f + 0.2f * j + 0.02f, zB), r, h, "ancho P" + f + " B" + j + " z" + zB.ToString("0.00"));
            }
            // llegada al piso siguiente y salida del piso (a pie, sobre la losa)
            for (float x = SXE - 0.6f; x <= SXE + 1.5f; x += 0.3f) hits += Test(new Vector3(x, yb + 4.02f, (SZ2 + SZ3) / 2f), r, h, "llegada P" + (f + 1) + " x" + x.ToString("0.0"));
            for (float x = SXE + 1.5f; x >= SXE - 0.6f; x -= 0.3f) hits += Test(new Vector3(x, yb + 0.02f, (SZ0 + SZ1) / 2f), r, h, "salida P" + f + " x" + x.ToString("0.0"));
        }
        Debug.Log("STAIRCHECK choques: " + hits);
    }

    static int Test(Vector3 feet, float r, float h, string n)
    {
        Collider[] c = Physics.OverlapCapsule(feet + Vector3.up * (0.4f + r), feet + Vector3.up * (h - r), r - 0.02f);
        if (c.Length == 0) return 0;
        string s = ""; foreach (var k in c) s += k.name + "(" + k.transform.parent?.name + ") ";
        Debug.Log("STAIRCHECK " + n + " en " + feet + ": " + s);
        return 1;
    }
}
